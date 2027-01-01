namespace ProjectEngawa.Simulation;

/// <summary>One remembered visit to a public town destination.</summary>
public sealed record DestinationVisitRecord(string Id, long LastTick, int Count);

/// <summary>Serialized personal destination knowledge and the current visit intention.</summary>
public sealed record DestinationMemoryState(
    string[] Known,
    DestinationVisitRecord[] Visits,
    string? Target,
    string Activity,
    bool Arrived,
    int Retries,
    string[] Tried,
    StationSnapshot? SeatTarget,
    StationSnapshot[] RejectedSeats,
    long NextSearch);

internal sealed class ParsedDestinationState
{
    public HashSet<string> Known { get; init; } = new(StringComparer.Ordinal);
    public Dictionary<string, DestinationVisitRecord> Visits { get; init; } = new(StringComparer.Ordinal);
    public string? Target { get; init; }
    public TownDestination? TargetPlace { get; init; }
    public string Activity { get; init; } = "";
    public bool Arrived { get; init; }
    public int Retries { get; init; }
    public HashSet<string> Tried { get; init; } = new(StringComparer.Ordinal);
    public StationSnapshot? SeatTarget { get; init; }
    public HashSet<string> RejectedSeats { get; init; } = new(StringComparer.Ordinal);
    public long NextSearch { get; init; }
}

public sealed partial class Resident
{
    private const int MaxDestinationRetries = 4;
    private const int DestinationSeatRadius = 4;
    private const int DestinationDiscoveryRadius = 3;
    private readonly HashSet<string> knownDestinations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DestinationVisitRecord> destinationVisits = new(StringComparer.Ordinal);
    private readonly HashSet<string> attemptedDestinations = new(StringComparer.Ordinal);
    private readonly HashSet<string> rejectedDestinationSeats = new(StringComparer.Ordinal);
    private bool hasPublicDestinations;
    private string? visitDestinationId;
    private string visitActivity = "";
    private bool visitArrived;
    private int visitRetries;
    private StationSnapshot? visitSeatTarget;
    private long nextVisitSearch;

    public string DestinationReport
    {
        get
        {
            var place = visitDestinationId is null ? null : FindDestination(visitDestinationId);
            var target = place is { Public: true } ? place.Name : "none";
            var activity = visitDestinationId is null || string.IsNullOrEmpty(visitActivity) ? "none" : visitActivity;
            var recent = destinationVisits.Count == 0 ? "none" :
                string.Join(", ", destinationVisits.Values
                    .OrderByDescending(v => v.LastTick)
                    .ThenBy(v => v.Id, StringComparer.Ordinal)
                    .Take(4)
                    .Select(v => $"{FindDestination(v.Id)?.Name ?? v.Id} ×{v.Count} ({(now - v.LastTick) / Minute} min ago)"));
            var known = map.Destinations
                .Where(d => d.Public && knownDestinations.Contains(d.Id))
                .OrderBy(d => d.Id, StringComparer.Ordinal)
                .Select(d => d.Name);
            return $"Destination: {target} | Activity: {activity} | Reason: {Reason} | Alternative: {DestinationAlternative()} | Recent visits: {recent} | Known: {string.Join(", ", known)}";
        }
    }

    private void InitializeDestinations()
    {
        knownDestinations.Clear();
        destinationVisits.Clear();
        hasPublicDestinations = false;
        foreach (var place in map.Destinations)
        {
            if (!place.Public) continue;
            hasPublicDestinations = true;
            if (place.Familiar) knownDestinations.Add(place.Id);
        }
    }

    private TownDestination? FindDestination(string id)
    {
        foreach (var place in map.Destinations)
            if (string.Equals(place.Id, id, StringComparison.Ordinal)) return place;
        return null;
    }

