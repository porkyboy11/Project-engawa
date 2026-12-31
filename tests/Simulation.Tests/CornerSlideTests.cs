using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class CornerSlideTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(60)]
    [InlineData(144)]
    public void DiagonalResumesAsSoonAsFeetClearFurniture(int fps)
    {
        // Table immediately to the right. Reach x=.75, slide to y=1.25,
        // then move diagonally again without losing a frame at the corner.
        var walker = new FreeWalker(new(0, 0), cell => cell != new GridPosition(1, 0));
        for (var frame = 0; frame < fps; frame++) walker.Advance(1d / fps, 1, 1);
        var component = 4 / Math.Sqrt(2);
        Assert.Equal(component, walker.X, 9);
        Assert.Equal(component + .5, walker.Y, 9);
        Assert.Equal(4 - .5 * Math.Sqrt(2) + .5, walker.DistanceTravelled, 9);
    }

    [Fact]
    public void OffCentreWalkThroughDoorAndBackDoesNotSnapToGrid()
    {
        var walker = new FreeWalker(new(3, 0), cell => cell.Y != 1 || cell.X == 3);
        walker.Advance(.05, 1, 0);
        walker.Advance(.5, 0, 1);
        Assert.Equal(2.5, walker.Y, 9);
        walker.Advance(.5, 0, -1);
        Assert.Equal(.5, walker.Y, 9);
        Assert.Equal(3.7, walker.X, 9);
    }
}
