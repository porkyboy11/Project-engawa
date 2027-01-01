namespace ProjectEngawa.Simulation;

/// <summary>Decisions use remembered places and local inspections, never a remote item lookup.</summary>
public sealed partial class Resident
{
    private enum Task { Rest, Inspect, Take, Fill, Drink, Eat, PutAway, Stroll, Bedtime, FetchBook, Settle, Outing, Visit }
    private const int Minute = SimulationClock.DefaultTicksPerGameMinute;
    private const int Second = SimulationClock.DefaultTicksPerRealSecond;
    private readonly PhysicalWorld world;
    private readonly CoastalMap map;
    private readonly Person? player;
    private readonly Station table, sink;
    private readonly string bedKind;
    private readonly HashSet<string> owners;
    private readonly Queue<GridPosition> route = new();
    private readonly HashSet<Station> checkedPlaces = [];
    private Task task;
    private Station? destination;
    private Sighting? candidate;
    private bool seekingWater, openedHere;
    private GridPosition? yieldingAt;
    private int detours;
    private long now, nextAction, nextDrinkSearch, nextMealSearch, bubbleUntil, nextStow;
    private string bubble = "";

    public ResidentProfile Profile { get; }
    public int Appearance => Profile.Appearance;
    public bool IsAuthored => Profile.IsAuthored;
    public string HomeRoomId => Profile.HomeRoomId;
    public Person Actor { get; }
    public double PreviousX { get; private set; }
    public double PreviousY { get; private set; }
    public ItemMemory Memory { get; } = new();
    public int Drinks { get; private set; }
    public int Meals { get; private set; }
    public int Surprises { get; private set; }
    public int Inspections { get; private set; }
    public string Goal { get; private set; } = "Enjoy the sea";
    public string Reason { get; private set; } = "Taking a quiet morning by the water.";
    public string LastFailure { get; private set; } = "None";
    public string Bubble => now < bubbleUntil ? bubble : "";
    public string Plan => yieldingAt is not null && now < nextAction ? "Give way"
        : Reading ? $"Read page {Page}" : Sleeping ? "Sleep" : task == Task.PutAway && HasBook ? "Return the almanac"
        : route.Count > 0 ? $"Walk to {destination?.Definition.Name ?? place} · {route.Count} steps"
        : task == Task.Visit ? $"Visit {place} · {visitActivity}" : task == Task.Take && candidate is null ? "Reconsider" : task == Task.PutAway ? "Put cup away" : task.ToString();
    public string Alternative => now < nextDrinkSearch ? $"Try water again in {(nextDrinkSearch - now + Minute - 1) / Minute} min"
        : now < nextMealSearch ? $"Try food again in {(nextMealSearch - now + Minute - 1) / Minute} min"
        : task is Task.Inspect or Task.Take ? destination == table ? "Check cupboard" : "Check table or defer"
        : "Water at 60 thirst · food at 60 hunger";

    public Resident(CoastalMap map, PhysicalWorld world, Person? player = null, bool child = false)
        : this(map, world, player, child ? ResidentProfiles.Mio : ResidentProfiles.Aki)
    {
    }

