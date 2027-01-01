using System.Text.Json.Serialization;

namespace ProjectEngawa.Simulation;

/// <summary>One resident authored through a town snapshot's optional households list.
/// These residents are deliberately independent of the original four: sharing a home
/// never invents a relative, and optional life stage, age and occupation are labels
/// rather than schedules or relationships.</summary>
public sealed record HouseholdResidentDefinition(
    string Id,
    string Name,
    string BedId,
    int Appearance,
    string Interest,
    int Hunger,
    int Thirst,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? LifeStage = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Age = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Occupation = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool VaryLeisure = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool VaryNeeds = false);

/// <summary>One direct known family or care fact. Store one fact per relationship:
/// sibling and partner are read symmetrically; the other kinds keep their direction.</summary>
public sealed record FamilyTie(string FromId, string Kind, string ToId);

/// <summary>An extra cottage's household: one blue cup per resident and a finite
/// store of food, both compiled into ordinary physical seed items.</summary>
public sealed record HouseholdDefinition(
    string RoomId,
    int Food,
    IReadOnlyList<HouseholdResidentDefinition?>? Residents);

public static class HouseholdRules
{
    public const int MaxFood = 36;
    public const int MaxAppearance = 10;
    public const int MinAge = 5;
    public const int MaxAge = 120;
    public const string CupDefinitionId = "cup";
    public const string FoodDefinitionId = "onigiri";

    public static readonly IReadOnlySet<string> LifeStages = new HashSet<string>(StringComparer.Ordinal)
    {
        "child", "teen", "adult", "elder"
    };

    public static string CanonicalLifeStage(string? stage) =>
        string.IsNullOrEmpty(stage) || stage == "adult" ? "adult" : stage;

    public static bool IsValidLifeStage(string? stage) => stage is null || LifeStages.Contains(stage);

    public static string DisplayNameOf(HouseholdResidentDefinition resident) =>
        string.IsNullOrWhiteSpace(resident.Name) ? resident.Id ?? "" : resident.Name;

    public static readonly IReadOnlySet<string> BuiltInRooms = new HashSet<string>(StringComparer.Ordinal)
    {
        "engawa_cottage_kitchen", "next_door", "third_cottage"
    };

    public static readonly IReadOnlySet<string> ProtectedResidentIds = new HashSet<string>(StringComparer.Ordinal)
    {
        "neighbour", "mio", "hana", "sachi", "traveller"
    };

    public static bool IsSafeId(string? id)
    {
        if (string.IsNullOrEmpty(id) || id[0] is < 'a' or > 'z') return false;
        foreach (var character in id)
        {
            if (character is >= 'a' and <= 'z' || character is >= '0' and <= '9' || character == '_') continue;
            return false;
        }
        return true;
    }

    public static string CupItemId(string residentId) => $"{residentId}_cup";
    public static string FoodItemId(string ownerId, int index) => $"{ownerId}_food_{index:00}";

