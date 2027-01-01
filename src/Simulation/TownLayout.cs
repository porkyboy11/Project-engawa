using System.Text.Json.Serialization;

namespace ProjectEngawa.Simulation;

public sealed record CottageSite(
    string RoomId,
    GridPosition Origin,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? EntranceX = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Purpose = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DisplayName = null)
{
    [JsonIgnore]
    public int EffectiveEntranceX => EntranceX ?? TownLayout.DefaultEntranceX;
}

/// <summary>
/// Authored town grid. Ground characters: G grass, P path, S sand, W water, R road, D decking, . void.
/// Prop characters: . empty, T tree, F fence, B hydrangea bush, L grass tuft.
/// </summary>
public sealed record TownLayout(
    string[] Ground,
    string[] Props,
    GridPosition Spawn,
    GridPosition Beach,
    CottageSite[] Cottages,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] InteractiveObjectDefinition[]? OutdoorObjects = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TownDestination[]? Destinations = null)
{
    public const int MinDimension = 1;
    public const int MaxDimension = 512;
    // Default 8x6 floor and 10x8 shell. Room.Width/Height are floor dimensions;
    // the outer footprint adds a one-tile shell on every side.
    public const int RoomWidth = 8;
    public const int RoomHeight = 6;
    public const int CottageWidth = RoomWidth + 2;
    public const int CottageHeight = RoomHeight + 2;
    public const int DefaultEntranceX = 4;
    public const int MinCottageWidth = 6;
    public const int MaxCottageWidth = 24;
    public const int MinCottageHeight = 6;
    public const int MaxCottageHeight = 20;
    public const int MinRoomWidth = MinCottageWidth - 2;
    public const int MaxRoomWidth = MaxCottageWidth - 2;
    public const int MinRoomHeight = MinCottageHeight - 2;
    public const int MaxRoomHeight = MaxCottageHeight - 2;
    public const string GroundCharacters = "GPSWRD.";
    public const string PropCharacters = ".TFBL";

    private sealed record Placement(
        CottageSite Site,
        string Label,
        GridPosition Origin,
        int FloorWidth,
        int FloorHeight,
        int? EntranceX)
    {
        public int OuterWidth => FloorWidth + 2;
        public int OuterHeight => FloorHeight + 2;
        public GridPosition Doorstep => new(Origin.X + EntranceX!.Value, Origin.Y + OuterHeight);
    }

    internal bool BlocksWalking(int x, int y) => Ground[y][x] is 'W' or '.' || Props[y][x] is 'T' or 'F';

    public IReadOnlyList<string> Validate() => Validate(null);

    public IReadOnlyList<string> Validate(IReadOnlyList<RoomDefinition?>? rooms)
    {
        var errors = new List<string>();
        var grid = ValidateGrids(errors);
        var placements = ValidateCottages(errors, rooms);
        if (grid is not { } size) return errors;

        var (width, height) = size;
        // Footprints, doors, overlaps and routes depend on each room's floor
        // dimensions and entrance. Without rooms, defer them until a document,
        // town snapshot or map supplies the interiors.
        if (rooms is not null)
        {
            ValidateCottageFootprints(errors, placements, width, height);
            ValidateOverlaps(errors, placements);
        }
        var spawnUsable = ValidateSpot(errors, "Spawn", Spawn, width, height, placements,
            "Choose a walkable land tile that is not water, a tree, a fence or inside a cottage.");
        var beachUsable = ValidateSpot(errors, "Beach", Beach, width, height, placements,
            "Choose a walkable land tile that is not water, a tree, a fence or inside a cottage.");
        if (rooms is not null && spawnUsable && beachUsable)
            ValidateConnectivity(errors, placements, width, height);

        if (errors.Count == 0)
        {
            errors.AddRange(TownDestination.Validate(this));
            if (rooms is not null && OutdoorObjects is { Length: > 0 })
                errors.AddRange(OutdoorRules.Validate(this, rooms));
        }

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

    private List<Placement> ValidateCottages(List<string> errors, IReadOnlyList<RoomDefinition?>? rooms)
    {
        var placements = new List<Placement>();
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
                errors.Add($"{label} has no room id. Set 'roomId' to the id of a room from rooms.json.");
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
                    continue;
                }

                var outerWidth = (long)room.Width + 2;
                var outerHeight = (long)room.Height + 2;
                var validDimensions = outerWidth is >= MinCottageWidth and <= MaxCottageWidth &&
                    outerHeight is >= MinCottageHeight and <= MaxCottageHeight;
                if (!validDimensions)
                {
                    errors.Add($"Cottage '{site.RoomId}' uses room '{site.RoomId}', which is {room.Width}x{room.Height} (outer {outerWidth}x{outerHeight}); cottage outer footprints must be between {MinCottageWidth} and {MaxCottageWidth} tiles wide and {MinCottageHeight} and {MaxCottageHeight} tiles deep.");
                    ValidateEntrance(errors, site, label, room.Width);
                    continue;
                }

                var entrance = site.EntranceX ?? DefaultEntranceX;
                var validEntrance = ValidateEntrance(errors, site, label, room.Width);
                if (validEntrance && room.Width > 0 && room.Height > 0)
                    ValidateDoorClearance(errors, room, label, entrance);
                placements.Add(new Placement(site, label, site.Origin, room.Width, room.Height, validEntrance ? entrance : null));
            }
        }

        return placements;
    }

    private static bool ValidateEntrance(List<string> errors, CottageSite site, string label, int roomWidth)
    {
        if (roomWidth <= 0) return false;
        var entrance = site.EntranceX ?? DefaultEntranceX;
        if (entrance >= 1 && entrance <= roomWidth) return true;
        errors.Add($"{label} has entranceX {entrance} outside the south wall door range 1..{roomWidth} for its {roomWidth}-tile-wide floor.");
        return false;
    }

    private static void ValidateDoorClearance(List<string> errors, RoomDefinition room, string label, int entrance)
    {
        if (room.AllowBlocked) return;
        // The entrance is the shell offset along the south wall; its floor cell
        // just inside is entranceX - 1 on the bottom floor row.
        var insideX = entrance - 1;
        var insideY = room.Height - 1;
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
        List<Placement> placements,
        int width,
        int height)
    {
        foreach (var placement in placements)
        {
            var site = placement.Site;
            var label = placement.Label;
            var origin = placement.Origin;
            var outerWidth = placement.OuterWidth;
            var outerHeight = placement.OuterHeight;
            var fits = origin.X >= 0 && origin.Y >= 0 &&
                (long)origin.X + outerWidth <= width && (long)origin.Y + outerHeight <= height;
            if (!fits)
            {
                errors.Add($"{label} at ({origin.X}, {origin.Y}) does not fit on the {width}x{height} map. A cottage needs a {outerWidth}x{outerHeight} area ({placement.FloorWidth}x{placement.FloorHeight} room plus a one-tile wall all around).");
            }

            var reportedWater = false;
            var reportedProp = false;
            var minX = Math.Max(0, origin.X);
            var minY = Math.Max(0, origin.Y);
            var maxX = (int)Math.Min(width, (long)origin.X + outerWidth);
            var maxY = (int)Math.Min(height, (long)origin.Y + outerHeight);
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

            if (placement.EntranceX is null) continue;
            var entry = placement.Doorstep;
            var entryX = entry.X;
            var entryY = entry.Y;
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
            foreach (var other in placements)
            {
                if (!ReferenceEquals(other, placement) && ContainsFootprint(other, entryX, entryY))
                {
                    blockers.Add($"the footprint of {LowerFirst(other.Label)}");
                }
            }
            if (blockers.Count > 0)
            {
                errors.Add($"The front door of {LowerFirst(label)} at ({entryX}, {entryY}) is blocked by {string.Join(" and ", blockers)}. Keep the tile directly below the door walkable.");
            }
        }
    }

    private static void ValidateOverlaps(List<string> errors, List<Placement> placements)
    {
        for (var first = 0; first < placements.Count; first++)
        for (var second = first + 1; second < placements.Count; second++)
        {
            var a = placements[first];
            var b = placements[second];
            if (!Overlaps(a, b)) continue;
            errors.Add($"{a.Label} and {LowerFirst(b.Label)} overlap. Move one so their {a.OuterWidth}x{a.OuterHeight} and {b.OuterWidth}x{b.OuterHeight} footprints do not share any tiles.");
        }
    }

    private bool ValidateSpot(
        List<string> errors,
        string name,
        GridPosition point,
        int width,
        int height,
        List<Placement> placements,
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
        foreach (var placement in placements)
        {
            if (ContainsFootprint(placement, point.X, point.Y)) blockers.Add($"the footprint of {LowerFirst(placement.Label)}");
        }
        if (blockers.Count == 0) return true;
        errors.Add($"{name} at ({point.X}, {point.Y}) is not usable because it is blocked by {string.Join(" and ", blockers)}. {hint}");
        return false;
    }

    private void ValidateConnectivity(
        List<string> errors,
        List<Placement> placements,
        int width,
        int height)
    {
        var reachable = ReachableFromSpawn(placements, width, height);
        if (!reachable.Contains(Beach))
        {
            errors.Add($"The beach at ({Beach.X}, {Beach.Y}) cannot be reached on foot from the spawn at ({Spawn.X}, {Spawn.Y}). Connect them with walkable land (grass, path, sand, road or decking) and keep water, trees, fences and cottages out of the way.");
        }
        foreach (var placement in placements)
        {
            if (placement.EntranceX is null) continue;
            var entry = placement.Doorstep;
            if (entry.X < 0 || entry.X >= width || entry.Y < 0 || entry.Y >= height) continue;
            if (!IsWalkable(entry.X, entry.Y, placements, width, height)) continue;
            if (reachable.Contains(entry)) continue;
            errors.Add($"The front door of {LowerFirst(placement.Label)} at ({entry.X}, {entry.Y}) cannot be reached on foot from the spawn at ({Spawn.X}, {Spawn.Y}). Add a walkable route from the spawn to the door.");
        }
    }

    private HashSet<GridPosition> ReachableFromSpawn(
        List<Placement> placements,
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

    private bool IsWalkable(int x, int y, List<Placement> placements, int width, int height)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return false;
        if (BlocksWalking(x, y)) return false;
        foreach (var placement in placements)
        {
            if (ContainsFootprint(placement, x, y)) return false;
        }
        return true;
    }

    private static bool ContainsFootprint(Placement placement, int x, int y) =>
        x >= placement.Origin.X && x < (long)placement.Origin.X + placement.OuterWidth &&
        y >= placement.Origin.Y && y < (long)placement.Origin.Y + placement.OuterHeight;

    private static bool Overlaps(Placement a, Placement b) =>
        a.Origin.X < (long)b.Origin.X + b.OuterWidth && (long)a.Origin.X + a.OuterWidth > b.Origin.X &&
        a.Origin.Y < (long)b.Origin.Y + b.OuterHeight && (long)a.Origin.Y + a.OuterHeight > b.Origin.Y;

    private static string LowerFirst(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text[1..];
}