    public Resident(CoastalMap map, PhysicalWorld world, Person? player, ResidentProfile profile, GridPosition? spawnOverride = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(profile);
        this.map = map;
        this.world = world;
        this.player = player;
        Profile = profile;
        owners = new(profile.OwnerIds ?? [profile.Id], StringComparer.Ordinal);
        shore = profile.NearbyShoreSlot is { } slot ? NearbyShore(map, slot)
            : profile.IsAuthored && profile.LifeStage is "child" or "teen" ? NearbyShore(map, 1) : map.Beach;
        var home = map.Houses.FirstOrDefault(h => h.Room.Id == profile.HomeRoomId)
            ?? throw new InvalidDataException($"Resident '{profile.Id}' needs a home room '{profile.HomeRoomId}'.");
        table = world.Stations.FirstOrDefault(s => s.House.Room.Id == profile.HomeRoomId && s.Definition.ObjectId == "table")
            ?? throw new InvalidDataException($"Resident '{profile.Id}' needs a table fixture in '{profile.HomeRoomId}'.");
        sink = world.Stations.FirstOrDefault(s => s.House.Room.Id == profile.HomeRoomId && s.Definition.ObjectId == "kitchen_sink")
            ?? throw new InvalidDataException($"Resident '{profile.Id}' needs a kitchen_sink fixture in '{profile.HomeRoomId}'.");
        var bed = home.Room.Objects.OfType<InteractiveObjectDefinition>().FirstOrDefault(f => f.Id == profile.BedObjectId);
        bedKind = bed?.Template ?? "bed";
        bedSpot = bed == null ? null : home.World(bed.InteractionPoint);
        sleepingSpot = bed == null ? null : home.World(bed.Position);
        if (bedSpot is { } unreachableBed && !map.CanEnter(unreachableBed))
        {
            bedSpot = null;
            sleepingSpot = null;
        }
        garden = new(home.Door.X, home.Door.Y + 1);
        var spawn = shore;
        if (spawnOverride is { } requested)
        {
            if (!map.CanEnter(requested))
                throw new InvalidDataException($"Resident '{profile.Id}' cannot spawn at ({requested.X}, {requested.Y}): the square is blocked.");
            spawn = requested;
        }
        else if (profile.IsAuthored)
        {
            if (bedSpot is not { } besideBed)
                throw new InvalidDataException($"Resident '{profile.Id}' needs an assigned bed '{profile.BedObjectId}' in '{profile.HomeRoomId}'.");
            if (!map.CanEnter(besideBed))
                throw new InvalidDataException($"Resident '{profile.Id}' cannot spawn beside '{profile.BedObjectId}': the square is blocked.");
            if (GridPath.Find(besideBed, shore, map.CanEnter, map.Width * map.Height) is null)
                throw new InvalidDataException($"Resident '{profile.Id}' cannot reach the shore from their bedside.");
            spawn = besideBed;
        }
        Actor = new(profile.Id, new(spawn, map.CanEnter, 2.8))
            { Needs = new(profile.StartHunger, profile.StartThirst) };
        PreviousX = Actor.Body.X;
        PreviousY = Actor.Body.Y;
        foreach (var sighting in world.InitialSurfaces.Where(s => s.Station == table)) Memory.Remember(sighting);
        Goal = profile.DefaultGoal;
        Reason = profile.DefaultReason;
        InitializeDestinations();
    }

    public void Advance(long ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        while (ticks-- > 0)
        {
            now++;
            PreviousX = Actor.Body.X;
            PreviousY = Actor.Body.Y;
            if (Sleeping)
            {
                Actor.Needs.Rest(1);
                if (Actor.Needs.Fatigue > 0 || now < bedRetry) continue;
                Sleeping = false;
                Say("Morning!");
            }
            Actor.Needs.Advance(1);
            DiscoverDestinations();
            if (world.Link?.Follower == Actor.Id) continue;
            if (now < nextAction) continue;
            // A leisure trip may wait at a crowded threshold indefinitely.
            // Recheck needs between steps, not only after reaching the seat.
            if (task == Task.Visit && route.Count > 0 && VisitNeedsAttention && Centred(Actor.Body, Actor.Body.Tile))
            {
                route.Clear();
                yieldingAt = null;
                LeaveSeat();
                ClearDestinationIntent();
                nextVisitSearch = now + 15 * Minute;
                Decide();
                continue;
            }
            if (route.Count > 0) { Walk(); continue; }
            if (TryClearDoorway()) { Walk(); continue; }
            if (destination is not null) Face(destination);
            switch (task)
            {
                case Task.Rest: Decide(); break;
                case Task.Inspect: Inspect(); break;
                case Task.Take: Take(); break;
                case Task.Fill: Fill(); break;
                case Task.Drink: Consume(Verb.Drink); break;
                case Task.Eat: Consume(Verb.Eat); break;
                case Task.PutAway: PutAway(); break;
                case Task.Stroll: case Task.Settle: Settle(); break;
                case Task.Bedtime: Sleep(); break;
                case Task.FetchBook: FetchBook(); break;
                case Task.Outing: FinishWalk(); break;
                case Task.Visit: VisitStep(); break;
            }
        }
    }

