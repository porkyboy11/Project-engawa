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
        Station Fixture(string id) => id == table.Definition.ObjectId ? table : id == sink.Definition.ObjectId ? sink
            : throw new InvalidDataException("Unknown fixture in resident plan.");
        Sighting Recall(Belief b) => new(b.Id, world.Items.FirstOrDefault(i => i.Id == b.Id)?.Definition
            ?? throw new InvalidDataException("Unknown memory."), Fixture(b.Fixture), b.Stored, b.Tick);
        if (s.Id != Actor.Id || s.Tick != elapsed || !Enum.IsDefined((Task)s.Action) ||
            !double.IsFinite(s.PreviousX) || !double.IsFinite(s.PreviousY) || s.Goal == null || s.Reason == null || s.Bubble == null ||
            s.Route.Any(p => !map.CanEnter(p)) || s.Destination == null && (Task)s.Action is Task.Inspect or Task.Take or Task.FetchBook or Task.PutAway)
            throw new InvalidDataException("Invalid resident plan.");
        Actor.Body.Restore(s.Body);
        Actor.Needs.Restore(s.Needs);
        PreviousX = s.PreviousX; PreviousY = s.PreviousY;
        now = s.Tick; task = (Task)s.Action;
        destination = s.Destination == null ? null : Fixture(s.Destination);
        foreach (var p in s.Route) route.Enqueue(p);
        foreach (var id in s.Checked) checkedPlaces.Add(Fixture(id));
        foreach (var sighting in Memory.Known) Memory.Forget(sighting.ItemId);
        foreach (var b in s.Memory) Memory.Remember(Recall(b));
        candidate = s.Candidate == null ? null : Recall(s.Candidate);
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
    private sealed record Save(int Version, string WorldDefinition, ClockSnapshot Clock, PhysicalSnapshot World,
        WalkerSnapshot Player, NeedsState PlayerNeeds, ResidentState Aki, ResidentState Mio, HandLink? Hands,
        Footprint[] Trail, int Walks, int Greetings, long NextWalk, string? BorrowedId, bool PlayerResting, bool WatchingTide, bool Reading, int ReadTicks);

    public string SaveJson() => JsonSerializer.Serialize(new Save(1, WorldContentJson.Write(content), Clock.Capture(),
        World.Capture(), Player.Body.Capture(), Player.Needs.Capture(), Aki.Capture(), Mio.Capture(), World.Link,
        trail.ToArray(), FamilyWalks, Greetings, nextWalk, BorrowedId, PlayerResting, WatchingTide, Reading, ReadTicks));

    // Build an independent session first. A truncated save or a moved house
    // must never partially replace a running world.
    public static Household Load(WorldContentDocument content, string json, double speed = 4)
    {
        try
        {
            var data = JsonSerializer.Deserialize<Save>(json);
            if (data == null || data.Version != 1 || data.WorldDefinition != WorldContentJson.Write(content))
                throw new InvalidDataException("This save needs its original town and furniture layout.");
            var h = new Household(content, speed);
            h.Clock.Restore(data.Clock);
            h.Elapsed = h.Clock.Ticks - Start;
            if (h.Elapsed < 0 || data.Clock.Ticks / SimulationClock.DefaultTicksPerGameMinute >= int.MaxValue ||
                data.Trail.Length > 66 || data.Trail.Any(p => p == null || !double.IsFinite(p.X + p.Y + p.Distance)))
                throw new InvalidDataException("Invalid timeline.");
            h.Player.Body.Restore(data.Player);
            h.Player.Needs.Restore(data.PlayerNeeds);
            h.Aki.Restore(data.Aki, h.Elapsed);
            h.Mio.Restore(data.Mio, h.Elapsed);
            Person[] people = [h.Player, h.Aki.Actor, h.Mio.Actor];
            h.World.Restore(data.World, people);
            if (data.Hands != null && data.Hands.Leader != h.Player.Id &&
                !(data.Hands.Leader == h.Aki.Actor.Id && data.Hands.Follower == h.Mio.Actor.Id))
                throw new InvalidDataException("Invalid walking companions.");
            h.World.RestoreLink(data.Hands, people);
            if (data.ReadTicks < 0 || data.Reading && !h.HasBook || data.WatchingTide && !h.AtShore() ||
                data.PlayerResting && (!h.AtBed() || h.Companion != null) ||
                data.Reading && (data.WatchingTide || data.PlayerResting) || data.WatchingTide && data.PlayerResting ||
                data.BorrowedId is not (null or "neighbour_cup"))
                throw new InvalidDataException("Invalid player activity.");
            foreach (var p in data.Trail) h.trail.Enqueue(p);
            h.FamilyWalks = data.Walks; h.Greetings = data.Greetings; h.nextWalk = data.NextWalk;
            h.BorrowedId = data.BorrowedId; h.PlayerResting = data.PlayerResting; h.WatchingTide = data.WatchingTide;
            h.Reading = data.Reading; h.ReadTicks = data.ReadTicks;
            return h;
        }
        catch (Exception e) when (e is JsonException or ArgumentException or NullReferenceException or InvalidOperationException)
        {
            throw new InvalidDataException("This save is incomplete or damaged.", e);
        }
    }
}
