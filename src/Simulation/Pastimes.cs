namespace ProjectEngawa.Simulation;

/// <summary>Preferences belong to a person, not a place. Familiarity keeps a
/// favourite spot attractive; a recent visit costs it some novelty.</summary>
public sealed record LeisureProfile(int Sea, int Garden, int Novelty, int Reading, int VisitMinutes);

public sealed partial class Resident
{
    private static readonly LeisureProfile TideReader = new(90, 45, 65, 85, 45);
    private static readonly LeisureProfile ShellCollector = new(70, 65, 50, 0, 28);
    public LeisureProfile Preferences => IsChild ? ShellCollector : TideReader;
    private readonly GridPosition shore, garden;
    private readonly GridPosition? bedSpot;
    private long pastimeUntil = 60 * Minute, bedRetry, nextBook = 60 * Minute, lastChat = -60 * Minute;
    private int readingTicks;
    private long lastShore, lastGarden = -120 * Minute;
    private string place = "beach";
    internal Resident? Peer { get; set; }
    public bool IsChild { get; }
    public string Name => IsChild ? "Mio" : "Aki";
    public bool Sleeping { get; private set; }
    public int Naps { get; private set; }
    public int Conversations { get; private set; }
    public int Page => readingTicks / (3 * Minute) + 1;
    public bool Reading => task == Task.Rest && now < pastimeUntil && Goal == "Read the tide almanac" && world.Link?.Follower != Actor.Id;
    public bool Available => task == Task.Rest && !Sleeping && route.Count == 0;
    public string Interest => IsChild ? "Shells & wildflowers" : "Reading by the sea";
    public GridPosition? SleepingPlace => Sleeping ? table.House.World(table.House.Room.Objects.OfType<InteractiveObjectDefinition>()
        .First(f => f.Id == (IsChild ? "futon" : "bed")).Position) : null;
    private bool HasBook => world.InHand(Actor, Hand.Left)?.Definition.Id == "book";
    private bool MayUse(PhysicalItem item) => item.Owner is null or "neighbour" or "mio";

    private static GridPosition NearbyShore(CoastalMap map)
    {
        foreach (var dx in new[] { 1, -1 })
        {
            var p = new GridPosition(map.Beach.X + dx, map.Beach.Y);
            if (map.CanEnter(p)) return p;
        }
        foreach (var dy in new[] { -1, 1 })
        {
            var p = new GridPosition(map.Beach.X, map.Beach.Y + dy);
            if (map.CanEnter(p)) return p;
        }
        throw new InvalidDataException("Leave space next to Aki's shore for Mio.");
    }

    private void Go(GridPosition target, Task arrival, string where, string goal, string why)
    {
        destination = null;
        place = where;
        Goal = goal;
        Reason = why;
        if (TravelTo(target)) Wait(arrival);
        else
        {
            LastFailure = "Path blocked.";
            Goal = "Take a break";
            pastimeUntil = now + 10 * Minute;
            Wait(Task.Rest);
        }
    }

    private void Sleep()
    {
        if (Actor.Body.Tile == bedSpot)
        {
            Sleeping = true;
            // Anchor mornings so that a shorter child day doesn't drift through
            // the night over several days. A late bedtime still costs rest time.
            const long day = 1440 * Minute;
            bedRetry = (now / day + 1) * day;
            Naps++;
            Goal = "Sleeping";
            Reason = IsChild ? "Curled up on the futon." : "Asleep in my own bed.";
            Say("Zzz…", 5);
        }
        pastimeUntil = 0;
        Wait(Task.Rest);
    }

    private void FreeTime()
    {
        if (now < pastimeUntil)
        {
            Actor.Needs.Enjoy(1);
            if (Reading && HasBook) readingTicks++;
            return;
        }
        if (HasBook) { ReturnBook(); return; }
        if (Preferences.Reading > 0 && now >= nextBook && world.HandFree(Actor, Hand.Left))
        {
            nextBook = now + 240 * Minute;
            var remembered = Memory.Known.FirstOrDefault(s => s.Definition.Id == "book");
            var at = remembered?.Station ?? table;
            Go(at.House.World(at.Furniture.InteractionPoint), Task.FetchBook, "the almanac", "Find my book",
                remembered == null ? "Try the table again." : $"Pick up where I left off: page {Page}.");
            destination = at;
            return;
        }
        var familyTime = Actor.Needs.Loneliness > 42 && Peer != null;
        // The front step is a familiar meeting place. Never read a distant person's location.
        double Score(GridPosition p, int affinity, long lastVisit)
        {
            var distance = Math.Abs(Actor.Body.Tile.X - p.X) + Math.Abs(Actor.Body.Tile.Y - p.Y);
            var familiar = Math.Clamp(1 - (now - lastVisit) / (double)(90 * Minute), 0, 1);
            return affinity - Preferences.Novelty * familiar - .4 * distance;
        }
        var outside = !familyTime && Score(shore, Preferences.Sea, lastShore) > Score(garden, Preferences.Garden, lastGarden);
        var spot = outside ? shore : garden;
        if (!outside && IsChild)
        {
            var beside = new GridPosition(garden.X + 1, garden.Y);
            if (map.CanEnter(beside)) spot = beside;
        }
        Go(spot, Task.Settle, outside ? "beach" : "garden", outside ? IsChild ? "Look for shells" : "Watch the tide"
            : familyTime ? "Wait for family" : IsChild ? "Count the flowers" : "Rest on the veranda",
            familyTime ? "Maybe we'll meet at home." : outside ? "I've missed the sound of the waves." : "Time for a change of scenery.");
    }

