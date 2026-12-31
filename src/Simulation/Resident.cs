namespace ProjectEngawa.Simulation;

/// <summary>One household, two needs. Decisions use remembered places; the only
/// live queries are the resident's own hands and the furniture they reach.</summary>
public sealed class Resident
{
    private enum Task { Rest, Inspect, Take, Fill, Drink, Eat, PutAway, Stroll }
    private const int Minute = SimulationClock.DefaultTicksPerGameMinute;
    private const int Second = SimulationClock.DefaultTicksPerRealSecond;
    private static readonly GridPosition Beach = new(30, 22);
    private readonly PhysicalWorld world;
    private readonly CoastalMap map;
    private readonly Person? player;
    private readonly Station table, sink;
    private readonly Queue<GridPosition> route = new();
    private readonly HashSet<Station> checkedPlaces = [];
    private Task task;
    private Station? destination;
    private Sighting? candidate;
    private bool seekingWater, openedHere;
    private GridPosition? yieldingAt;
    private int detours;
    private long now, nextAction, nextDrinkSearch, nextMealSearch, bubbleUntil;
    private string bubble = "";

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
        : route.Count > 0 ? $"Walk to {destination?.Definition.Name ?? "beach"} · {route.Count} steps"
        : task == Task.Take && candidate is null ? "Reconsider" : task == Task.PutAway ? "Put cup away" : task.ToString();
    public string Alternative => now < nextDrinkSearch ? $"Try water again in {(nextDrinkSearch - now + Minute - 1) / Minute} min"
        : now < nextMealSearch ? $"Try food again in {(nextMealSearch - now + Minute - 1) / Minute} min"
        : task is Task.Inspect or Task.Take ? destination == table ? "Check cupboard" : "Check table or defer"
        : "Water at 60 thirst · food at 60 hunger";

    public Resident(CoastalMap map, PhysicalWorld world, Person? player = null)
    {
        this.map = map;
        this.world = world;
        this.player = player;
        Actor = new("neighbour", new(Beach, map.CanEnter, 2.8)) { Needs = new(hunger: 54, thirst: 55) };
        PreviousX = Actor.Body.X;
        PreviousY = Actor.Body.Y;
        table = world.Stations.Single(s => s.House.Room.Id == "next_door" && s.Definition.SurfaceSlots > 0);
        sink = world.Stations.Single(s => s.House.Room.Id == "next_door" && s.Definition.Tap);
        foreach (var sighting in world.InitialSurfaces.Where(s => s.Station == table)) Memory.Remember(sighting);
    }

    public void Advance(long ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        while (ticks-- > 0)
        {
            now++;
            PreviousX = Actor.Body.X;
            PreviousY = Actor.Body.Y;
            Actor.Needs.Advance(1);
            if (now < nextAction) continue;
            if (route.Count > 0) { Walk(); continue; }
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
                case Task.Stroll: Rest(); break;
            }
        }
    }

    private void Decide()
    {
        var water = Actor.Needs.Thirsty && now >= nextDrinkSearch;
        var food = Actor.Needs.Hungry && now >= nextMealSearch;
        if (!water && !food) return;
        seekingWater = water && (!food || Actor.Needs.Thirst >= Actor.Needs.Hunger);
        Goal = seekingWater ? "Get a drink" : "Find food";
        checkedPlaces.Clear();
        if (world.InHand(Actor, Hand.Left) is { } held)
        {
            if (seekingWater && held.Contents is not null) UseCup(held);
            else if (!seekingWater && held.Definition.Edible) Wait(Task.Eat);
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
        candidate = Memory.Known.FirstOrDefault(s => s.Station == station && s.Stored == stored && Suitable(s));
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
            Travel(sink, Task.Fill);
        }
    }

    private void Fill()
    {
        var cup = world.InHand(Actor, Hand.Left);
        if (cup is null || !Act(new(Verb.Fill, Hand.Left, cup.Id, sink))) { Defer("Couldn’t fill the cup."); return; }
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
            Say("Breakfast!");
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
        destination = null;
        Goal = "Enjoy the sea";
        if (Actor.Body.Tile != Beach && TravelTo(Beach)) Wait(Task.Stroll, 2 * Second);
        else Wait(Task.Rest);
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
        var path = GridPath.Find(Actor.Body.Tile, target, map.CanEnter);
        if (path is null) return false;
        foreach (var cell in path) route.Enqueue(cell);
        return true;
    }

    private void Walk()
    {
        var body = Actor.Body;
        var next = route.Peek();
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
        var dx = next.X + .5 - body.X;
        var dy = next.Y + .5 - body.Y;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        var before = body.DistanceTravelled;
        body.Advance(Math.Min(1d / Second, distance / body.Speed),
            Math.Abs(dx) < 1e-8 ? 0 : Math.Sign(dx), Math.Abs(dy) < 1e-8 ? 0 : Math.Sign(dy));
        if (distance <= body.Speed / Second + 1e-8)
        {
            route.Dequeue();
            yieldingAt = null;
            if (route.Count == 0) nextAction = now + Second / 2;
        }
        else if (body.DistanceTravelled == before) { route.Clear(); Defer("The path is blocked."); }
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
