namespace ProjectEngawa.Simulation;

public sealed partial class Household
{
    // A local lookup at an approach tile, not a scan of the island per tick.
    private readonly Dictionary<GridPosition, List<Station>> publicTaps = [];

    private void IndexPublicWater()
    {
        foreach (var station in World.Stations)
        {
            if (!station.House.IsOutdoor || !station.Definition.Tap) continue;
            var port = station.House.World(station.Furniture.InteractionPoint);
            if (!Map.CanEnter(port)) continue;
            if (!publicTaps.TryGetValue(port, out var here)) publicTaps.Add(port, here = []);
            here.Add(station);
        }
    }
}

public sealed partial class Resident
{
    private readonly Dictionary<string, Station> knownTaps = new(StringComparer.Ordinal);
    public int KnownPublicTaps => knownTaps.Count;

    internal void NoticeWater(IEnumerable<Station> taps)
    {
        if (Sleeping) return;
        foreach (var tap in taps)
            if (!knownTaps.ContainsKey(tap.Furniture.Id) && world.CanReach(Actor, tap))
                knownTaps.Add(tap.Furniture.Id, tap);
    }

    private void RestoreWater(string[]? ids)
    {
        knownTaps.Clear();
        if (ids is not { Length: > 0 }) return;
        var taps = world.Stations.Where(s => s.House.IsOutdoor && s.Definition.Tap).ToDictionary(s => s.Furniture.Id);
        foreach (var id in ids)
            if (string.IsNullOrEmpty(id) || !taps.TryGetValue(id, out var tap) || !knownTaps.TryAdd(id, tap))
                throw new InvalidDataException("Unknown or duplicate public tap in resident memory.");
    }

    // A familiar source near the walker can save a walk home. If the home
    // approach fails, try up to two alternatives before the ordinary cooldown.
    private void FindWater()
    {
        if (knownTaps.Count == 0) { Travel(sink, Task.Fill); return; }
        var start = Actor.Body.Tile;
        GridPosition Port(Station station) => station.House.World(station.Furniture.InteractionPoint);
        int Distance(Station station) => Math.Abs(start.X - Port(station).X) + Math.Abs(start.Y - Port(station).Y);
        var options = knownTaps.Values.OrderBy(Distance).ThenBy(s => s.Furniture.Id, StringComparer.Ordinal)
            .Take(2).Prepend(sink).OrderBy(Distance);
        foreach (var station in options)
        {
            if (!map.CanEnter(Port(station)) || !TravelTo(Port(station))) continue;
            destination = station;
            if (station != sink) Reason = $"I remember water here: {station.Definition.Name}.";
            Wait(Task.Fill);
            return;
        }
        Defer("I can't reach a familiar tap.");
    }
}
