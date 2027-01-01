using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class CanvasTests
{
    private const int Width = 30;
    private const int Height = 20;

    private static readonly RoomDefinition Kitchen = new("engawa_cottage_kitchen", 8, 6, [
        new InteractiveObjectDefinition("table", new(0, 0), new(2, 0), 2, 1)
    ]);

    private static string[] Blank(int height, int width, char fill) =>
        Enumerable.Repeat(new string(fill, width), height).ToArray();

    private static string[] Put(string[] rows, int x, int y, char value)
    {
        var copy = (string[])rows.Clone();
        var chars = copy[y].ToCharArray();
        chars[x] = value;
        copy[y] = new string(chars);
        return copy;
    }

    private static WorldContentDocument Document(TownLayout town) => new(1, [Kitchen], null, town);

    // The editor canvas was shifted by (-3, -2) and painted three columns west
    // (water at normalized x=0) plus a Garden-only tree and hydrangea east of
    // the old Map Size (x=29). Unpainted gaps remain void after normalization.
    private static TownLayout NormalizedExtension()
    {
        var ground = Blank(Height, Width, 'G');
        ground = Put(ground, 0, 10, 'W');
        var props = Blank(Height, Width, '.');
        props = Put(props, 29, 5, 'T');
        props = Put(props, 29, 6, 'B');
        return new TownLayout(
            ground,
            props,
            new GridPosition(10, 12),
            new GridPosition(25, 12),
            [new CottageSite("engawa_cottage_kitchen", new(6, 2))]);
    }

    [Fact]
    public void MaximumSpanIsAcceptedOnBothAxes()
    {
        var max = TownLayout.MaxDimension;
        var wide = new TownLayout(
            [new string('G', max)],
            [new string('.', max)],
            new(0, 0),
            new(max - 1, 0),
            []);
        Assert.Empty(wide.Validate());
        var wideMap = new CoastalMap(Document(wide));
        Assert.Equal((max, 1), (wideMap.Width, wideMap.Height));
        Assert.True(wideMap.CanEnter(new(max - 1, 0)));
        Assert.False(wideMap.CanEnter(new(max, 0)));
        Assert.False(wideMap.CanEnter(new(-1, 0)));

        var tall = new TownLayout(
            Enumerable.Repeat("G", max).ToArray(),
            Enumerable.Repeat(".", max).ToArray(),
            new(0, 0),
            new(0, max - 1),
            []);
        Assert.Empty(tall.Validate());
        var tallMap = new CoastalMap(Document(tall));
        Assert.Equal((1, max), (tallMap.Width, tallMap.Height));
        Assert.True(tallMap.CanEnter(new(0, max - 1)));
        Assert.False(tallMap.CanEnter(new(0, max)));
        Assert.False(tallMap.CanEnter(new(0, -1)));

        var full = new TownLayout(
            Blank(max, max, 'G'),
            Blank(max, max, '.'),
            new(0, 0),
            new(max - 1, max - 1),
            []);
        Assert.Empty(full.Validate());
        var fullMap = new CoastalMap(Document(full));
        Assert.Equal((max, max), (fullMap.Width, fullMap.Height));
        Assert.True(fullMap.CanEnter(new(max - 1, max - 1)));
        Assert.False(fullMap.CanEnter(new(max, 0)));
    }

    [Fact]
    public void NormalizedExtensionGapsAreGrassAndGardenCellsBlock()
    {
        var town = NormalizedExtension();

        Assert.Empty(town.Validate());
        Assert.Empty(town.Validate([Kitchen]));

        var map = new CoastalMap(Document(town));
        Assert.Equal(Width, map.Width);
        Assert.Equal(Height, map.Height);
        Assert.Equal(new GridPosition(10, 12), map.Spawn);
        Assert.Equal(new GridPosition(25, 12), map.Beach);
        Assert.Equal(new GridPosition(6, 2), map.Houses[0].Origin);
        Assert.False(map.CanEnter(new(0, 10)));  // painted water in the west strip
        Assert.True(map.CanEnter(new(1, 10)));   // unpainted void gap exported as grass
        Assert.True(map.CanEnter(new(29, 4)));   // grass beside the Garden-only cells
        Assert.False(map.CanEnter(new(29, 5)));  // tree in the east extension
        Assert.True(map.CanEnter(new(29, 6)));   // hydrangea is cosmetic
        Assert.Contains(new GridPosition(29, 5), map.Trees);
        Assert.NotNull(GridPath.Find(map.Spawn, map.Beach, map.CanEnter));
        Assert.NotNull(GridPath.Find(map.Spawn, new GridPosition(29, 7), map.CanEnter));
    }

    [Fact]
    public void NormalizedLayoutStillValidatesMarkersInLocalCoordinates()
    {
        var town = NormalizedExtension();
        Assert.Empty(town.Validate());

        var negativeSpawn = town with { Spawn = new GridPosition(-1, 12) };
        Assert.Contains(negativeSpawn.Validate(), error =>
            error.Contains("Spawn at (-1, 12)", StringComparison.Ordinal) &&
            error.Contains("outside the 30x20 map", StringComparison.Ordinal));

        var beyondBeach = town with { Beach = new GridPosition(Width, 12) };
        Assert.Contains(beyondBeach.Validate(), error =>
            error.Contains("Beach at (30, 12)", StringComparison.Ordinal) &&
            error.Contains("outside the 30x20 map", StringComparison.Ordinal));

        var offMapCottage = town with { Cottages = [new("engawa_cottage_kitchen", new(25, 2))] };
        Assert.Contains(offMapCottage.Validate([Kitchen]), error =>
            error.Contains("does not fit on the 30x20 map", StringComparison.Ordinal) &&
            error.Contains("10x8", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void EmptyCanvasIsNotWalkableLand()
    {
        var town = NormalizedExtension();
        town = town with { Ground = Put(town.Ground, 1, 10, '.') };
        Assert.False(new CoastalMap(Document(town)).CanEnter(new(1,10)));
        Assert.NotEmpty((town with { Spawn = new(1,10) }).Validate());
    }

    [Fact]
    public void NormalizedJsonRoundTripKeepsExtendedCanvas()
    {
        var json = WorldContentJson.Write(Document(NormalizedExtension()));

        var read = WorldContentJson.Read(json);
        var town = Assert.IsType<TownLayout>(read.Town);
        Assert.Equal(Width, town.Ground[0].Length);
        Assert.Equal(Height, town.Ground.Length);
        Assert.Equal('W', town.Ground[10][0]);
        Assert.Equal('T', town.Props[5][29]);
        Assert.Equal('B', town.Props[6][29]);
        Assert.Equal('G', town.Ground[10][1]);
        Assert.Equal(new GridPosition(10, 12), town.Spawn);
        Assert.Equal(new GridPosition(25, 12), town.Beach);
        Assert.Equal(new GridPosition(6, 2), town.Cottages[0].Origin);

        var map = new CoastalMap(read);
        Assert.False(map.CanEnter(new(0, 10)));
        Assert.True(map.CanEnter(new(1, 10)));
        Assert.False(map.CanEnter(new(29, 5)));
    }
}