    private void Decide()
    {
        var water = Actor.Needs.Thirsty && now >= nextDrinkSearch;
        var food = Actor.Needs.Hungry && now >= nextMealSearch;
        if (Actor.Needs.Fatigue >= (IsChild ? 76 : 84) && bedSpot.HasValue && now >= bedRetry)
        {
            if (HasBook) { ReturnBook(); return; }
            bedRetry = now + 30 * Minute;
            Go(bedSpot.Value, Task.Bedtime, bedKind, "Go to sleep", "A long day. Time to turn in.");
            return;
        }
        if (!water && !food) { FreeTime(); return; }
        if (HasBook && now >= nextStow) { ReturnBook(); return; }
        seekingWater = water && (!food || Actor.Needs.Thirst >= Actor.Needs.Hunger);
        Goal = seekingWater ? "Get a drink" : "Find food";
        checkedPlaces.Clear();
        if (world.InHand(Actor, Hand.Left) is { } held)
        {
            if (seekingWater && held.Contents is not null) UseCup(held);
            else if (!seekingWater && held.Definition.Edible) Wait(Task.Eat);
            else if (!seekingWater && world.HandFree(Actor, Hand.Right) &&
                Act(new(Verb.SwitchHand, Hand.Left, held.Id))) Search();
            else Defer("My hand is still occupied.");
            return;
        }
        Search();
    }

    private bool Suitable(Sighting item) => seekingWater ? item.Definition.CapacityMl > 0 : item.Definition.Edible;

    private void Search()
    {
        // Only two plausible search locations in this household. Never scan a
        // neighbour's inventory or choose a target from the world's live items.
        var remembered = Memory.Known.FirstOrDefault(s => Suitable(s) && !checkedPlaces.Contains(s.Station));
        var station = remembered?.Station ?? (!checkedPlaces.Contains(table) ? table : !checkedPlaces.Contains(sink) ? sink : null);
        if (station is null) { Defer(seekingWater ? "No cup at home." : "No food at home."); return; }
        checkedPlaces.Add(station);
        Reason = remembered is not null ? $"Last saw {remembered.Definition.Name} here."
            : station == sink ? "Maybe there’s one in the cupboard." : "Worth checking the table.";
        Travel(station, Task.Inspect);
    }

    private void Inspect()
    {
        var station = destination!;
        var stored = station == sink;
        if (!world.CanReach(Actor, station) || (stored && !OpenCupboard())) { Search(); return; }
        Inspections++;
        var missing = Memory.Inspect(world, Actor, station, stored, now).FirstOrDefault(Suitable);
        candidate = Memory.Known.FirstOrDefault(s => s.Station == station && s.Stored == stored && Suitable(s) &&
            world.Items.Any(i => i.Id == s.ItemId && MayUse(i)));
        if (missing is not null)
        {
            Surprises++;
            LastFailure = $"{missing.Definition.Name} missing from {(stored ? "cupboard" : "table")}.";
            Reason = LastFailure;
            Say(seekingWater ? "Where’s my cup?" : "Where’s my food?", 3);
            Wait(Task.Take, 3 * Second);
        }
        else Wait(Task.Take);
    }

    private void Take()
    {
        // The player could have picked it up in the time between seeing and
        // reaching. Recheck locally, never infer who moved it or where it went.
        if (candidate is not null && world.CanReach(Actor, candidate.Station) &&
            (!candidate.Stored || world.IsOpen(candidate.Station)))
        {
            var missing = Memory.Inspect(world, Actor, candidate.Station, candidate.Stored, now);
            if (missing.Any(s => s.ItemId == candidate.ItemId))
            {
                Surprises++;
                LastFailure = $"{candidate.Definition.Name} moved before pickup.";
                Say("Oh! It’s gone.");
                candidate = null;
            }
        }
        var taken = candidate is not null && Act(new(Verb.Take, Hand.Left, candidate.ItemId, destination));
        CloseCupboard();
        if (!taken) { Search(); return; }
        Memory.Forget(candidate!.ItemId);
        if (seekingWater) UseCup(world.InHand(Actor, Hand.Left)!);
        else Wait(Task.Eat);
    }

