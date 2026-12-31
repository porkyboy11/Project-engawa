namespace ProjectEngawa.Simulation;

public readonly record struct GridPosition(int X, int Y);

public sealed record InteractiveObjectDefinition(
    string Id,
    GridPosition Position,
    GridPosition InteractionPoint,
    int Width = 1,
    int Height = 1)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string Template => Id.StartsWith("kitchen_sink", StringComparison.Ordinal) ? "kitchen_sink" : Id.Split('_')[0];

    public string? ValidationError()
    {
        if (string.IsNullOrWhiteSpace(Id)) return "Object id is required.";
        if (Width <= 0 || Height <= 0) return $"Object '{Id}' must have a positive footprint.";
        if (Position.X < 0 || Position.Y < 0) return $"Object '{Id}' has a negative position.";
        if (InteractionPoint.X < 0 || InteractionPoint.Y < 0) return $"Object '{Id}' has a negative interaction point.";
        return null;
    }
}

public sealed record RoomDefinition(
    string Id,
    int Width,
    int Height,
    IReadOnlyList<InteractiveObjectDefinition?> Objects)
{
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Id)) errors.Add("Room id is required.");
        if (Width <= 0 || Height <= 0) errors.Add($"Room '{Id}' must have a positive size.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var objects = Objects ?? [];
        for (var index = 0; index < objects.Count; index++)
        {
            var item = objects[index];
            if (item is null)
            {
                errors.Add($"Room '{Id}' contains a null object at index {index}.");
                continue;
            }
            if (!ids.Add(item.Id)) errors.Add($"Room '{Id}' contains duplicate object id '{item.Id}'.");
            if (item.ValidationError() is { } itemError) errors.Add(itemError);
            if ((long)item.Position.X + item.Width > Width || (long)item.Position.Y + item.Height > Height)
            {
                errors.Add($"Object '{item.Id}' does not fit inside room '{Id}'.");
            }
            if (item.InteractionPoint.X >= Width || item.InteractionPoint.Y >= Height)
            {
                errors.Add($"Object '{item.Id}' interaction point is outside room '{Id}'.");
            }

            if (IsInside(item.InteractionPoint, item))
            {
                errors.Add($"Object '{item.Id}' interaction point is inside its own footprint.");
            }
            for (var otherIndex = 0; otherIndex < index; otherIndex++)
            {
                var other = objects[otherIndex];
                if (other is null) continue;
                if (Overlaps(item, other))
                {
                    errors.Add($"Objects '{item.Id}' and '{other.Id}' overlap in room '{Id}'.");
                }
                if (IsInside(item.InteractionPoint, other))
                {
                    errors.Add($"Object '{item.Id}' interaction point overlaps '{other.Id}'.");
                }
                if (IsInside(other.InteractionPoint, item))
                {
                    errors.Add($"Object '{other.Id}' interaction point overlaps '{item.Id}'.");
                }
            }
        }

        return errors;
    }

    private static bool IsInside(GridPosition point, InteractiveObjectDefinition rectangle) =>
        point.X >= rectangle.Position.X && point.X < (long)rectangle.Position.X + rectangle.Width &&
        point.Y >= rectangle.Position.Y && point.Y < (long)rectangle.Position.Y + rectangle.Height;

    private static bool Overlaps(InteractiveObjectDefinition first, InteractiveObjectDefinition second) =>
        first.Position.X < (long)second.Position.X + second.Width &&
        (long)first.Position.X + first.Width > second.Position.X &&
        first.Position.Y < (long)second.Position.Y + second.Height &&
        (long)first.Position.Y + first.Height > second.Position.Y;
}

public static class WorldContentValidator
{
    public static void ThrowIfInvalid(RoomDefinition? room)
    {
        ArgumentNullException.ThrowIfNull(room);
        var errors = room.Validate();
        if (errors.Count > 0)
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        }
    }
}
