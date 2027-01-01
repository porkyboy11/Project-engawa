using System.Text.Json.Serialization;

namespace ProjectEngawa.Simulation;

public readonly record struct GridPosition(int X, int Y);

// Facing matches the renderer's furniture directions: 0 south, 1 west, 2 north, 3 east.
public sealed record InteractiveObjectDefinition(
    string Id,
    GridPosition Position,
    GridPosition InteractionPoint,
    int Width = 1,
    int Height = 1,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Facing = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Label = null)
{
    public const int MinFacing = 0;
    public const int MaxFacing = 3;

    [JsonIgnore]
    public string Template => string.IsNullOrEmpty(Id) ? "" : Id.StartsWith("kitchen_sink", StringComparison.Ordinal) ? "kitchen_sink" : Id.Split('_')[0];

    // Partitions are solid 1x1 blocks with no interaction of their own. Their
    // authored interaction point is only a placeholder so the JSON shape stays
    // uniform; it never has to be free, adjacent or inside the room.
    [JsonIgnore]
    public bool IsPartition => !string.IsNullOrEmpty(Id) && Template == "partition";

    public bool HasAdjacentPort()
    {
        var dx = (long)InteractionPoint.X - Position.X;
        var dy = (long)InteractionPoint.Y - Position.Y;
        return (dx == -1 || dx == Width) && dy >= 0 && dy < Height ||
            (dy == -1 || dy == Height) && dx >= 0 && dx < Width;
    }

    public string? ValidationError() => ValidationError(allowBlocked: false);

    public string? ValidationError(bool allowBlocked)
    {
        if (string.IsNullOrWhiteSpace(Id)) return "Object id is required.";
        if (Width <= 0 || Height <= 0) return $"Object '{Id}' must have a positive footprint.";
        if (IsPartition && (Width != 1 || Height != 1)) return $"Partition '{Id}' must occupy exactly one cell.";
        if (Facing is < MinFacing or > MaxFacing) return $"Object '{Id}' facing must be between {MinFacing} and {MaxFacing}.";
        if (Position.X < 0 || Position.Y < 0) return $"Object '{Id}' has a negative position.";
        if (!IsPartition && !allowBlocked && (InteractionPoint.X < 0 || InteractionPoint.Y < 0))
            return $"Object '{Id}' has a negative interaction point.";
        return null;
    }
}

