using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class PhysicalWorldTests
{
    private const string Kitchen = "engawa_cottage_kitchen";
    private const string NextDoor = "next_door";
    private static readonly WorldContentDocument Content = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));
    private static readonly CoastalMap Map = new(Content);
    private static Station Find(PhysicalWorld world, string room, string objectId) =>
        world.Stations.Single(s => s.Definition.RoomId == room && s.Definition.ObjectId == objectId);
    private static Person Actor(string id, Station station) =>
        new(id, new FreeWalker(station.House.World(station.Furniture.InteractionPoint), Map.CanEnter));
    private static (PhysicalWorld World, Station Table, Station Sink, Person AtTable, Person AtSink) KitchenWorld()
    {
        var world = new PhysicalWorld(Map, Content.Supplies!);
        var table = Find(world, Kitchen, "table");
        var sink = Find(world, Kitchen, "kitchen_sink");
        return (world, table, sink, Actor("traveller", table), Actor("traveller", sink));
    }
    private static int Volume(PhysicalWorld world, Person actor, Hand hand) =>
        world.InHand(actor, hand)!.Contents!.Value.VolumeMl;
    private static string Snapshot(PhysicalWorld world) =>
        string.Join("|", world.Stations.Select(s => world.IsOpen(s))) + "|" +
        string.Join("|", world.Items.OrderBy(i => i.Id).Select(i => $"{i.Id}:{i.Owner}:{i.Place}:{i.Contents?.VolumeMl}"));

    [Fact]
    public void CupCycleKeepsIdentityOwnerVolumesAndFullHandRules()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Fill, Hand.Left, "blue_cup", sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Right, "coral_cup", table)).Success);
        Assert.False(world.Execute(atSink, new(Verb.Fill, Hand.Left, "blue_cup", sink)).Success);
        Assert.Equal(250, Volume(world, atSink, Hand.Left));
        Assert.True(world.Execute(atSink, new(Verb.Drink, Hand.Left, "blue_cup", AmountMl: 60)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "coral_cup", AmountMl: 120)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Place, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Place, Hand.Right, "coral_cup", table)).Success);
        var blue = world.At(new Placed(table, 0, false))!;
        var coral = world.At(new Placed(table, 1, false))!;
        Assert.Equal(("blue_cup", "traveller", 70), (blue.Id, blue.Owner!, blue.Contents!.Value.VolumeMl));
        Assert.Equal(("coral_cup", "traveller", 120), (coral.Id, coral.Owner!, coral.Contents!.Value.VolumeMl));
        Assert.Null(world.InHand(atTable, Hand.Left)); Assert.Null(world.InHand(atTable, Hand.Right));
        Assert.Equal(Content.Supplies!.Items.Count, world.Items.Count());
    }
    [Fact]
    public void PourClampsAndFullCupRejectsWithoutMutation()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Fill, Hand.Left, "blue_cup", sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Right, "coral_cup", table)).Success);
        var before = Snapshot(world);
        Assert.False(world.Execute(atTable, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "blue_cup")).Success);
        Assert.False(world.Execute(atTable, new(Verb.Eat, Hand.Left, "blue_cup")).Success);
        Assert.Equal(before, Snapshot(world));
        Assert.True(world.Execute(atTable, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "coral_cup", AmountMl: 1000)).Success);
        Assert.Equal((70, 180), (Volume(world, atTable, Hand.Left), Volume(world, atTable, Hand.Right)));
        Assert.False(world.Execute(atTable, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "coral_cup", AmountMl: 30)).Success);
        Assert.Equal((70, 180), (Volume(world, atTable, Hand.Left), Volume(world, atTable, Hand.Right)));
        Assert.True(world.Execute(atTable, new(Verb.Drink, Hand.Right, "coral_cup", AmountMl: 30)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "coral_cup", AmountMl: 100)).Success);
        Assert.Equal((40, 180), (Volume(world, atTable, Hand.Left), Volume(world, atTable, Hand.Right)));
        Assert.True(world.Execute(atTable, new(Verb.Drink, Hand.Right, "coral_cup", AmountMl: 100)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "coral_cup", AmountMl: 1000)).Success);
        Assert.Equal((0, 120), (Volume(world, atTable, Hand.Left), Volume(world, atTable, Hand.Right)));
    }
    [Fact]
    public void StorageRequiresReachOpenStateAndFreeHand()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        var far = Actor("traveller", Find(world, NextDoor, "table"));
        Assert.False(world.Execute(atTable, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.False(world.Execute(atTable, new(Verb.Take, Hand.Left, "straw_hat", sink)).Success);
        Assert.False(world.Execute(far, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.False(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: table)).Success);
        Assert.False(world.IsOpen(sink));
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.IsOpen(sink));
        Assert.False(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Take, Hand.Left, "straw_hat", sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Close, Hand.Right, Station: sink)).Success);
        Assert.False(world.IsOpen(sink));
        Assert.False(world.Execute(atSink, new(Verb.Store, Hand.Left, "straw_hat", sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Right, Station: sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Store, Hand.Left, "straw_hat", sink)).Success);
        Assert.Equal("straw_hat", world.At(new Placed(sink, 0, true))!.Id);
        Assert.Null(world.InHand(atSink, Hand.Left));
        Assert.True(world.Execute(atSink, new(Verb.Close, Hand.Left, Station: sink)).Success);
        Assert.False(world.IsOpen(sink));
    }
    [Fact]
    public void EatWearRemoveAndSwitchHandFollowRules()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        var otherSink = Find(world, NextDoor, "kitchen_sink");
        var atOther = Actor("traveller", otherSink);
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "rice_ball", table)).Success);
        var beforeEat = Snapshot(world);
        Assert.True(world.Preview(atTable, new(Verb.Eat, Hand.Left, "rice_ball")).Success);
        Assert.Equal(beforeEat, Snapshot(world));
        Assert.True(world.Execute(atTable, new(Verb.Eat, Hand.Left, "rice_ball")).Success);
        Assert.DoesNotContain(world.Items, item => item.Id == "rice_ball");
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Take, Hand.Left, "straw_hat", sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Wear, Hand.Left, "straw_hat")).Success);
        Assert.Equal("straw_hat", world.At(new Worn("traveller", WearSlot.Head))!.Id);
        Assert.True(world.Execute(atOther, new(Verb.Open, Hand.Left, Station: otherSink)).Success);
        Assert.True(world.Execute(atOther, new(Verb.Take, Hand.Left, "neighbour_hat", otherSink)).Success);
        Assert.False(world.Execute(atOther, new(Verb.Wear, Hand.Left, "neighbour_hat")).Success);
        Assert.False(world.Execute(atSink, new(Verb.Remove, Hand.Left, "straw_hat")).Success);
        Assert.True(world.Execute(atSink, new(Verb.SwitchHand, Hand.Left, "neighbour_hat")).Success);
        Assert.True(world.Execute(atSink, new(Verb.Remove, Hand.Left, "straw_hat")).Success);
        Assert.True(world.Execute(atSink, new(Verb.Wear, Hand.Right, "neighbour_hat")).Success);
        Assert.Equal("neighbour_hat", world.At(new Worn("traveller", WearSlot.Head))!.Id);
    }
    [Fact]
    public void PreviewDoesNotMutateWorldState()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Fill, Hand.Left, "blue_cup", sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Right, Station: sink)).Success);
        Assert.True(world.Preview(atSink, new(Verb.Close, Hand.Right, Station: sink)).Success);
        Assert.True(world.IsOpen(sink));
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Right, "coral_cup", table)).Success);
        var before = Snapshot(world);
        Assert.True(world.Preview(atTable, new(Verb.Place, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Preview(atTable, new(Verb.Drink, Hand.Left, "blue_cup", AmountMl: 50)).Success);
        Assert.True(world.Preview(atTable, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "coral_cup", AmountMl: 100)).Success);
        Assert.True(world.Preview(atSink, new(Verb.Store, Hand.Left, "blue_cup", sink)).Success);
        Assert.True(world.Preview(atSink, new(Verb.Empty, Hand.Left, "blue_cup", sink)).Success);
        Assert.Equal(before, Snapshot(world));
    }
    [Fact]
    public void ActorContentionAndStaleActorRevalidateOnExecute()
    {
        var (world, table, sink, traveller, _) = KitchenWorld();
        var neighbour = Actor("neighbour", table);
        var take = new Command(Verb.Take, Hand.Left, "blue_cup", table);
        Assert.True(world.Preview(traveller, take).Success);
        Assert.True(world.Execute(neighbour, take).Success);
        Assert.Equal(("blue_cup", "traveller"), (world.InHand(neighbour, Hand.Left)!.Id, world.InHand(neighbour, Hand.Left)!.Owner!));
        Assert.False(world.Execute(traveller, take).Success);
        var open = new Command(Verb.Open, Hand.Left, Station: sink);
        var travellerAtSink = Actor("traveller", sink);
        var neighbourAtSink = Actor("neighbour", sink);
        Assert.True(world.Preview(travellerAtSink, open).Success);
        Assert.False(world.IsOpen(sink));
        Assert.True(world.Execute(neighbourAtSink, open).Success);
        Assert.False(world.Execute(travellerAtSink, open).Success);
        var staleTake = new Command(Verb.Take, Hand.Left, "rice_ball", table);
        Assert.True(world.Preview(traveller, staleTake).Success);
        Assert.False(world.Execute(travellerAtSink, staleTake).Success);
        Assert.Equal("rice_ball", world.At(new Placed(table, 2, false))!.Id);
    }
    [Fact]
    public void CapacityLimitsFailSafelyForHandsAndSurfaces()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Right, "coral_cup", table)).Success);
        var before = Snapshot(world);
        Assert.False(world.Execute(atTable, new(Verb.Take, Hand.Left, "rice_ball", table)).Success);
        Assert.False(world.Execute(atTable, new(Verb.Take, Hand.Right, "rice_ball", table)).Success);
        Assert.Equal(before, Snapshot(world));
        Assert.Equal("rice_ball", world.At(new Placed(table, 2, false))!.Id);
        Assert.True(world.Execute(atTable, new(Verb.Place, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Place, Hand.Right, "coral_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Take, Hand.Left, "stored_cup", sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Place, Hand.Left, "stored_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Take, Hand.Left, "straw_hat", sink)).Success);
        Assert.Equal(4, world.Items.Count(i => i.Place is Placed p && p.Station == table && !p.Stored));
        var full = Snapshot(world);
        Assert.False(world.Execute(atTable, new(Verb.Place, Hand.Left, "straw_hat", table)).Success);
        Assert.Equal(full, Snapshot(world));
        Assert.Equal("straw_hat", world.InHand(atTable, Hand.Left)!.Id);
        Assert.Equal("stored_cup", world.At(new Placed(table, 3, false))!.Id);
    }
}
