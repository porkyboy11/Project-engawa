using System.Text.Json;

namespace ProjectEngawa.Simulation;

// Memories reference seed IDs, not live items: an eaten rice ball can still
// be remembered by someone who wasn't there, including across reloads.
public sealed record Belief(string Id, string Fixture, bool Stored, long Tick);
public sealed record ResidentState(string Id, WalkerSnapshot Body, NeedsState Needs, double PreviousX, double PreviousY,
    long Tick, int Action, string? Destination, GridPosition[] Route, string[] Checked, Belief[] Memory, Belief? Candidate,
    bool Water, bool Opened, GridPosition? YieldAt, int Detours, long NextAction, long DrinkRetry, long MealRetry,
    long BubbleUntil, string Bubble, string Goal, string Reason, string Failure, int Drinks, int Meals, int Surprises,
    int Checks, long PastimeUntil, long BedRetry, long NextBook, long LastChat, long LastShore, long LastGarden, int ReadingTicks,
    string Place, bool Sleeping, int Naps, int Chats, long StowRetry);

public sealed partial class Resident
{
    private static Belief Note(Sighting s) => new(s.ItemId, s.Station.Definition.ObjectId, s.Stored, s.SeenAt);
    public ResidentState Capture() => new(Actor.Id, Actor.Body.Capture(), Actor.Needs.Capture(), PreviousX, PreviousY,
        now, (int)task, destination?.Definition.ObjectId, route.ToArray(), checkedPlaces.Select(s => s.Definition.ObjectId).Order().ToArray(),
        Memory.Known.Select(Note).ToArray(), candidate == null ? null : Note(candidate), seekingWater, openedHere, yieldingAt,
        detours, nextAction, nextDrinkSearch, nextMealSearch, bubbleUntil, bubble, Goal, Reason, LastFailure, Drinks,
        Meals, Surprises, Inspections, pastimeUntil, bedRetry, nextBook, lastChat, lastShore, lastGarden, readingTicks, place, Sleeping,
        Naps, Conversations, nextStow);

    internal void Restore(ResidentState s, long elapsed)
    {
        if (s is null || s.Route is null || s.Checked is null || s.Memory is null || s.Body is null || s.Needs is null)
            throw new InvalidDataException("Invalid resident plan.");
        // Fixture ids in a resident plan are local to that resident's own home.
        // A plan can never name another household's table or cupboard, even when
        // both rooms use the same authored object id.
        Station Fixture(string id)
        {
            if (table.House.Room.Id != Profile.HomeRoomId || sink.House.Room.Id != Profile.HomeRoomId)
                throw new InvalidDataException("Resident fixture is outside its home.");
            return id == table.Definition.ObjectId ? table
                : id == sink.Definition.ObjectId ? sink
                : throw new InvalidDataException("Unknown fixture in resident plan.");
        }
        Sighting Recall(Belief b)
        {
            if (b is null || string.IsNullOrWhiteSpace(b.Id) || string.IsNullOrWhiteSpace(b.Fixture) || b.Tick < 0)
                throw new InvalidDataException("Unknown memory.");
            var definition = world.SeedDefinition(b.Id) ?? throw new InvalidDataException("Unknown memory.");
            return new(b.Id, definition, Fixture(b.Fixture), b.Stored, b.Tick);
        }
        if (s.Id != Actor.Id || s.Tick != elapsed || !Enum.IsDefined((Task)s.Action) ||
            !double.IsFinite(s.PreviousX) || !double.IsFinite(s.PreviousY) ||
            s.Goal == null || s.Reason == null || s.Bubble == null || s.Failure == null || s.Place == null ||
            s.Route.Any(p => !map.CanEnter(p)) ||
            s.Destination == null && (Task)s.Action is Task.Inspect or Task.Take or Task.FetchBook or Task.PutAway)
            throw new InvalidDataException("Invalid resident plan.");

        var nextDestination = s.Destination == null ? null : Fixture(s.Destination);
        var nextChecked = s.Checked.Select(Fixture).ToArray();
        var nextMemory = s.Memory.Select(Recall).ToArray();
        var nextCandidate = s.Candidate == null ? null : Recall(s.Candidate);

        Actor.Body.Restore(s.Body);
        Actor.Needs.Restore(s.Needs);
        PreviousX = s.PreviousX; PreviousY = s.PreviousY;
        now = s.Tick; task = (Task)s.Action;
        destination = nextDestination;
        route.Clear();
        foreach (var p in s.Route) route.Enqueue(p);
        checkedPlaces.Clear();
        foreach (var station in nextChecked) checkedPlaces.Add(station);
        foreach (var sighting in Memory.Known) Memory.Forget(sighting.ItemId);
        foreach (var sighting in nextMemory) Memory.Remember(sighting);
        candidate = nextCandidate;
        seekingWater = s.Water; openedHere = s.Opened; yieldingAt = s.YieldAt; detours = s.Detours;
        nextAction = s.NextAction; nextDrinkSearch = s.DrinkRetry; nextMealSearch = s.MealRetry;
        bubbleUntil = s.BubbleUntil; bubble = s.Bubble; Goal = s.Goal; Reason = s.Reason; LastFailure = s.Failure;
        Drinks = s.Drinks; Meals = s.Meals; Surprises = s.Surprises; Inspections = s.Checks;
        pastimeUntil = s.PastimeUntil; bedRetry = s.BedRetry; nextBook = s.NextBook; lastChat = s.LastChat;
        lastShore = s.LastShore; lastGarden = s.LastGarden; readingTicks = s.ReadingTicks; place = s.Place; Sleeping = s.Sleeping;
        Naps = s.Naps; Conversations = s.Chats; nextStow = s.StowRetry;
    }
}

