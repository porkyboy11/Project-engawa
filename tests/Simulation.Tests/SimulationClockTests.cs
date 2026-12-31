using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class SimulationClockTests
{
    [Fact]
    public void TwoTimesFiveMinutesFromEightIsNoon()
    {
		var clock = new SimulationClock(initialTicks: 8 * 60 * SimulationClock.DefaultTicksPerGameMinute);
        clock.SetSpeed(2);
        clock.AdvanceRealSeconds(5 * 60);

        Assert.Equal(12, clock.Current.Hour);
        Assert.Equal(0, clock.Current.Minute);
    }

    [Fact]
    public void MultiplePauseReasonsMustAllClearBeforeTimeMoves()
    {
		var clock = new SimulationClock();
        clock.SetPaused(PauseReason.Manual, true);
        clock.SetPaused(PauseReason.Dialogue, true);

        clock.AdvanceRealSeconds(60);
        Assert.Equal(0, clock.Ticks);

        clock.SetPaused(PauseReason.Dialogue, false);
        clock.AdvanceRealSeconds(60);
        Assert.Equal(0, clock.Ticks);

        clock.SetPaused(PauseReason.Manual, false);
        clock.AdvanceRealSeconds(1);
        Assert.Equal(SimulationClock.DefaultTicksPerRealSecond, clock.Ticks);
    }

    [Fact]
    public void PausedMinutesDoNotAdvanceClock()
    {
		var clock = new SimulationClock(initialTicks: 8 * 60 * SimulationClock.DefaultTicksPerGameMinute);
        clock.SetSpeed(2);
        clock.AdvanceRealSeconds(5 * 60);
        clock.SetPaused(PauseReason.Manual, true);
        clock.AdvanceRealSeconds(3 * 60);

		Assert.Equal((12, 0), (clock.Current.Hour, clock.Current.Minute));
	}

	[Fact]
	public void FractionalRealFramesAccumulateInsteadOfBeingDiscarded()
	{
		var clock = new SimulationClock();

		for (var frame = 0; frame < 60; frame++)
		{
			clock.AdvanceRealSeconds(1.0 / 60.0);
		}

		Assert.Equal(SimulationClock.DefaultTicksPerRealSecond, clock.Ticks);
	}
}
