using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class GridPathTests
{
    private static readonly double DiagonalCost = Math.Sqrt(2.0);

    private static Func<GridPosition, bool> OpenExcept(params GridPosition[] blocked)
    {
        var blockedCells = blocked.ToHashSet();
        return position => !blockedCells.Contains(position);
    }

    private static double Cost(GridPosition start, IReadOnlyList<GridPosition> path)
    {
        var total = 0.0;
        var previous = start;
        foreach (var next in path)
        {
            var dx = Math.Abs(next.X - previous.X);
            var dy = Math.Abs(next.Y - previous.Y);
            Assert.Equal(1, Math.Max(dx, dy));
            Assert.InRange(Math.Min(dx, dy), 0, 1);
            total += dx == 1 && dy == 1 ? DiagonalCost : 1.0;
            previous = next;
        }

        return total;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ProjectEngawa.sln"))) return directory.FullName;
        }

        throw new DirectoryNotFoundException("Could not locate ProjectEngawa.sln above the test output directory.");
    }

    [Fact]
    public void Find_StartEqualsGoal_ReturnsEmpty()
    {
        var path = GridPath.Find(new(4, 4), new(4, 4), _ => false);

        Assert.NotNull(path);
        Assert.Empty(path!);
    }

    [Fact]
    public void Find_NullCanEnter_Throws()
    {
        Assert.Throws<ArgumentNullException>("canEnter", () => GridPath.Find(default, new(1, 0), null!));
    }

    [Fact]
    public void Find_WalledOffGoal_ReturnsNull()
    {
        var wall = new HashSet<GridPosition>
        {
            new(1, -1), new(1, 0), new(1, 1),
            new(2, -1), new(2, 1),
            new(3, -1), new(3, 0), new(3, 1)
        };

        Assert.Null(GridPath.Find(new(0, 0), new(2, 0), position => !wall.Contains(position)));
    }

    [Fact]
    public void Find_WallDetour_TakesShortestRouteAroundWall()
    {
        var canEnter = OpenExcept(new(1, -1), new(1, 0), new(1, 1));

        var path = GridPath.Find(new(0, 0), new(2, 0), canEnter);

        Assert.NotNull(path);
        Assert.Equal(
            new GridPosition[] { new(0, 1), new(0, 2), new(1, 2), new(2, 2), new(2, 1), new(2, 0) },
            path!.ToArray());
        Assert.Equal(6.0, Cost(new(0, 0), path), 12);
    }

    [Theory]
    [InlineData(1, 0, 0, 1)]
    [InlineData(0, 1, 1, 0)]
    public void Find_DiagonalStep_RequiresBothOrthogonalNeighbours(
        int blockedX, int blockedY, int firstX, int firstY)
    {
        var path = GridPath.Find(new(0, 0), new(1, 1), OpenExcept(new GridPosition(blockedX, blockedY)));

        Assert.NotNull(path);
        Assert.Equal(new GridPosition[] { new(firstX, firstY), new(1, 1) }, path!.ToArray());
        Assert.Equal(2.0, Cost(new(0, 0), path), 12);
    }

    [Fact]
    public void Find_OpenDiagonal_UsesDiagonalsAndExcludesStart()
    {
        var path = GridPath.Find(new(0, 0), new(4, 4), _ => true);

        Assert.NotNull(path);
        Assert.Equal(new GridPosition[] { new(1, 1), new(2, 2), new(3, 3), new(4, 4) }, path!.ToArray());
        Assert.Equal(4 * DiagonalCost, Cost(new(0, 0), path), 12);
    }

    [Fact]
    public void Find_InfiniteGrid_StopsAtVisitedBudget()
    {
        Assert.Null(GridPath.Find(new(0, 0), new(5000, 5000), _ => true));
        Assert.Null(GridPath.Find(new(0, 0), new(100, 100), _ => true, maxVisited: 100));

        var path = GridPath.Find(new(0, 0), new(100, 100), _ => true, maxVisited: 101);

        Assert.NotNull(path);
        Assert.Equal(100, path!.Count);
        Assert.Equal(new GridPosition(100, 100), path[^1]);
    }

    [Fact]
    public void Find_RealCoastalMap_RoutesFromBeachThroughDoorToCottage()
    {
        var contentPath = Path.Combine(FindRepositoryRoot(), "src", "Game", "content", "generated", "world.json");
        var map = new CoastalMap(WorldContentJson.Read(File.ReadAllText(contentPath)));
        var start = new GridPosition(30, 22);
        var goal = new GridPosition(30, 7);

        var path = GridPath.Find(start, goal, map.CanEnter);

        Assert.NotNull(path);
        var expected = Enumerable.Range(0, 15).Select(index => new GridPosition(30, 21 - index)).ToArray();
        Assert.Equal(expected, path!.ToArray());
        Assert.Equal(15.0, Cost(start, path), 12);
        Assert.All(path, position => Assert.True(map.CanEnter(position)));
    }
}
