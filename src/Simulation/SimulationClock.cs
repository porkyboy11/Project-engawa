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
