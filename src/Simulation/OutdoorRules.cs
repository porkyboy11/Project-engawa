namespace ProjectEngawa.Simulation;

/// <summary>Furniture placed on the town map rather than inside a cottage. Outdoor
/// objects use absolute map coordinates and live in the synthetic "__outdoors"
/// room at origin (-1, -1), so House.World(local) maps back to the same cells.
/// Footprint conflicts are hard errors; an unreachable or blocked approach is
/// allowed and reported only as an advisory (the piece stays as decoration).</summary>
public static class OutdoorRules
{
    public const string RoomId = "__outdoors";

    public static RoomDefinition? SyntheticRoom(TownLayout? town)
    {
        if (town?.OutdoorObjects is not { Length: > 0 } objects) return null;
        if (town.Ground is not { Length: > 0 } ground || ground[0] is null) return null;
        var width = ground[0].Length;
        var height = ground.Length;
        if (width <= 0) return null;
        return new RoomDefinition(RoomId, width, height, objects);
    }

    // Supplies may reference outdoor fixtures, but "__outdoors" is never added
    // to WorldContentDocument.Rooms. Callers append this synthetic room only
    // while validating fixtures and building physical stations.
    internal static IReadOnlyList<RoomDefinition?> SuppliesRooms(IReadOnlyList<RoomDefinition?>? rooms, TownLayout? town)
    {
        var existing = rooms ?? [];
        if (SyntheticRoom(town) is not { } outdoor) return existing;
        var combined = new List<RoomDefinition?>(existing.Count + 1);
        combined.AddRange(existing);
        combined.Add(outdoor);
        return combined;
    }

    public static IReadOnlyList<string> Validate(TownLayout town, IReadOnlyList<RoomDefinition?> rooms)
    {
        ArgumentNullException.ThrowIfNull(town);
        var errors = new List<string>();
        if (!TryGrid(town, out var width, out var height)) return errors;
        if (town.OutdoorObjects is not { Length: > 0 } objects) return errors;

        var buildings = Buildings(town, rooms);
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var items = new List<InteractiveObjectDefinition>();
        for (var index = 0; index < objects.Length; index++)
        {
            var item = objects[index];
            if (item is null)
            {
                errors.Add($"Outdoor objects contain a null entry at index {index}.");
                continue;
            }
            var label = string.IsNullOrWhiteSpace(item.Id) ? $"Outdoor object at index {index}" : $"Outdoor object '{item.Id}'";
            if (item.ValidationError() is { } itemError) errors.Add(itemError);
            if (!string.IsNullOrWhiteSpace(item.Id) && !seenIds.Add(item.Id))
                errors.Add($"Outdoor objects contain duplicate id '{item.Id}'.");
            if (!FurnitureCatalog.Supports(item.Template))
                errors.Add($"Unknown furniture type in {RoomId}: {item.Id}.");
            items.Add(item);
            if (item.Width <= 0 || item.Height <= 0) continue;

            var fits = item.Position.X >= 0 && item.Position.Y >= 0 &&
                (long)item.Position.X + item.Width <= width &&
                (long)item.Position.Y + item.Height <= height;
            if (!fits)
            {
                errors.Add($"{label} at ({item.Position.X}, {item.Position.Y}) does not fit on the {width}x{height} map. Outdoor furniture must stay inside the painted town bounds.");
            }

            var reportedWater = false;
            var reportedVoid = false;
            var reportedTree = false;
            var reportedFence = false;
            var reportedSpawn = false;
            var reportedBeach = false;
            var reportedBuildings = new HashSet<string>(StringComparer.Ordinal);
            var minX = Math.Max(0, item.Position.X);
            var minY = Math.Max(0, item.Position.Y);
            var maxX = (int)Math.Min(width, (long)item.Position.X + item.Width);
            var maxY = (int)Math.Min(height, (long)item.Position.Y + item.Height);
            for (var y = minY; y < maxY; y++)
            for (var x = minX; x < maxX; x++)
            {
                var ground = town.Ground[y][x];
                if (!reportedWater && ground == 'W')
                {
                    errors.Add($"{label} is placed over water ('W') at ({x}, {y}). Place outdoor furniture on walkable land or decking.");
                    reportedWater = true;
                }
                if (!reportedVoid && ground == '.')
                {
                    errors.Add($"{label} sits over empty canvas ('.') at ({x}, {y}). Paint solid ground under the furniture.");
                    reportedVoid = true;
                }
                var prop = town.Props[y][x];
                if (!reportedTree && prop == 'T')
                {
                    errors.Add($"{label} overlaps a tree ('T') on the props layer at ({x}, {y}).");
                    reportedTree = true;
                }
                if (!reportedFence && prop == 'F')
                {
                    errors.Add($"{label} overlaps a fence ('F') on the props layer at ({x}, {y}).");
                    reportedFence = true;
                }
                if (!reportedSpawn && x == town.Spawn.X && y == town.Spawn.Y)
                {
                    errors.Add($"{label} covers the spawn at ({x}, {y}). Leave the spawn tile clear.");
                    reportedSpawn = true;
                }
                if (!reportedBeach && x == town.Beach.X && y == town.Beach.Y)
                {
                    errors.Add($"{label} covers the beach destination at ({x}, {y}). Leave the beach tile clear.");
                    reportedBeach = true;
                }
                foreach (var building in buildings)
                {
                    // Only the solid building footprint is a hard conflict. A
                    // furniture piece on the doorstep or its approach is allowed
                    // and reported by Advisories instead.
                    if (building.Contains(x, y) && reportedBuildings.Add(building.RoomId))
                    {
                        errors.Add($"{label} overlaps building '{building.RoomId}' at ({x}, {y}). Keep outdoor furniture outside cottage footprints.");
                    }
                }
            }

            if (!item.IsPartition)
            {
                // An object's own footprint cell is accepted as a placeholder
                // approach for an inaccessible outdoor piece; CanReach refuses
                // interaction whenever the approach tile is blocked.
                var at = item.InteractionPoint;
                if (at.X >= width || at.Y >= height)
                {
                    errors.Add($"{label} interaction point ({at.X}, {at.Y}) is outside the {width}x{height} map.");
                }
                else if (at != item.Position && !item.HasAdjacentPort())
                    errors.Add($"{label} needs an adjacent interaction point or its own cell as an inaccessible marker.");
            }
        }

        for (var first = 0; first < items.Count; first++)
        {
            var a = items[first];
            if (a is null || a.Width <= 0 || a.Height <= 0) continue;
            for (var second = first + 1; second < items.Count; second++)
            {
                var b = items[second];
                if (b is null || b.Width <= 0 || b.Height <= 0) continue;
                if (Overlaps(a, b))
                {
                    errors.Add($"Outdoor objects '{a.Id}' and '{b.Id}' overlap.");
                }
            }
        }

        return errors;
    }

