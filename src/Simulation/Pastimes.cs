namespace ProjectEngawa.Simulation;

/// <summary>Preferences belong to a person, not a place. Familiarity keeps a
/// favourite spot attractive; a recent visit costs it some novelty.</summary>
public sealed record LeisureProfile(int Sea, int Garden, int Novelty, int Reading, int VisitMinutes);

public sealed partial class Resident
{
    public LeisureProfile Preferences => Profile.Leisure;
    private readonly GridPosition shore, garden;
    private readonly GridPosition? bedSpot, sleepingSpot;
    private long pastimeUntil = 60 * Minute, bedRetry, nextBook = 60 * Minute, lastChat = -60 * Minute;
    private int readingTicks;
    private long lastShore, lastGarden = -120 * Minute;
    private string place = "beach";
    private bool SeekCompany => Actor.Needs.Loneliness > 42 && hasHousemates;
    public bool IsChild => Profile.IsChild;
    public string Name => Profile.Name;
    public bool Sleeping { get; private set; }
    public int Naps { get; private set; }
    public int Conversations { get; private set; }
    public int Page => readingTicks / (3 * Minute) + 1;
    public bool Reading => ((task == Task.Rest && now < pastimeUntil && Goal == "Read the tide almanac") ||
        (task == Task.Visit && visitArrived && visitActivity == "read" && now < pastimeUntil)) &&
        world.Link?.Follower != Actor.Id;
    public bool Available => (task == Task.Rest || task == Task.Visit && visitArrived) && !Sleeping && route.Count == 0;
    public string Interest => Profile.Interest;
    public GridPosition? SleepingPlace => Sleeping ? sleepingSpot : null;
    private bool HasBook => world.InHand(Actor, Hand.Left)?.Definition.Id == "book";
    private bool MayUse(PhysicalItem item) => item.Owner is null || owners.Contains(item.Owner);

    private static GridPosition NearbyShore(CoastalMap map, int slot = 0)
    {
        var candidates = new List<GridPosition>();
        foreach (var dx in new[] { 1, -1 }) candidates.Add(new(map.Beach.X + dx, map.Beach.Y));
        foreach (var dy in new[] { -1, 1 }) candidates.Add(new(map.Beach.X, map.Beach.Y + dy));
        var available = candidates.Where(map.CanEnter).ToArray();
        if (slot < available.Length) return available[slot];
        if (slot > 0) return map.Beach;
        throw new InvalidDataException("Leave space next to the shore for another resident.");
    }

    private void Go(GridPosition target, Task arrival, string where, string goal, string why)
    {
        LeaveSeat();
        ClearDestinationIntent();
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
        LeaveSeat();
        ClearDestinationIntent();
        if (Actor.Body.Tile == bedSpot)
        {
            Sleeping = true;
            // Anchor mornings so that a shorter child day doesn't drift through
            // the night over several days. A late bedtime still costs rest time.
            const long day = 1440 * Minute;
            bedRetry = (now / day + 1) * day;
            Naps++;
            Goal = "Sleeping";
            Reason = bedKind == "futon" ? "Curled up on the futon." : "Asleep in my own bed.";
            Say("Zzz…", 5);
        }
        pastimeUntil = 0;
        Wait(Task.Rest);
    }

    private void FreeTime()
    {
        if (residentSeat is not null && (Actor.Body.Tile != residentSeat.InteractionTile || HandLinked))
            LeaveSeat();
        if (now < pastimeUntil)
        {
            Actor.Needs.Enjoy(1);
            if (Reading && HasBook) readingTicks++;
            return;
        }
        if (residentSeat is not null) LeaveSeat();
        if (HasBook && !hasPublicDestinations) { ReturnBook(); return; }
        if (!HasBook && Preferences.Reading > 0 && now >= nextBook && world.HandFree(Actor, Hand.Left))
        {
            nextBook = now + 240 * Minute;
            var remembered = Memory.Known.FirstOrDefault(s => s.Definition.Id == "book");
            var at = remembered?.Station ?? table;
            Go(at.House.World(at.Furniture.InteractionPoint), Task.FetchBook, "the almanac", "Find my book",
                remembered == null ? "Try the table again." : $"Pick up where I left off: page {Page}.");
            destination = at;
            return;
        }
        var familyTime = SeekCompany;
        if (!familyTime && hasPublicDestinations && now >= nextVisitSearch && TryStartDestinationVisit()) return;
        if (HasBook) { ReturnBook(); return; }
        // The front step is a familiar meeting place. Never read a distant person's location.
        double Score(GridPosition p, int affinity, long lastVisit)
        {
            var distance = Math.Abs(Actor.Body.Tile.X - p.X) + Math.Abs(Actor.Body.Tile.Y - p.Y);
            var familiar = Math.Clamp(1 - (now - lastVisit) / (double)(90 * Minute), 0, 1);
            return affinity - Preferences.Novelty * familiar - .4 * distance;
        }
        var outside = !familyTime && Score(shore, Preferences.Sea, lastShore) > Score(garden, Preferences.Garden, lastGarden);
        if (!outside && TryChooseHomeSeat(out var homeSeat))
        {
            Go(homeSeat!.InteractionTile, Task.Settle, "home", IsChild ? "Sit for a bit" : "Take a seat",
                IsChild ? "A little rest indoors." : "Time to sit down for a while.");
            return;
        }
        var spot = outside ? shore : garden;
        if (!outside && IsChild)
        {
            var beside = new GridPosition(garden.X + 1, garden.Y);
            if (map.CanEnter(beside)) spot = beside;
        }
        Go(spot, Task.Settle, outside ? "beach" : "garden", outside ? IsChild ? "Look for shells" : "Watch the tide"
            : familyTime ? "Wait for company" : IsChild ? "Count the flowers" : "Rest on the veranda",
            familyTime ? "Maybe we'll meet at home." : outside ? "I've missed the sound of the waves." : "Time for a change of scenery.");
    }

