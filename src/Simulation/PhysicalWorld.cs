namespace ProjectEngawa.Simulation;

public enum Hand { Left, Right }
public enum Verb { Take, Place, Store, Open, Close, SwitchHand, Fill, Drink, Empty, Pour, Eat, Wear, Remove }

public sealed record Person(string Id, FreeWalker Body)
{
    public Needs Needs { get; init; } = new();
}
public sealed record Station(FixtureDefinition Definition, House House, InteractiveObjectDefinition Furniture)
{
    public GridPosition Origin => House.World(Furniture.Position);

    public double DistanceTo(Person actor)
    {
        if (!House.Contains(actor.Body.Tile)) return double.PositiveInfinity;
        var x = actor.Body.X;
        var y = actor.Body.Y;
        var dx = x - Math.Clamp(x, Origin.X, Origin.X + Furniture.Width);
        var dy = y - Math.Clamp(y, Origin.Y, Origin.Y + Furniture.Height);
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

// A portable object is in exactly one place. Hands, surfaces and cupboards are
// views of this state, never separate inventories that can get out of sync.
public abstract record ItemPlace;
public sealed record Held(string PersonId, Hand Hand) : ItemPlace;
public sealed record Worn(string PersonId, WearSlot Slot) : ItemPlace;
public sealed record Placed(Station Station, int Slot, bool Stored) : ItemPlace;
public sealed record PhysicalItem(string Id, ItemDefinition Definition, string? Owner, ItemPlace Place, Vessel? Contents);

public sealed record Command(Verb Verb, Hand Hand, string? ItemId = null, Station? Station = null,
    string? TargetId = null, int AmountMl = 100);
public readonly record struct Outcome(bool Success, string Message);

/// <summary>Shared physical actions for people in this world. Preview never mutates state;
/// execution repeats the same checks, including reach and possession.</summary>
public sealed partial class PhysicalWorld
{
    public event Action<Person, Command, PhysicalItem?>? Committed;
    private readonly Dictionary<string, PhysicalItem> items = [];
    private readonly Dictionary<string, ItemDefinition> seedDefinitions = [];
    private readonly HashSet<Station> open = [];
    private readonly CoastalMap map;
    public IReadOnlyList<Station> Stations { get; }
    public IEnumerable<PhysicalItem> Items => items.Values;
    public long Revision { get; private set; }
    // Initial household knowledge is authored, not a scan of the current world.
    internal IReadOnlyList<Sighting> InitialSurfaces { get; }

    public PhysicalWorld(CoastalMap map, PhysicalContent content)
    {
        this.map = map;
        var areas = map.FurnishingAreas.ToArray();
        var errors = content.Validate(areas.Select(h => h.Room).ToArray());
        if (errors.Count != 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        var fixtures = content.Fixtures.ToDictionary(f => (f.RoomId, f.ObjectId), f =>
        {
            var house = areas.Single(h => h.Room.Id == f.RoomId);
            return new Station(f, house, house.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Id == f.ObjectId));
        });
        Stations = fixtures.Values.ToArray();
        var definitions = content.Definitions.ToDictionary(d => d.Id);
        foreach (var seed in content.Items)
        {
            var definition = definitions[seed.DefinitionId];
            seedDefinitions[seed.Id] = definition;
            var place = new Placed(fixtures[(seed.RoomId, seed.ObjectId)], seed.Slot, seed.Stored);
            items.Add(seed.Id, new(seed.Id, definition, seed.Owner, place,
                definition.CapacityMl > 0 ? new Vessel(definition.CapacityMl) : null));
        }
        InitialSurfaces = items.Values.Where(i => i.Place is Placed { Stored: false })
            .Select(i => new Sighting(i.Id, i.Definition, ((Placed)i.Place).Station, false, 0)).ToArray();
    }

    // Memories refer to seed identities even after an edible item has been eaten.
    internal ItemDefinition? SeedDefinition(string id) => seedDefinitions.GetValueOrDefault(id);
    public PhysicalItem? At(ItemPlace place) => items.Values.FirstOrDefault(i => i.Place == place);
    public PhysicalItem? InHand(Person actor, Hand hand) => At(new Held(actor.Id, hand));
    public bool HandFree(Person actor, Hand hand) => InHand(actor, hand) is null && !Linked(actor, hand);
    public bool HasFreeHand(Person actor) => HandFree(actor, Hand.Left) || HandFree(actor, Hand.Right);
    public bool IsOpen(Station station) => open.Contains(station);

    public bool CanReach(Person actor, Station station)
    {
        if (!Stations.Contains(station) || station.DistanceTo(actor) > 1.05) return false;
        // A permissive or outdoor placement whose authored approach tile is
        // blocked uses its own footprint cell as a placeholder port and cannot
        // be used. Strict rooms already guarantee an open adjacent marker.
        if ((station.House.Room.AllowBlocked || station.House.IsOutdoor) &&
            !map.CanEnter(station.House.World(station.Furniture.InteractionPoint)))
            return false;
        // The nearest occupied cell must share an edge with the actor's cell or
        // have a clear diagonal approach. Do not reach through furniture corners.
        var p = actor.Body.Tile;
        var origin = station.Origin;
        var x = Math.Clamp(p.X, origin.X, origin.X + station.Furniture.Width - 1);
        var y = Math.Clamp(p.Y, origin.Y, origin.Y + station.Furniture.Height - 1);
        return Math.Abs(x - p.X) <= 1 && Math.Abs(y - p.Y) <= 1 &&
            (p.X == x || p.Y == y || (map.CanEnter(new(p.X, y)) && map.CanEnter(new(x, p.Y))));
    }

    public Outcome Preview(Person actor, Command command) => Apply(actor, command, false);
    public Outcome Execute(Person actor, Command command)
    {
        var before = command.ItemId is { } id ? items.GetValueOrDefault(id) : null;
        var result = Apply(actor, command, true);
        if (result.Success)
        {
            Revision++;
            Committed?.Invoke(actor, command, before);
        }
        return result;
    }

    private Outcome Apply(Person actor, Command command, bool commit)
    {
        static Outcome Fail(string reason) => new(false, reason);
        static Outcome Ok(string message) => new(true, message);
        var (verb, hand, id, station, target, amount) = command;
        if (!Enum.IsDefined(hand)) return Fail("Unknown hand.");
        var here = new Held(actor.Id, hand);
        var other = new Held(actor.Id, hand == Hand.Left ? Hand.Right : Hand.Left);
        var current = At(here);
        var second = At(other);
        if (Linked(actor, hand) && verb is not (Verb.Open or Verb.Close)) return Fail("Holding hands.");
        var item = id is null ? null : items.GetValueOrDefault(id);
        if (verb is Verb.Take or Verb.Place or Verb.Store or Verb.Open or Verb.Close or Verb.Fill or Verb.Empty)
        {
            if (station is null || !CanReach(actor, station)) return Fail("Move closer first.");
            var fixture = station.Definition;
            if (verb is Verb.Open or Verb.Close)
            {
                if (fixture.StorageSlots == 0) return Fail("No cupboard here.");
                if (!HasFreeHand(actor)) return Fail("Free a hand for the cupboard.");
                if (IsOpen(station) == (verb == Verb.Open)) return Fail("Cupboard already in that state.");
                if (commit)
                {
                    if (verb == Verb.Open) open.Add(station);
                    else open.Remove(station);
                }
                return Ok(verb == Verb.Open ? "Opened the cupboard." : "Closed the cupboard.");
            }
        }

        if (item is null) return Fail("Item is no longer there.");
        var name = item.Definition.Name;
        Outcome Change(PhysicalItem updated, string message)
        {
            if (commit) items[item.Id] = updated;
            return Ok(message);
        }

        if (verb is Verb.Take or Verb.Remove)
        {
            if (current is not null) return Fail($"{hand} hand is full.");
            if (verb == Verb.Take)
            {
                if (item.Place is not Placed place || place.Station != station) return Fail("Item has moved.");
                if (place.Stored && !IsOpen(place.Station)) return Fail("Open the cupboard first.");
            }
            else if (item.Place is not Worn worn || worn.PersonId != actor.Id) return Fail("Not wearing that.");
            return Change(item with { Place = here }, $"{name} in {hand.ToString().ToLowerInvariant()} hand.");
        }

        if (item.Place != here) return Fail("Not in that hand.");
        switch (verb)
        {
            case Verb.SwitchHand:
                if (!HandFree(actor, other.Hand)) return Fail("Other hand is full.");
                return Change(item with { Place = other }, $"Moved {name} to the other hand.");
            case Verb.Store:
            case Verb.Place:
                var stored = verb == Verb.Store;
                var slots = stored ? station!.Definition.StorageSlots : station!.Definition.SurfaceSlots;
                if (slots == 0) return Fail("No suitable space here.");
                if (stored && !IsOpen(station)) return Fail("Open the cupboard first.");
                for (var slot = 0; slot < slots; slot++)
                {
                    var destination = new Placed(station, slot, stored);
                    if (At(destination) is null)
                        return Change(item with { Place = destination }, stored ? $"Stored {name}." : $"Set down {name}.");
                }
                return Fail(stored ? "Cupboard is full." : "Surface is full.");
            case Verb.Wear:
                if (item.Definition.Wear is not { } slotType) return Fail("Not wearable.");
                var worn = new Worn(actor.Id, slotType);
                if (At(worn) is not null) return Fail($"{slotType} slot occupied.");
                return Change(item with { Place = worn }, $"Put on {name}.");
            case Verb.Eat:
                if (!item.Definition.Edible) return Fail("Not food.");
                if (commit)
                {
                    items.Remove(item.Id);
                    actor.Needs.Eat();
                }
                return Ok($"Ate {name}.");
        }

        if (item.Contents is not { } vessel) return Fail("Not a vessel.");
        if ((verb is Verb.Fill or Verb.Empty) && !station!.Definition.Tap) return Fail("Find a sink.");
        if (verb == Verb.Fill)
        {
            if (!HandFree(actor, other.Hand)) return Fail("Free a hand for the tap.");
            if (vessel.VolumeMl == vessel.CapacityMl) return Fail("Already full.");
            return Change(item with { Contents = vessel.Fill() }, $"Filled {name} to {vessel.CapacityMl} ml.");
        }
        if (vessel.VolumeMl == 0) return Fail("Already empty.");
        if (verb == Verb.Empty)
            return Change(item with { Contents = vessel.Remove(vessel.VolumeMl) }, $"Emptied {name}.");
        if (amount <= 0) return Fail("Choose a positive amount.");
        if (verb == Verb.Drink)
        {
            var after = vessel.Remove(amount);
            if (commit) actor.Needs.Drink(vessel.VolumeMl - after.VolumeMl);
            return Change(item with { Contents = after }, $"Drank {vessel.VolumeMl - after.VolumeMl} ml of water.");
        }
        if (verb != Verb.Pour || second?.Contents is not { } into || second.Id != target)
            return Fail("Hold a second cup to pour.");
        var transfer = vessel.PourInto(into, amount);
        if (transfer.MovedMl == 0) return Fail("Other cup is full.");
        if (commit) items[second.Id] = second with { Contents = transfer.Destination };
        return Change(item with { Contents = transfer.Source }, $"Poured {transfer.MovedMl} ml into {second.Definition.Name}.");
    }
}
