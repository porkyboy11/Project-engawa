namespace ProjectEngawa.Simulation;

public enum PauseReason
{
    Manual,
    Dialogue,
    Menu,
    Developer
}

public readonly record struct SimulationTime
{
	public SimulationTime(long ticks, int ticksPerGameMinute = SimulationClock.DefaultTicksPerGameMinute)
	{
		if (ticks < 0) throw new ArgumentOutOfRangeException(nameof(ticks));
		if (ticksPerGameMinute <= 0) throw new ArgumentOutOfRangeException(nameof(ticksPerGameMinute));
		Ticks = ticks;
		TicksPerGameMinute = ticksPerGameMinute;
	}

	public long Ticks { get; }
	public int TicksPerGameMinute { get; }
	public int TotalGameMinutes => checked((int)(Ticks / TicksPerGameMinute));
	public int MinuteOfDay => TotalGameMinutes % SimulationClock.MinutesPerDay;
	public int Hour => MinuteOfDay / 60;
	public int Minute => MinuteOfDay % 60;
}

/// <summary>Saved clock state: time, the fractional tick carried between frames, speed and only the
/// manual pause. Transient pauses (dialogue, menu, developer) and the tick settings are not saved;
/// TicksPerGameMinute is recorded so a snapshot can be matched against the clock's fixed settings.</summary>
public sealed record ClockSnapshot(
    int TicksPerGameMinute,
    long Ticks,
    double TickFraction,
    int SpeedMultiplier,
    bool ManuallyPaused);

public sealed class SimulationClock
{
    public const int MinutesPerDay = 24 * 60;
    public const int DefaultTicksPerGameMinute = 50;
    public const int DefaultTicksPerRealSecond = 20;

	private readonly HashSet<PauseReason> pauseReasons = [];
	private double fractionalTicks;

	public SimulationClock(int ticksPerGameMinute = DefaultTicksPerGameMinute, long initialTicks = 0)
	{
		if (ticksPerGameMinute <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(ticksPerGameMinute));
		}
		if (initialTicks < 0)
		{
			throw new ArgumentOutOfRangeException(nameof(initialTicks));
		}

		TicksPerGameMinute = ticksPerGameMinute;
		Ticks = initialTicks;
	}

    public int TicksPerGameMinute { get; }
    public long Ticks { get; private set; }
    public double TickFraction => fractionalTicks;
    public int SpeedMultiplier { get; private set; } = 1;
    public bool IsPaused => pauseReasons.Count > 0;
	public IReadOnlySet<PauseReason> PauseReasons => pauseReasons.ToHashSet();
    public SimulationTime Current => new(Ticks, TicksPerGameMinute);

    public void SetSpeed(int multiplier)
    {
        if (multiplier is not (1 or 2 or 4 or 8))
        {
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Engawa supports speeds 1x, 2x, 4x and 8x.");
        }

        SpeedMultiplier = multiplier;
    }

    public void SetPaused(PauseReason reason, bool paused)
    {
        if (paused)
        {
            pauseReasons.Add(reason);
        }
        else
        {
            pauseReasons.Remove(reason);
        }
    }

    public ClockSnapshot Capture() =>
        new(TicksPerGameMinute, Ticks, fractionalTicks, SpeedMultiplier, pauseReasons.Contains(PauseReason.Manual));

    /// <summary>Restores time, fractional progress, speed and the manual pause. Other pause reasons are
    /// left as they are because they belong to the current session, not to the saved clock.</summary>
    public void Restore(ClockSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        static InvalidDataException Invalid(string message) => new(message);

        if (snapshot.TicksPerGameMinute != TicksPerGameMinute)
            throw Invalid($"Clock settings of {snapshot.TicksPerGameMinute} ticks per game minute do not match this clock's {TicksPerGameMinute}.");
        if (snapshot.Ticks < 0) throw Invalid("Clock ticks must not be negative.");
        if (!double.IsFinite(snapshot.TickFraction) || snapshot.TickFraction < 0 || snapshot.TickFraction >= 1)
            throw Invalid("Clock tick fraction must be within [0, 1).");
        if (snapshot.SpeedMultiplier is not (1 or 2 or 4 or 8))
            throw Invalid("Clock speed must be 1x, 2x, 4x or 8x.");

        Ticks = snapshot.Ticks;
        fractionalTicks = snapshot.TickFraction;
        SpeedMultiplier = snapshot.SpeedMultiplier;
        if (snapshot.ManuallyPaused)
        {
            pauseReasons.Add(PauseReason.Manual);
        }
        else
        {
            pauseReasons.Remove(PauseReason.Manual);
        }
    }

    public long AdvanceRealSeconds(double realSeconds)
    {
        if (realSeconds < 0 || double.IsNaN(realSeconds) || double.IsInfinity(realSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(realSeconds));
        }

        if (IsPaused || realSeconds == 0)
        {
            return 0;
        }

		var exactAdvance = realSeconds * DefaultTicksPerRealSecond * SpeedMultiplier + fractionalTicks;
		var advance = checked((long)Math.Floor(exactAdvance));
		fractionalTicks = exactAdvance - advance;
        Ticks = checked(Ticks + advance);
        return advance;
    }

    public void AdvanceTicks(long ticks)
    {
        if (ticks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticks));
        }

        if (!IsPaused)
        {
            Ticks = checked(Ticks + ticks);
        }
    }
}
