namespace ProjectEngawa.Simulation;

// The shell is one tile thick. Authored furniture positions are relative to the walkable floor.
public sealed record House(GridPosition Origin, RoomDefinition Room)
{
    public GridPosition Door => new(Origin.X + 4, Origin.Y + Room.Height + 1);
    public GridPosition World(GridPosition local) => new(Origin.X + 1 + local.X, Origin.Y + 1 + local.Y);

    public bool Contains(GridPosition p) => p == Door ||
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
    public IReadOnlyList<GridPosition> Trees { get; }
    private readonly HashSet<GridPosition> blocked = [];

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
        Spawn = layout.Spawn;
        Beach = layout.Beach;

        var rooms = content.Rooms.OfType<RoomDefinition>().ToDictionary(room => room.Id, StringComparer.Ordinal);
        Houses = layout.Cottages.Select(site => new House(site.Origin, rooms[site.RoomId])).ToArray();

        var trees = new List<GridPosition>();
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            var p = new GridPosition(x, y);
            if (layout.BlocksWalking(x, y)) blocked.Add(p);
            if (layout.Props[y][x] == 'T') trees.Add(p);
        }
        Trees = trees;

        foreach (var house in Houses)
        {
            for (int y = 0; y < house.Room.Height + 2; y++)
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
}
