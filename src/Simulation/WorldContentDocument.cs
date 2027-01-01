using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectEngawa.Simulation;

public sealed record WorldContentDocument(
    int SchemaVersion,
    IReadOnlyList<RoomDefinition?> Rooms,
    PhysicalContent? Supplies = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TownLayout? Town = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<HouseholdDefinition?>? Households = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<FamilyTie>? FamilyTies = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int PopulationSeed = 0)
{
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (SchemaVersion != 1) errors.Add($"Unsupported world content schema version: {SchemaVersion}.");
        if (Rooms is null || Rooms.Count == 0) errors.Add("World content must contain at least one room.");
        else
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < Rooms.Count; index++)
            {
                var room = Rooms[index];
                if (room is null)
                {
                    errors.Add($"World content contains a null room at index {index}.");
                    continue;
                }
                if (!ids.Add(room.Id)) errors.Add($"World content contains duplicate room id '{room.Id}'.");
                errors.AddRange(room.Validate());
            }
        }
        if (Supplies is not null) errors.AddRange(Supplies.Validate(OutdoorRules.SuppliesRooms(Rooms, Town)));
        if (Town is not null) errors.AddRange(Town.Validate(Rooms));
        if (Households is { Count: > 0 }) errors.AddRange(HouseholdRules.Validate(this));
        if (FamilyTies is { Count: > 0 }) errors.AddRange(PopulationRoster.ValidateFamilies(this));

        return errors;
    }
}