public sealed record RoomDefinition(
    string Id,
    int Width,
    int Height,
    IReadOnlyList<InteractiveObjectDefinition?> Objects,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool AllowBlocked = false)
{
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Id)) errors.Add("Room id is required.");
        else if (Id == OutdoorRules.RoomId) errors.Add($"The room id '{Id}' is reserved for outdoor objects.");
        if (Width <= 0 || Height <= 0) errors.Add($"Room '{Id}' must have a positive size.");
        else
        {
            var outerWidth = (long)Width + 2;
            var outerHeight = (long)Height + 2;
            if (outerWidth is < TownLayout.MinCottageWidth or > TownLayout.MaxCottageWidth ||
                outerHeight is < TownLayout.MinCottageHeight or > TownLayout.MaxCottageHeight)
            {
                errors.Add($"Room '{Id}' is {Width}x{Height} (outer {outerWidth}x{outerHeight}); cottage outer footprints must be between {TownLayout.MinCottageWidth} and {TownLayout.MaxCottageWidth} tiles wide and {TownLayout.MinCottageHeight} and {TownLayout.MaxCottageHeight} tiles deep.");
            }
        }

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
            if (item.ValidationError(AllowBlocked) is { } itemError) errors.Add(itemError);
            if (AllowBlocked && !item.IsPartition && item.InteractionPoint != item.Position && !item.HasAdjacentPort())
                errors.Add($"Object '{item.Id}' needs an adjacent interaction point or its own cell as an inaccessible marker.");
            if ((long)item.Position.X + item.Width > Width || (long)item.Position.Y + item.Height > Height)
            {
                errors.Add($"Object '{item.Id}' does not fit inside room '{Id}'.");
            }
            if (!item.IsPartition && !AllowBlocked)
            {
                if (item.InteractionPoint.X >= Width || item.InteractionPoint.Y >= Height)
                {
                    errors.Add($"Object '{item.Id}' interaction point is outside room '{Id}'.");
                }

                if (IsInside(item.InteractionPoint, item))
                {
                    errors.Add($"Object '{item.Id}' interaction point is inside its own footprint.");
                }
            }
            for (var otherIndex = 0; otherIndex < index; otherIndex++)
            {
                var other = objects[otherIndex];
                if (other is null) continue;
                if (Overlaps(item, other))
                {
                    errors.Add($"Objects '{item.Id}' and '{other.Id}' overlap in room '{Id}'.");
                }
                if (AllowBlocked) continue;
                if (!item.IsPartition && IsInside(item.InteractionPoint, other))
                {
                    errors.Add($"Object '{item.Id}' interaction point overlaps '{other.Id}'.");
                }
                if (!other.IsPartition && IsInside(other.InteractionPoint, item))
                {
                    errors.Add($"Object '{other.Id}' interaction point overlaps '{item.Id}'.");
                }
            }
        }

        // Check the size before allocating the flood-fill grid. Older unpartitioned
        // layouts can have unused pockets behind furniture; keep those loadable.
        // AllowBlocked opts a room out of floor connectivity (and approach) checks:
        // its disconnected or blocked furniture stays in place as unusable decoration.
        if (!AllowBlocked && objects.Any(item => item is { IsPartition: true }))
        {
            if (Width > TownLayout.MaxDimension || Height > TownLayout.MaxDimension)
                errors.Add($"Partitioned room '{Id}' exceeds the town size limit.");
            else if (Width > 0 && Height > 0) ValidateFloorConnectivity(errors, objects);
        }
        return errors;
    }

    // Residents and the player only walk on free floor squares (4-way
    // connectivity matches GridPath/TileWalker corner rules). Any open square
    // cut off behind a wall or partition makes the room invalid, even if no
    // fixture happens to sit there.
    private void ValidateFloorConnectivity(List<string> errors, IReadOnlyList<InteractiveObjectDefinition?> objects)
    {
        var blocked = new bool[Width, Height];
        foreach (var item in objects)
        {
            if (item is null) continue;
            var minX = Math.Max(0, item.Position.X);
            var minY = Math.Max(0, item.Position.Y);
            var maxX = (int)Math.Min(Width, (long)item.Position.X + item.Width);
            var maxY = (int)Math.Min(Height, (long)item.Position.Y + item.Height);
            for (var y = minY; y < maxY; y++)
            for (var x = minX; x < maxX; x++)
                blocked[x, y] = true;
        }

        GridPosition? first = null;
        var openCount = 0;
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            if (blocked[x, y]) continue;
            openCount++;
            first ??= new GridPosition(x, y);
        }
        if (first is not { } start)
        {
            errors.Add($"Room '{Id}' has no open floor. Leave at least one walkable square.");
            return;
        }

        var reached = new bool[Width, Height];
        ReadOnlySpan<(int X, int Y)> steps = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        var queue = new Queue<GridPosition>();
        reached[start.X, start.Y] = true;
        queue.Enqueue(start);
        var seen = 1;
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            foreach (var (dx, dy) in steps)
            {
                var nx = at.X + dx;
                var ny = at.Y + dy;
                if (nx < 0 || nx >= Width || ny < 0 || ny >= Height || blocked[nx, ny] || reached[nx, ny]) continue;
                reached[nx, ny] = true;
                seen++;
                queue.Enqueue(new GridPosition(nx, ny));
            }
        }
        if (seen == openCount) return;

        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            if (blocked[x, y] || reached[x, y]) continue;
            errors.Add($"Room '{Id}' has a disconnected open floor area at ({x}, {y}). Leave a doorway or gap in partition walls so every open square connects.");
            return;
        }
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
