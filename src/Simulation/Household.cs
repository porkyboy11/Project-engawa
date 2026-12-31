namespace ProjectEngawa.Simulation;

/// <summary>One clock for both residents. Requests for the same item are committed
/// in tick order, never in per-character batches at fast-forward speeds.</summary>
public sealed partial class Household
{
    public const long Start = 8 * 60 * SimulationClock.DefaultTicksPerGameMinute;
    public SimulationClock Clock { get; } = new(initialTicks: Start);
    public PhysicalWorld World { get; }
    public Person Player { get; }
    public Resident Aki { get; }
    public Resident Mio { get; }
    public CoastalMap Map { get; }
    public int FamilyWalks { get; private set; }
    public int Greetings { get; private set; }
    public string? BorrowedId { get; private set; }
    public bool PlayerResting { get; private set; }
    public bool WatchingTide { get; private set; }
    public bool Reading { get; private set; }
    public int ReadTicks { get; private set; }
    public bool HasBook => World.InHand(Player, Hand.Left)?.Definition.Id == "book" || World.InHand(Player, Hand.Right)?.Definition.Id == "book";
    public long Elapsed { get; private set; }
    private long nextWalk = 42 * SimulationClock.DefaultTicksPerGameMinute;
    private readonly Queue<Footprint> trail = [];
    private readonly WorldContentDocument content;
    public Resident? Companion => World.Link is { Leader: "traveller" } link ? link.Follower == "mio" ? Mio : Aki : null;

    public Household(WorldContentDocument content, double speed = 4)
    {
        this.content = content;
        Map = new(content);
        Player = new("traveller", new(Map.Spawn, Map.CanEnter, speed)) { Needs = new(30, 35) };
        World = new(Map, content.Supplies ?? throw new InvalidDataException("Missing household supplies."));
        World.Committed += (actor, _, _) =>
        {
            if (actor == Player && Reading && !HasBook) StopActivity();
            if (BorrowedId != null && World.Items.Any(i => i.Id == BorrowedId && i.Place is Placed { Stored: false } p &&
                p.Station.Definition is { RoomId: "next_door", ObjectId: "table" }))
                BorrowedId = null;
        };
        Aki = new(Map, World, Player);
        Mio = new(Map, World, Player, child: true);
        Aki.Peer = Mio;
        Mio.Peer = Aki;
    }

    public long Advance(double seconds)
    {
        var ticks = Clock.AdvanceRealSeconds(seconds);
        Step(ticks);
        return ticks;
    }

    public void AdvanceTicks(long ticks)
    {
        Clock.AdvanceTicks(ticks);
        if (!Clock.IsPaused) Step(ticks);
    }

    private void Step(long ticks)
    {
        while (ticks-- > 0)
        {
            Elapsed++;
            if (PlayerResting && AtBed())
            {
                Player.Needs.Rest(1);
                if (Player.Needs.Fatigue == 0) StopActivity();
            }
            else
            {
                PlayerResting = false;
                Player.Needs.Advance(1);
                if (WatchingTide && AtShore()) Player.Needs.Enjoy(1);
                else WatchingTide = false;
                if (Reading && HasBook) { ReadTicks++; Player.Needs.Enjoy(1); }
                else Reading = false;
            }
            if (Elapsed >= nextWalk && World.Link == null && Aki.WalkHome(Mio))
            {
                FamilyWalks++;
                nextWalk = Elapsed + 12 * 60 * SimulationClock.DefaultTicksPerGameMinute;
                trail.Clear();
            }
            var leader = World.Link?.Leader == Aki.Actor.Id ? Aki.Actor : Player;
            var follower = World.Link?.Follower == Mio.Actor.Id ? Mio : Aki;
            if (World.Link != null) Mark(leader.Body);
            Aki.Advance(1);
            Mio.Advance(1);
            if (World.Link != null)
            {
                Follow(leader, follower);
                if (leader == Player && (follower.Actor.Needs.Thirsty || follower.Actor.Needs.Hungry || follower.Actor.Needs.Fatigue >= 75))
                    LetGo();
            }
            else if (Elapsed % 20 == 0) Aki.Socialise(Mio);
        }
    }