public static class WorldContentJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static WorldContentDocument Read(string json)
    {
        var document = JsonSerializer.Deserialize<WorldContentDocument>(json, Options)
            ?? throw new InvalidDataException("World content JSON is empty.");
        var errors = document.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return Normalize(document);
    }

    public static PhysicalContent ReadSupplies(string json)
    {
        var supplies = JsonSerializer.Deserialize<PhysicalContent>(json, Options)
            ?? throw new InvalidDataException("Supplies JSON is empty.");
        // A shorthand at authoring time only: each meal has its own slot and identity.
        if (supplies.Items?.Any(i => i is { Count: > 1 and <= FixtureDefinition.MaxStored }) == true)
            supplies = supplies with { Items = supplies.Items.SelectMany(i => i is { Count: > 1 and <= FixtureDefinition.MaxStored }
                ? Enumerable.Range(0, i.Count).Select(n => i with { Id = $"{i.Id}_{n:00}", Slot = i.Slot + n, Count = 1 })
                : Enumerable.Repeat(i, 1)).ToArray() };
        var errors = supplies.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return supplies;
    }

    public static TownLayout ReadTown(string json)
    {
        var town = JsonSerializer.Deserialize<TownLayout>(json, Options)
            ?? throw new InvalidDataException("Town layout JSON is empty.");
        var errors = town.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return town;
    }

    public static WorldContentDocument WithTown(WorldContentDocument source, string json)
    {
        ArgumentNullException.ThrowIfNull(source);
        var town = ReadTown(json);
        using var data = JsonDocument.Parse(json);
        var root = data.RootElement;
        var hasInteriors = TryProperty(root, "interiors", out var interiors);
        var households = ReadHouseholds(root);
        if (households is { Count: 0 }) households = null;
        var familyTies = ReadFamilyTies(root);
        if (familyTies is { Count: 0 }) familyTies = null;
        var populationSeed = ReadPopulationSeed(root);
        var outdoor = OutdoorRules.SyntheticRoom(town);
        var hadOutdoor = source.Town?.OutdoorObjects is { Length: > 0 } && source.Supplies is not null ||
            (source.Supplies?.Fixtures?.Any(f => f is not null && f.RoomId == OutdoorRules.RoomId) ?? false) ||
            (source.Supplies?.Items?.Any(i => i is not null && i.RoomId == OutdoorRules.RoomId) ?? false);
        if (!hasInteriors && households is null && source.Households is not { Count: > 0 } &&
            !hadOutdoor && outdoor is null)
        {
            // A snapshot is authoritative for the optional family fields too: leaving
            // them out removes links and seed carried over from an earlier snapshot.
            var familyContent = source with { Town = town, FamilyTies = familyTies, PopulationSeed = populationSeed };
            if (familyTies is not null)
            {
                var familyErrors = PopulationRoster.ValidateFamilies(familyContent);
                if (familyErrors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, familyErrors));
            }
            return Normalize(familyContent);
        }

        RoomDefinition?[] rooms;
        if (hasInteriors)
        {
            try
            {
                rooms = interiors.Deserialize<RoomDefinition?[]>(Options) ?? throw new InvalidDataException("Missing interiors.");
            }
            catch (JsonException e)
            {
                throw new InvalidDataException("Invalid interiors in town snapshot.", e);
            }
        }
        else
        {
            rooms = (source.Rooms ?? []).ToArray();
        }

        var supplies = source.Supplies ?? throw new InvalidDataException("Missing supplies.");
        var roomIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var room in rooms)
        {
            if (room is not null && !string.IsNullOrWhiteSpace(room.Id)) roomIds.Add(room.Id);
        }
        // The synthetic outdoor room is never stored in Rooms; it exists only
        // while validating supplies and building stations, so outdoor seeds
        // belong to it only when the town actually has outdoor objects.
        if (outdoor is not null) roomIds.Add(OutdoorRules.RoomId);
        // Anything seeded for the previous households list or for a cottage that no
        // longer exists is removed before this snapshot is compiled, so re-applying
        // WithTown is idempotent and moving or deleting a household leaves no stale items.
        var oldGenerated = HouseholdRules.GeneratedItemIds(source.Households);
        var items = (supplies.Items ?? [])
            .Where(i => i is not null && !oldGenerated.Contains(i.Id) && roomIds.Contains(i.RoomId))
            .ToList();
        var fixtures = (supplies.Fixtures ?? [])
            .Where(f => f is not null && items.Any(i => i.RoomId == f.RoomId && i.ObjectId == f.ObjectId))
            .ToList();
        foreach (var room in rooms)
        {
            if (room is null) continue;
            foreach (var item in room.Objects.OfType<InteractiveObjectDefinition>())
            {
                if (!FurnitureCatalog.Supports(item.Template))
                    throw new InvalidDataException($"Unknown furniture type in {room.Id}: {item.Id}.");
                if (fixtures.Any(f => f.RoomId == room.Id && f.ObjectId == item.Id)) continue;
                if (FurnitureCatalog.Fixture(room.Id, item) is { } fixture) fixtures.Add(fixture);
            }
        }
        if (outdoor is not null)
        {
            foreach (var item in outdoor.Objects.OfType<InteractiveObjectDefinition>())
            {
                if (!FurnitureCatalog.Supports(item.Template))
                    throw new InvalidDataException($"Unknown furniture type in {OutdoorRules.RoomId}: {item.Id}.");
                if (fixtures.Any(f => f.RoomId == OutdoorRules.RoomId && f.ObjectId == item.Id)) continue;
                if (FurnitureCatalog.Fixture(OutdoorRules.RoomId, item) is { } fixture) fixtures.Add(fixture);
            }
        }

        var content = source with
        {
            Rooms = rooms,
            Town = town,
            Supplies = supplies with { Fixtures = fixtures, Items = items },
            Households = households,
            FamilyTies = familyTies,
            PopulationSeed = populationSeed
        };
        if (households is not null)
        {
            var householdErrors = HouseholdRules.Validate(content, checkCapacity: false);
            if (householdErrors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, householdErrors));
            var usedItemIds = items.Select(i => i.Id).ToHashSet(StringComparer.Ordinal);
            foreach (var household in households)
            {
                var definition = household!;
                var residents = definition.Residents!.Where(r => r is not null).Select(r => r!).ToArray();
                var tableIndex = fixtures.FindIndex(f => f.RoomId == definition.RoomId && f.ObjectId == "table");
                var sinkIndex = fixtures.FindIndex(f => f.RoomId == definition.RoomId && f.ObjectId == "kitchen_sink");
                if (tableIndex < 0 || sinkIndex < 0)
                    throw new InvalidDataException($"Household '{definition.RoomId}' needs table and kitchen_sink fixtures.");
                var table = fixtures[tableIndex];
                var sink = fixtures[sinkIndex];
                var surfaceCups = Math.Min(residents.Length, table.SurfaceSlots);
                var overflowCups = residents.Length - surfaceCups;
                var requiredStorage = definition.Food + overflowCups;
                if (requiredStorage > FixtureDefinition.MaxStored)
                    throw new InvalidDataException(
                        $"Household '{definition.RoomId}' needs {requiredStorage} storage slots, but a kitchen_sink can hold at most {FixtureDefinition.MaxStored}.");
                if (requiredStorage > sink.StorageSlots)
                    fixtures[sinkIndex] = sink with { StorageSlots = requiredStorage };
                for (var index = 0; index < residents.Length; index++)
                {
                    var resident = residents[index];
                    var cupId = HouseholdRules.CupItemId(resident.Id);
                    if (!usedItemIds.Add(cupId))
                        throw new InvalidDataException($"Household item id '{cupId}' collides with existing supplies.");
                    items.Add(index < surfaceCups
                        ? new(cupId, HouseholdRules.CupDefinitionId, definition.RoomId, "table", index, Stored: false, Owner: resident.Id)
                        : new(cupId, HouseholdRules.CupDefinitionId, definition.RoomId, "kitchen_sink",
                            definition.Food + (index - surfaceCups), Stored: true, Owner: resident.Id));
                }
                var owner = residents[0].Id;
                for (var index = 0; index < definition.Food; index++)
                {
                    var foodId = HouseholdRules.FoodItemId(owner, index);
                    if (!usedItemIds.Add(foodId))
                        throw new InvalidDataException($"Household item id '{foodId}' collides with existing supplies.");
                    items.Add(new(foodId, HouseholdRules.FoodDefinitionId, definition.RoomId, "kitchen_sink", index,
                        Stored: true, Owner: owner));
                }
            }
            content = content with { Supplies = supplies with { Fixtures = fixtures, Items = items } };
        }

        var errors = content.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        var family = rooms.SingleOrDefault(r => r?.Id == "next_door");
        if (family == null || !new[] {"table", "kitchen_sink", "bed", "futon"}.All(id => family.Objects.Any(o => o?.Id == id)))
            throw new InvalidDataException("Keep a table, sink, bed and futon in next_door for Aki and Mio.");
        foreach (var room in rooms)
        {
            if (room is null) continue;
            // AllowBlocked rooms opt out of approach and entrance-route checks;
            // their inaccessible objects stay as decoration and cannot be used.
            if (room.AllowBlocked) continue;
            var objects = room.Objects.OfType<InteractiveObjectDefinition>().ToArray();
            bool Open(GridPosition p) => p.X >= 0 && p.Y >= 0 && p.X < room.Width && p.Y < room.Height &&
                !objects.Any(o => p.X >= o.Position.X && p.X < o.Position.X + o.Width && p.Y >= o.Position.Y && p.Y < o.Position.Y + o.Height);
            var site = town.Cottages?.FirstOrDefault(c => c?.RoomId == room.Id);
            var doorX = site?.EntranceX ?? TownLayout.DefaultEntranceX;
            var doorPort = new GridPosition(Math.Clamp(doorX - 1, 0, Math.Max(0, room.Width - 1)), Math.Max(0, room.Height - 1));
            foreach (var item in objects)
            {
                // Partitions are solid walls, not fixtures; their placeholder
                // interaction marker is never used and may point at a blocked cell.
                if (item.IsPartition) continue;
                var at = item.InteractionPoint;
                var dx = Math.Abs(at.X - Math.Clamp(at.X,item.Position.X,item.Position.X + item.Width - 1));
                var dy = Math.Abs(at.Y - Math.Clamp(at.Y,item.Position.Y,item.Position.Y + item.Height - 1));
                if (dx + dy != 1 || GridPath.Find(doorPort, at, Open) == null)
                    throw new InvalidDataException($"{room.Id}: leave a reachable square beside {item.Id}. Check its interaction marker.");
            }
        }
        if (households is not null)
        {
            var map = new CoastalMap(content);
            var spawns = new HashSet<GridPosition>();
            foreach (var household in households)
            {
                var definition = household!;
                var house = map.Houses.Single(h => h.Room.Id == definition.RoomId);
                foreach (var resident in definition.Residents!)
                {
                    if (resident is null) continue;
                    var bed = house.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Id == resident.BedId);
                    if (house.Room.AllowBlocked || town.OutdoorObjects is { Length: > 0 })
                    {
                        spawns.Add(map.StartBesideBed(house, bed, spawns, resident.Id));
                        continue;
                    }
                    var spawn = house.World(bed.InteractionPoint);
                    if (!spawns.Add(spawn))
                        throw new InvalidDataException(
                            $"Residents cannot share a spawn tile at ({spawn.X}, {spawn.Y}); leave distinct floor squares beside each bed.");
                    if (!map.CanEnter(spawn))
                        throw new InvalidDataException($"Resident '{resident.Id}' spawns on a blocked tile at ({spawn.X}, {spawn.Y}).");
                    if (GridPath.Find(spawn, map.Beach, map.CanEnter, map.Width * map.Height) is null)
                        throw new InvalidDataException(
                            $"Resident '{resident.Id}' cannot reach the shore from their bedside at ({spawn.X}, {spawn.Y}).");
                }
            }
        }
        return Normalize(content);
    }

    private static bool TryProperty(JsonElement root, string name, out JsonElement value)
    {
        value = default;
        if (root.ValueKind != JsonValueKind.Object) return false;
        foreach (var property in root.EnumerateObject())
        {
            if (!string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
            value = property.Value;
            return true;
        }
        return false;
    }

    private static List<HouseholdDefinition?>? ReadHouseholds(JsonElement root)
    {
        if (!TryProperty(root, "households", out var element) || element.ValueKind == JsonValueKind.Null) return null;
        if (element.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Town households must be an array.");
        try
        {
            return element.Deserialize<List<HouseholdDefinition?>>(Options);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("Invalid households in town snapshot.", e);
        }
        catch (InvalidOperationException e)
        {
            throw new InvalidDataException("Invalid households in town snapshot.", e);
        }
    }

    private static List<FamilyTie>? ReadFamilyTies(JsonElement root)
    {
        if (!TryProperty(root, "familyTies", out var element) || element.ValueKind == JsonValueKind.Null) return null;
        if (element.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Town family ties must be an array.");
        try
        {
            return element.Deserialize<List<FamilyTie>>(Options);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("Invalid family ties in town snapshot.", e);
        }
        catch (InvalidOperationException e)
        {
            throw new InvalidDataException("Invalid family ties in town snapshot.", e);
        }
    }

    private static int ReadPopulationSeed(JsonElement root)
    {
        if (!TryProperty(root, "populationSeed", out var element) || element.ValueKind == JsonValueKind.Null) return 0;
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out var seed))
            throw new InvalidDataException("Town populationSeed must be an integer.");
        return seed;
    }

    private static HouseholdResidentDefinition Normalize(HouseholdResidentDefinition resident)
    {
        var lifeStage = resident.LifeStage is null or "adult" ? null : resident.LifeStage;
        var occupation = string.IsNullOrWhiteSpace(resident.Occupation) ? null : resident.Occupation;
        if (lifeStage == resident.LifeStage && occupation == resident.Occupation) return resident;
        return resident with { LifeStage = lifeStage, Occupation = occupation };
    }

    private static WorldContentDocument Normalize(WorldContentDocument document)
    {
        var households = document.Households;
        var householdsChanged = false;
        if (households is { Count: 0 })
        {
            households = null;
            householdsChanged = true;
        }
        else if (households is not null)
        {
            HouseholdDefinition?[] normalizedHouseholds = new HouseholdDefinition?[households.Count];
            for (var index = 0; index < households.Count; index++)
            {
                var household = households[index];
                if (household?.Residents is not { } residents)
                {
                    normalizedHouseholds[index] = household;
                    continue;
                }
                var normalizedResidents = residents.ToArray();
                for (var residentIndex = 0; residentIndex < normalizedResidents.Length; residentIndex++)
                {
                    if (normalizedResidents[residentIndex] is not { } resident) continue;
                    var normalizedResident = Normalize(resident);
                    if (!ReferenceEquals(normalizedResident, resident))
                    {
                        normalizedResidents[residentIndex] = normalizedResident;
                        householdsChanged = true;
                    }
                }
                normalizedHouseholds[index] = household with { Residents = normalizedResidents };
            }
            households = normalizedHouseholds;
        }
        var familyTies = document.FamilyTies;
        if (familyTies is { Count: 0 })
        {
            familyTies = null;
            householdsChanged = true;
        }
        return householdsChanged || !ReferenceEquals(households, document.Households) || !ReferenceEquals(familyTies, document.FamilyTies)
            ? document with { Households = households, FamilyTies = familyTies }
            : document;
    }

    public static string Write(WorldContentDocument document)
    {
        var errors = document.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return JsonSerializer.Serialize(Normalize(document), Options);
    }
}
