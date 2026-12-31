using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class ResidentTests
{
    private const string Kitchen = "engawa_cottage_kitchen";
    private const string NextDoor = "next_door";
    private const long Minute = 50;
    private static readonly WorldContentDocument Content = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));
    private static readonly CoastalMap Map = new(Content);

    private static Station Find(PhysicalWorld world, string room, string objectId) =>
        world.Stations.Single(s => s.Definition.RoomId == room && s.Definition.ObjectId == objectId);
    private static Person Traveller(Station station) =>
        new("traveller", new FreeWalker(station.House.World(station.Furniture.InteractionPoint), Map.CanEnter));
    private static (Resident Resident, PhysicalWorld World, Station Table, Station Sink) Scene()
    {
        var world = new PhysicalWorld(Map, Content.Supplies!);
        return (new Resident(Map, world), world, Find(world, NextDoor, "table"), Find(world, NextDoor, "kitchen_sink"));
    }
    private static PhysicalItem Item(PhysicalWorld world, string id) => world.Items.Single(i => i.Id == id);
    private static void AssertAtTable(PhysicalItem item, Station table)
    {
        var place = Assert.IsType<Placed>(item.Place);
        Assert.Equal(table, place.Station);
        Assert.False(place.Stored);
    }

    [Fact]
    public void ResidentStartsAtSeaRemembersCupAndCompletesErrandWithinFiftyMinutes()
    {
        var (resident, world, table, _) = Scene();
        Assert.Equal(new GridPosition(30, 22), resident.Actor.Body.Tile);
        Assert.Contains(resident.Memory.Known, s => s.ItemId == "neighbour_cup" && s.Station == table && !s.Stored);
        Assert.DoesNotContain(resident.Memory.Known, s => s.ItemId == "neighbour_spare");

        resident.Advance(50 * Minute);

        Assert.True(resident.Drinks > 0);
        Assert.True(resident.Meals > 0);
        Assert.Equal(0, resident.Surprises);
        AssertAtTable(Item(world, "neighbour_cup"), table);
        Assert.InRange(resident.Actor.Needs.Thirst, 0, 100);
        Assert.InRange(resident.Actor.Needs.Hunger, 0, 100);
    }

    [Fact]
    public void UnseenRemovalKeepsBeliefUntilApproachThenSurprisesAndUsesSpare()
    {
        var (resident, world, table, _) = Scene();
        var playerKitchenTable = Find(world, Kitchen, "table");
        Assert.True(world.Execute(Traveller(table), new(Verb.Take, Hand.Left, "neighbour_cup", table)).Success);
        Assert.True(world.Execute(Traveller(playerKitchenTable), new(Verb.Place, Hand.Left, "neighbour_cup", playerKitchenTable)).Success);

        Assert.Contains(resident.Memory.Known, s => s.ItemId == "neighbour_cup" && s.Station == table && !s.Stored);
        Assert.DoesNotContain(resident.Memory.Known, s => s.ItemId == "neighbour_spare");
        Assert.Equal(0, resident.Surprises);
        resident.Advance(Minute / 2);
        Assert.Equal(0, resident.Surprises);
        Assert.Contains(resident.Memory.Known, s => s.ItemId == "neighbour_cup" && s.Station == table);

        resident.Advance(50 * Minute - Minute / 2);

        Assert.True(resident.Surprises > 0);
        Assert.True(resident.Drinks > 0);
        AssertAtTable(Item(world, "neighbour_spare"), table);
        Assert.Equal(100, Item(world, "neighbour_spare").Contents!.Value.VolumeMl);
        Assert.DoesNotContain(resident.Memory.Known, s => s.ItemId == "neighbour_cup" && s.Station == table);
        Assert.Equal(playerKitchenTable, Assert.IsType<Placed>(Item(world, "neighbour_cup").Place).Station);
    }

    [Fact]
    public void BothCupsGoneMeansNoDrinksNoTheftBoundedInspectionsAndSomeMeals()
    {
        var (resident, world, table, sink) = Scene();
        var playerAtSink = Traveller(sink);
        Assert.True(world.Execute(Traveller(table), new(Verb.Take, Hand.Left, "neighbour_cup", table)).Success);
        Assert.True(world.Execute(playerAtSink, new(Verb.Open, Hand.Right, Station: sink)).Success);
        Assert.True(world.Execute(playerAtSink, new(Verb.Take, Hand.Right, "neighbour_spare", sink)).Success);
        var travellerItems = world.Items.Where(i => i.Owner == "traveller").ToDictionary(i => i.Id, i => i.Place);

        resident.Advance(6 * 60 * Minute);

        Assert.Equal(0, resident.Drinks);
        Assert.True(resident.Meals > 0);
        Assert.InRange(resident.Inspections, 1, 29);
        Assert.Equal<ItemPlace>(new Held("traveller", Hand.Left), Item(world, "neighbour_cup").Place);
        Assert.Equal<ItemPlace>(new Held("traveller", Hand.Right), Item(world, "neighbour_spare").Place);
        foreach (var (id, place) in travellerItems)
            Assert.Equal(place, Item(world, id).Place);
    }

    [Fact]
    public void MugTakenBetweenInspectionAndPickupIsNeitherDuplicatedNorMagicallyTracked()
    {
        var (resident, world, table, _) = Scene();
        for (var i = 0; i < 25 * Minute && resident.Inspections == 0; i++) resident.Advance(1);
        Assert.Equal(1, resident.Inspections);
        Assert.True(world.CanReach(resident.Actor, table));
        Assert.True(world.Execute(Traveller(table), new(Verb.Take, Hand.Right, "neighbour_cup", table)).Success);
        resident.Advance(12 * Minute);
        Assert.Equal(1, resident.Surprises);
        Assert.Equal(1, resident.Drinks);
        Assert.DoesNotContain(resident.Memory.Known, s => s.ItemId == "neighbour_cup");
        Assert.Equal(new Held("traveller", Hand.Right), Item(world, "neighbour_cup").Place);
    }

    [Fact]
    public void PausesAtOccupiedThresholdButDoesNotDeadlock()
    {
        var (_, world, table, _) = Scene();
        var blocker = new Person("traveller", new(table.House.Door, Map.CanEnter));
        var resident = new Resident(Map, world, blocker);
        var yielded = false;
        for (var i = 0; i < 25 * Minute; i++)
        {
            resident.Advance(1);
            if (resident.Plan == "Give way") yielded = true;
        }
        Assert.True(yielded);
        Assert.Equal(1, resident.Drinks);
    }

    [Fact]
    public void OnlyCommittedConsumptionReducesNeedsAndOnlyByWhatWasAvailable()
    {
        var (_, world, table, sink) = Scene();
        var player = Traveller(table) with { Needs = new(80, 90) };
        Assert.True(world.Execute(player, new(Verb.Take, Hand.Left, "neighbour_cup", table)).Success);
        var drink = new Command(Verb.Drink, Hand.Left, "neighbour_cup", AmountMl: 300);
        Assert.False(world.Execute(player, drink).Success);
        Assert.True(world.Execute(Traveller(sink), new(Verb.Fill, Hand.Left, "neighbour_cup", sink)).Success);
        Assert.True(world.Preview(player, drink).Success);
        Assert.Equal(90, player.Needs.Thirst);
        Assert.True(world.Execute(player, drink).Success);
        Assert.Equal(18, player.Needs.Thirst);
        Assert.True(world.Execute(player, new(Verb.Take, Hand.Right, "neighbour_onigiri", table)).Success);
        Assert.True(world.Execute(player, new(Verb.Eat, Hand.Right, "neighbour_onigiri")).Success);
        Assert.Equal(15, player.Needs.Hunger);
    }

    [Fact]
    public void AdvanceIsChunkIndependentForPositionCountersAndNeeds()
    {
        static Resident RemovedCup()
        {
            var (resident, world, table, _) = Scene();
            var kitchenTable = Find(world, Kitchen, "table");
            Assert.True(world.Execute(Traveller(table), new(Verb.Take, Hand.Left, "neighbour_cup", table)).Success);
            Assert.True(world.Execute(Traveller(kitchenTable), new(Verb.Place, Hand.Left, "neighbour_cup", kitchenTable)).Success);
            return resident;
        }

        var whole = RemovedCup();
        var chunked = RemovedCup();
        const long total = 50 * Minute;
        whole.Advance(total);
        long advanced = 0;
        foreach (var chunk in new long[] { 1, 7, 49, 50, 111, 333, 700, 1249 })
        {
            chunked.Advance(chunk);
            advanced += chunk;
        }

        Assert.Equal(total, advanced);
        Assert.True(whole.Drinks > 0 && whole.Surprises > 0);
        Assert.Equal(whole.Actor.Body.Tile, chunked.Actor.Body.Tile);
        Assert.InRange(Math.Abs(whole.Actor.Body.X - chunked.Actor.Body.X), 0.0, 1e-9);
        Assert.InRange(Math.Abs(whole.Actor.Body.Y - chunked.Actor.Body.Y), 0.0, 1e-9);
        Assert.Equal((whole.Drinks, whole.Meals, whole.Surprises, whole.Inspections),
            (chunked.Drinks, chunked.Meals, chunked.Surprises, chunked.Inspections));
        Assert.InRange(Math.Abs(whole.Actor.Needs.Hunger - chunked.Actor.Needs.Hunger), 0.0, 1e-9);
        Assert.InRange(Math.Abs(whole.Actor.Needs.Thirst - chunked.Actor.Needs.Thirst), 0.0, 1e-9);
    }
}
