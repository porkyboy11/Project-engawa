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
    public const int Width = 44, Height = 28;
    public static readonly GridPosition Spawn = new(14, 13);
    public IReadOnlyList<House> Houses { get; }
    public IReadOnlyList<GridPosition> Trees { get; } = [
        new(1,4), new(4,3), new(8,4), new(6,6), new(2,8), new(7,10), new(4,12),
        new(13,2), new(18,2), new(22,5), new(24,7), new(21,10), new(23,12),
        new(28,2), new(35,2), new(38,6), new(41,5), new(39,9), new(37,12), new(42,12),
        new(3,19), new(8,19), new(20,19), new(25,19), new(37,19), new(42,19)];
    private readonly HashSet<GridPosition> blocked = [];

    public CoastalMap(WorldContentDocument content)
    {
        var rooms = content.Rooms.ToDictionary(r => r!.Id, r => r!);
        Houses = [new(new(10, 4), rooms["engawa_cottage_kitchen"]), new(new(26, 4), rooms["next_door"])];
        blocked.UnionWith(Trees);
        for (int x = 0; x < Width; x++)
            if (x is < 12 or (>= 17 and < 28) or >= 33) blocked.Add(new(x, 19));

        foreach (var house in Houses)
        {
            if (house.Room is not { Width: 8, Height: 6 }) throw new InvalidDataException("House art requires an 8×6 floor.");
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

    public bool CanEnter(GridPosition p) => p.X >= 0 && p.X < Width && p.Y is >= 0 and < 24 && !blocked.Contains(p);
}