    private void UseCup(PhysicalItem cup)
    {
        var water = cup.Contents!.Value;
        if (water.VolumeMl >= Math.Min(150, water.CapacityMl)) Wait(Task.Drink);
        else
        {
            Reason = "An empty cup needs water.";
            FindWater();
        }
    }

    private void Fill()
    {
        var cup = world.InHand(Actor, Hand.Left);
        if (cup is null || destination is not { Definition.Tap: true } tap ||
            !Act(new(Verb.Fill, Hand.Left, cup.Id, tap))) { Defer("Couldn't fill the cup."); return; }
        if (tap.House.IsOutdoor) destination = null;
        Say("A little water…");
        Wait(Task.Drink, Second);
    }

    private void Consume(Verb verb)
    {
        var held = world.InHand(Actor, Hand.Left);
        if (held is null || !Act(new(verb, Hand.Left, held.Id, AmountMl: 150))) { Defer("That didn’t work."); return; }
        if (verb == Verb.Eat)
        {
            Meals++;
            Say(now < 90 * Minute ? "Breakfast!" : "That was good.");
            Rest();
            return;
        }
        Drinks++;
        Say("Much better.");
        Goal = "Put the cup away";
        Travel(table, Task.PutAway);
        nextAction = now + Second;
    }

    private void PutAway()
    {
        var cup = world.InHand(Actor, Hand.Left);
        if (cup is null) { Rest(); return; }
        var stored = destination == sink;
        if ((!stored || OpenCupboard()) && Act(new(stored ? Verb.Store : Verb.Place, Hand.Left, cup.Id, destination)))
        {
            Memory.Remember(new(cup.Id, cup.Definition, destination!, stored, now));
            CloseCupboard();
            Rest();
            return;
        }
        CloseCupboard();
        if (!stored) Travel(sink, Task.PutAway);
        else if (HasBook)
        {
            LastFailure = "No room to put the book away.";
            nextStow = now + 30 * Minute;
            Rest();
        }
        else Defer("No space. I’ll keep the cup.");
    }

    private bool OpenCupboard()
    {
        if (world.IsOpen(sink)) return true;
        openedHere = Act(new(Verb.Open, Hand.Right, Station: sink));
        return openedHere;
    }

    private void CloseCupboard()
    {
        if (openedHere && world.IsOpen(sink)) Act(new(Verb.Close, Hand.Right, Station: sink));
        openedHere = false;
    }

    private bool Act(Command command)
    {
        var result = world.Execute(Actor, command);
        Reason = result.Message;
        if (!result.Success) LastFailure = result.Message;
        return result.Success;
    }

    private void Defer(string reason)
    {
        if (seekingWater) nextDrinkSearch = now + 60 * Minute;
        else nextMealSearch = now + 60 * Minute;
        LastFailure = Reason = reason;
        Say(reason, 3);
        Rest();
    }

    private void Rest()
    {
        ClearDestinationIntent();
        destination = null;
        candidate = null;
        if (world.InHand(Actor, Hand.Right) is { } held && world.HandFree(Actor, Hand.Left))
            Act(new(Verb.SwitchHand, Hand.Right, held.Id));
        if (now < 60 * Minute && Actor.Body.Tile != shore)
            Go(shore, Task.Stroll, "beach", IsChild ? "Look for shells" : "Enjoy the sea", "A quiet hour by the water.");
        else { pastimeUntil = 0; Wait(Task.Rest); }
    }

    private void Say(string text, int seconds = 2) { bubble = text; bubbleUntil = now + seconds * Second; }
    private void Wait(Task next, int ticks = Second / 2) { task = next; nextAction = now + ticks; }

    private void Travel(Station station, Task arrival)
    {
        destination = station;
        if (!TravelTo(station.House.World(station.Furniture.InteractionPoint)))
        {
            Defer("Can’t get there.");
            return;
        }
        Wait(arrival);
    }

