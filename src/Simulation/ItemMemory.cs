namespace ProjectEngawa.Simulation;

public sealed record Sighting(string ItemId, ItemDefinition Definition, Station Station, bool Stored, long SeenAt);

/// <summary>What one person last saw at each place they inspected. Memories are keyed by item
/// identity and only change for the station part actually observed.</summary>
public sealed class ItemMemory
{
    private readonly Dictionary<string, Sighting> known = new(StringComparer.Ordinal);

    public IEnumerable<Sighting> Known => known.Values.OrderBy(s => s.ItemId, StringComparer.Ordinal).ToArray();

    public void Remember(Sighting sighting)
    {
        ArgumentNullException.ThrowIfNull(sighting);
        known[sighting.ItemId] = sighting;
    }

    public void Forget(string itemId)
    {
        ArgumentNullException.ThrowIfNull(itemId);
        known.Remove(itemId);
    }

    /// <summary>Observe one station part (surface or storage). Returns previous memories for that
    /// exact part that the current view contradicts, then replaces them with what is visible now.</summary>
    public IReadOnlyList<Sighting> Inspect(PhysicalWorld world, Person observer, Station station, bool stored, long tick)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(observer);
        ArgumentNullException.ThrowIfNull(station);
        if (!world.CanReach(observer, station) || (stored && !world.IsOpen(station))) return [];

        var visible = world.Items
            .Where(i => i.Place is Placed p && p.Station == station && p.Stored == stored)
            .OrderBy(i => i.Id, StringComparer.Ordinal)
            .ToArray();
        var present = visible.Select(i => i.Id).ToHashSet(StringComparer.Ordinal);

        var contradicted = known.Values
            .Where(s => s.Station == station && s.Stored == stored && !present.Contains(s.ItemId))
            .OrderBy(s => s.ItemId, StringComparer.Ordinal)
            .ToArray();

        foreach (var stale in contradicted) known.Remove(stale.ItemId);
        foreach (var item in visible) known[item.Id] = new Sighting(item.Id, item.Definition, station, stored, tick);

        return contradicted;
    }
}
