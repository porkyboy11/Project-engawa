namespace ProjectEngawa.Simulation;

public sealed class Needs
{
    private const long UnitsPerPoint = 250;
    private const long MaxUnits = 100 * UnitsPerPoint;
    private const long NeedThresholdUnits = 60 * UnitsPerPoint;
    private const long ThirstUnitsPerMl = 100;
    private const long EatHungerUnits = 65 * UnitsPerPoint;

    private long hungerUnits;
    private long thirstUnits;
    private long tired, bored, lonely;
    private const int Slow = 500;
    public double Fatigue => tired / (double)Slow;
    public double Boredom => bored / (double)Slow;
    public double Loneliness => lonely / (double)Slow;
    public void Rest(long ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        tired = Math.Max(0, tired - 2 * Math.Min(ticks, Slow * 100));
    }
    public void Enjoy(long ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        bored = Math.Max(0, bored - 10 * Math.Min(ticks, Slow * 100));
    }
    public void Chat() => lonely = Math.Max(0, lonely - 55 * Slow);
    public NeedsState Capture() => new(hungerUnits, thirstUnits, tired, bored, lonely);
    public void Restore(NeedsState state)
    {
        if (state.Hunger is < 0 or > MaxUnits || state.Thirst is < 0 or > MaxUnits ||
            state.Tired is < 0 or > 100 * Slow || state.Bored is < 0 or > 100 * Slow || state.Lonely is < 0 or > 100 * Slow)
            throw new InvalidDataException("Invalid needs.");
        (hungerUnits, thirstUnits, tired, bored, lonely) = state;
    }

    public Needs(double hunger = 0, double thirst = 0)
    {
        hungerUnits = ToUnits(hunger, nameof(hunger));
        thirstUnits = ToUnits(thirst, nameof(thirst));
    }

    public double Hunger => hungerUnits / (double)UnitsPerPoint;
    public double Thirst => thirstUnits / (double)UnitsPerPoint;
    public bool Hungry => hungerUnits >= NeedThresholdUnits;
    public bool Thirsty => thirstUnits >= NeedThresholdUnits;

    public void Advance(long ticks)
    {
        if (ticks < 0) throw new ArgumentOutOfRangeException(nameof(ticks));

        hungerUnits = Math.Min(MaxUnits, hungerUnits + Math.Min(ticks, MaxUnits));
        thirstUnits = Math.Min(MaxUnits, thirstUnits + Math.Min(ticks, MaxUnits / 2) * 2);
        var step = Math.Min(ticks, Slow * 100);
        tired = Math.Min(Slow * 100, tired + step);
        bored = Math.Min(Slow * 100, bored + 2 * step);
        lonely = Math.Min(Slow * 100, lonely + step);
    }

    public void Drink(int ml)
    {
        if (ml < 0) throw new ArgumentOutOfRangeException(nameof(ml));

        var reducedMl = Math.Min((long)ml, MaxUnits / ThirstUnitsPerMl);
        thirstUnits = Math.Max(0, thirstUnits - reducedMl * ThirstUnitsPerMl);
    }

    public void Eat() => hungerUnits = Math.Max(0, hungerUnits - EatHungerUnits);

    private static long ToUnits(double value, string paramName)
    {
        if (!double.IsFinite(value) || value < 0 || value > 100)
        {
            throw new ArgumentOutOfRangeException(paramName, "Needs values must be within 0..100.");
        }

        return (long)Math.Round(value * UnitsPerPoint, MidpointRounding.AwayFromZero);
    }
}

public sealed record NeedsState(long Hunger, long Thirst, long Tired, long Bored, long Lonely);