    /// <summary>Non-fatal hints for outdoor furniture whose approach square is
    /// blocked or cannot be reached from the town spawn. Validation accepts these
    /// placements; callers may surface them in an authoring warning panel.</summary>
    public static IReadOnlyList<string> Advisories(TownLayout town, IReadOnlyList<RoomDefinition?> rooms)
    {
        ArgumentNullException.ThrowIfNull(town);
        var advisories = new List<string>();
        if (!TryGrid(town, out var width, out var height)) return advisories;
        if (town.OutdoorObjects is not { Length: > 0 } objects) return advisories;

        var blocked = new bool[width, height];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            if (town.Ground[y][x] is 'W' or '.' || town.Props[y][x] is 'T' or 'F') blocked[x, y] = true;
        }

        var buildings = Buildings(town, rooms);
        foreach (var building in buildings)
        {
            var minX = Math.Max(0, building.Origin.X);
            var minY = Math.Max(0, building.Origin.Y);
            var maxX = (int)Math.Min(width, (long)building.Origin.X + building.OuterWidth);
            var maxY = (int)Math.Min(height, (long)building.Origin.Y + building.OuterHeight);
            for (var y = minY; y < maxY; y++)
            for (var x = minX; x < maxX; x++)
            {
                if (!building.IsWalkable(x, y)) blocked[x, y] = true;
            }
            foreach (var item in building.Room.Objects ?? [])
            {
                if (item is null || item.Width <= 0 || item.Height <= 0) continue;
                var at = building.Interior(item.Position);
                Block(blocked, width, height, at.X, at.Y, item.Width, item.Height);
            }
        }

        foreach (var item in objects)
        {
            if (item is null || item.Width <= 0 || item.Height <= 0) continue;
            Block(blocked, width, height, item.Position.X, item.Position.Y, item.Width, item.Height);
        }

