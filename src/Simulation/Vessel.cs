namespace ProjectEngawa.Simulation;

public enum LiquidKind
{
    Water
}

public readonly record struct Vessel
{
    public Vessel(int capacityMl)
        : this(capacityMl, 0, null)
    {
    }

    private Vessel(int capacityMl, int volumeMl, LiquidKind? liquid)
    {
        if (capacityMl <= 0) throw new ArgumentOutOfRangeException(nameof(capacityMl));
        if (volumeMl < 0 || volumeMl > capacityMl) throw new ArgumentOutOfRangeException(nameof(volumeMl));
        if ((liquid is null) != (volumeMl == 0)) throw new ArgumentException("Liquid must be present exactly when the vessel is not empty.", nameof(liquid));

        CapacityMl = capacityMl;
        VolumeMl = volumeMl;
        Liquid = liquid;
    }

    public int CapacityMl { get; }
    public int VolumeMl { get; }
    public LiquidKind? Liquid { get; }

    public Vessel Fill()
    {
        EnsureUsable();
        return new Vessel(CapacityMl, CapacityMl, LiquidKind.Water);
    }

    public Vessel Remove(int requestedMl)
    {
        EnsureUsable();
        if (requestedMl < 0) throw new ArgumentOutOfRangeException(nameof(requestedMl));

        var remainingMl = VolumeMl - Math.Min(requestedMl, VolumeMl);
        return new Vessel(CapacityMl, remainingMl, remainingMl == 0 ? null : Liquid);
    }

    public (Vessel Source, Vessel Destination, int MovedMl) PourInto(Vessel destination, int requestedMl)
    {
        EnsureUsable();
        destination.EnsureUsable();
        if (requestedMl < 0) throw new ArgumentOutOfRangeException(nameof(requestedMl));

        var movedMl = Math.Min(requestedMl, Math.Min(VolumeMl, destination.CapacityMl - destination.VolumeMl));
        var source = Remove(movedMl);
        var destinationMl = destination.VolumeMl + movedMl;
        var updatedDestination = new Vessel(destination.CapacityMl, destinationMl, destinationMl == 0 ? null : LiquidKind.Water);
        return (source, updatedDestination, movedMl);
    }

    private void EnsureUsable()
    {
        if (CapacityMl <= 0) throw new InvalidOperationException("Create vessels with Vessel(int capacityMl).");
    }
}
