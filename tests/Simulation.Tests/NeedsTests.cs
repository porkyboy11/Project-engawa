using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class NeedsTests
{
    [Fact]
    public void AdvanceRaisesNeedsPerGameMinuteUsingDefaultClock()
    {
        var needs = new Needs();
        needs.Advance(SimulationClock.DefaultTicksPerGameMinute);

        Assert.Equal(0.2, needs.Hunger);
        Assert.Equal(0.4, needs.Thirst);

        needs.Advance(5 * SimulationClock.DefaultTicksPerGameMinute);
        Assert.Equal(1.2, needs.Hunger);
        Assert.Equal(2.4, needs.Thirst);
    }

    [Fact]
    public void AdvanceIsDeterministicAcrossChunkSizes()
    {
        var whole = new Needs();
        var chunked = new Needs();
        whole.Advance(1234);

        foreach (var chunk in new long[] { 1, 49, 50, 333, 801 })
        {
            chunked.Advance(chunk);
        }

        Assert.Equal(whole.Hunger, chunked.Hunger);
        Assert.Equal(whole.Thirst, chunked.Thirst);
    }

    [Fact]
    public void AdvanceClampsAtOneHundredWithoutOverflow()
    {
        var needs = new Needs();
        needs.Advance(long.MaxValue);

        Assert.Equal(100, needs.Hunger);
        Assert.Equal(100, needs.Thirst);

        needs.Advance(long.MaxValue);
        Assert.Equal(100, needs.Hunger);
        Assert.Equal(100, needs.Thirst);
    }

    [Fact]
    public void ThresholdsTriggerAtSixtyIncludingBoundary()
    {
        var hunger = new Needs();
        hunger.Advance(14_999);
        Assert.Equal(59.996, hunger.Hunger);
        Assert.False(hunger.Hungry);

        hunger.Advance(1);
        Assert.Equal(60, hunger.Hunger);
        Assert.True(hunger.Hungry);

        var thirst = new Needs();
        thirst.Advance(7_499);
        Assert.Equal(59.992, thirst.Thirst);
        Assert.False(thirst.Thirsty);
        Assert.False(thirst.Hungry);

        thirst.Advance(1);
        Assert.Equal(60, thirst.Thirst);
        Assert.True(thirst.Thirsty);

        var hungryOnly = new Needs(hunger: 60, thirst: 59.9);
        Assert.True(hungryOnly.Hungry);
        Assert.False(hungryOnly.Thirsty);

        var thirstyOnly = new Needs(hunger: 59.9, thirst: 60);
        Assert.False(thirstyOnly.Hungry);
        Assert.True(thirstyOnly.Thirsty);
    }

    [Fact]
    public void DrinkLowersThirstOnlyAndClampsAtZero()
    {
        var needs = new Needs(hunger: 40, thirst: 60);
        needs.Drink(50);

        Assert.Equal(40, needs.Hunger);
        Assert.Equal(40, needs.Thirst);

        needs.Drink(1_000_000);
        Assert.Equal(0, needs.Thirst);
        Assert.Equal(40, needs.Hunger);

        needs.Drink(0);
        Assert.Equal(0, needs.Thirst);
    }

    [Fact]
    public void EatLowersHungerBySixtyFiveAndClampsAtZero()
    {
        var needs = new Needs(hunger: 80, thirst: 10);
        needs.Eat();

        Assert.Equal(15, needs.Hunger);
        Assert.Equal(10, needs.Thirst);

        needs.Eat();
        Assert.Equal(0, needs.Hunger);

        var nearlyFull = new Needs(hunger: 100);
        nearlyFull.Eat();
        Assert.Equal(35, nearlyFull.Hunger);
    }

    [Fact]
    public void NegativeInputsAndOutOfRangeInitialValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Needs(hunger: -0.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Needs(thirst: -0.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Needs(hunger: 100.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Needs(thirst: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Needs(thirst: double.PositiveInfinity));

        var needs = new Needs();
        Assert.Throws<ArgumentOutOfRangeException>(() => needs.Advance(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => needs.Drink(-1));
        Assert.Equal(0, needs.Hunger);
        Assert.Equal(0, needs.Thirst);
    }
}