public sealed partial class Household
{
    // Version 1 is the original 4.0 two-resident save. It is read-only compatibility;
    // new saves use version 2 with the complete resident roster.
    private sealed record SaveV1(int Version, string WorldDefinition, ClockSnapshot Clock, PhysicalSnapshot World,
        WalkerSnapshot Player, NeedsState PlayerNeeds, ResidentState Aki, ResidentState Mio, HandLink? Hands,
        Footprint[] Trail, int Walks, int Greetings, long NextWalk, string? BorrowedId, bool PlayerResting, bool WatchingTide, bool Reading, int ReadTicks);

    private sealed record SaveV2(int Version, string WorldDefinition, ClockSnapshot Clock, PhysicalSnapshot World,
        WalkerSnapshot Player, NeedsState PlayerNeeds, ResidentState[] Residents, HandLink? Hands,
        Footprint[] Trail, int Walks, int Greetings, long NextWalk, string? BorrowedId, bool PlayerResting, bool WatchingTide, bool Reading, int ReadTicks);

    public string SaveJson() => JsonSerializer.Serialize(new SaveV2(2, WorldContentJson.Write(content), Clock.Capture(),
        World.Capture(), Player.Body.Capture(), Player.Needs.Capture(), Residents.Select(r => r.Capture()).ToArray(), World.Link,
        trail.ToArray(), FamilyWalks, Greetings, nextWalk, BorrowedId, PlayerResting, WatchingTide, Reading, ReadTicks));

