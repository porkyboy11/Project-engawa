namespace ProjectEngawa.Simulation;

public enum WearSlot
{
    Head,
    Torso,
    Outerwear,
    Feet
}

public sealed record ItemDefinition(
    string Id,
    string Name,
    string Art,
    int CapacityMl = 0,
    bool Edible = false,
    WearSlot? Wear = null)
{
    public const int MaxCapacityMl = 10000;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Id)) errors.Add("Item definition id is required.");
        var label = string.IsNullOrWhiteSpace(Id) ? "Item definition" : $"Item definition '{Id}'";
        if (string.IsNullOrWhiteSpace(Name)) errors.Add($"{label} must have a name.");
        if (string.IsNullOrWhiteSpace(Art)) errors.Add($"{label} must specify art.");
        else if (IsUnsafeArt(Art)) errors.Add($"{label} art '{Art}' must be a plain name without path segments.");
        if (CapacityMl < 0 || CapacityMl > MaxCapacityMl) errors.Add($"{label} capacity must be between 0 and {MaxCapacityMl} ml.");
        if (Wear is { } wear && !Enum.IsDefined(wear)) errors.Add($"{label} has an invalid wear slot '{wear}'.");
        return errors;
    }

    private static bool IsUnsafeArt(string art)
    {
        if (art is "." || art.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(art)) return true;
        var invalid = Path.GetInvalidFileNameChars();
        foreach (var character in art)
        {
            if (character is '/' or '\\' or ':' || char.IsControl(character) || Array.IndexOf(invalid, character) >= 0) return true;
        }
        return false;
    }
}

public sealed record FixtureDefinition(
    string RoomId,
    string ObjectId,
    string Name,
    int SurfaceSlots = 0,
    int StorageSlots = 0,
    bool Tap = false)
{
    public const int MaxSlotsPerType = 4;
    public const int MaxStored = 48;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        var label = string.IsNullOrWhiteSpace(RoomId) || string.IsNullOrWhiteSpace(ObjectId)
            ? "Fixture"
            : $"Fixture '{RoomId}/{ObjectId}'";
        if (string.IsNullOrWhiteSpace(RoomId)) errors.Add("Fixture room id is required.");
        if (string.IsNullOrWhiteSpace(ObjectId)) errors.Add($"{label} object id is required.");
        if (string.IsNullOrWhiteSpace(Name)) errors.Add($"{label} must have a name.");
        if (SurfaceSlots < 0 || SurfaceSlots > MaxSlotsPerType) errors.Add($"{label} surface slots must be between 0 and {MaxSlotsPerType}.");
        if (StorageSlots < 0 || StorageSlots > MaxStored) errors.Add($"{label} storage slots must be between 0 and {MaxStored}.");
        if (!Tap && SurfaceSlots == 0 && StorageSlots == 0) errors.Add($"{label} must provide a tap, surface slots, or storage slots.");
        return errors;
    }
}

public sealed record ItemSeed(
    string Id,
    string DefinitionId,
    string RoomId,
    string ObjectId,
    int Slot,
    bool Stored = false,
    string? Owner = null,
    int Count = 1)
{
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Id)) errors.Add("Item id is required.");
        var label = string.IsNullOrWhiteSpace(Id) ? "Item" : $"Item '{Id}'";
        if (string.IsNullOrWhiteSpace(DefinitionId)) errors.Add($"{label} must reference an item definition.");
        if (string.IsNullOrWhiteSpace(RoomId)) errors.Add($"{label} room id is required.");
        if (string.IsNullOrWhiteSpace(ObjectId)) errors.Add($"{label} object id is required.");
        if (Slot < 0) errors.Add($"{label} slot must not be negative.");
        if (Count is < 1 or > FixtureDefinition.MaxStored) errors.Add($"{label} invalid stack seed count.");
        if (Owner is not null && string.IsNullOrWhiteSpace(Owner)) errors.Add($"{label} owner must not be blank when provided.");
        return errors;
    }
}

