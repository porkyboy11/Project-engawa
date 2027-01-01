namespace ProjectEngawa.Simulation;

// The shell is one tile thick. Authored furniture positions are relative to the walkable floor.
public sealed record House(GridPosition Origin, RoomDefinition Room, int? EntranceX = null)
{
    public bool IsOutdoor => Room.Id == "__outdoors";
    internal IReadOnlyList<House> Buildings { get; init; } = [];
    public int EntranceOffset => EntranceX ?? TownLayout.DefaultEntranceX;
    public GridPosition Door => new(Origin.X + EntranceOffset, Origin.Y + Room.Height + 1);
    public GridPosition InsideDoor => new(Origin.X + EntranceOffset, Origin.Y + Room.Height);
    public GridPosition Doorstep => new(Origin.X + EntranceOffset, Origin.Y + Room.Height + 2);
    public GridPosition World(GridPosition local) => new(Origin.X + 1 + local.X, Origin.Y + 1 + local.Y);

    public bool Contains(GridPosition p) => IsOutdoor ? !Buildings.Any(h => h.Contains(p)) : p == Door ||
        (p.X > Origin.X && p.X <= Origin.X + Room.Width && p.Y > Origin.Y && p.Y <= Origin.Y + Room.Height);
}

public sealed class CoastalMap
{
    public int Width { get; }
    public int Height { get; }
    public GridPosition Spawn { get; }
    public GridPosition Beach { get; }
    public TownLayout Layout { get; }
    public IReadOnlyList<House> Houses { get; }
    public House? OutdoorHouse { get; }
    public IEnumerable<House> FurnishingAreas => OutdoorHouse is null ? Houses : Houses.Append(OutdoorHouse);
    public IReadOnlyList<TownDestination> Destinations { get; }
    public IReadOnlyList<GridPosition> Trees { get; }
    private readonly HashSet<GridPosition> blocked = [];
    private readonly int[] components;
    private int componentCount;

    public CoastalMap(WorldContentDocument content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Town is not { } layout)
        {
            throw new InvalidDataException("World content has no town layout. Add a 'town' section (generated from town.json) before creating the coastal map.");
        }
        var errors = layout.Validate(content.Rooms);
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));

        Layout = layout;
        Width = layout.Ground[0].Length;
        Height = layout.Ground.Length;
        components = new int[Width * Height];
        Spawn = layout.Spawn;
        Beach = layout.Beach;

        var rooms = content.Rooms.OfType<RoomDefinition>().ToDictionary(room => room.Id, StringComparer.Ordinal);
        Houses = layout.Cottages.Select(site => new House(site.Origin, rooms[site.RoomId], site.EntranceX)).ToArray();
        Destinations = (layout.Destinations ?? []).Concat(TownDestination.FromBuildings(layout, Houses)).ToArray();
        if (OutdoorRules.SyntheticRoom(layout) is { } outdoors)
            OutdoorHouse = new(new(-1, -1), outdoors) { Buildings = Houses };

        var trees = new List<GridPosition>();
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            var p = new GridPosition(x, y);
            if (layout.BlocksWalking(x, y)) blocked.Add(p);
            if (layout.Props[y][x] == 'T') trees.Add(p);
        }
        Trees = trees;

        foreach (var house in FurnishingAreas)
        {
            for (int y = 0; !house.IsOutdoor && y < house.Room.Height + 2; y++)
            for (int x = 0; x < house.Room.Width + 2; x++)
            {
                var p = new GridPosition(house.Origin.X + x, house.Origin.Y + y);
                if (!house.Contains(p)) blocked.Add(p);
            }
            foreach (var item in house.Room.Objects.OfType<InteractiveObjectDefinition>())
            {
                var at = house.World(item.Position);
                for (int y = 0; y < item.Height; y++)
                for (int x = 0; x < item.Width; x++) blocked.Add(new(at.X + x, at.Y + y));
            }
        }
    }

    public bool CanEnter(GridPosition p) => p.X >= 0 && p.X < Width && p.Y >= 0 && p.Y < Height && !blocked.Contains(p);

    // Prefer a free bedside with a route outside. A sealed house can still be
    // inhabited: choose a real floor cell and let the usual routing rules apply.
    internal GridPosition StartBesideBed(House house, InteractiveObjectDefinition bed,
        HashSet<GridPosition> used, string residentId)
    {
        var desired = house.World(bed.InteractionPoint);
        var available = from y in Enumerable.Range(0, house.Room.Height)
                        from x in Enumerable.Range(0, house.Room.Width)
                        let p = house.World(new(x, y))
                        where CanEnter(p) && !used.Contains(p)
                        orderby Connected(p, Beach) descending, Math.Abs(p.X - (long)desired.X) + Math.Abs(p.Y - (long)desired.Y)
                        select (GridPosition?)p;
        return available.FirstOrDefault() ?? throw new InvalidDataException($"No free starting square for '{residentId}' in '{house.Room.Id}'.");
    }

    // A static map can contain sealed-off rooms. Label each walkable region
    // once on demand so failed errands don't repeatedly search the whole island.
    // Four-way connectivity is equivalent to our no-corner-cutting walker.
    internal bool Connected(GridPosition from, GridPosition to)
    {
        if (!CanEnter(from) || !CanEnter(to)) return false;
        int Index(GridPosition p) => p.Y * Width + p.X;
        var region = components[Index(from)];
        if (region == 0)
        {
            region = ++componentCount;
            components[Index(from)] = region;
            var fringe = new Queue<GridPosition>();
            fringe.Enqueue(from);
            void Add(GridPosition cell)
            {
                if (!CanEnter(cell) || components[Index(cell)] != 0) return;
                components[Index(cell)] = region;
                fringe.Enqueue(cell);
            }
            while (fringe.TryDequeue(out var cell))
            {
                Add(new(cell.X - 1, cell.Y)); Add(new(cell.X + 1, cell.Y));
                Add(new(cell.X, cell.Y - 1)); Add(new(cell.X, cell.Y + 1));
            }
        }
        return components[Index(to)] == region;
    }
}