    // Build an independent session first. A truncated save, a moved house or an
    // incompatible world must never partially replace a running world.
    public static Household Load(WorldContentDocument content, string json, double speed = 4)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Version", out var versionValue) ||
                !versionValue.TryGetInt32(out var version))
                throw new InvalidDataException("This save is incomplete or damaged.");
            var definition = WorldContentJson.Write(content);
            return version switch
            {
                1 => LoadV1(content, definition, json, speed),
                2 => LoadV2(content, definition, json, speed),
                _ => throw new InvalidDataException($"Unsupported save version {version}.")
            };
        }
        catch (Exception e) when (e is JsonException or ArgumentException or NullReferenceException or InvalidOperationException)
        {
            throw new InvalidDataException("This save is incomplete or damaged.", e);
        }
    }

    private static Household LoadV1(WorldContentDocument content, string definition, string json, double speed)
    {
        var data = JsonSerializer.Deserialize<SaveV1>(json)
            ?? throw new InvalidDataException("This save is incomplete or damaged.");
        if (data.Version != 1 || data.WorldDefinition != definition)
            throw new InvalidDataException("This save needs its original town and furniture layout.");
        var h = new Household(content, speed);
        if (h.Residents.Count != 2)
            throw new InvalidDataException("This two-resident save cannot load a town with additional households.");
        if (data.Aki is null || data.Mio is null)
            throw new InvalidDataException("This save is missing Aki or Mio.");
        return Restore(h, data.Clock, data.World, data.Player, data.PlayerNeeds, [data.Aki, data.Mio], data.Hands,
            data.Trail, data.Walks, data.Greetings, data.NextWalk, data.BorrowedId, data.PlayerResting,
            data.WatchingTide, data.Reading, data.ReadTicks);
    }

    private static Household LoadV2(WorldContentDocument content, string definition, string json, double speed)
    {
        var data = JsonSerializer.Deserialize<SaveV2>(json)
            ?? throw new InvalidDataException("This save is incomplete or damaged.");
        if (data.Version != 2 || data.WorldDefinition != definition)
            throw new InvalidDataException("This save needs its original town and furniture layout.");
        var h = new Household(content, speed);
        if (data.Residents is null)
            throw new InvalidDataException("Invalid resident roster.");
        return Restore(h, data.Clock, data.World, data.Player, data.PlayerNeeds, data.Residents, data.Hands,
            data.Trail, data.Walks, data.Greetings, data.NextWalk, data.BorrowedId, data.PlayerResting,
            data.WatchingTide, data.Reading, data.ReadTicks);
    }

    private static Household Restore(Household h, ClockSnapshot clock, PhysicalSnapshot world, WalkerSnapshot player,
        NeedsState playerNeeds, ResidentState[] residents, HandLink? hands, Footprint[] trail, int walks, int greetings,
        long nextWalk, string? borrowedId, bool playerResting, bool watchingTide, bool reading, int readTicks)
    {
        if (clock is null || world is null || player is null || playerNeeds is null || trail is null || residents is null)
            throw new InvalidDataException("This save is incomplete or damaged.");
        if (residents.Length != h.Residents.Count)
            throw new InvalidDataException("Invalid resident roster.");
        var states = new Dictionary<string, ResidentState>(StringComparer.Ordinal);
        foreach (var state in residents)
        {
            if (state is null || string.IsNullOrWhiteSpace(state.Id) || !states.TryAdd(state.Id, state))
                throw new InvalidDataException("Invalid resident roster.");
        }
        foreach (var resident in h.Residents)
        {
            if (!states.ContainsKey(resident.Actor.Id))
                throw new InvalidDataException("Invalid resident roster.");
        }

        h.Clock.Restore(clock);
        h.Elapsed = h.Clock.Ticks - Start;
        if (h.Elapsed < 0 || clock.Ticks / SimulationClock.DefaultTicksPerGameMinute >= int.MaxValue ||
            trail.Length > 66 || trail.Any(p => p is null || !double.IsFinite(p.X + p.Y + p.Distance)))
            throw new InvalidDataException("Invalid timeline.");
        if (walks < 0 || greetings < 0 || nextWalk < 0 || readTicks < 0)
            throw new InvalidDataException("Invalid household state.");

        h.Player.Body.Restore(player);
        h.Player.Needs.Restore(playerNeeds);
        foreach (var resident in h.Residents) resident.Restore(states[resident.Actor.Id], h.Elapsed);
        Person[] people = [h.Player, .. h.Residents.Select(r => r.Actor)];
        h.World.Restore(world, people);
        if (hands != null)
        {
            var followerExists = h.Residents.Any(r => r.Actor.Id == hands.Follower);
            var allowed = followerExists && (hands.Leader == h.Player.Id ||
                hands.Leader == h.Aki.Actor.Id && hands.Follower == h.Mio.Actor.Id);
            if (!allowed) throw new InvalidDataException("Invalid walking companions.");
        }
        h.World.RestoreLink(hands, people);
        if (readTicks < 0 || reading && !h.HasBook || watchingTide && !h.AtShore() ||
            playerResting && (!h.AtBed() || h.Companion != null) ||
            reading && (watchingTide || playerResting) || watchingTide && playerResting ||
            borrowedId is not (null or "neighbour_cup"))
            throw new InvalidDataException("Invalid player activity.");
        foreach (var p in trail) h.trail.Enqueue(p);
        h.FamilyWalks = walks; h.Greetings = greetings; h.nextWalk = nextWalk;
        h.BorrowedId = borrowedId; h.PlayerResting = playerResting; h.WatchingTide = watchingTide;
        h.Reading = reading; h.ReadTicks = readTicks;
        return h;
    }
}