    // A private place is never advertised. An unfamiliar public place becomes
    // personal knowledge only when this resident actually walks near its arrival.
    private void DiscoverDestinations()
    {
        if (!hasPublicDestinations) return;
        var tile = Actor.Body.Tile;
        foreach (var place in map.Destinations)
        {
            if (!place.Public || knownDestinations.Contains(place.Id)) continue;
            foreach (var arrival in place.Arrivals ?? [])
            {
                if (Math.Abs(arrival.X - tile.X) + Math.Abs(arrival.Y - tile.Y) <= DestinationDiscoveryRadius)
                {
                    knownDestinations.Add(place.Id);
                    break;
                }
            }
        }
    }

    private double ScoreDestination(TownDestination place)
    {
        var tile = Actor.Body.Tile;
        var arrivals = place.Arrivals ?? [];
        var distance = arrivals.Length == 0 ? 1000 :
            arrivals.Min(a => Math.Abs(a.X - tile.X) + Math.Abs(a.Y - tile.Y));
        var activities = place.Activities ?? [];
        bool Has(string activity) => activities.Contains(activity, StringComparer.Ordinal);
        var affinity = place.Kind switch
        {
            "shore" => Preferences.Sea,
            "garden" or "park" or "woodland" => Preferences.Garden,
            "viewpoint" => Math.Max(Preferences.Sea, Preferences.Garden) * .8 + 8,
            "public" or "supermarket" or "church" or "restaurant" or "bar" => 40,
            _ => (Preferences.Sea + Preferences.Garden) / 2.0
        };
        if (HasBook && Has("read")) affinity += 18 + Preferences.Reading * .15;
        else if (Preferences.Reading > 0 && Has("read")) affinity += Preferences.Reading * .12;
        if (Actor.Needs.Fatigue >= 50)
        {
            if (Has("rest")) affinity += (Actor.Needs.Fatigue - 50) * .5;
            else if (Has("sit")) affinity += (Actor.Needs.Fatigue - 50) * .35;
        }
        if (Actor.Needs.Boredom >= 50 && (Has("walk") || Has("watch")))
            affinity += (Actor.Needs.Boredom - 50) * .15;
        var lastVisit = destinationVisits.TryGetValue(place.Id, out var visit) ? visit.LastTick : -240 * Minute;
        var familiar = Math.Clamp(1 - (now - lastVisit) / (double)(90 * Minute), 0, 1);
        return affinity - Preferences.Novelty * familiar - .4 * distance;
    }

    private IReadOnlyList<TownDestination> RankedDestinations()
    {
        var candidates = new List<TownDestination>();
        foreach (var place in map.Destinations)
            if (place.Public && knownDestinations.Contains(place.Id)) candidates.Add(place);
        return candidates
            .OrderByDescending(ScoreDestination)
            .ThenBy(p => p.Id, StringComparer.Ordinal)
            .ToArray();
    }

    private string ChooseActivity(TownDestination place)
    {
        var activities = place.Activities ?? [];
        bool Has(string activity) => activities.Contains(activity, StringComparer.Ordinal);
        if (HasBook && Has("read")) return "read";
        if (Actor.Needs.Fatigue >= 55)
        {
            if (Has("rest")) return "rest";
            if (Has("sit")) return "sit";
        }
        if (Actor.Needs.Boredom >= 65 && Has("walk")) return "walk";
        var preferred = place.Kind switch
        {
            "shore" => new[] { "watch", "walk", "sit", "rest" },
            "garden" or "park" or "woodland" => new[] { "walk", "sit", "rest", "watch" },
            "viewpoint" => new[] { "watch", "walk", "sit", "rest" },
            "public" or "supermarket" or "church" or "restaurant" or "bar" => new[] { "sit", "rest", "watch", "walk" },
            _ => Preferences.Sea >= Preferences.Garden
                ? new[] { "watch", "walk", "sit", "rest" }
                : new[] { "walk", "sit", "rest", "watch" }
        };
        foreach (var activity in preferred)
            if (Has(activity)) return activity;
        return activities.FirstOrDefault(a => HasBook || a != "read") ?? activities.FirstOrDefault() ?? "rest";
    }

