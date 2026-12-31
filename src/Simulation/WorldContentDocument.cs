using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectEngawa.Simulation;

public sealed record WorldContentDocument(
    int SchemaVersion,
    IReadOnlyList<RoomDefinition?> Rooms,
    PhysicalContent? Supplies = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TownLayout? Town = null)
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
        if (Supplies is not null) errors.AddRange(Supplies.Validate(Rooms));
        if (Town is not null) errors.AddRange(Town.Validate(Rooms));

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
        return document;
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
        var town = ReadTown(json);
        using var data = JsonDocument.Parse(json);
        if (!data.RootElement.TryGetProperty("interiors", out var interiors)) return source with { Town = town };
        var rooms = interiors.Deserialize<RoomDefinition[]>(Options) ?? throw new InvalidDataException("Missing interiors.");
        var supplies = source.Supplies ?? throw new InvalidDataException("Missing supplies.");
        var fixtures = supplies.Fixtures.Where(f => supplies.Items.Any(i => i.RoomId == f.RoomId && i.ObjectId == f.ObjectId)).ToList();
        foreach (var room in rooms)
        foreach (var item in room.Objects.OfType<InteractiveObjectDefinition>())
        {
            if (item.Template is not ("table" or "kitchen_sink" or "bed" or "futon" or "pot"))
                throw new InvalidDataException($"Unknown furniture type in {room.Id}: {item.Id}.");
            if (fixtures.Any(f => f.RoomId == room.Id && f.ObjectId == item.Id)) continue;
            if (item.Template == "table") fixtures.Add(new(room.Id, item.Id, "Table", SurfaceSlots: 4));
            if (item.Template == "kitchen_sink") fixtures.Add(new(room.Id, item.Id, "Kitchen sink", StorageSlots: 4, Tap: true));
        }
        var content = source with { Rooms = rooms, Town = town, Supplies = supplies with { Fixtures = fixtures } };
        var errors = content.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        var family = rooms.SingleOrDefault(r => r.Id == "next_door");
        if (family == null || !new[] {"table", "kitchen_sink", "bed", "futon"}.All(id => family.Objects.Any(o => o?.Id == id)))
            throw new InvalidDataException("Keep a table, sink, bed and futon in next_door for Aki and Mio.");
        foreach (var room in rooms)
        {
            var objects = room.Objects.OfType<InteractiveObjectDefinition>().ToArray();
            bool Open(GridPosition p) => p.X >= 0 && p.Y >= 0 && p.X < room.Width && p.Y < room.Height &&
                !objects.Any(o => p.X >= o.Position.X && p.X < o.Position.X + o.Width && p.Y >= o.Position.Y && p.Y < o.Position.Y + o.Height);
            foreach (var item in objects)
            {
                var at = item.InteractionPoint;
                var dx = Math.Abs(at.X - Math.Clamp(at.X,item.Position.X,item.Position.X + item.Width - 1));
                var dy = Math.Abs(at.Y - Math.Clamp(at.Y,item.Position.Y,item.Position.Y + item.Height - 1));
                if (dx + dy != 1 || GridPath.Find(new(3,5), at, Open) == null)
                    throw new InvalidDataException($"{room.Id}: leave a reachable square beside {item.Id}. Check its interaction marker.");
            }
        }
        return content;
    }

    public static string Write(WorldContentDocument document)
    {
        var errors = document.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return JsonSerializer.Serialize(document, Options);
    }
}
