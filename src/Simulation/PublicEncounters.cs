namespace ProjectEngawa.Simulation;

public sealed partial class Household
{
    // Only neighbours already close enough to speak can meet. No message or
    // destination choice reveals the location of someone across town.
    private void MeetAtPublicPlaces()
    {
        if (Map.Destinations.Count == 0) return;
        for (var i = 0; i < Residents.Count; i++)
        {
            var visitor = Residents[i];
            if (!visitor.CanExchangeGreeting) continue;
            for (var j = i + 1; j < Residents.Count; j++)
            {
                var neighbour = Residents[j];
                if (!neighbour.CanExchangeGreeting || !World.Beside(visitor.Actor, neighbour.Actor)) continue;
                if (!PublicMeeting(visitor, neighbour)) continue;
                visitor.ExchangeGreeting(neighbour);
                break;
            }
        }
    }

    private bool PublicMeeting(Resident a, Resident b)
    {
        static bool Near(GridPosition x, GridPosition y) => Math.Abs(x.X - y.X) + Math.Abs(x.Y - y.Y) <= 2;
        return Map.Destinations.Any(place => place.Public && place.Arrivals.Any(p =>
            Near(a.Actor.Body.Tile, p) && Near(b.Actor.Body.Tile, p)));
    }
}

public sealed partial class Resident
{
    public bool KnowsPlaces => knownDestinations.Count > 0;

    internal bool CanExchangeGreeting => (Available || Sitting) && !HandLinked && !Sleeping &&
        now >= 3 * Minute && (lastChat < 0 || now - lastChat >= 120 * Minute);

    internal void ExchangeGreeting(Resident other)
    {
        if (!Chat(other.Actor, $"Hello, {other.Name}!")) return;
        other.Say($"Good to see you, {Name}.", 4);
        other.Conversations++;
        other.lastChat = now;
    }
}
