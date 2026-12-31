using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class ItemMemoryTests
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

    private static Sighting Known(ItemMemory memory, string itemId) =>
        memory.Known.Single(s => s.ItemId == itemId);

    private static (PhysicalWorld World, Station Table, Station Sink, Person AtTable, Person AtSink) KitchenWorld()
    {
        var world = new PhysicalWorld(Map, Content.Supplies!);
        var table = Find(world, Kitchen, "table");
        var sink = Find(world, Kitchen, "kitchen_sink");
        return (world, table, sink, Actor("traveller", table), Actor("traveller", sink));
    }

    [Fact]
    public void InspectLearnsOnlyTheObservedPartAndReportsUnseenMovement()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        var memory = new ItemMemory();

        Assert.Empty(memory.Known);
        Assert.Empty(memory.Inspect(world, atTable, table, stored: false, tick: 10));
        Assert.Equal(3, memory.Known.Count());
        var blue = Known(memory, "blue_cup");
        Assert.Equal(("cup", table, false, 10L), (blue.Definition.Id, blue.Station, blue.Stored, blue.SeenAt));
        Assert.All(memory.Known, s => Assert.Equal((table, false, 10L), (s.Station, s.Stored, s.SeenAt)));

        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Store, Hand.Left, "blue_cup", sink)).Success);

        var moved = Assert.Single(memory.Inspect(world, atTable, table, stored: false, tick: 20));
        Assert.Equal(new Sighting("blue_cup", blue.Definition, table, false, 10), moved);
        Assert.DoesNotContain(memory.Known, s => s.ItemId == "blue_cup");
        Assert.Equal(2, memory.Known.Count());
        Assert.All(memory.Known, s => Assert.Equal((table, false, 20L), (s.Station, s.Stored, s.SeenAt)));

        Assert.Empty(memory.Inspect(world, atSink, sink, stored: true, tick: 30));
        Assert.Equal(6, memory.Known.Count());
        var seenStored = Known(memory, "blue_cup");
        Assert.Equal((sink, true, 30L), (seenStored.Station, seenStored.Stored, seenStored.SeenAt));
        Assert.Equal(20L, Known(memory, "coral_cup").SeenAt);

        Assert.True(world.Execute(atSink, new(Verb.Take, Hand.Left, "straw_hat", sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Place, Hand.Left, "straw_hat", table)).Success);
        var hat = world.Items.Single(i => i.Id == "straw_hat").Definition;

        var gone = Assert.Single(memory.Inspect(world, atSink, sink, stored: true, tick: 40));
        Assert.Equal(new Sighting("straw_hat", hat, sink, true, 30), gone);
        Assert.DoesNotContain(memory.Known, s => s.ItemId == "straw_hat");
        Assert.Equal(5, memory.Known.Count());
        Assert.Equal(20L, Known(memory, "coral_cup").SeenAt);
        Assert.All(memory.Known.Where(s => s.Station == sink),
            s => Assert.Equal((sink, true, 40L), (s.Station, s.Stored, s.SeenAt)));

        Assert.Empty(memory.Inspect(world, atTable, table, stored: false, tick: 50));
        Assert.Equal(new Sighting("straw_hat", hat, table, false, 50), Known(memory, "straw_hat"));
        Assert.Equal(50L, Known(memory, "rice_ball").SeenAt);
        Assert.Equal(40L, Known(memory, "blue_cup").SeenAt);
        Assert.Equal(40L, Known(memory, "stored_cup").SeenAt);
    }

    [Fact]
    public void ClosedOrUnreachablePartsAreNotObservedAndKeepOldMemories()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        var far = Actor("traveller", Find(world, NextDoor, "table"));
        var memory = new ItemMemory();

        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.Empty(memory.Inspect(world, atSink, sink, stored: true, tick: 5));
        var before = memory.Known.ToArray();
        Assert.Equal(3, before.Count());

        Assert.True(world.Execute(atSink, new(Verb.Close, Hand.Right, Station: sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Take, Hand.Left, "straw_hat", sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Close, Hand.Right, Station: sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Place, Hand.Left, "straw_hat", table)).Success);
        var hat = world.Items.Single(i => i.Id == "straw_hat").Definition;

        Assert.Empty(memory.Inspect(world, atSink, sink, stored: true, tick: 10));
        Assert.Equal<Sighting>(before, memory.Known.ToArray());
        Assert.Empty(memory.Inspect(world, far, sink, stored: true, tick: 11));
        Assert.Equal<Sighting>(before, memory.Known.ToArray());

        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.Empty(memory.Inspect(world, far, sink, stored: true, tick: 12));
        Assert.Equal<Sighting>(before, memory.Known.ToArray());

        var contradicted = Assert.Single(memory.Inspect(world, atSink, sink, stored: true, tick: 13));
        Assert.Equal(new Sighting("straw_hat", hat, sink, true, 5), contradicted);
        Assert.DoesNotContain(memory.Known, s => s.ItemId == "straw_hat");
        Assert.Equal(2, memory.Known.Count());
        Assert.All(memory.Known, s => Assert.Equal((sink, true, 13L), (s.Station, s.Stored, s.SeenAt)));

        Assert.Empty(memory.Inspect(world, atTable, table, stored: false, tick: 20));
        var riceBall = world.Items.Single(i => i.Id == "rice_ball").Definition;
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "rice_ball", table)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Eat, Hand.Left, "rice_ball")).Success);
        Assert.Empty(memory.Inspect(world, far, table, stored: false, tick: 30));
        Assert.Equal((table, false, 20L), (Known(memory, "rice_ball").Station, Known(memory, "rice_ball").Stored, Known(memory, "rice_ball").SeenAt));

        var eaten = Assert.Single(memory.Inspect(world, atTable, table, stored: false, tick: 40));
        Assert.Equal(new Sighting("rice_ball", riceBall, table, false, 20), eaten);
        Assert.Equal(13L, Known(memory, "stored_cup").SeenAt);
        Assert.Equal(40L, Known(memory, "blue_cup").SeenAt);
    }

    [Fact]
    public void SeparateMindsLearnIndependently()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        var traveller = new ItemMemory();
        var neighbour = new ItemMemory();
        var cup = world.Items.Single(i => i.Id == "blue_cup").Definition;

        Assert.Empty(traveller.Inspect(world, atTable, table, stored: false, tick: 10));
        Assert.Empty(neighbour.Known);

        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Store, Hand.Left, "blue_cup", sink)).Success);

        Assert.Empty(neighbour.Inspect(world, atTable, table, stored: false, tick: 20));
        Assert.Equal(2, neighbour.Known.Count());
        Assert.All(neighbour.Known, s => Assert.Equal((table, false, 20L), (s.Station, s.Stored, s.SeenAt)));

        var moved = Assert.Single(traveller.Inspect(world, atTable, table, stored: false, tick: 21));
        Assert.Equal(new Sighting("blue_cup", cup, table, false, 10), moved);
        Assert.Equal(2, traveller.Known.Count());
        Assert.Equal(20L, Known(neighbour, "coral_cup").SeenAt);

        Assert.Empty(traveller.Inspect(world, atSink, sink, stored: true, tick: 22));
        Assert.Equal(6, traveller.Known.Count());
        Assert.Equal(2, neighbour.Known.Count());
        Assert.DoesNotContain(neighbour.Known, s => s.Station == sink);

        traveller.Forget("coral_cup");
        Assert.DoesNotContain(traveller.Known, s => s.ItemId == "coral_cup");
        Assert.Equal("coral_cup", Known(neighbour, "coral_cup").ItemId);

        Assert.Empty(traveller.Inspect(world, atTable, table, stored: false, tick: 23));
        Assert.Equal(23L, Known(traveller, "coral_cup").SeenAt);
        Assert.Equal(20L, Known(neighbour, "coral_cup").SeenAt);
    }

    [Fact]
    public void RememberSeedsAndForgetClearsOnlyThatItem()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        var memory = new ItemMemory();
        var cup = world.Items.Single(i => i.Id == "blue_cup").Definition;
        var mug = world.Items.Single(i => i.Id == "coral_cup").Definition;

        memory.Remember(new Sighting("blue_cup", cup, table, false, 3));
        memory.Remember(new Sighting("blue_cup", cup, table, false, 4));
        Assert.Equal(new Sighting("blue_cup", cup, table, false, 4), Assert.Single(memory.Known));

        memory.Remember(new Sighting("coral_cup", mug, table, false, 2));
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.True(world.Execute(atTable, new(Verb.Take, Hand.Left, "blue_cup", table)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Store, Hand.Left, "blue_cup", sink)).Success);

        var contradicted = Assert.Single(memory.Inspect(world, atTable, table, stored: false, tick: 10));
        Assert.Equal(new Sighting("blue_cup", cup, table, false, 4), contradicted);
        Assert.Equal(new Sighting("coral_cup", mug, table, false, 10), Known(memory, "coral_cup"));
        Assert.Equal(2, memory.Known.Count());
        Assert.DoesNotContain(memory.Known, s => s.ItemId == "blue_cup");

        memory.Forget("coral_cup");
        memory.Forget("coral_cup");
        memory.Forget("never_seen");
        Assert.Single(memory.Known);

        Assert.Empty(memory.Inspect(world, atTable, table, stored: false, tick: 11));
        Assert.Equal(2, memory.Known.Count());
        Assert.Equal(11L, Known(memory, "coral_cup").SeenAt);
        Assert.Equal(11L, Known(memory, "rice_ball").SeenAt);
    }

    [Fact]
    public void SurfaceAndStorageMemoriesAreSeparatePartsOfOneStation()
    {
        var (world, _, sink, _, atSink) = KitchenWorld();
        var memory = new ItemMemory();
        var hat = world.Items.Single(i => i.Id == "straw_hat").Definition;
        var onigiri = world.Items.Single(i => i.Id == "stored_onigiri").Definition;

        memory.Remember(new Sighting("straw_hat", hat, sink, true, 1));
        memory.Remember(new Sighting("stored_onigiri", onigiri, sink, false, 2));
        Assert.False(world.IsOpen(sink));

        var surface = Assert.Single(memory.Inspect(world, atSink, sink, stored: false, tick: 5));
        Assert.Equal(new Sighting("stored_onigiri", onigiri, sink, false, 2), surface);
        Assert.Equal(new Sighting("straw_hat", hat, sink, true, 1), Assert.Single(memory.Known));

        Assert.Empty(memory.Inspect(world, atSink, sink, stored: true, tick: 6));
        Assert.Equal(new Sighting("straw_hat", hat, sink, true, 1), Assert.Single(memory.Known));

        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.Empty(memory.Inspect(world, atSink, sink, stored: true, tick: 7));
        Assert.Equal(3, memory.Known.Count());
        Assert.All(memory.Known, s => Assert.Equal((sink, true, 7L), (s.Station, s.Stored, s.SeenAt)));
        Assert.Equal(new Sighting("straw_hat", hat, sink, true, 7), Known(memory, "straw_hat"));
    }

    [Fact]
    public void RemoteChangesAreNotReactedToUntilThatPartIsInspected()
    {
        var (world, table, sink, atTable, atSink) = KitchenWorld();
        var nextTable = Find(world, NextDoor, "table");
        var atNext = Actor("neighbour", nextTable);
        var memory = new ItemMemory();
        var nextCup = world.Items.Single(i => i.Id == "neighbour_cup").Definition;

        Assert.Empty(memory.Inspect(world, atTable, table, stored: false, tick: 10));
        Assert.True(world.Execute(atSink, new(Verb.Open, Hand.Left, Station: sink)).Success);
        Assert.Empty(memory.Inspect(world, atSink, sink, stored: true, tick: 11));
        memory.Remember(new Sighting("neighbour_cup", nextCup, nextTable, false, 1));
        var onigiri = world.Items.Single(i => i.Id == "stored_onigiri").Definition;

        Assert.True(world.Execute(atSink, new(Verb.Take, Hand.Left, "stored_onigiri", sink)).Success);
        Assert.True(world.Execute(atSink, new(Verb.Eat, Hand.Left, "stored_onigiri")).Success);
        Assert.True(world.Execute(atNext, new(Verb.Take, Hand.Left, "neighbour_cup", nextTable)).Success);

        Assert.Empty(memory.Inspect(world, atTable, table, stored: false, tick: 20));
        Assert.Equal(7, memory.Known.Count());
        Assert.Equal(new Sighting("stored_onigiri", onigiri, sink, true, 11), Known(memory, "stored_onigiri"));
        Assert.Equal(new Sighting("neighbour_cup", nextCup, nextTable, false, 1), Known(memory, "neighbour_cup"));
        Assert.Equal(20L, Known(memory, "blue_cup").SeenAt);

        var contradicted = Assert.Single(memory.Inspect(world, atSink, sink, stored: true, tick: 30));
        Assert.Equal(new Sighting("stored_onigiri", onigiri, sink, true, 11), contradicted);
        Assert.Equal(20L, Known(memory, "blue_cup").SeenAt);
        Assert.Equal(30L, Known(memory, "straw_hat").SeenAt);
        Assert.Equal(1L, Known(memory, "neighbour_cup").SeenAt);

        Assert.Empty(memory.Inspect(world, atTable, table, stored: false, tick: 40));
        Assert.Equal(1L, Known(memory, "neighbour_cup").SeenAt);

        var taken = Assert.Single(memory.Inspect(world, atNext, nextTable, stored: false, tick: 50));
        Assert.Equal(new Sighting("neighbour_cup", nextCup, nextTable, false, 1), taken);
        Assert.DoesNotContain(memory.Known, s => s.ItemId == "neighbour_cup");
        Assert.Equal(50L, Known(memory, "neighbour_onigiri").SeenAt);
        Assert.Equal(40L, Known(memory, "coral_cup").SeenAt);
    }
}
