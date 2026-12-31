using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class VesselTests
{
    [Fact]
    public void VesselsWithSameStateAreEqual()
    {
        var original = new Vessel(500).Fill();
        var same = new Vessel(500).Fill();
        var different = original.Remove(1);
        Assert.Equal(original, same);
        Assert.True(original == same);
        Assert.NotEqual(original, different);
    }

    [Fact]
    public void PourClampsToDestinationCapacity()
    {
        var source = new Vessel(100).Fill();
        var destination = new Vessel(40);
        var (remaining, filled, moved) = source.PourInto(destination, 100);
        Assert.Equal((60, 40, 40), (remaining.VolumeMl, filled.VolumeMl, moved));
        Assert.Equal(LiquidKind.Water, remaining.Liquid);
        Assert.Equal(LiquidKind.Water, filled.Liquid);
        Assert.Equal(source.VolumeMl - remaining.VolumeMl, filled.VolumeMl - destination.VolumeMl);
    }

    [Fact]
    public void PourClampsToSourceVolumeAndDestinationFreeSpace()
    {
        var source = new Vessel(100).Fill();
        var partlyFilled = new Vessel(40).Fill().Remove(10);
        var (remaining, toppedUp, moved) = source.PourInto(partlyFilled, 500);
        var (_, full, sourceLimited) = source.PourInto(new Vessel(200), 500);
        Assert.Equal((10, 90, 40), (moved, remaining.VolumeMl, toppedUp.VolumeMl));
        Assert.Equal((100, 100), (sourceLimited, full.VolumeMl));
        Assert.Equal(0, full.Remove(500).VolumeMl);
    }

    [Fact]
    public void OperationsReturnIndependentImmutableValues()
    {
        var original = new Vessel(100).Fill();
        var copy = original;
        var emptied = copy.Remove(100);
        var (poured, destination, _) = original.PourInto(new Vessel(50), 25);
        Assert.Equal(100, original.VolumeMl);
        Assert.Equal(LiquidKind.Water, original.Liquid);
        Assert.Equal(0, emptied.VolumeMl);
        Assert.Equal((75, 25), (poured.VolumeMl, destination.VolumeMl));
    }

    [Fact]
    public void EmptyVesselHasNoLiquidAndRefillRestoresWater()
    {
        var empty = new Vessel(80);
        var full = empty.Fill();
        var drained = full.Remove(500);
        Assert.Equal(0, empty.VolumeMl);
        Assert.Null(empty.Liquid);
        Assert.Equal(80, full.VolumeMl);
        Assert.Equal(LiquidKind.Water, full.Liquid);
        Assert.Equal(0, drained.VolumeMl);
        Assert.Null(drained.Liquid);
        Assert.Equal(full, drained.Fill());
    }

    [Fact]
    public void InvalidInputsAreRejected()
    {
        var source = new Vessel(100).Fill();
        var destination = new Vessel(100);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Vessel(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Vessel(-10));
        Assert.Throws<ArgumentOutOfRangeException>(() => source.Remove(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => source.PourInto(destination, -1));
    }
}
