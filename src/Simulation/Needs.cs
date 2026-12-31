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
