using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class FreeWalkerTests
{
    private static Func<GridPosition, bool> OpenGrid(params GridPosition[] blocked)
    {
        var cells = blocked.ToHashSet();
        return position => !cells.Contains(position);
    }

    [Fact]
    public void ReleaseResponseReverse_AreImmediate_AndDistanceCountsActualPath()
    {
        var walker = new FreeWalker(new GridPosition(0, 0), OpenGrid());
        walker.Advance(0.05, 1, 0);
        walker.Advance(1.0, 0, 0);
        Assert.Equal(0.7, walker.X, 12);
        walker.Advance(0.05, -1, 0);
        walker.Advance(0.5, 0, 1);
        Assert.Equal(0.5, walker.X, 12);
        Assert.Equal(2.5, walker.Y, 12);
        Assert.Equal(new GridPosition(0, 2), walker.Tile);
        Assert.Equal(new GridPosition(0, 1), walker.LastDirection);
        Assert.Equal(2.4, walker.DistanceTravelled, 12);
    }

    [Fact]
    public void DiagonalAndCustomSpeed_MatchCardinal()
    {
        var cardinal = new FreeWalker(new GridPosition(0, 0), OpenGrid(), speed: 2.0);
        var diagonal = new FreeWalker(new GridPosition(0, 0), OpenGrid(), speed: 2.0);
        cardinal.Advance(0.5, 0, -1);
        diagonal.Advance(0.5, 1, -1);
        var dx = diagonal.X - 0.5;
        var dy = diagonal.Y - 0.5;
        Assert.Equal(-1.0, cardinal.Y - 0.5, 12);
        Assert.Equal(dx, -dy, 12);
        Assert.Equal(1.0, Math.Sqrt(dx * dx + dy * dy), 12);
        Assert.Equal(cardinal.DistanceTravelled, diagonal.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, -1), diagonal.LastDirection);
    }

    [Fact]
    public void LongAdvanceAndRepeatedPushes_NeverTunnelOrCreep()
    {
        var walker = new FreeWalker(new GridPosition(0, 0), OpenGrid(new GridPosition(2, 0)));
        walker.Advance(100.0, 1, 0);
        var stoppedX = walker.X;
        for (var i = 0; i < 100; i++) walker.Advance(1.0 / 60.0, 1, 0);
        Assert.InRange(stoppedX, 1.75 - 1e-3, 1.75 + 1e-9);
        Assert.Equal(stoppedX, walker.X, 9);
        Assert.Equal(0.5, walker.Y, 12);
        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
        Assert.Equal(walker.X - 0.5, walker.DistanceTravelled, 9);
    }

    [Fact]
    public void DiagonalIntoWall_SlidesAlongIt()
    {
        var walker = new FreeWalker(new GridPosition(0, 0), position => position.Y != 1);
        walker.Advance(1.0, 1, 1);
        Assert.InRange(walker.Y, 0.75 - 1e-3, 0.75 + 1e-9);
        Assert.True(walker.X > 2.5, $"Expected sliding along the wall, but X was {walker.X}.");
        Assert.Equal(0, walker.Tile.Y);
    }

    [Fact]
    public void DiagonalBlockers_PreventSqueezingThroughCorner()
    {
        var walker = new FreeWalker(new GridPosition(0, 0), OpenGrid(new GridPosition(1, 0), new GridPosition(0, 1)));
        walker.Advance(1.0, 1, 1);
        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.InRange(walker.X, 0.75 - 1e-3, 0.75 + 1e-9);
        Assert.InRange(walker.Y, 0.75 - 1e-3, 0.75 + 1e-9);
        Assert.Equal(new GridPosition(1, 1), walker.FacingDirection);
        Assert.Equal(new GridPosition(1, 1), walker.LastDirection);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, -1)]
    [InlineData(-1, 1)]
    [InlineData(-1, -1)]
    public void DiagonalInput_FacesSignedInput_AndReleaseKeepsIt(int dx, int dy)
    {
        var walker = new FreeWalker(new GridPosition(0, 0), OpenGrid());
        walker.Advance(0.05, dx, dy);
        Assert.Equal(new GridPosition(dx, dy), walker.FacingDirection);
        Assert.Equal(new GridPosition(dx, dy), walker.LastDirection);

        walker.Advance(0.05, 0, 0);
        Assert.Equal(new GridPosition(dx, dy), walker.FacingDirection);
    }

    [Fact]
    public void DiagonalSlide_FacesSignedInput_WhileLastDirectionRecordsSlide()
    {
        var walker = new FreeWalker(new GridPosition(0, 0), position => position.Y != -1);
        walker.Advance(0.25, 1, -1);
        Assert.Equal(new GridPosition(1, -1), walker.FacingDirection);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
        Assert.Equal(0.25, walker.Y, 12);
        Assert.True(walker.X > 1.0, $"Expected sliding along the wall, but X was {walker.X}.");
    }

    [Fact]
    public void Tile_FloorsNegativeCoordinates()
    {
        var walker = new FreeWalker(new GridPosition(-2, -3), OpenGrid());
        Assert.Equal(new GridPosition(-2, -3), walker.Tile);
        walker.Advance(0.25, -1, 0);
        Assert.Equal(-2.5, walker.X, 12);
        Assert.Equal(-2.5, walker.Y, 12);
        Assert.Equal(new GridPosition(-3, -3), walker.Tile);
        Assert.Equal(new GridPosition(-1, 0), walker.LastDirection);
    }

    [Fact]
    public void FacingFollowsBlockedIntent_WhileLastDirectionRecordsActualMotion()
    {
        // The cell to the left is only blocked once the walker stands flush against its
        // edge; while there is clearance, pressing left is real (successful) motion.
        var blocked = new HashSet<GridPosition>();
        var walker = new FreeWalker(new GridPosition(0, 0), position => !blocked.Contains(position));
        Assert.Equal(new GridPosition(0, 0), walker.FacingDirection);

        walker.Advance(3.0 / 16.0, 1, 0); // 0.75 tiles: stops flush with the left edge of tile (1, 0).
        Assert.Equal(1.25, walker.X, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
        Assert.Equal(new GridPosition(1, 0), walker.FacingDirection);

        blocked.Add(new GridPosition(0, 0));
        walker.Advance(1, -1, 0);

        Assert.Equal(new GridPosition(-1, 0), walker.FacingDirection);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
        Assert.Equal(1.25, walker.X, 12);

        walker.Advance(.1, 0, 0);

        Assert.Equal(new GridPosition(-1, 0), walker.FacingDirection);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
    }
}