    private bool TravelTo(GridPosition target)
    {
        route.Clear();
        yieldingAt = null;
        detours = 0;
        if (!map.Connected(Actor.Body.Tile, target)) return false;
        var path = GridPath.Find(Actor.Body.Tile, target, map.CanEnter, map.Width * map.Height);
        if (path is null) return false;
        var b = Actor.Body;
        if (Math.Abs(b.Tile.X + .5 - b.X) > 1e-7 || Math.Abs(b.Tile.Y + .5 - b.Y) > 1e-7) route.Enqueue(b.Tile);
        foreach (var cell in path) route.Enqueue(cell);
        return true;
    }

    private void Walk()
    {
        var body = Actor.Body;
        var next = route.Peek();
        if (yieldingAt != next && !NearAnyDoor(map, next) && SomeoneInPath(next))
        {
            yieldingAt = next;
            nextAction = now + (IsChild ? Second : Second / 2);
            return;
        }
        if (world.Link?.Leader == Actor.Id && player?.Body.Tile == next && yieldingAt == next)
        {
            // A hand-linked pair cannot squeeze through someone in a narrow door.
            // Give the whole party space, then resume home life once clear.
            FinishWalk();
            Goal = "Wait outside";
            Reason = "The doorway is busy.";
            pastimeUntil = now + 2 * Minute;
            return;
        }
        if (player?.Body.Tile == next && yieldingAt != next)
        {
            // People aren't solid walls: wait once at a pinch point, then allow
            // passage rather than permanently deadlocking a one-tile doorway.
            yieldingAt = next;
            var goal = route.Last();
            var centred = Math.Abs(body.X - body.Tile.X - .5) < 1e-8 && Math.Abs(body.Y - body.Tile.Y - .5) < 1e-8;
            var detour = centred && detours < 2 && next != goal
                ? GridPath.Find(body.Tile, goal, p => p != next && map.CanEnter(p)) : null;
            if (detour is { Count: > 0 })
            {
                detours++;
                route.Clear();
                foreach (var cell in detour) route.Enqueue(cell);
            }
            else
            {
                Say("Excuse me…");
                nextAction = now + Second;
            }
            return;
        }
        if (ResolveDoorTraffic(next)) return;
        var dx = next.X + .5 - body.X;
        var dy = next.Y + .5 - body.Y;
        if (Math.Abs(dx) < 1e-7) dx = 0;
        if (Math.Abs(dy) < 1e-7) dy = 0;
        var distance = dx == 0 || dy == 0 ? Math.Abs(dx) + Math.Abs(dy) : Math.Min(Math.Abs(dx), Math.Abs(dy)) * Math.Sqrt(2);
        var before = body.DistanceTravelled;
        body.Advance(Math.Min(1d / Second, distance / body.Speed),
            Math.Abs(dx) < 1e-8 ? 0 : Math.Sign(dx), Math.Abs(dy) < 1e-8 ? 0 : Math.Sign(dy));
        if (Math.Abs(next.X + .5 - body.X) < 1e-7 && Math.Abs(next.Y + .5 - body.Y) < 1e-7)
        {
            route.Dequeue();
            yieldingAt = null;
            if (route.Count == 0) nextAction = now + Second / 2;
        }
        else if (body.DistanceTravelled == before)
        {
            route.Clear();
            if (task == Task.Outing) FinishWalk();
            else if (task == Task.Visit && visitDestinationId is not null) HandleVisitRouteBlocked("The path is blocked.");
            else Defer("The path is blocked.");
        }
    }

    private bool SomeoneInPath(GridPosition next)
    {
        foreach (var other in residents)
            if (other != this && other.Actor.Body.Tile == next && world.Link?.Follower != other.Actor.Id) return true;
        return false;
    }

    private void Face(Station station)
    {
        var tile = Actor.Body.Tile;
        var f = station.Furniture;
        var p = station.Origin;
        Actor.Body.Advance(0, Math.Sign(Math.Clamp(tile.X, p.X, p.X + f.Width - 1) - tile.X),
            Math.Sign(Math.Clamp(tile.Y, p.Y, p.Y + f.Height - 1) - tile.Y));
    }
}