    public bool AtBed() => Map.Houses.Any(h => h.Room.Id == "engawa_cottage_kitchen" && h.Room.Objects.Any(o =>
        o is { Template: "bed" or "futon" } && h.World(o.InteractionPoint) == Player.Body.Tile));
    public bool AtShore() => Map.Layout.Ground[Player.Body.Tile.Y][Player.Body.Tile.X] == 'S';
    public void StopActivity() => PlayerResting = WatchingTide = Reading = false;
    public void ToggleActivity()
    {
        if (Clock.IsPaused) return;
        if (PlayerResting || WatchingTide || Reading) { StopActivity(); return; }
        if (HasBook) { Reading = true; return; }
        PlayerResting = AtBed() && Companion == null;
        WatchingTide = !PlayerResting && AtShore();
    }

    public Outcome BorrowMug(Resident owner)
    {
        if (owner != Aki || !World.Beside(Player, owner.Actor) || owner.Sleeping)
            return new(false,"Ask Aki in person.");
        if (!new[] { Hand.Left, Hand.Right }.Any(hand => World.InHand(Player,hand) is { Id: "neighbour_cup", Owner: "neighbour" }))
            return new(false,"Bring the coral mug so I can see it.");
        BorrowedId = "neighbour_cup";
        Aki.Memory.Forget(BorrowedId);
        return new(true,"Of course. Leave it on my table when you’re done.");
    }

    public Outcome Greet(Resident neighbour)
    {
        if (neighbour != Aki && neighbour != Mio) return new(false, "Unknown neighbour.");
        if (!neighbour.Chat(Player, neighbour.IsChild ? "Have you seen the tide pools?" : Greetings == 0 ? "Good morning, neighbour." : "Nice to see you again."))
            return new(false, "Come closer while they're awake.");
        Greetings++;
        return new(true, neighbour.IsChild ? "Dad reads about tides. I find the shells!" : neighbour.Reading
            ? $"I’m on page {neighbour.Page}. The tide will turn soon." : neighbour.Surprises > 0
            ? "I keep wondering where my things went." : "I like the shore best before everyone wakes up.");
    }

    public Outcome Invite(Resident who)
    {
        if (who != Aki && who != Mio || !who.Available) return new(false, "I'm in the middle of something.");
        var result = World.Join(Player, who.Actor);
        if (result.Success) { trail.Clear(); Mark(Player.Body); }
        return result;
    }

    public void LetGo()
    {
        if (Companion is not { } who) return;
        World.Release(Player);
        who.EndVisit();
        trail.Clear();
    }

    // Leave a short trail through turns, rather than pulling a companion through
    // the corner of a building. The follower still walks with swept collision.
    private void Mark(FreeWalker leader)
    {
        var point = new Footprint(leader.X, leader.Y, leader.DistanceTravelled);
        if (trail.Count == 0 || trail.Last().Distance + .07 <= point.Distance) trail.Enqueue(point);
    }

    private void Follow(Person leader, Resident follower)
    {
        var body = follower.Actor.Body;
        var lead = leader.Body;
        if (trail.Count > 65 || Math.Abs(body.X - lead.X) > 2.5 || Math.Abs(body.Y - lead.Y) > 2.5)
        {
            if (leader == Player) LetGo(); else Aki.FinishWalk();
            return;
        }
        var budget = Math.Max(body.Speed, lead.Speed) * 1.35 / SimulationClock.DefaultTicksPerRealSecond;
        while (trail.TryPeek(out var p) && lead.DistanceTravelled - p.Distance >= .82 && budget > 1e-7)
        {
            var dx = p.X - body.X;
            var dy = p.Y - body.Y;
            if (Math.Abs(dx) < .001 && Math.Abs(dy) < .001) { trail.Dequeue(); continue; }
            var x = Math.Abs(dx) < .001 ? 0 : Math.Sign(dx);
            var y = Math.Abs(dy) < .001 ? 0 : Math.Sign(dy);
            var step = x * y != 0 ? Math.Min(Math.Abs(dx), Math.Abs(dy)) * Math.Sqrt(2) : Math.Abs(dx) + Math.Abs(dy);
            var before = body.DistanceTravelled;
            body.Advance(Math.Min(step, budget) / body.Speed, x, y);
            var moved = body.DistanceTravelled - before;
            if (moved < 1e-8) break;
            budget -= moved;
        }
    }
}

public sealed record Footprint(double X, double Y, double Distance);