    private string? ChooseStandingActivity(TownDestination place)
    {
        var activities = place.Activities ?? [];
        bool Has(string activity) => activities.Contains(activity, StringComparer.Ordinal);
        if (HasBook && Has("read")) return "read";
        if (Actor.Needs.Boredom >= 50 && Has("walk")) return "walk";
        if (Has("watch")) return "watch";
        if (Has("walk")) return "walk";
        if (Has("rest")) return "rest";
        return null;
    }

    private string DestinationAlternative()
    {
        if (visitDestinationId is not null)
        {
            if (visitRetries > 1) return "Try another familiar place or head home";
            var next = RankedDestinations().FirstOrDefault(p => p.Id != visitDestinationId);
            return next is null ? "Return home" : next.Name;
        }
        var best = RankedDestinations().FirstOrDefault();
        return best is null ? "Home routine" : best.Name;
    }

    private bool TryStartDestinationVisit()
    {
        if (!hasPublicDestinations || now < nextVisitSearch || visitDestinationId is not null) return false;
        attemptedDestinations.Clear();
        rejectedDestinationSeats.Clear();
        visitRetries = 0;
        visitSeatTarget = null;
        if (TryChooseAndTravelToDestination()) return true;
        var attempted = attemptedDestinations.Count > 0;
        ClearDestinationIntent();
        if (attempted)
        {
            nextVisitSearch = now + 15 * Minute;
            LastFailure = "No destination was reachable.";
        }
        return false;
    }

    private bool TryChooseAndTravelToDestination()
    {
        foreach (var place in RankedDestinations())
        {
            if (visitRetries >= MaxDestinationRetries) break;
            if (!HasBook && place.Activities.All(a => a == "read")) continue;
            if (!attemptedDestinations.Add(place.Id)) continue;
            SetDestinationIntentFields(place, ChooseActivity(place));
            if (TryTravelToArrival(place))
            {
                Wait(Task.Visit, Second / 2);
                return true;
            }
        }
        return false;
    }

    private bool TryTravelToArrival(TownDestination place)
    {
        var start = Actor.Body.Tile;
        var arrivals = (place.Arrivals ?? [])
            .OrderBy(a => Math.Abs(a.X - start.X) + Math.Abs(a.Y - start.Y))
            .ThenBy(a => a.Y)
            .ThenBy(a => a.X)
            .ToArray();
        foreach (var arrival in arrivals)
        {
            if (visitRetries >= MaxDestinationRetries) break;
            visitRetries++;
            if (!map.CanEnter(arrival)) continue;
            if (TravelTo(arrival)) return true;
        }
        return false;
    }

    private void SetDestinationIntentFields(TownDestination place, string activity)
    {
        LeaveSeat();
        destination = null;
        visitDestinationId = place.Id;
        visitActivity = activity;
        visitArrived = false;
        visitSeatTarget = null;
        rejectedDestinationSeats.Clear();
        pastimeUntil = 0;
        this.place = place.Name;
        Goal = activity switch
        {
            "read" => "Find a reading spot",
            "watch" => $"Watch {place.Name}",
            "walk" => $"Walk around {place.Name}",
            "sit" => "Take a seat",
            "rest" => "Take a break",
            _ => $"Visit {place.Name}"
        };
        Reason = activity switch
        {
            "read" => $"{place.Name} looks like a quiet place to read.",
            "watch" => $"I'd like to watch what happens at {place.Name}.",
            "walk" => $"A little walk around {place.Name}.",
            "sit" => $"A seat at {place.Name} sounds nice.",
            "rest" => $"A breather at {place.Name} would do me good.",
            _ => $"Visiting {place.Name}."
        };
    }

    private void ClearDestinationIntent()
    {
        visitDestinationId = null;
        visitActivity = "";
        visitArrived = false;
        visitRetries = 0;
        visitSeatTarget = null;
        rejectedDestinationSeats.Clear();
        attemptedDestinations.Clear();
        pastimeUntil = 0;
    }

    private bool VisitNeedsAttention =>
        Actor.Needs.Fatigue >= (IsChild ? 76 : 84) && bedSpot.HasValue && now >= bedRetry ||
        Actor.Needs.Thirsty && now >= nextDrinkSearch || Actor.Needs.Hungry && now >= nextMealSearch;