public sealed record PhysicalContent(
    IReadOnlyList<ItemDefinition> Definitions,
    IReadOnlyList<FixtureDefinition> Fixtures,
    IReadOnlyList<ItemSeed> Items)
{
    // Without rooms only internal consistency is checked; pass the rooms to also verify fixtures match authored furniture.
    public IReadOnlyList<string> Validate() => Validate(null);

    public IReadOnlyList<string> Validate(IReadOnlyList<RoomDefinition?>? rooms)
    {
        var errors = new List<string>();

        var definitions = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
        if (Definitions is null) errors.Add("Supplies must contain a definitions list.");
        else
        {
            for (var index = 0; index < Definitions.Count; index++)
            {
                var definition = Definitions[index];
                if (definition is null)
                {
                    errors.Add($"Supplies contain a null item definition at index {index}.");
                    continue;
                }
                errors.AddRange(definition.Validate());
                if (!string.IsNullOrWhiteSpace(definition.Id) && !definitions.TryAdd(definition.Id, definition))
                {
                    errors.Add($"Supplies contain duplicate item definition id '{definition.Id}'.");
                }
            }
        }

        var fixtures = new Dictionary<(string RoomId, string ObjectId), FixtureDefinition>();
        if (Fixtures is null) errors.Add("Supplies must contain a fixtures list.");
        else
        {
            for (var index = 0; index < Fixtures.Count; index++)
            {
                var fixture = Fixtures[index];
                if (fixture is null)
                {
                    errors.Add($"Supplies contain a null fixture at index {index}.");
                    continue;
                }
                errors.AddRange(fixture.Validate());
                if (string.IsNullOrWhiteSpace(fixture.RoomId) || string.IsNullOrWhiteSpace(fixture.ObjectId)) continue;
                if (!fixtures.TryAdd((fixture.RoomId, fixture.ObjectId), fixture))
                {
                    errors.Add($"Supplies contain duplicate fixture '{fixture.RoomId}/{fixture.ObjectId}'.");
                }
            }
        }

        if (rooms is not null && fixtures.Count > 0)
        {
            var roomsById = new Dictionary<string, RoomDefinition>(StringComparer.Ordinal);
            foreach (var room in rooms)
            {
                if (room is not null && !string.IsNullOrWhiteSpace(room.Id)) roomsById.TryAdd(room.Id, room);
            }

            foreach (var fixture in fixtures.Values)
            {
                if (!roomsById.TryGetValue(fixture.RoomId, out var room))
                {
                    errors.Add($"Fixture '{fixture.RoomId}/{fixture.ObjectId}' references unknown room '{fixture.RoomId}'.");
                    continue;
                }
                var exists = false;
                foreach (var item in room.Objects ?? [])
                {
                    if (item is not null && string.Equals(item.Id, fixture.ObjectId, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    errors.Add($"Fixture '{fixture.RoomId}/{fixture.ObjectId}' references unknown object '{fixture.ObjectId}' in room '{fixture.RoomId}'.");
                }
            }
        }

        var itemIds = new HashSet<string>(StringComparer.Ordinal);
        var occupied = new HashSet<(string RoomId, string ObjectId, bool Stored, int Slot)>();
        if (Items is null) errors.Add("Supplies must contain an items list.");
        else
        {
            for (var index = 0; index < Items.Count; index++)
            {
                var item = Items[index];
                if (item is null)
                {
                    errors.Add($"Supplies contain a null item at index {index}.");
                    continue;
                }
                errors.AddRange(item.Validate());
                var label = string.IsNullOrWhiteSpace(item.Id) ? $"Item at index {index}" : $"Item '{item.Id}'";
                if (!string.IsNullOrWhiteSpace(item.Id) && !itemIds.Add(item.Id))
                {
                    errors.Add($"Supplies contain duplicate item id '{item.Id}'.");
                }
                if (!string.IsNullOrWhiteSpace(item.DefinitionId) && !definitions.ContainsKey(item.DefinitionId))
                {
                    errors.Add($"{label} references unknown item definition '{item.DefinitionId}'.");
                }
                if (string.IsNullOrWhiteSpace(item.RoomId) || string.IsNullOrWhiteSpace(item.ObjectId)) continue;
                if (!fixtures.TryGetValue((item.RoomId, item.ObjectId), out var fixture))
                {
                    errors.Add($"{label} references unknown fixture '{item.RoomId}/{item.ObjectId}'.");
                    continue;
                }
                if (item.Slot < 0) continue;
                var kind = item.Stored ? "storage" : "surface";
                var capacity = item.Stored ? fixture.StorageSlots : fixture.SurfaceSlots;
                if (item.Slot >= capacity)
                {
                    errors.Add($"{label} slot {item.Slot} is outside the {capacity} {kind} slot(s) of fixture '{item.RoomId}/{item.ObjectId}'.");
                }
                if (!occupied.Add((item.RoomId, item.ObjectId, item.Stored, item.Slot)))
                {
                    errors.Add($"{label} shares {kind} slot {item.Slot} on fixture '{item.RoomId}/{item.ObjectId}' with another item.");
                }
            }
        }

        return errors;
    }
}
