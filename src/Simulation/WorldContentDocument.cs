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

    public static string Write(WorldContentDocument document)
    {
        var errors = document.Validate();
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        return JsonSerializer.Serialize(document, Options);
    }
}