    private void AbortVisit(string reason)
    {
        LeaveSeat();
        var attempted = attemptedDestinations.Count > 0;
        ClearDestinationIntent();
        if (attempted) nextVisitSearch = now + 15 * Minute;
        LastFailure = Reason = reason;
        Wait(Task.Rest);
    }

    private void HandleVisitRouteBlocked(string reason)
    {
        LastFailure = reason;
        Reason = reason;
        visitRetries = Math.Min(MaxDestinationRetries, visitRetries + 1);
        if (visitRetries < MaxDestinationRetries && TryChooseAndTravelToDestination()) return;
        AbortVisit(reason);
    }

    private static string SeatKey(Seat seat) => seat.RoomId + "\u0000" + seat.ObjectId;
    private static string SeatKey(StationSnapshot snapshot) => snapshot.RoomId + "\u0000" + snapshot.ObjectId;
    private static int Distance(GridPosition a, GridPosition b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private bool SeatWithinDestination(Seat seat, TownDestination place)
    {
        if (seat.RoomId == place.Id && map.Houses.Any(h => h.Room.Id == place.Id)) return true;
        if (seat.RoomId != "__outdoors") return false;
        return (place.Arrivals ?? []).Any(a => Distance(a, seat.InteractionTile) <= DestinationSeatRadius);
    }

    private IEnumerable<Seat> DestinationSeats(TownDestination place)
    {
        // Two arrival points can be on opposite banks. Reaching one doesn't
        // reveal the state of seats on the other, or in a nearby building.
        var room = map.Houses.FirstOrDefault(h => h.Contains(Actor.Body.Tile));
        if (room != null && room.Room.Id != place.Id) yield break;
        foreach (var seat in SeatRegistry.InRoom(room?.Room.Id ?? OutdoorRules.RoomId))
            if ((room != null || Distance(Actor.Body.Tile, seat.InteractionTile) <= DestinationSeatRadius) && SeatWithinDestination(seat, place))
                yield return seat;
    }

    private Seat? ResolveSeat(StationSnapshot snapshot) => SeatRegistry.Find(snapshot.RoomId, snapshot.ObjectId);

    private void HandleVisitSeatUnavailable()
    {
        LastFailure = "That seat was taken.";
        Reason = LastFailure;
        visitRetries = Math.Min(MaxDestinationRetries, visitRetries + 1);
        if (visitRetries < MaxDestinationRetries && TryChooseAndTravelToDestination()) return;
        AbortVisit("No free seat or alternative.");
    }

    private void ApproachVisit(TownDestination place)
    {
        if (visitActivity == "read" && !HasBook)
        {
            var alternative = ChooseStandingActivity(place);
            if (alternative is null) { HandleVisitSeatUnavailable(); return; }
            visitActivity = alternative;
        }
        if (visitActivity != "walk" && TryApproachDestinationSeat(place, visitActivity)) return;
        if (visitActivity == "sit")
        {
            var alternative = ChooseStandingActivity(place);
            if (alternative is null) { HandleVisitSeatUnavailable(); return; }
            visitActivity = alternative;
        }
        BeginVisitAtDestination(place, visitActivity, seated: false);
    }

    private void ContinueVisitApproach(TownDestination place)
    {
        if (visitActivity != "walk" && TryApproachDestinationSeat(place, visitActivity)) return;
        if (visitActivity == "sit")
        {
            var alternative = ChooseStandingActivity(place);
            if (alternative is null) { HandleVisitSeatUnavailable(); return; }
            visitActivity = alternative;
        }
        BeginVisitAtDestination(place, visitActivity, seated: false);
    }

    private bool TileOccupiedByOther(GridPosition tile)
    {
        if (player is not null && player.Id != Actor.Id && player.Body.Tile == tile) return true;
        foreach (var other in residents)
            if (!ReferenceEquals(other, this) && other.Actor.Body.Tile == tile) return true;
        return false;
    }

    private bool TryApproachDestinationSeat(TownDestination place, string activity)
    {
        var candidates = DestinationSeats(place)
            .Where(s => !rejectedDestinationSeats.Contains(SeatKey(s)))
            .OrderBy(s => Distance(Actor.Body.Tile, s.InteractionTile))
            .ThenBy(s => s.RoomId, StringComparer.Ordinal)
            .ThenBy(s => s.ObjectId, StringComparer.Ordinal)
            .Take(MaxDestinationRetries)
            .ToArray();
        foreach (var seat in candidates)
        {
            if (seat.InteractionTile == Actor.Body.Tile)
            {
                if (SeatRegistry.TryClaim(seat, Actor.Id))
                {
                    residentSeat = seat;
                    seatAttempts = 0;
                    visitSeatTarget = null;
                    BeginVisitAtDestination(place, activity, seated: true);
                    return true;
                }
                rejectedDestinationSeats.Add(SeatKey(seat));
                continue;
            }
            // This is a local observation at the destination, not a map-wide
            // occupancy lookup: someone is already standing on that seat port.
            if (!map.CanEnter(seat.InteractionTile) ||
                (Distance(Actor.Body.Tile, seat.InteractionTile) <= DestinationSeatRadius && TileOccupiedByOther(seat.InteractionTile)))
            {
                rejectedDestinationSeats.Add(SeatKey(seat));
                continue;
            }
            if (TravelTo(seat.InteractionTile))
            {
                visitSeatTarget = new StationSnapshot(seat.RoomId, seat.ObjectId);
                Wait(Task.Visit, Second / 2);
                return true;
            }
            rejectedDestinationSeats.Add(SeatKey(seat));
        }
        return false;
    }

    private void BeginVisitAtDestination(TownDestination place, string activity, bool seated)
    {
        visitArrived = true;
        visitSeatTarget = null;
        visitActivity = activity;
        pastimeUntil = now < 60 * Minute ? 60 * Minute : now + Preferences.VisitMinutes * Minute;
        destinationVisits[place.Id] = destinationVisits.TryGetValue(place.Id, out var old)
            ? old with { LastTick = now, Count = old.Count + 1 }
            : new DestinationVisitRecord(place.Id, now, 1);
        Goal = activity switch
        {
            "read" => "Read the tide almanac",
            "watch" => $"Watch {place.Name}",
            "walk" => $"Walk around {place.Name}",
            "sit" => IsChild ? "Sit for a bit" : "Take a seat",
            "rest" => "Take a break",
            _ => $"Visit {place.Name}"
        };
        Reason = activity switch
        {
            "read" => $"{place.Name} is a quiet place to read.",
            "watch" => $"Watching the goings-on at {place.Name}.",
            "walk" => $"A little stroll around {place.Name}.",
            "sit" => seated ? $"Found a seat at {place.Name}." : $"Resting at {place.Name}.",
            "rest" => $"Taking a breather at {place.Name}.",
            _ => $"Visiting {place.Name}."
        };
        if (activity == "read" && HasBook) Say($"Page {Page}…", 4);
        Wait(Task.Visit, 1);
    }

    private void VisitStep()
    {
        var place = visitDestinationId is null ? null : FindDestination(visitDestinationId);
        if (place is null || !place.Public || !knownDestinations.Contains(place.Id))
        {
            AbortVisit("The plan slipped away.");
            return;
        }
        if (HandLinked)
        {
            LeaveSeat();
            ClearDestinationIntent();
            Decide();
            return;
        }
        if (VisitNeedsAttention)
        {
            LeaveSeat();
            ClearDestinationIntent();
            Decide();
            return;
        }
        if (!visitArrived)
        {
            if (visitSeatTarget is not null)
            {
                var target = visitSeatTarget;
                visitSeatTarget = null;
                var seat = ResolveSeat(target);
                if (seat is not null && Actor.Body.Tile == seat.InteractionTile && SeatRegistry.TryClaim(seat, Actor.Id))
                {
                    residentSeat = seat;
                    seatAttempts = 0;
                    BeginVisitAtDestination(place, visitActivity, seated: true);
                    return;
                }
                if (seat is not null) rejectedDestinationSeats.Add(SeatKey(seat));
                ContinueVisitApproach(place);
                return;
            }
            ApproachVisit(place);
            return;
        }
        if (residentSeat is { } current && (Actor.Body.Tile != current.InteractionTile || !SeatRegistry.OwnedBy(current, Actor.Id)))
        {
            LeaveSeat();
            if (visitActivity == "sit")
            {
                var alternative = ChooseStandingActivity(place);
                if (alternative is null) { AbortVisit("The seat was lost."); return; }
                visitActivity = alternative;
            }
        }
        if (now >= pastimeUntil)
        {
            var hadBook = HasBook;
            LeaveSeat();
            ClearDestinationIntent();
            if (hadBook) { ReturnBook(); return; }
            Wait(Task.Rest);
            return;
        }
        // An authored walking route follows the arrival points in order. Keep
        // detours local and pause between legs so needs can interrupt a stroll.
        if (visitActivity == "walk" && place.Arrivals.Length > 1 &&
            (now - destinationVisits[place.Id].LastTick) % (5 * Minute) == 0)
        {
            var index = Array.IndexOf(place.Arrivals, Actor.Body.Tile);
            var next = place.Arrivals[(index + 1) % place.Arrivals.Length];
            if (Distance(Actor.Body.Tile, next) <= 16 && map.Connected(Actor.Body.Tile, next))
                TravelTo(next);
        }
        Actor.Needs.Enjoy(1);
        if (visitActivity == "read" && HasBook) readingTicks++;
        Wait(Task.Visit, 1);
    }

    private DestinationMemoryState? CaptureDestinationState()
    {
        if (knownDestinations.Count == 0 && destinationVisits.Count == 0 && visitDestinationId is null &&
            visitRetries == 0 && attemptedDestinations.Count == 0 && visitSeatTarget is null &&
            rejectedDestinationSeats.Count == 0 && nextVisitSearch == 0)
            return null;
        var rejected = rejectedDestinationSeats.Order(StringComparer.Ordinal)
            .Select(key =>
            {
                var parts = key.Split('\u0000', 2);
                return new StationSnapshot(parts[0], parts.Length > 1 ? parts[1] : "");
            })
            .ToArray();
        return new DestinationMemoryState(
            knownDestinations.Order(StringComparer.Ordinal).ToArray(),
            destinationVisits.Values.OrderBy(v => v.Id, StringComparer.Ordinal).ToArray(),
            visitDestinationId,
            visitActivity,
            visitArrived,
            visitRetries,
            attemptedDestinations.Order(StringComparer.Ordinal).ToArray(),
            visitSeatTarget,
            rejected,
            nextVisitSearch);
    }

    private ParsedDestinationState ParseDestinationState(DestinationMemoryState? state, long elapsed, Task action)
    {
        if (state is null)
        {
            if (action == Task.Visit) throw new InvalidDataException("Invalid destination visit.");
            var initial = new HashSet<string>(StringComparer.Ordinal);
            if (hasPublicDestinations)
                foreach (var place in map.Destinations)
                    if (place.Public && place.Familiar) initial.Add(place.Id);
            return new ParsedDestinationState { Known = initial };
        }
        if (state.Known is null || state.Visits is null || state.Tried is null || state.RejectedSeats is null ||
            state.Activity is null || state.NextSearch < 0 || state.Retries < 0 || state.Retries > MaxDestinationRetries)
            throw new InvalidDataException("Invalid destination knowledge.");
        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in state.Known)
        {
            if (string.IsNullOrWhiteSpace(id) || !known.Add(id))
                throw new InvalidDataException("Invalid destination knowledge.");
            var place = FindDestination(id);
            if (place is null || !place.Public)
                throw new InvalidDataException("Invalid destination knowledge.");
        }
        var visits = new Dictionary<string, DestinationVisitRecord>(StringComparer.Ordinal);
        foreach (var visit in state.Visits)
        {
            if (visit is null || string.IsNullOrWhiteSpace(visit.Id) || !known.Contains(visit.Id) ||
                visits.ContainsKey(visit.Id) || visit.LastTick < 0 || visit.LastTick > elapsed || visit.Count <= 0)
                throw new InvalidDataException("Invalid destination visit.");
            visits.Add(visit.Id, visit);
        }
        var tried = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in state.Tried)
        {
            if (string.IsNullOrWhiteSpace(id) || !tried.Add(id) || !known.Contains(id) ||
                FindDestination(id) is not { Public: true })
                throw new InvalidDataException("Invalid destination visit.");
        }
        TownDestination? target = null;
        if (state.Target is not null)
        {
            if (string.IsNullOrWhiteSpace(state.Target) || !known.Contains(state.Target))
                throw new InvalidDataException("Invalid destination visit.");
            target = FindDestination(state.Target);
            if (target is null || !target.Public || (state.Arrived && !visits.ContainsKey(state.Target)) ||
                !(target.Activities ?? []).Contains(state.Activity, StringComparer.Ordinal))
                throw new InvalidDataException("Invalid destination visit.");
        }
        else if (state.Activity.Length != 0 || state.Arrived || state.Retries != 0 || state.Tried.Length != 0 ||
            state.SeatTarget is not null || state.RejectedSeats.Length != 0)
        {
            throw new InvalidDataException("Invalid destination visit.");
        }
        if ((action == Task.Visit) != (state.Target is not null))
            throw new InvalidDataException("Invalid destination visit.");
        var rejected = new HashSet<string>(StringComparer.Ordinal);
        foreach (var snapshot in state.RejectedSeats)
        {
            if (snapshot is null || string.IsNullOrWhiteSpace(snapshot.RoomId) || string.IsNullOrWhiteSpace(snapshot.ObjectId))
                throw new InvalidDataException("Invalid destination seat.");
            var seat = SeatRegistry.Find(snapshot.RoomId, snapshot.ObjectId);
            if (seat is null || target is null || !SeatWithinDestination(seat, target) || !rejected.Add(SeatKey(seat)))
                throw new InvalidDataException("Invalid destination seat.");
        }
        if (state.SeatTarget is not null)
        {
            if (target is null || state.Arrived || string.IsNullOrWhiteSpace(state.SeatTarget.RoomId) ||
                string.IsNullOrWhiteSpace(state.SeatTarget.ObjectId))
                throw new InvalidDataException("Invalid destination seat.");
            var seat = SeatRegistry.Find(state.SeatTarget.RoomId, state.SeatTarget.ObjectId);
            if (seat is null || !SeatWithinDestination(seat, target) || rejected.Contains(SeatKey(seat)))
                throw new InvalidDataException("Invalid destination seat.");
        }
        return new ParsedDestinationState
        {
            Known = known,
            Visits = visits,
            Target = state.Target,
            TargetPlace = target,
            Activity = state.Activity,
            Arrived = state.Arrived,
            Retries = state.Retries,
            Tried = tried,
            SeatTarget = state.SeatTarget,
            RejectedSeats = rejected,
            NextSearch = state.NextSearch
        };
    }

    private void ApplyDestinationState(ParsedDestinationState state)
    {
        knownDestinations.Clear();
        foreach (var id in state.Known) knownDestinations.Add(id);
        destinationVisits.Clear();
        foreach (var pair in state.Visits) destinationVisits.Add(pair.Key, pair.Value);
        visitDestinationId = state.Target;
        visitActivity = state.Activity;
        visitArrived = state.Arrived;
        visitRetries = state.Retries;
        attemptedDestinations.Clear();
        foreach (var id in state.Tried) attemptedDestinations.Add(id);
        rejectedDestinationSeats.Clear();
        foreach (var key in state.RejectedSeats) rejectedDestinationSeats.Add(key);
        visitSeatTarget = state.SeatTarget;
        nextVisitSearch = state.NextSearch;
    }
}