    // Used to remove previously compiled household seeds before rebuilding them,
    // so repeated WithTown calls never duplicate items or leave stale ones behind.
    public static IReadOnlySet<string> GeneratedItemIds(IEnumerable<HouseholdDefinition?>? households)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (households is null) return ids;
        foreach (var household in households)
        {
            if (household?.Residents is not { } residents) continue;
            HouseholdResidentDefinition? first = null;
            foreach (var resident in residents)
            {
                if (resident is null) continue;
                if (!string.IsNullOrWhiteSpace(resident.Id)) ids.Add(CupItemId(resident.Id));
                first ??= resident;
            }
            if (first is not null && !string.IsNullOrWhiteSpace(first.Id))
            {
                var count = Math.Clamp(household.Food, 0, MaxFood);
                for (var index = 0; index < count; index++) ids.Add(FoodItemId(first.Id, index));
            }
        }
        return ids;
    }

    public static IReadOnlyList<string> Validate(WorldContentDocument document, bool checkCapacity = true)
    {
        var errors = new List<string>();
        var households = document.Households;
        if (households is null || households.Count == 0) return errors;

        var rooms = new Dictionary<string, RoomDefinition>(StringComparer.Ordinal);
        foreach (var room in document.Rooms ?? [])
        {
            if (room is not null && !string.IsNullOrWhiteSpace(room.Id)) rooms.TryAdd(room.Id, room);
        }
        var town = document.Town;
        var supplies = document.Supplies;
        var seenRooms = new HashSet<string>(StringComparer.Ordinal);
        var seenResidentIds = new HashSet<string>(StringComparer.Ordinal);
        var seenSpawns = new HashSet<GridPosition>();

        if (supplies is null)
        {
            errors.Add("Households need supplies for their cups and food.");
        }
        else
        {
            var definitions = (supplies.Definitions ?? []).Where(d => d is not null).ToArray();
            var cup = definitions.FirstOrDefault(d => d.Id == CupDefinitionId);
            if (cup is null) errors.Add($"Households need the '{CupDefinitionId}' item definition for each resident's blue cup.");
            else if (cup.CapacityMl <= 0) errors.Add($"Household cup definition '{CupDefinitionId}' must hold water.");
            var food = definitions.FirstOrDefault(d => d.Id == FoodDefinitionId);
            if (food is null) errors.Add($"Households need the '{FoodDefinitionId}' item definition for their food.");
            else if (!food.Edible) errors.Add($"Household food definition '{FoodDefinitionId}' must be edible.");
        }

        foreach (var household in households)
        {
            if (household is null)
            {
                errors.Add("World households contain a null entry.");
                continue;
            }
            var roomId = household.RoomId;
            var label = string.IsNullOrWhiteSpace(roomId) ? "Household" : $"Household '{roomId}'";
            RoomDefinition? room = null;
            if (string.IsNullOrWhiteSpace(roomId))
            {
                errors.Add("Household room id is required.");
            }
            else
            {
                if (BuiltInRooms.Contains(roomId))
                    errors.Add($"{label} must use an extra cottage, not the built-in room '{roomId}'.");
                if (!seenRooms.Add(roomId))
                    errors.Add($"Household '{roomId}' is listed more than once.");
                if (!rooms.TryGetValue(roomId, out room))
                    errors.Add($"{label} references unknown room '{roomId}'.");
                if (town is not null && !town.Cottages.Any(c => c?.RoomId == roomId))
                    errors.Add($"{label} references '{roomId}', which is not a cottage in the town layout.");
            }

            if (household.Food is < 0 or > MaxFood)
                errors.Add($"{label} food must be between 0 and {MaxFood}.");

            if (household.Residents is null || household.Residents.Count == 0)
            {
                errors.Add($"{label} needs at least one resident.");
                continue;
            }

            var objects = room?.Objects?.OfType<InteractiveObjectDefinition>().Where(o => o is not null).ToArray() ?? [];
            var table = room is null ? null : objects.FirstOrDefault(o => o.Id == "table");
            var sink = room is null ? null : objects.FirstOrDefault(o => o.Id == "kitchen_sink");
            FixtureDefinition? tableFixture = null, sinkFixture = null;
            if (room is not null)
            {
                if (table is null) errors.Add($"{label} needs a 'table' object in room '{room.Id}'.");
                if (sink is null) errors.Add($"{label} needs a 'kitchen_sink' object in room '{room.Id}'.");
                if (supplies is not null)
                {
                    var fixtures = (supplies.Fixtures ?? []).Where(f => f is not null).ToArray();
                    tableFixture = fixtures.FirstOrDefault(f => f.RoomId == room.Id && f.ObjectId == "table");
                    sinkFixture = fixtures.FirstOrDefault(f => f.RoomId == room.Id && f.ObjectId == "kitchen_sink");
                    if (tableFixture is null) errors.Add($"{label} needs a table fixture in room '{room.Id}'.");
                    if (sinkFixture is null) errors.Add($"{label} needs a kitchen_sink fixture in room '{room.Id}'.");
                    else if (!sinkFixture.Tap) errors.Add($"{label} kitchen_sink fixture needs a tap.");
                }
            }

            CottageSite? site = room is null ? null : town?.Cottages.FirstOrDefault(c => c?.RoomId == room.Id);
            var assignedBeds = new HashSet<string>(StringComparer.Ordinal);
            var residentCount = 0;
            for (var index = 0; index < household.Residents.Count; index++)
            {
                var resident = household.Residents[index];
                if (resident is null)
                {
                    errors.Add($"{label} contains a null resident at index {index}.");
                    continue;
                }
                residentCount++;
                var residentLabel = string.IsNullOrWhiteSpace(resident.Id)
                    ? $"Resident at index {index} in {label}"
                    : $"Resident '{resident.Id}'";
                if (!IsSafeId(resident.Id))
                    errors.Add($"{residentLabel} id must be a safe stable id matching [a-z][a-z0-9_]*.");
                else
                {
                    if (ProtectedResidentIds.Contains(resident.Id))
                        errors.Add($"{residentLabel} uses the reserved id '{resident.Id}'.");
                    if (!seenResidentIds.Add(resident.Id))
                        errors.Add($"Duplicate resident id '{resident.Id}'.");
                }
                if (string.IsNullOrWhiteSpace(resident.Name))
                    errors.Add($"{residentLabel} must have a name.");
                if (resident.Appearance is < 0 or > MaxAppearance)
                    errors.Add($"{residentLabel} appearance must be between 0 and {MaxAppearance}.");
                if (resident.Hunger is < 0 or > 100)
                    errors.Add($"{residentLabel} hunger must be between 0 and 100.");
                if (resident.Thirst is < 0 or > 100)
                    errors.Add($"{residentLabel} thirst must be between 0 and 100.");
                if (resident.Interest is not ("garden" or "shore"))
                    errors.Add($"{residentLabel} interest must be 'garden' or 'shore'.");
                if (!IsValidLifeStage(resident.LifeStage))
                    errors.Add($"{residentLabel} life stage must be 'child', 'teen', 'adult' or 'elder'.");
                if (resident.Age != 0 && (resident.Age < MinAge || resident.Age > MaxAge))
                    errors.Add($"{residentLabel} age must be 0 (unset) or between {MinAge} and {MaxAge}.");
                if (string.IsNullOrWhiteSpace(resident.BedId))
                {
                    errors.Add($"{residentLabel} must name a bed or futon.");
                    continue;
                }
                if (room is null) continue;
                var bed = objects.FirstOrDefault(o => o.Id == resident.BedId);
                if (bed is null || bed.Template is not ("bed" or "futon"))
                {
                    errors.Add($"{residentLabel} bed '{resident.BedId}' must be a bed or futon in room '{room.Id}'.");
                    continue;
                }
                if (!assignedBeds.Add(resident.BedId))
                    errors.Add($"{label} assigns bed '{resident.BedId}' to more than one resident.");
                if (site is null) continue;
                if (room.AllowBlocked)
                {
                    // A permissive room may seal off an assigned bed or block its
                    // marker. The resident still needs a real, unused floor square
                    // to start on; Household picks the same nearest free square.
                    if (room.Width is <= 0 or > TownLayout.MaxRoomWidth || room.Height is <= 0 or > TownLayout.MaxRoomHeight) continue;
                    var open = new List<GridPosition>();
                    for (var y = 0; y < room.Height; y++)
                    for (var x = 0; x < room.Width; x++)
                    {
                        var covered = objects.Any(o => x >= o.Position.X && x < (long)o.Position.X + o.Width &&
                                                       y >= o.Position.Y && y < (long)o.Position.Y + o.Height);
                        if (!covered) open.Add(new GridPosition(x, y));
                    }
                    if (open.Count == 0)
                    {
                        errors.Add($"{label} room '{room.Id}' has no open floor for a resident spawn.");
                        continue;
                    }
                    var local = bed.InteractionPoint;
                    var desired = new GridPosition(site.Origin.X + 1 + local.X, site.Origin.Y + 1 + local.Y);
                    GridPosition? chosen = null;
                    if (open.Any(p => p.X == local.X && p.Y == local.Y) && !seenSpawns.Contains(desired))
                        chosen = desired;
                    else
                    {
                        var bestDistance = int.MaxValue;
                        foreach (var p in open)
                        {
                            var world = new GridPosition(site.Origin.X + 1 + p.X, site.Origin.Y + 1 + p.Y);
                            if (seenSpawns.Contains(world)) continue;
                            var distance = Math.Abs(world.X - desired.X) + Math.Abs(world.Y - desired.Y);
                            if (distance >= bestDistance) continue;
                            bestDistance = distance;
                            chosen = world;
                        }
                    }
                    if (chosen is not { } safeSpawn)
                    {
                        errors.Add($"{residentLabel} has no free starting square in room '{room.Id}'. Leave an open floor square for their spawn.");
                        continue;
                    }
                    seenSpawns.Add(safeSpawn);
                    continue;
                }
                var localPoint = bed.InteractionPoint;
                var spawn = new GridPosition(site.Origin.X + 1 + localPoint.X, site.Origin.Y + 1 + localPoint.Y);
                if (!seenSpawns.Add(spawn))
                    errors.Add($"Residents cannot share a spawn tile at ({spawn.X}, {spawn.Y}); leave distinct floor squares beside each bed.");
                var dx = Math.Abs(localPoint.X - Math.Clamp(localPoint.X, bed.Position.X, bed.Position.X + bed.Width - 1));
                var dy = Math.Abs(localPoint.Y - Math.Clamp(localPoint.Y, bed.Position.Y, bed.Position.Y + bed.Height - 1));
                if (dx + dy != 1)
                {
                    errors.Add($"{residentLabel} must spawn on a square beside '{resident.BedId}'.");
                    continue;
                }
                var entrance = site.EntranceX ?? TownLayout.DefaultEntranceX;
                if (room.Width > 0 && room.Height > 0 && entrance >= 1 && entrance <= room.Width)
                {
                    var door = new GridPosition(entrance - 1, room.Height - 1);
                    bool Open(GridPosition p) => p.X >= 0 && p.Y >= 0 && p.X < room.Width && p.Y < room.Height &&
                        !objects.Any(o => p.X >= o.Position.X && p.X < (long)o.Position.X + o.Width &&
                                          p.Y >= o.Position.Y && p.Y < (long)o.Position.Y + o.Height);
                    if (!Open(localPoint) || GridPath.Find(door, localPoint, Open) is null)
                        errors.Add($"{residentLabel} cannot reach '{resident.BedId}' from the cottage door.");
                }
            }

            if (checkCapacity && room is not null && tableFixture is not null && sinkFixture is not null &&
                household.Food is >= 0 and <= MaxFood)
            {
                var surfaceCups = Math.Min(residentCount, tableFixture.SurfaceSlots);
                var overflowCups = residentCount - surfaceCups;
                var requiredStorage = household.Food + overflowCups;
                if (requiredStorage > FixtureDefinition.MaxStored)
                    errors.Add($"{label} needs {requiredStorage} storage slots, but a kitchen_sink can hold at most {FixtureDefinition.MaxStored}.");
                else if (requiredStorage > sinkFixture.StorageSlots)
                    errors.Add($"{label} needs {requiredStorage} kitchen_sink storage slot(s) for its food and spare cups, but has {sinkFixture.StorageSlots}.");
            }
        }
        return errors;
    }
}
