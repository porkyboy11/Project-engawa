using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class TileWalkerTests
{
    private static readonly double DiagonalStepSeconds = Math.Sqrt(2.0) / 4.0;

    private static Func<GridPosition, bool> OpenGrid(params GridPosition[] blocked)
    {
        var blockedCells = blocked.ToHashSet();
        return position => !blockedCells.Contains(position);
    }

    [Fact]
    public void Constructor_StartsIdleAtStartWithoutQueryingCanEnter()
    {
        var calls = 0;
        var walker = new TileWalker(new GridPosition(3, 5), _ =>
        {
            calls++;
            return true;
        });

        Assert.Equal(new GridPosition(3, 5), walker.Tile);
        Assert.Equal(new GridPosition(3, 5), walker.Target);
        Assert.Equal(3, walker.X);
        Assert.Equal(5, walker.Y);
        Assert.False(walker.Moving);
        Assert.Equal(0.0, walker.DistanceTravelled);
        Assert.Equal(new GridPosition(0, 0), walker.LastDirection);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Constructor_RejectsNullCanEnter()
    {
        Assert.Throws<ArgumentNullException>("canEnter", () => new TileWalker(default, null!));
    }

    [Fact]
    public void CardinalStep_TakesQuarterSecondPerTileAndInterpolates()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(0.125, 1, 0);

        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.True(walker.Moving);
        Assert.Equal(0.5, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
        Assert.Equal(0.5, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);

        walker.Advance(0.125, 1, 0);

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
        Assert.Equal(1.0, walker.DistanceTravelled, 12);
    }

    [Fact]
    public void HoldingInput_CarriesElapsedTimeAcrossStepsWithinOneCall()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(0.6, 1, 0);

        Assert.Equal(new GridPosition(2, 0), walker.Tile);
        Assert.Equal(new GridPosition(3, 0), walker.Target);
        Assert.True(walker.Moving);
        Assert.Equal(2.4, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
        Assert.Equal(2.4, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);

        walker.Advance(0.3, 1, 0);

        Assert.Equal(new GridPosition(3, 0), walker.Tile);
        Assert.Equal(new GridPosition(4, 0), walker.Target);
        Assert.True(walker.Moving);
        Assert.Equal(3.6, walker.X, 12);
        Assert.Equal(3.6, walker.DistanceTravelled, 12);
    }

    [Fact]
    public void HoldingInputForWholeSeconds_CompletesFourTilesPerSecond()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(1.0, 0, 1);

        Assert.Equal(new GridPosition(0, 4), walker.Tile);
        Assert.Equal(new GridPosition(0, 4), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(0.0, walker.X, 12);
        Assert.Equal(4.0, walker.Y, 12);
        Assert.Equal(4.0, walker.DistanceTravelled, 12);
    }

    [Fact]
    public void FractionalFrames_AccumulateIntoCompleteSteps()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());
        var frame = 1.0 / 60.0;

        for (var i = 0; i < 60; i++)
        {
            walker.Advance(frame, 1, 0);
        }

        Assert.Equal(new GridPosition(4, 0), walker.Tile);
        Assert.False(walker.Moving);
        Assert.Equal(4.0, walker.X, 9);
        Assert.Equal(0.0, walker.Y, 12);
    }

    [Fact]
    public void MovingIntoExactlyOneStep_FinishesIdleWithoutStartingNextStep()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(0.25, 1, 0);

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(1.0, walker.DistanceTravelled, 12);
    }

    [Fact]
    public void DiagonalStep_HasSamePhysicalSpeedAsCardinal()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(0.25, 1, 1);

        // A quarter second at 4 tiles/second covers 1 tile of distance, so a
        // diagonal step is not finished yet.
        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 1), walker.Target);
        Assert.True(walker.Moving);
        Assert.True(walker.X < 1.0);
        Assert.Equal(0.25 / DiagonalStepSeconds, walker.X, 12);
        Assert.Equal(walker.X, walker.Y, 12);

        var distance = Math.Sqrt(walker.X * walker.X + walker.Y * walker.Y);
        Assert.Equal(1.0, distance, 12);
        Assert.Equal(1.0, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 1), walker.LastDirection);

        walker.Advance(DiagonalStepSeconds - 0.25, 1, 1);

        Assert.Equal(new GridPosition(1, 1), walker.Tile);
        Assert.Equal(new GridPosition(1, 1), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(1.0, walker.Y, 12);
        Assert.Equal(Math.Sqrt(2.0), walker.DistanceTravelled, 12);
    }

    [Fact]
    public void DiagonalStep_TravelsFourTilesPerSecondAlongItsPath()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(0.1, -1, 1);

        var distance = Math.Sqrt(walker.X * walker.X + walker.Y * walker.Y);
        Assert.Equal(0.4, distance, 12);
        Assert.Equal(-0.4 / Math.Sqrt(2.0), walker.X, 12);
        Assert.Equal(0.4 / Math.Sqrt(2.0), walker.Y, 12);
    }

    [Fact]
    public void DiagonalStep_CompletesInRootTwoQuarterSeconds()
    {
        var walker = new TileWalker(new GridPosition(2, 2), OpenGrid());

        walker.Advance(DiagonalStepSeconds, -1, -1);

        Assert.Equal(new GridPosition(1, 1), walker.Tile);
        Assert.Equal(new GridPosition(1, 1), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(1.0, walker.Y, 12);
    }

    [Theory]
    [InlineData(1, 0, 1, 1)]
    [InlineData(1, 0, 1, -1)]
    [InlineData(-1, 0, -1, -1)]
    [InlineData(0, 1, 1, 1)]
    [InlineData(0, 1, -1, 1)]
    [InlineData(0, -1, -1, -1)]
    public void DiagonalStep_IsBlockedWhenEitherCardinalNeighbourIsBlocked(
        int blockedX, int blockedY, int dx, int dy)
    {
        var blocked = new HashSet<GridPosition> { new(blockedX, blockedY) };
        var walker = new TileWalker(new GridPosition(0, 0), position => !blocked.Contains(position));

        walker.Advance(10.0, dx, dy);

        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(0, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(0.0, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
    }

    [Fact]
    public void DiagonalStep_IsBlockedWhenDestinationIsBlocked()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid(new GridPosition(1, 1)));

        walker.Advance(1.0, 1, 1);

        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(0, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(0.0, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
        Assert.Equal(0.0, walker.DistanceTravelled);
        Assert.Equal(new GridPosition(0, 0), walker.LastDirection);
    }

    [Fact]
    public void BlockedCardinalStep_StaysStillUntilCellOpens()
    {
        var blocked = new HashSet<GridPosition> { new(1, 0) };
        var walker = new TileWalker(new GridPosition(0, 0), position => !blocked.Contains(position));

        walker.Advance(0.5, 1, 0);

        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(0, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(0.0, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);

        blocked.Remove(new GridPosition(1, 0));
        walker.Advance(0.125, 1, 0);

        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.True(walker.Moving);
        Assert.Equal(0.5, walker.X, 12);
    }

    [Fact]
    public void BlockedNextStep_AfterCompletingCurrentStep_StopsOnLastOpenTile()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid(new GridPosition(2, 0)));

        walker.Advance(0.6, 1, 0);

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
        Assert.Equal(1.0, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);

        walker.Advance(0.5, 1, 0);

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(1.0, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
    }

    [Fact]
    public void ReleasingInput_FinishesOnlyTheCurrentStepAtNormalSpeed()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(0.1, 1, 0);
        Assert.True(walker.Moving);
        Assert.Equal(0.4, walker.X, 12);
        Assert.Equal(0.4, walker.DistanceTravelled, 12);

        walker.Advance(0.01, 0, 0);
        Assert.True(walker.Moving);
        Assert.Equal(0.44, walker.X, 10);
        walker.Advance(1, 0, 0);

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
        Assert.Equal(1.0, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
    }

    [Fact]
    public void ReleasingInput_WhenIdleDoesNothing()
    {
        var calls = 0;
        var walker = new TileWalker(new GridPosition(2, 3), _ =>
        {
            calls++;
            return true;
        });

        walker.Advance(5.0, 0, 0);

        Assert.Equal(new GridPosition(2, 3), walker.Tile);
        Assert.Equal(new GridPosition(2, 3), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(2.0, walker.X, 12);
        Assert.Equal(3.0, walker.Y, 12);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void ZeroSeconds_DoesNotStartAStep()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        walker.Advance(0.0, 1, 0);

        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(0, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(0.0, walker.X, 12);
    }

    [Fact]
    public void Stop_SnapsBackToLastCompletedTileAndCancelsStep()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());
        walker.Advance(0.375, 1, 0);

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(2, 0), walker.Target);
        Assert.True(walker.Moving);
        Assert.Equal(1.5, walker.X, 12);
        Assert.Equal(1.5, walker.DistanceTravelled, 12);

        walker.Stop();

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);
        Assert.Equal(1.5, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);

        // The cancelled step must not complete later.
        walker.Advance(0.25, 0, 0);
        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(1.5, walker.DistanceTravelled, 12);

        // Walking resumes from the tile we snapped back to.
        walker.Advance(0.25, 1, 0);
        Assert.Equal(new GridPosition(2, 0), walker.Tile);
        Assert.Equal(2.0, walker.X, 12);
        Assert.Equal(2.5, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
    }

    [Fact]
    public void Stop_WhenIdleIsHarmless()
    {
        var walker = new TileWalker(new GridPosition(4, 4), OpenGrid());

        walker.Stop();

        Assert.Equal(new GridPosition(4, 4), walker.Tile);
        Assert.Equal(new GridPosition(4, 4), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(4.0, walker.X, 12);
        Assert.Equal(4.0, walker.Y, 12);
    }

    [Fact]
    public void DirectionChange_FinishesCurrentStepBeforeTurningWithLeftoverTime()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());
        walker.Advance(0.1, 1, 0);

        walker.Advance(0.05, 0, 1);

        // Still on the original rightward step.
        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.Equal(0.6, walker.X, 12);
        Assert.Equal(0.0, walker.Y, 12);

        walker.Advance(0.35, 0, 1);

        // 0.5s total covers the remaining 0.15s of the right step and exactly
        // 0.25s of the downward step.
        Assert.Equal(new GridPosition(1, 1), walker.Tile);
        Assert.Equal(new GridPosition(1, 1), walker.Target);
        Assert.False(walker.Moving);
        Assert.Equal(1.0, walker.X, 12);
        Assert.Equal(1.0, walker.Y, 12);
    }

    [Theory]
    [InlineData(-0.001)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Advance_RejectsInvalidSeconds(double seconds)
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        Assert.Throws<ArgumentOutOfRangeException>("seconds", () => walker.Advance(seconds, 1, 0));
        Assert.False(walker.Moving);
        Assert.Equal(new GridPosition(0, 0), walker.Tile);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(-2, 0)]
    [InlineData(0, 2)]
    [InlineData(0, -2)]
    [InlineData(int.MaxValue, 0)]
    [InlineData(0, int.MinValue)]
    public void Advance_RejectsInvalidDirection(int dx, int dy)
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => walker.Advance(0.1, dx, dy));
        Assert.Equal(dx is < -1 or > 1 ? "dx" : "dy", exception.ParamName);
        Assert.False(walker.Moving);
        Assert.Equal(new GridPosition(0, 0), walker.Tile);
    }

    [Fact]
    public void Advance_InvalidCallDoesNotDisturbInProgressStep()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());
        walker.Advance(0.1, 1, 0);

        Assert.Throws<ArgumentOutOfRangeException>("seconds", () => walker.Advance(-1.0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>("dx", () => walker.Advance(0.1, 2, 0));

        Assert.Equal(new GridPosition(0, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 0), walker.Target);
        Assert.True(walker.Moving);
        Assert.Equal(0.4, walker.X, 12);
        Assert.Equal(0.4, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);
    }

    [Fact]
    public void Telemetry_TurnMidStep_KeepsActualDirectionAndCountsLeftover()
    {
        var walker = new TileWalker(new GridPosition(0, 0), OpenGrid());
        walker.Advance(0.1, 1, 0);
        walker.Advance(0.05, 0, 1);

        Assert.Equal(0.6, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), walker.LastDirection);

        walker.Advance(0.3, 0, 1);

        Assert.Equal(new GridPosition(1, 0), walker.Tile);
        Assert.Equal(new GridPosition(1, 1), walker.Target);
        Assert.Equal(0.8, walker.Y, 12);
        Assert.Equal(1.8, walker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(0, 1), walker.LastDirection);

        walker.Advance(0.05, 0, 1);

        Assert.False(walker.Moving);
        Assert.Equal(2.0, walker.DistanceTravelled, 12);
    }

    [Fact]
    public void Telemetry_FrameRateAndExactBoundaries_MatchSingleAdvance()
    {
        var frameWalker = new TileWalker(new GridPosition(0, 0), OpenGrid());
        var singleWalker = new TileWalker(new GridPosition(0, 0), OpenGrid());

        for (var i = 0; i < 60; i++)
        {
            frameWalker.Advance(1.0 / 60.0, 1, 0);
        }

        singleWalker.Advance(1.0, 1, 0);

        Assert.False(frameWalker.Moving);
        Assert.Equal(4.0, frameWalker.DistanceTravelled, 12);
        Assert.Equal(singleWalker.DistanceTravelled, frameWalker.DistanceTravelled, 12);

        frameWalker.Advance(0.0, -1, 0);

        Assert.Equal(4.0, frameWalker.DistanceTravelled, 12);
        Assert.Equal(new GridPosition(1, 0), frameWalker.LastDirection);
    }
}
