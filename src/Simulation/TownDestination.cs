namespace ProjectEngawa.Simulation;

/// <summary>A place advertises possible activities. Its visitors and available
/// objects are deliberately absent; residents must find those on arrival.</summary>
public sealed record TownDestination(string Id, string Name, string Kind, GridPosition[] Arrivals,
    string[] Activities, bool Public = true, bool Familiar = true)
{
    internal static IEnumerable<string> Validate(TownLayout layout)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var site in layout.Cottages)
        {
            if (site.RoomId == "__outdoors") yield return "The room ID '__outdoors' is reserved for outdoor objects.";
            ids.Add(site.RoomId);
        }
        foreach (var place in layout.Destinations ?? [])
        {
            if (place is null || string.IsNullOrWhiteSpace(place.Id) || string.IsNullOrWhiteSpace(place.Name) ||
                string.IsNullOrWhiteSpace(place.Kind))
            {
                yield return "Each destination needs an ID, display name and kind.";
                continue;
            }
            if (place.Id == OutdoorRules.RoomId || !ids.Add(place.Id)) yield return $"Duplicate destination ID '{place.Id}'. Choose a unique ID distinct from any building.";
            if (place.Arrivals is not { Length: > 0 and <= 32 })
                yield return $"Destination '{place.Id}' needs 1 to 32 arrival points.";
            else if (place.Arrivals.Any(p => p.X < 0 || p.Y < 0 || p.X >= layout.Ground[0].Length || p.Y >= layout.Ground.Length))
                yield return $"Destination '{place.Id}' has an arrival point outside the town.";
            if (place.Activities is not { Length: > 0 } || place.Activities.Any(a => a is not ("rest" or "sit" or "watch" or "read" or "walk")))
                yield return $"Destination '{place.Id}' needs activities from rest, sit, watch, read or walk.";
        }
    }

    private static bool IsPublicSite(CottageSite site) => site.Purpose is "public" or "church" or "restaurant" or "bar" or "supermarket";

    internal static IEnumerable<TownDestination> FromBuildings(TownLayout layout, IReadOnlyList<House> houses)
    {
        for (var i = 0; i < houses.Count; i++)
        {
            var site = layout.Cottages[i];
            if (!IsPublicSite(site)) continue;
            var house = houses[i];
            var name = string.IsNullOrWhiteSpace(site.DisplayName) ? site.RoomId.Replace('_', ' ') : site.DisplayName;
            yield return new(site.RoomId, name, site.Purpose!, [house.InsideDoor], ["rest", "sit", "read"]);
        }
    }
}
