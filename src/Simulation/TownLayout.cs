namespace ProjectEngawa.Simulation;

public sealed record CottageSite(string RoomId, GridPosition Origin);

/// <summary>
/// Authored town grid. Ground characters: G grass, P path, S sand, W water, R road, D decking, . void.
/// Prop characters: . empty, T tree, F fence, B hydrangea bush, L grass tuft.
/// </summary>
public sealed record TownLayout(
    string[] Ground,
    string[] Props,
    GridPosition Spawn,
    GridPosition Beach,
    CottageSite[] Cottages)
{
    public const int MinDimension = 1;
    public const int MaxDimension = 512;
    public const int RoomWidth = 8;
    public const int RoomHeight = 6;
    // A cottage is its 8x6 floor plus a one-tile shell all the way around.
    public const int CottageWidth = RoomWidth + 2;
    public const int CottageHeight = RoomHeight + 2;
    public const string GroundCharacters = "GPSWRD.";
    public const string PropCharacters = ".TFBL";

    internal bool BlocksWalking(int x, int y) => Ground[y][x] is 'W' or '.' || Props[y][x] is 'T' or 'F';

    public IReadOnlyList<string> Validate() => Validate(null);

    public IReadOnlyList<string> Validate(IReadOnlyList<RoomDefinition?>? rooms)
    {
        var errors = new List<string>();
        var grid = ValidateGrids(errors);
        var placements = ValidateCottages(errors, rooms);
        if (grid is not { } size) return errors;

        var (width, height) = size;
        ValidateCottageFootprints(errors, placements, width, height);
        ValidateOverlaps(errors, placements);
        var spawnUsable = ValidateSpot(errors, "Spawn", Spawn, width, height, placements,
            "Choose a walkable land tile that is not water, a tree, a fence or inside a cottage.");
        var beachUsable = ValidateSpot(errors, "Beach", Beach, width, height, placements,
            "Choose a walkable land tile that is not water, a tree, a fence or inside a cottage.");
        if (spawnUsable && beachUsable) ValidateConnectivity(errors, placements, width, height);

        return errors;
    }

    private (int Width, int Height)? ValidateGrids(List<string> errors)
    {
        var groundOk = ValidateGrid("ground", Ground, GroundCharacters,
            "G (grass), P (path), S (sand), W (water), R (road) or D (decking)", errors, out var width, out var height);
        var propsOk = ValidateGrid("props", Props, PropCharacters,
            ". (empty), T (tree), F (fence), B (hydrangea bush) or L (grass tuft)", errors, out var propsWidth, out var propsHeight);
        if (!groundOk || !propsOk) return null;
        if (propsWidth != width || propsHeight != height)
        {
            errors.Add($"The props grid is {propsWidth}x{propsHeight} but the ground grid is {width}x{height}. Both layers must cover the same map.");
            return null;
        }
        return (width, height);
    }

    private static bool ValidateGrid(
        string layerName,
        string[]? rows,
        string allowed,
        string allowedDescription,
        List<string> errors,
        out int width,
        out int height)
    {
        width = 0;
        height = 0;
        if (rows is null)
        {
            errors.Add($"Town layout is missing its {layerName} grid ('{layerName}'). Add one string per row using {allowedDescription}.");
            return false;
        }
        if (rows.Length == 0)
        {
            errors.Add($"Town layout {layerName} grid has no rows. Add at least one row of tile characters.");
            return false;
        }

        height = rows.Length;
        var ok = true;
        if (height is < MinDimension or > MaxDimension)
        {
            errors.Add($"Town layout {layerName} grid is {height} rows tall; it must be between {MinDimension} and {MaxDimension} rows.");
            ok = false;
        }

        int? rowWidth = null;
        var widthRowNumber = 0;
        for (var y = 0; y < rows.Length; y++)
        {
            var row = rows[y];
            if (row is null)
            {
                errors.Add($"Town layout {layerName} row {y + 1} is missing. Every row must be a string of tile characters.");
                ok = false;
                continue;
            }
            if (rowWidth is null)
            {
                rowWidth = row.Length;
                widthRowNumber = y + 1;
            }
            else if (row.Length != rowWidth)
            {
                errors.Add($"Town layout {layerName} row {y + 1} is {row.Length} tiles wide, but row {widthRowNumber} is {rowWidth} tiles wide. Every row must have the same number of tiles.");
                ok = false;
            }
            for (var x = 0; x < row.Length; x++)
            {
                if (allowed.IndexOf(row[x]) < 0)
                {
                    errors.Add($"Town layout {layerName} row {y + 1}, column {x + 1} has unknown character '{Printable(row[x])}'. Use {allowedDescription}.");
                    ok = false;
                }
            }
        }

        width = rowWidth ?? 0;
        if (width == 0)
        {
            errors.Add($"Town layout {layerName} rows are empty. Each row needs at least one tile.");
            ok = false;
        }
        else if (width > MaxDimension)
        {
            errors.Add($"Town layout {layerName} grid is {width} tiles wide; it must be between {MinDimension} and {MaxDimension} tiles wide.");
            ok = false;
        }
        return ok;
    }

    private static string Printable(char value) => char.IsControl(value) ? $"\\u{(int)value:X4}" : value.ToString();

    private List<(CottageSite Site, string Label)> ValidateCottages(List<string> errors, IReadOnlyList<RoomDefinition?>? rooms)
    {
        var placements = new List<(CottageSite Site, string Label)>();
        if (Cottages is null)
        {
            errors.Add("Town layout is missing its cottages list ('cottages'). Use an empty list if there are no cottages.");
            return placements;
        }

        Dictionary<string, RoomDefinition>? roomsById = null;
        if (rooms is not null)
        {
            roomsById = new Dictionary<string, RoomDefinition>(StringComparer.Ordinal);
            foreach (var room in rooms)
            {
                if (room is not null && !string.IsNullOrWhiteSpace(room.Id)) roomsById.TryAdd(room.Id, room);
            }
        }

        var seenRooms = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < Cottages.Length; index++)
        {
            var site = Cottages[index];
            if (site is null)
            {
                errors.Add($"Town layout contains a null cottage at index {index}.");
                continue;
            }
            var label = string.IsNullOrWhiteSpace(site.RoomId) ? $"Cottage at index {index}" : $"Cottage '{site.RoomId}'";
            if (string.IsNullOrWhiteSpace(site.RoomId))
            {
                errors.Add($"{label} has no room id. Set 'roomId' to the id of an {RoomWidth}x{RoomHeight} room from rooms.json.");
            }
            else if (!seenRooms.Add(site.RoomId))
            {
                errors.Add($"Cottage '{site.RoomId}' is listed more than once. Each room can only be placed as one cottage.");
                continue;
            }
            else if (roomsById is not null)
            {
                if (!roomsById.TryGetValue(site.RoomId, out var room))
                {
                    errors.Add($"Cottage '{site.RoomId}' references room '{site.RoomId}', which is not in rooms.json.");
                }
                else if (room.Width != RoomWidth || room.Height != RoomHeight)
                {
                    errors.Add($"Cottage '{site.RoomId}' uses room '{site.RoomId}', which is {room.Width}x{room.Height}; cottage rooms must be {RoomWidth}x{RoomHeight} tiles.");
                }
                else
                {
                    ValidateDoorClearance(errors, room, label);
                }
            }
            placements.Add((site, label));
        }

        return placements;
    }

    private static void ValidateDoorClearance(List<string> errors, RoomDefinition room, string label)
    {
        // The door sits on the bottom wall at local x=3; the floor tile just inside is (3, 5).
        const int insideX = 3;
        const int insideY = RoomHeight - 1;
        foreach (var item in room.Objects ?? [])
        {
            if (item is null) continue;
            var coversTile = insideX >= item.Position.X && insideX < (long)item.Position.X + item.Width &&
                insideY >= item.Position.Y && insideY < (long)item.Position.Y + item.Height;
            if (!coversTile) continue;
            errors.Add($"The front door of {LowerFirst(label)} opens onto '{item.Id}' inside room '{room.Id}'. Leave the floor tile just inside the door (local {insideX}, {insideY}) clear so people can walk in.");
            return;
        }
    }

    private void ValidateCottageFootprints(
        List<string> errors,
        List<(CottageSite Site, string Label)> placements,
        int width,
        int height)
    {
        foreach (var (site, label) in placements)
        {
            var origin = site.Origin;
            var fits = origin.X >= 0 && origin.Y >= 0 &&
                (long)origin.X + CottageWidth <= width && (long)origin.Y + CottageHeight <= height;
            if (!fits)
            {
                errors.Add($"{label} at ({origin.X}, {origin.Y}) does not fit on the {width}x{height} map. A cottage needs a {CottageWidth}x{CottageHeight} area ({RoomWidth}x{RoomHeight} room plus a one-tile wall all around).");
            }

            var reportedWater = false;
            var reportedProp = false;
            var minX = Math.Max(0, origin.X);
            var minY = Math.Max(0, origin.Y);
            var maxX = (int)Math.Min(width, (long)origin.X + CottageWidth);
            var maxY = (int)Math.Min(height, (long)origin.Y + CottageHeight);
            for (var y = minY; y < maxY; y++)
            for (var x = minX; x < maxX; x++)
            {
                if (!reportedWater && Ground[y][x] == 'W')
                {
                    errors.Add($"{label} is built over water at ({x}, {y}). Place cottages on solid ground (decking 'D' works beside the sea), not on W.");
                    reportedWater = true;
                }
                if (!reportedWater && Ground[y][x] == '.')
                {
                    errors.Add($"{label} sits over empty canvas at ({x}, {y}). Paint solid ground under the entire cottage.");
                    reportedWater = true;
                }
                if (!reportedProp && Props[y][x] is 'T' or 'F')
                {
                    errors.Add($"{label} overlaps a {(Props[y][x] == 'T' ? "tree ('T')" : "fence ('F')")} on the props layer at ({x}, {y}). Only bushes ('B'), grass tufts ('L') and empty tiles ('.') may decorate a cottage footprint.");
                    reportedProp = true;
                }
            }

            var entryX = origin.X + 4;
            var entryY = origin.Y + CottageHeight;
            if (entryX < 0 || entryX >= width || entryY < 0 || entryY >= height)
            {
                if (fits)
                {
                    errors.Add($"The front door of {LowerFirst(label)} at ({entryX}, {entryY}) is outside the map. Leave at least one walkable row below the cottage for the doorstep.");
                }
                continue;
            }

            var blockers = new List<string>();
            if (Ground[entryY][entryX] == 'W') blockers.Add("water ('W')");
            if (Ground[entryY][entryX] == '.') blockers.Add("empty canvas");
            if (Props[entryY][entryX] is 'T' or 'F')
            {
                blockers.Add(Props[entryY][entryX] == 'T' ? "a tree ('T') on the props layer" : "a fence ('F') on the props layer");
            }
            foreach (var (other, otherLabel) in placements)
            {
                if (!ReferenceEquals(other, site) && ContainsFootprint(other.Origin, entryX, entryY))
                {
                    blockers.Add($"the footprint of {LowerFirst(otherLabel)}");
                }
            }
            if (blockers.Count > 0)
            {
                errors.Add($"The front door of {LowerFirst(label)} at ({entryX}, {entryY}) is blocked by {string.Join(" and ", blockers)}. Keep the tile directly below the door walkable.");
            }
        }
    }

    private static void ValidateOverlaps(List<string> errors, List<(CottageSite Site, string Label)> placements)
    {
        for (var first = 0; first < placements.Count; first++)
        for (var second = first + 1; second < placements.Count; second++)
        {
            var (a, aLabel) = placements[first];
            var (b, bLabel) = placements[second];
            if (!Overlaps(a.Origin, b.Origin)) continue;
            errors.Add($"{aLabel} and {LowerFirst(bLabel)} overlap. Move one so their {CottageWidth}x{CottageHeight} footprints do not share any tiles.");
        }
    }

    private bool ValidateSpot(
        List<string> errors,
        string name,
        GridPosition point,
        int width,
        int height,
        List<(CottageSite Site, string Label)> placements,
        string hint)
    {
        if (point.X < 0 || point.X >= width || point.Y < 0 || point.Y >= height)
        {
            errors.Add($"{name} at ({point.X}, {point.Y}) is outside the {width}x{height} map. {hint}");
            return false;
        }

        var blockers = new List<string>();
        if (Ground[point.Y][point.X] == 'W') blockers.Add("water ('W')");
        if (Ground[point.Y][point.X] == '.') blockers.Add("empty canvas");
        if (Props[point.Y][point.X] is 'T' or 'F')
        {
            blockers.Add(Props[point.Y][point.X] == 'T' ? "a tree ('T') on the props layer" : "a fence ('F') on the props layer");
        }
        foreach (var (site, label) in placements)
        {
            if (ContainsFootprint(site.Origin, point.X, point.Y)) blockers.Add($"the footprint of {LowerFirst(label)}");
        }
        if (blockers.Count == 0) return true;
        errors.Add($"{name} at ({point.X}, {point.Y}) is not usable because it is blocked by {string.Join(" and ", blockers)}. {hint}");
        return false;
    }

    private void ValidateConnectivity(
        List<string> errors,
        List<(CottageSite Site, string Label)> placements,
        int width,
        int height)
    {
        var reachable = ReachableFromSpawn(placements, width, height);
        if (!reachable.Contains(Beach))
        {
            errors.Add($"The beach at ({Beach.X}, {Beach.Y}) cannot be reached on foot from the spawn at ({Spawn.X}, {Spawn.Y}). Connect them with walkable land (grass, path, sand, road or decking) and keep water, trees, fences and cottages out of the way.");
        }
        foreach (var (site, label) in placements)
        {
            var entry = new GridPosition(site.Origin.X + 4, site.Origin.Y + CottageHeight);
            if (entry.X < 0 || entry.X >= width || entry.Y < 0 || entry.Y >= height) continue;
            if (!IsWalkable(entry.X, entry.Y, placements, width, height)) continue;
            if (reachable.Contains(entry)) continue;
            errors.Add($"The front door of {LowerFirst(label)} at ({entry.X}, {entry.Y}) cannot be reached on foot from the spawn at ({Spawn.X}, {Spawn.Y}). Add a walkable route from the spawn to the door.");
        }
    }

    private HashSet<GridPosition> ReachableFromSpawn(
        List<(CottageSite Site, string Label)> placements,
        int width,
        int height)
    {
        var reachable = new HashSet<GridPosition>();
        if (!IsWalkable(Spawn.X, Spawn.Y, placements, width, height)) return reachable;
        var queue = new Queue<GridPosition>();
        reachable.Add(Spawn);
        queue.Enqueue(Spawn);
        ReadOnlySpan<(int Dx, int Dy)> steps = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var (dx, dy) in steps)
            {
                var next = new GridPosition(current.X + dx, current.Y + dy);
                if (!IsWalkable(next.X, next.Y, placements, width, height)) continue;
                if (reachable.Add(next)) queue.Enqueue(next);
            }
        }
        return reachable;
    }

    private bool IsWalkable(int x, int y, List<(CottageSite Site, string Label)> placements, int width, int height)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return false;
        if (BlocksWalking(x, y)) return false;
        foreach (var (site, _) in placements)
        {
            if (ContainsFootprint(site.Origin, x, y)) return false;
        }
        return true;
    }

    private static bool ContainsFootprint(GridPosition origin, int x, int y) =>
        x >= origin.X && x < (long)origin.X + CottageWidth &&
        y >= origin.Y && y < (long)origin.Y + CottageHeight;

    private static bool Overlaps(GridPosition a, GridPosition b) =>
        a.X < (long)b.X + CottageWidth && (long)a.X + CottageWidth > b.X &&
        a.Y < (long)b.Y + CottageHeight && (long)a.Y + CottageHeight > b.Y;

    private static string LowerFirst(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text[1..];
}