        var reachable = new bool[width, height];
        if (town.Spawn.X >= 0 && town.Spawn.X < width && town.Spawn.Y >= 0 && town.Spawn.Y < height &&
            !blocked[town.Spawn.X, town.Spawn.Y])
        {
            var queue = new Queue<GridPosition>();
            reachable[town.Spawn.X, town.Spawn.Y] = true;
            queue.Enqueue(town.Spawn);
            ReadOnlySpan<(int X, int Y)> steps = [(1, 0), (-1, 0), (0, 1), (0, -1)];
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var (dx, dy) in steps)
                {
                    var nx = at.X + dx;
                    var ny = at.Y + dy;
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height || blocked[nx, ny] || reachable[nx, ny]) continue;
                    reachable[nx, ny] = true;
                    queue.Enqueue(new GridPosition(nx, ny));
                }
            }
        }

        foreach (var item in objects)
        {
            if (item is null) continue;
            var label = string.IsNullOrWhiteSpace(item.Id) ? "Outdoor object" : $"Outdoor object '{item.Id}'";
            foreach (var building in buildings)
            {
                if (Covers(item, building.Doorstep))
                {
                    advisories.Add($"{label} blocks the front door of building '{building.RoomId}' at ({building.Doorstep.X}, {building.Doorstep.Y}); the doorstep cannot be reached.");
                }
            }
            if (item.IsPartition) continue;
            var at = item.InteractionPoint;
            if (at.X < 0 || at.Y < 0 || at.X >= width || at.Y >= height)
            {
                advisories.Add($"{label} has no usable approach inside the map and cannot be used.");
            }
            else if (blocked[at.X, at.Y])
            {
                advisories.Add($"{label} has a blocked approach square at ({at.X}, {at.Y}) and cannot be used.");
            }
            else if (!reachable[at.X, at.Y])
            {
                advisories.Add($"{label} cannot be reached on foot from the spawn at ({town.Spawn.X}, {town.Spawn.Y}) and cannot be used.");
            }
        }
        return advisories;
    }

    private sealed record Building(
        string RoomId,
        RoomDefinition Room,
        GridPosition Origin,
        int OuterWidth,
        int OuterHeight,
        GridPosition Door,
        GridPosition Doorstep)
    {
        public bool Contains(int x, int y) =>
            x >= Origin.X && x < (long)Origin.X + OuterWidth &&
            y >= Origin.Y && y < (long)Origin.Y + OuterHeight;

        // Mirrors House.Contains: the door threshold and the interior floor are
        // walkable; the one-tile shell around them is solid.
        public bool IsWalkable(int x, int y) =>
            (x == Door.X && y == Door.Y) ||
            (x > Origin.X && x <= Origin.X + Room.Width && y > Origin.Y && y <= Origin.Y + Room.Height);

        public GridPosition Interior(GridPosition local) =>
            new(Origin.X + 1 + local.X, Origin.Y + 1 + local.Y);
    }

    private static bool Covers(InteractiveObjectDefinition item, GridPosition point) =>
        point.X >= item.Position.X && point.X < (long)item.Position.X + item.Width &&
        point.Y >= item.Position.Y && point.Y < (long)item.Position.Y + item.Height;

    private static List<Building> Buildings(TownLayout town, IReadOnlyList<RoomDefinition?> rooms)
    {
        var buildings = new List<Building>();
        if (town.Cottages is not { Length: > 0 } cottages) return buildings;
        var roomsById = new Dictionary<string, RoomDefinition>(StringComparer.Ordinal);
        foreach (var room in rooms ?? [])
        {
            if (room is not null && !string.IsNullOrWhiteSpace(room.Id)) roomsById.TryAdd(room.Id, room);
        }
        foreach (var site in cottages)
        {
            if (site is null || string.IsNullOrWhiteSpace(site.RoomId)) continue;
            if (!roomsById.TryGetValue(site.RoomId, out var room) || room.Width <= 0 || room.Height <= 0) continue;
            var outerWidth = room.Width + 2;
            var outerHeight = room.Height + 2;
            var entrance = site.EffectiveEntranceX;
            var door = new GridPosition(site.Origin.X + entrance, site.Origin.Y + room.Height + 1);
            var doorstep = new GridPosition(site.Origin.X + entrance, site.Origin.Y + room.Height + 2);
            buildings.Add(new Building(site.RoomId, room, site.Origin, outerWidth, outerHeight, door, doorstep));
        }
        return buildings;
    }

    private static bool TryGrid(TownLayout town, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (town.Ground is not { Length: > 0 } ground || town.Props is not { Length: var propsHeight } props ||
            propsHeight != ground.Length || ground[0] is null || ground[0].Length == 0)
            return false;
        width = ground[0].Length;
        height = ground.Length;
        for (var y = 0; y < height; y++)
        {
            if (ground[y] is null || ground[y].Length != width || props[y] is null || props[y].Length != width)
                return false;
        }
        return true;
    }

    private static void Block(bool[,] blocked, int width, int height, int x, int y, int w, int h)
    {
        var minX = Math.Max(0, x);
        var minY = Math.Max(0, y);
        var maxX = (int)Math.Min(width, (long)x + w);
        var maxY = (int)Math.Min(height, (long)y + h);
        for (var cy = minY; cy < maxY; cy++)
        for (var cx = minX; cx < maxX; cx++)
            blocked[cx, cy] = true;
    }

    private static bool Overlaps(InteractiveObjectDefinition first, InteractiveObjectDefinition second) =>
        first.Position.X < (long)second.Position.X + second.Width &&
        (long)first.Position.X + first.Width > second.Position.X &&
        first.Position.Y < (long)second.Position.Y + second.Height &&
        (long)first.Position.Y + first.Height > second.Position.Y;
}