    private void Settle()
    {
        if (residentSeat is { } seat)
        {
            if (Actor.Body.Tile != seat.InteractionTile || HandLinked || !SeatRegistry.OwnedBy(seat, Actor.Id))
            {
                LeaveSeat();
                Decide();
                return;
            }
            var tired = Actor.Needs.Fatigue >= (IsChild ? 76 : 84) && bedSpot.HasValue && now >= bedRetry;
            var water = Actor.Needs.Thirsty && now >= nextDrinkSearch;
            var food = Actor.Needs.Hungry && now >= nextMealSearch;
            if (tired || water || food || now >= pastimeUntil)
            {
                LeaveSeat();
                Decide();
                return;
            }
            Actor.Needs.Enjoy(1);
            Wait(Task.Settle, 1);
            return;
        }
        if (SettleSeat()) return;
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
            if (hasPublicDestinations && now >= nextVisitSearch && TryStartDestinationVisit()) return;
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

    internal bool AtHomeOrStep => table.House.Contains(Actor.Body.Tile) ||
        Actor.Body.Tile.Y == garden.Y && Math.Abs(Actor.Body.Tile.X - garden.X) <= 1;

    internal bool ReadyToChat => (Available || Sitting) && !HandLinked && !Sleeping &&
        now >= 3 * Minute && now - lastChat >= 120 * Minute;

    internal void Socialise(Resident other, bool original, string? relation)
    {
        var (question, reply) = relation switch
            {
                _ when original && Reading => ("Want to see the tide chart?", "Show me, Dad!"),
                _ when original && Actor.Body.Tile == shore => ("Found any shells, Mio?", "A pink one!"),
                _ when original => ("How many flowers today?", "I lost count at twelve!"),
                "grandparent" => ($"Have you eaten, {other.Name}?", "You always ask me that!"),
                "parent" => ($"How's your day going, {other.Name}?", "I'll tell you all about it."),
                "sibling" => ($"Up for a game later, {other.Name}?", "Only if I get the first move!"),
                "partner" => ($"There you are, {other.Name}.", "It's good to see you."),
                "caregiver" => ($"Everything all right, {other.Name}?", "Thanks for checking on me."),
                _ => ($"Got a minute, {other.Name}?", $"Of course, {Name}.")
            };
        if (!Chat(other.Actor, question)) return;
        other.Say(reply, 4);
        other.Conversations++;
        other.lastChat = now;
    }

    internal bool LeadingHome => task == Task.Outing;
    internal bool NeedsBreak => Actor.Needs.Hungry || Actor.Needs.Thirsty || Actor.Needs.Fatigue >= (IsChild ? 76 : 84);
    private bool ReadyForWalk => Available && !Sitting && !HasBook && !NeedsBreak;

    internal bool WalkHome(Resident child, bool original)
    {
        var inside = table.House.InsideDoor;
        if (!ReadyForWalk || !child.ReadyForWalk || Actor.Body.Tile == child.Actor.Body.Tile || !world.Beside(Actor, child.Actor) ||
            (original ? Actor.Body.Tile != shore || child.Actor.Body.Tile != child.shore :
                map.Layout.Ground[Actor.Body.Tile.Y][Actor.Body.Tile.X] != 'S') ||
            !map.Connected(Actor.Body.Tile, inside) || !world.Join(Actor, child.Actor).Success) return false;
        Go(inside, Task.Outing, "home", $"Walk {child.Name} home", "Through the gate together.");
        if (task != Task.Outing) { FinishWalk(); return false; }
        child.ClearDestinationIntent();
        child.Wait(Task.Rest, 1);
        child.Goal = original ? "Walk with Dad" : $"Walk with {Name}";
        child.Reason = "Holding hands on the way home.";
        Say("Home together?", 3);
        return true;
    }

    internal void FinishWalk()
    {
        LeaveSeat();
        ClearDestinationIntent();
        if (world.Link is { } link && link.Leader == Actor.Id)
        {
            var companion = residents.FirstOrDefault(r => r.Actor.Id == link.Follower);
            if (companion != null)
            {
                companion.pastimeUntil = 0;
                companion.Wait(Task.Rest, 1);
                companion.Goal = "Take a break";
                companion.Reason = "I'm walking on my own again.";
            }
            world.Release(Actor);
        }
        route.Clear();
        pastimeUntil = 0;
        Wait(Task.Rest);
    }

    internal void EndVisit()
    {
        LeaveSeat();
        ClearDestinationIntent();
        pastimeUntil = 0;
        Say("See you soon!");
        Wait(Task.Rest, 1);
    }

}