    private void Settle()
    {
        pastimeUntil = now < 60 * Minute ? 60 * Minute : now + Preferences.VisitMinutes * Minute;
        if (Actor.Body.Tile == shore) lastShore = pastimeUntil;
        else lastGarden = pastimeUntil;
        if (HasBook)
        {
            Goal = "Read the tide almanac";
            Reason = Actor.Body.Tile == shore ? "A book and the sea. My favourite combination." : "One chapter before bed.";
            Say($"Page {Page}…", 4);
        }
        Wait(Task.Rest, 1);
    }

    private void FetchBook()
    {
        var at = destination!;
        if (at == sink && !OpenCupboard()) { Rest(); return; }
        Memory.Inspect(world, Actor, at, at == sink, now);
        var book = Memory.Known.FirstOrDefault(s => s.Station == at && s.Definition.Id == "book");
        if (book != null && Act(new(Verb.Take, Hand.Left, book.ItemId, at)))
        {
            Memory.Forget(book.ItemId);
            CloseCupboard();
            var seaside = Preferences.Sea >= Preferences.Garden && Actor.Needs.Fatigue < 75;
            Go(seaside ? shore : garden, Task.Settle, seaside ? "beach" : "garden", "Find a reading spot",
                seaside ? "The shore is my favourite reading spot." : "I'd rather stay near my bed.");
            return;
        }
        CloseCupboard();
        LastFailure = "No book here.";
        Say("Where did I put it?");
        Rest();
    }

    private void ReturnBook()
    {
        if (now < nextStow)
        {
            Wait(Task.Rest, 5 * Second);
            return;
        }
        nextStow = now + 10 * Minute;
        Goal = "Put the book away";
        Travel(table, Task.PutAway);
    }

    internal bool Chat(Person other, string line)
    {
        if (Sleeping || !world.Beside(Actor, other)) return false;
        Conversations++;
        Actor.Needs.Chat();
        other.Needs.Chat();
        lastChat = now;
        Say(line, 4);
        return true;
    }

    internal void Socialise(Resident child)
    {
        if (!Available || !child.Available || now - lastChat < 120 * Minute || now - child.lastChat < 120 * Minute ||
            !world.Beside(Actor, child.Actor)) return;
        if (now < 3 * Minute) return;
        var (question, reply) = Reading ? ("Want to see the tide chart?", "Show me, Dad!") :
            Actor.Body.Tile == shore ? ("Found any shells, Mio?", "A pink one!") :
            ("How many flowers today?", "I lost count at twelve!");
        Chat(child.Actor, question);
        child.Say(reply, 4);
        child.Conversations++;
        child.lastChat = now;
    }

    internal bool WalkHome(Resident child)
    {
        if (!Available || !child.Available || Actor.Body.Tile != shore || child.Actor.Body.Tile != child.shore ||
            HasBook || !world.Join(Actor, child.Actor).Success) return false;
        var inside = table.House.World(new(3, 5));
        Go(inside, Task.Outing, "home", "Walk Mio home", "Through the gate together.");
        child.Goal = "Walk with Dad";
        child.Reason = "Holding hands on the way home.";
        Say("Home together?", 3);
        if (task != Task.Outing) FinishWalk();
        return true;
    }

    internal void FinishWalk()
    {
        world.Release(Actor);
        route.Clear();
        pastimeUntil = 0;
        Wait(Task.Rest);
        if (Peer != null && !IsChild) Peer.pastimeUntil = 0;
    }

    internal void EndVisit()
    {
        pastimeUntil = 0;
        Say("See you soon!");
        Wait(Task.Rest, 1);
    }

}
