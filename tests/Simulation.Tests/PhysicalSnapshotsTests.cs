using System.Text.Json;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class PhysicalSnapshotsTests
{
    private const string Kitchen = "engawa_cottage_kitchen";
    private const string NextDoor = "next_door";

    private static readonly WorldContentDocument Document = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));
    private static readonly CoastalMap Map = new(Document);

    // The map comes from the generated world, but these tests build their own small deterministic
    // household so they keep covering surfaces, cupboards, food, cups and wearables regardless of
    // future content additions such as extra stored food or shelves.
    private static readonly ItemDefinition[] Definitions =
    [
        new("cup", "Blue cup", "cup_blue", CapacityMl: 250),
        new("mug", "Coral mug", "cup_coral", CapacityMl: 180),
        new("onigiri", "Onigiri", "onigiri", Edible: true),
        new("straw_hat", "Straw hat", "hat", Wear: WearSlot.Head)
    ];

    private static readonly FixtureDefinition[] Fixtures =
    [
        new(Kitchen, "table", "Table", SurfaceSlots: 4),
        new(Kitchen, "kitchen_sink", "Kitchen sink", StorageSlots: 4, Tap: true),
        new(NextDoor, "table", "Table", SurfaceSlots: 4),
        new(NextDoor, "kitchen_sink", "Kitchen sink", StorageSlots: 4, Tap: true)
    ];

    private static readonly ItemSeed[] Seeds =
    [
        new("blue_cup", "cup", Kitchen, "table", 0, Owner: "traveller"),
        new("coral_cup", "mug", Kitchen, "table", 1, Owner: "traveller"),
        new("rice_ball", "onigiri", Kitchen, "table", 2, Owner: "traveller"),
        new("stored_onigiri", "onigiri", Kitchen, "kitchen_sink", 0, Stored: true, Owner: "traveller"),
        new("stored_cup", "cup", Kitchen, "kitchen_sink", 1, Stored: true, Owner: "traveller"),
        new("straw_hat", "straw_hat", Kitchen, "kitchen_sink", 2, Stored: true, Owner: "traveller"),
        new("stored_mug", "mug", Kitchen, "kitchen_sink", 3, Stored: true, Owner: "neighbour"),
        new("neighbour_onigiri", "onigiri", NextDoor, "table", 0, Owner: "neighbour"),
        new("neighbour_cup", "mug", NextDoor, "table", 1, Owner: "neighbour"),
        new("neighbour_hat", "straw_hat", NextDoor, "kitchen_sink", 0, Stored: true, Owner: "neighbour"),
        new("neighbour_spare", "mug", NextDoor, "kitchen_sink", 1, Stored: true, Owner: "neighbour")
    ];

    private static readonly PhysicalContent Content = new(Definitions, Fixtures, Seeds);

    // ---------- helpers ----------

    private static string Json<T>(T value) => JsonSerializer.Serialize(value);

    private static PhysicalWorld NewWorld() => new(Map, Content);

    private static Station Find(PhysicalWorld world, string room, string objectId) =>
        world.Stations.Single(station => station.Definition.RoomId == room && station.Definition.ObjectId == objectId);

    private static Person Actor(string id, Station station) =>
        new(id, new FreeWalker(station.House.World(station.Furniture.InteractionPoint), Map.CanEnter));

    private static Person[] People(PhysicalWorld world)
    {
        var start = world.Stations[0].House.World(world.Stations[0].Furniture.InteractionPoint);
        return
        [
            new("traveller", new FreeWalker(start, Map.CanEnter)),
            new("neighbour", new FreeWalker(start, Map.CanEnter))
        ];
    }

    private static void Do(PhysicalWorld world, Person actor, Command command)
    {
        var outcome = world.Execute(actor, command);
        Assert.True(outcome.Success, outcome.Message);
    }

    private static PhysicalSnapshot Edit(PhysicalSnapshot snapshot, string id, Func<ItemSnapshot, ItemSnapshot> change) =>
        snapshot with { Items = snapshot.Items.Select(item => item.Id == id ? change(item) : item).ToArray() };

    private static PhysicalSnapshot Place(PhysicalSnapshot snapshot, string id, ItemPlaceSnapshot place) =>
        Edit(snapshot, id, item => item with { Place = place });

    private static string[] ConsumedIds(PhysicalSnapshot snapshot)
    {
        var alive = snapshot.Items.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        return Seeds.Select(seed => seed.Id).Where(id => !alive.Contains(id)).OrderBy(id => id, StringComparer.Ordinal).ToArray();
    }

    private static void Rejects(string label, PhysicalSnapshot snapshot, string? messagePart = null, Person[]? people = null)
    {
        var world = NewWorld();
        var before = Json(world.Capture());
        var error = Record.Exception(() => world.Restore(snapshot, people ?? People(world)));
        Assert.True(error is InvalidDataException, $"{label}: expected InvalidDataException, got {error?.GetType().Name ?? "no exception"}.");
        if (messagePart is not null)
        {
            Assert.True(error!.Message.Contains(messagePart, StringComparison.OrdinalIgnoreCase),
                $"{label}: '{error.Message}' should mention '{messagePart}'.");
        }
        Assert.True(before == Json(world.Capture()), $"{label}: a failed restore must leave the world untouched.");
    }

    /// <summary>Runs a morning of mixed gameplay: filling, pouring, drinking, storing, wearing,
    /// two people each with their own cupboard, and two different foods eaten.</summary>
    private static (PhysicalWorld World, Person Traveller, Person Neighbour) PlayedWorld()
    {
        var world = NewWorld();
        var table = Find(world, Kitchen, "table");
        var sink = Find(world, Kitchen, "kitchen_sink");
        var nextTable = Find(world, NextDoor, "table");
        var nextSink = Find(world, NextDoor, "kitchen_sink");
        var traveller = Actor("traveller", table);
        var travellerAtSink = Actor("traveller", sink);
        var neighbourAtTable = Actor("neighbour", nextTable);
        var neighbourAtSink = Actor("neighbour", nextSink);

        Do(world, traveller, new(Verb.Take, Hand.Left, "blue_cup", table));
        Do(world, travellerAtSink, new(Verb.Fill, Hand.Left, "blue_cup", sink));
        Do(world, travellerAtSink, new(Verb.Drink, Hand.Left, "blue_cup", AmountMl: 60));
        Do(world, traveller, new(Verb.Take, Hand.Right, "coral_cup", table));
        Do(world, travellerAtSink, new(Verb.Pour, Hand.Left, "blue_cup", TargetId: "coral_cup", AmountMl: 120));
        Do(world, traveller, new(Verb.Place, Hand.Left, "blue_cup", table));
        Do(world, travellerAtSink, new(Verb.Open, Hand.Right, Station: sink));
        Do(world, travellerAtSink, new(Verb.Take, Hand.Left, "stored_cup", sink));
        Do(world, traveller, new(Verb.Place, Hand.Right, "coral_cup", table));
        Do(world, travellerAtSink, new(Verb.Fill, Hand.Left, "stored_cup", sink));
        Do(world, travellerAtSink, new(Verb.Take, Hand.Right, "straw_hat", sink));
        Do(world, travellerAtSink, new(Verb.Wear, Hand.Right, "straw_hat"));
        Do(world, travellerAtSink, new(Verb.Store, Hand.Left, "stored_cup", sink));
        Do(world, travellerAtSink, new(Verb.Close, Hand.Left, Station: sink));
        Do(world, traveller, new(Verb.Take, Hand.Left, "rice_ball", table));
        Do(world, traveller, new(Verb.Eat, Hand.Left, "rice_ball"));
        Do(world, travellerAtSink, new(Verb.Open, Hand.Left, Station: sink));
        Do(world, travellerAtSink, new(Verb.Take, Hand.Left, "stored_onigiri", sink));
        Do(world, travellerAtSink, new(Verb.Eat, Hand.Left, "stored_onigiri"));

        Do(world, neighbourAtTable, new(Verb.Take, Hand.Left, "neighbour_cup", nextTable));
        Do(world, neighbourAtSink, new(Verb.Open, Hand.Right, Station: nextSink));
        Do(world, neighbourAtSink, new(Verb.Take, Hand.Right, "neighbour_hat", nextSink));
        Do(world, neighbourAtSink, new(Verb.Wear, Hand.Right, "neighbour_hat"));

        return (world, traveller, neighbourAtTable);
    }

    // ---------- physical world snapshots ----------

    [Fact]
    public void CaptureRestoreRoundTripThroughDefaultJsonReproducesWholeState()
    {
        var (world, _, _) = PlayedWorld();
        var snapshot = world.Capture();

        Assert.Equal(23, snapshot.Revision);
        Assert.Equal(9, snapshot.Items.Count);
        Assert.Equal(new[] { "rice_ball", "stored_onigiri" }, ConsumedIds(snapshot));
        Assert.Equal(
            new[] { "blue_cup", "coral_cup", "neighbour_cup", "neighbour_hat", "neighbour_onigiri", "neighbour_spare", "stored_cup", "stored_mug", "straw_hat" },
            snapshot.Items.Select(item => item.Id).ToArray());
        Assert.Equal(
            new[] { new StationSnapshot(Kitchen, "kitchen_sink"), new StationSnapshot(NextDoor, "kitchen_sink") },
            snapshot.OpenStations);

        var json = Json(snapshot);
        var read = JsonSerializer.Deserialize<PhysicalSnapshot>(json)!;
        Assert.Equal(json, Json(read));

        var fresh = NewWorld();
        var people = People(fresh);
        fresh.Restore(read, people);
        Assert.Equal(json, Json(fresh.Capture()));
        Assert.Equal(snapshot.Revision, fresh.Revision);
        Assert.Equal(9, fresh.Items.Count());

        var table = Find(fresh, Kitchen, "table");
        var sink = Find(fresh, Kitchen, "kitchen_sink");
        var nextTable = Find(fresh, NextDoor, "table");
        var nextSink = Find(fresh, NextDoor, "kitchen_sink");

        var blue = fresh.At(new Placed(table, 0, false))!;
        Assert.Equal(("blue_cup", "traveller", 70), (blue.Id, blue.Owner!, blue.Contents!.Value.VolumeMl));
        Assert.Equal(LiquidKind.Water, blue.Contents!.Value.Liquid);
        var coral = fresh.At(new Placed(table, 1, false))!;
        Assert.Equal(("coral_cup", "traveller", 120), (coral.Id, coral.Owner!, coral.Contents!.Value.VolumeMl));
        Assert.Null(fresh.At(new Placed(table, 2, false)));
        var storedCup = fresh.At(new Placed(sink, 1, true))!;
        Assert.Equal(("stored_cup", "traveller", 250), (storedCup.Id, storedCup.Owner!, storedCup.Contents!.Value.VolumeMl));
        var storedMug = fresh.At(new Placed(sink, 3, true))!;
        Assert.Equal(("stored_mug", "neighbour", 0), (storedMug.Id, storedMug.Owner!, storedMug.Contents!.Value.VolumeMl));
        Assert.Null(storedMug.Contents!.Value.Liquid);
        Assert.Null(fresh.At(new Placed(sink, 0, true)));
        Assert.Null(fresh.At(new Placed(sink, 2, true)));
        Assert.Equal("straw_hat", fresh.At(new Worn("traveller", WearSlot.Head))!.Id);
        Assert.Equal("neighbour_hat", fresh.At(new Worn("neighbour", WearSlot.Head))!.Id);
        var neighbour = people.Single(person => person.Id == "neighbour");
        Assert.Equal("neighbour_cup", fresh.InHand(neighbour, Hand.Left)!.Id);
        Assert.Null(fresh.InHand(neighbour, Hand.Right));
        Assert.True(fresh.IsOpen(sink));
        Assert.True(fresh.IsOpen(nextSink));
        Assert.False(fresh.IsOpen(table));
        Assert.False(fresh.IsOpen(nextTable));
        Assert.Equal("neighbour_onigiri", fresh.At(new Placed(nextTable, 0, false))!.Id);
        Assert.Equal("neighbour_spare", fresh.At(new Placed(nextSink, 1, true))!.Id);
        Assert.DoesNotContain(fresh.Items, item => item.Id is "rice_ball" or "stored_onigiri");

        // Continuing from the restored state matches continuing from the original world.
        var tableA = Find(world, Kitchen, "table");
        var sinkA = Find(world, Kitchen, "kitchen_sink");
        var travellerA = Actor("traveller", tableA);
        var travellerASink = Actor("traveller", sinkA);
        var travellerB = Actor("traveller", table);
        var travellerBSink = Actor("traveller", sink);
        Do(world, travellerA, new(Verb.Take, Hand.Left, "blue_cup", tableA));
        Do(fresh, travellerB, new(Verb.Take, Hand.Left, "blue_cup", table));
        Do(world, travellerASink, new(Verb.Fill, Hand.Left, "blue_cup", sinkA));
        Do(fresh, travellerBSink, new(Verb.Fill, Hand.Left, "blue_cup", sink));
        Do(world, travellerASink, new(Verb.Drink, Hand.Left, "blue_cup", AmountMl: 100));
        Do(fresh, travellerBSink, new(Verb.Drink, Hand.Left, "blue_cup", AmountMl: 100));
        Do(world, travellerA, new(Verb.Take, Hand.Right, "coral_cup", tableA));
        Do(fresh, travellerB, new(Verb.Take, Hand.Right, "coral_cup", table));
        Do(world, travellerASink, new(Verb.Pour, Hand.Right, "coral_cup", TargetId: "blue_cup", AmountMl: 100));
        Do(fresh, travellerBSink, new(Verb.Pour, Hand.Right, "coral_cup", TargetId: "blue_cup", AmountMl: 100));
        Assert.Equal(28, fresh.Revision);
        Assert.Equal(Json(world.Capture()), Json(fresh.Capture()));

        // A rejected command after restoring does not advance the revision.
        var rejected = fresh.Execute(travellerBSink, new(Verb.Take, Hand.Left, "stored_mug", sink));
        Assert.False(rejected.Success);
        Assert.Equal(28, fresh.Revision);
    }

    [Fact]
    public void SnapshotIsDetachedFromLaterWorldChanges()
    {
        var (world, _, _) = PlayedWorld();
        var snapshot = world.Capture();
        var json = Json(snapshot);

        var table = Find(world, Kitchen, "table");
        var sink = Find(world, Kitchen, "kitchen_sink");
        Do(world, Actor("traveller", table), new(Verb.Take, Hand.Left, "blue_cup", table));
        Do(world, Actor("traveller", sink), new(Verb.Close, Hand.Left, Station: sink));

        Assert.NotEqual(snapshot.Revision, world.Revision);
        Assert.Equal(json, Json(snapshot));

        // The older snapshot still restores the earlier state onto fresh content.
        var fresh = NewWorld();
        fresh.Restore(snapshot, People(fresh));
        Assert.Equal(json, Json(fresh.Capture()));
    }

    [Fact]
    public void RestoreOnlyConsumesEdibleSeedsAndNeverAddsItems()
    {
        var (world, _, _) = PlayedWorld();
        var snapshot = world.Capture();

        // Consuming one more edible seed is legal when that seed was still alive in the snapshot.
        var hungrier = snapshot with { Items = snapshot.Items.Where(item => item.Id != "neighbour_onigiri").ToArray() };
        var fresh = NewWorld();
        fresh.Restore(hungrier, People(fresh));
        Assert.DoesNotContain(fresh.Items, item => item.Id == "neighbour_onigiri");
        Assert.Equal(Json(hungrier), Json(fresh.Capture()));

        // Dropping a seed that is not food is not.
        foreach (var seed in Seeds.Where(seed => !Definitions.Single(definition => definition.Id == seed.DefinitionId).Edible))
        {
            var tampered = snapshot with { Items = snapshot.Items.Where(item => item.Id != seed.Id).ToArray() };
            Rejects($"missing non-edible {seed.Id}", tampered, "only edible");
        }

        // Inventing an item is rejected even on a free, valid slot.
        var phantom = new ItemSnapshot("phantom_cup", "traveller",
            new ItemPlaceSnapshot(ItemPlaceKind.Placed, RoomId: NextDoor, ObjectId: "table", Slot: 2, Stored: false), 0, null);
        Rejects("new item", snapshot with { Items = [.. snapshot.Items, phantom] }, "cannot add");

        // Listing an item twice is rejected.
        Rejects("duplicate item", snapshot with { Items = [.. snapshot.Items, snapshot.Items[0]] }, "more than once");
    }

    [Fact]
    public void RestoreRejectsInvalidPlacesAndStations()
    {
        var (world, _, _) = PlayedWorld();
        var snapshot = world.Capture();
        static ItemPlaceSnapshot Placed(string? room, string? furniture, int? slot, bool stored = false) =>
            new(ItemPlaceKind.Placed, RoomId: room, ObjectId: furniture, Slot: slot, Stored: stored);

        // Sanity: moving the blue cup into the free first storage slot of the open cupboard works.
        var movedToCupboard = Place(snapshot, "blue_cup", Placed(Kitchen, "kitchen_sink", 0, stored: true));
        var fresh = NewWorld();
        fresh.Restore(movedToCupboard, People(fresh));
        Assert.Equal(70, fresh.At(new Placed(Find(fresh, Kitchen, "kitchen_sink"), 0, true))!.Contents!.Value.VolumeMl);

        Rejects("negative slot", Place(snapshot, "blue_cup", Placed(Kitchen, "table", -1)), "outside");
        Rejects("surface slot past capacity", Place(snapshot, "blue_cup", Placed(Kitchen, "table", 4)), "outside");
        Rejects("storage on surface-only fixture", Place(snapshot, "blue_cup", Placed(Kitchen, "table", 0, stored: true)), "outside");
        Rejects("storage slot past capacity", Place(snapshot, "blue_cup", Placed(Kitchen, "kitchen_sink", 4, stored: true)), "outside");
        Rejects("missing slot", Place(snapshot, "blue_cup", Placed(Kitchen, "table", null)), "must name its slot");

        Rejects("unknown station", Place(snapshot, "blue_cup", Placed("attic", "table", 0)), "unknown station");
        Rejects("furniture without a fixture", Place(snapshot, "blue_cup", Placed(Kitchen, "bed", 0)), "unknown station");
        Rejects("blank room", Place(snapshot, "blue_cup", Placed(" ", "table", 0)), "must name a station");
        Rejects("null object", Place(snapshot, "blue_cup", Placed(Kitchen, null, 0)), "must name a station");
        Rejects("unknown place kind", Place(snapshot, "blue_cup", Placed(Kitchen, "table", 0) with { Kind = (ItemPlaceKind)99 }), "unknown place kind");

        Rejects("placed with person", Place(snapshot, "blue_cup", Placed(Kitchen, "table", 0) with { PersonId = "traveller" }), "mixes");
        Rejects("placed with hand", Place(snapshot, "blue_cup", Placed(Kitchen, "table", 0) with { Hand = Hand.Left }), "mixes");
        Rejects("placed with wear slot", Place(snapshot, "blue_cup", Placed(Kitchen, "table", 0) with { WearSlot = WearSlot.Head }), "mixes");
    }

    [Fact]
    public void RestoreRejectsInvalidHandsWearersAndSharedPlaces()
    {
        var (world, _, _) = PlayedWorld();
        var snapshot = world.Capture();
        static ItemPlaceSnapshot Held(string? person, Hand? hand) =>
            new(ItemPlaceKind.Held, PersonId: person, Hand: hand);
        static ItemPlaceSnapshot Worn(string? person, WearSlot? slot) =>
            new(ItemPlaceKind.Worn, PersonId: person, WearSlot: slot);

        // Sanity: the traveller can hold the blue cup in their free left hand while wearing the hat.
        var carried = Place(snapshot, "blue_cup", Held("traveller", Hand.Left));
        var fresh = NewWorld();
        var people = People(fresh);
        fresh.Restore(carried, people);
        var traveller = people.Single(person => person.Id == "traveller");
        Assert.Equal("blue_cup", fresh.InHand(traveller, Hand.Left)!.Id);
        Assert.Null(fresh.InHand(traveller, Hand.Right));
        Assert.Equal("straw_hat", fresh.At(new Worn("traveller", WearSlot.Head))!.Id);

        Rejects("held by stranger", Place(snapshot, "neighbour_cup", Held("ghost", Hand.Left)), "not present");
        Rejects("held by nobody", Place(snapshot, "neighbour_cup", Held(null, Hand.Left)), "not present");
        Rejects("held with blank person", Place(snapshot, "neighbour_cup", Held(" ", Hand.Left)), "not present");
        Rejects("held without hand", Place(snapshot, "neighbour_cup", Held("neighbour", null)), "valid hand");
        Rejects("held with bad hand", Place(snapshot, "neighbour_cup", Held("neighbour", (Hand)7)), "valid hand");
        Rejects("held with room", Place(snapshot, "neighbour_cup", Held("neighbour", Hand.Left) with { RoomId = Kitchen }), "mixes");
        Rejects("held with object", Place(snapshot, "neighbour_cup", Held("neighbour", Hand.Left) with { ObjectId = "table" }), "mixes");
        Rejects("held with slot", Place(snapshot, "neighbour_cup", Held("neighbour", Hand.Left) with { Slot = 0 }), "mixes");
        Rejects("held as stored", Place(snapshot, "neighbour_cup", Held("neighbour", Hand.Left) with { Stored = true }), "mixes");
        Rejects("held with wear slot", Place(snapshot, "neighbour_cup", Held("neighbour", Hand.Left) with { WearSlot = WearSlot.Head }), "mixes");

        Rejects("worn by stranger", Place(snapshot, "straw_hat", Worn("ghost", WearSlot.Head)), "not present");
        Rejects("worn without slot", Place(snapshot, "straw_hat", Worn("traveller", null)), "valid wear slot");
        Rejects("worn with bad slot", Place(snapshot, "straw_hat", Worn("traveller", (WearSlot)9)), "valid wear slot");
        Rejects("worn in wrong slot", Place(snapshot, "straw_hat", Worn("traveller", WearSlot.Feet)), "cannot be worn");
        Rejects("worn with hand", Place(snapshot, "straw_hat", Worn("traveller", WearSlot.Head) with { Hand = Hand.Left }), "mixes");
        Rejects("worn with slot", Place(snapshot, "straw_hat", Worn("traveller", WearSlot.Head) with { Slot = 0 }), "mixes");
        Rejects("worn as stored", Place(snapshot, "straw_hat", Worn("traveller", WearSlot.Head) with { Stored = true }), "mixes");
        Rejects("worn with room", Place(snapshot, "straw_hat", Worn("traveller", WearSlot.Head) with { RoomId = Kitchen }), "mixes");
        Rejects("non-wearable worn", Place(snapshot, "blue_cup", Worn("traveller", WearSlot.Head)), "cannot be worn");

        Rejects("two items in one hand", Place(snapshot, "blue_cup", Held("neighbour", Hand.Left)), "shares a hand");
        Rejects("two items in one wear slot", Place(snapshot, "neighbour_hat", Worn("traveller", WearSlot.Head)), "shares a wear slot");
        Rejects("two items on one surface slot", Place(snapshot, "coral_cup", new ItemPlaceSnapshot(ItemPlaceKind.Placed, RoomId: Kitchen, ObjectId: "table", Slot: 0, Stored: false)), "shares its slot");
        Rejects("two items in one storage slot", Place(snapshot, "blue_cup", new ItemPlaceSnapshot(ItemPlaceKind.Placed, RoomId: Kitchen, ObjectId: "kitchen_sink", Slot: 1, Stored: true)), "shares its slot");
    }

    [Fact]
    public void RestoreValidatesVesselVolumeAndLiquid()
    {
        var (world, _, _) = PlayedWorld();
        var snapshot = world.Capture();
        static PhysicalSnapshot With(PhysicalSnapshot snapshot, string id, int? volume, LiquidKind? liquid) =>
            snapshot with
            {
                Items = snapshot.Items.Select(item => item.Id == id ? item with { VolumeMl = volume, Liquid = liquid } : item).ToArray()
            };

        // Valid boundary states: an emptied cup and a brim-full one.
        var empty = With(snapshot, "blue_cup", 0, null);
        var fresh = NewWorld();
        fresh.Restore(empty, People(fresh));
        var cup = fresh.At(new Placed(Find(fresh, Kitchen, "table"), 0, false))!;
        Assert.Equal((0, (LiquidKind?)null), (cup.Contents!.Value.VolumeMl, cup.Contents!.Value.Liquid));

        var full = With(snapshot, "blue_cup", 250, LiquidKind.Water);
        fresh = NewWorld();
        fresh.Restore(full, People(fresh));
        Assert.Equal(250, fresh.At(new Placed(Find(fresh, Kitchen, "table"), 0, false))!.Contents!.Value.VolumeMl);

        Rejects("vessel without volume", With(snapshot, "blue_cup", null, null), "must record its volume");
        Rejects("negative volume", With(snapshot, "blue_cup", -1, null), "outside");
        Rejects("volume over capacity", With(snapshot, "blue_cup", 251, LiquidKind.Water), "outside");
        Rejects("water without liquid", With(snapshot, "blue_cup", 70, null), "valid liquid");
        Rejects("water with unknown liquid", With(snapshot, "blue_cup", 70, (LiquidKind)42), "valid liquid");
        Rejects("empty cup with liquid", With(snapshot, "blue_cup", 0, LiquidKind.Water), "cannot hold liquid");
        Rejects("liquid without volume", With(snapshot, "stored_cup", null, LiquidKind.Water), "must record its volume");
        Rejects("non-vessel with volume", With(snapshot, "straw_hat", 0, null), "not a vessel");
        Rejects("non-vessel with liquid", With(snapshot, "straw_hat", null, LiquidKind.Water), "not a vessel");
    }

    [Fact]
    public void RestoreRejectsMalformedSnapshotsAndInvalidPeople()
    {
        var (world, _, _) = PlayedWorld();
        var snapshot = world.Capture();

        Rejects("negative revision", snapshot with { Revision = -1 }, "revision");
        Rejects("null items", snapshot with { Items = null! }, "list its items");
        Rejects("null open stations", snapshot with { OpenStations = null! }, "list its open stations");
        Rejects("null item", snapshot with { Items = [.. snapshot.Items, null!] }, "null item");
        Rejects("blank item id",
            snapshot with { Items = [.. snapshot.Items, new ItemSnapshot(" ", null, new ItemPlaceSnapshot(ItemPlaceKind.Held, PersonId: "traveller", Hand: Hand.Right))] },
            "must have an id");
        Rejects("blank owner", Edit(snapshot, "blue_cup", item => item with { Owner = " " }), "blank owner");
        Rejects("changed owner", Edit(snapshot, "blue_cup", item => item with { Owner = "neighbour" }), "different owner");
        Rejects("missing place", Edit(snapshot, "blue_cup", item => item with { Place = null }), "no place");

        Rejects("table open", snapshot with { OpenStations = [.. snapshot.OpenStations, new StationSnapshot(Kitchen, "table")] }, "no storage");
        Rejects("duplicate open station", snapshot with { OpenStations = [.. snapshot.OpenStations, snapshot.OpenStations[0]] }, "more than once");
        Rejects("unknown open station", snapshot with { OpenStations = [.. snapshot.OpenStations, new StationSnapshot(Kitchen, "bed")] }, "unknown station");
        Rejects("blank open station", snapshot with { OpenStations = [new StationSnapshot("", "kitchen_sink")] }, "must name a station");
        Rejects("null open station", snapshot with { OpenStations = [.. snapshot.OpenStations, null!] }, "null open station");

        // The roster supplied with the snapshot must be clean, unique and include every holder.
        var fresh = NewWorld();
        var travellerOnly = new[] { Actor("traveller", Find(fresh, Kitchen, "table")) };
        Rejects("holder absent from people", snapshot, "not present", travellerOnly);
        Rejects("duplicate people", snapshot, "duplicate id", [.. People(fresh), Actor("traveller", Find(fresh, Kitchen, "table"))]);
        Rejects("blank person id", snapshot, "must have an id", [new Person(" ", Actor("traveller", Find(fresh, Kitchen, "table")).Body)]);
        Rejects("null person", snapshot, "null entries", [.. People(fresh), null!]);

        var untouched = Json(fresh.Capture());
        Assert.Throws<ArgumentNullException>(() => fresh.Restore(null!, People(fresh)));
        Assert.Throws<ArgumentNullException>(() => fresh.Restore(snapshot, null!));
        Assert.Equal(untouched, Json(fresh.Capture()));

        // With the right roster the very same snapshot restores cleanly.
        fresh.Restore(snapshot, People(fresh));
        Assert.Equal(Json(snapshot), Json(fresh.Capture()));
    }

    [Fact]
    public void GeneratedWorldContentRoundTripsAfterEatingEveryEdibleItem()
    {
        Assert.NotNull(Document.Supplies);
        var world = new PhysicalWorld(Map, Document.Supplies!);
        var eaten = new List<string>();
        foreach (var station in world.Stations)
        {
            var actor = Actor("traveller", station);
            if (station.Definition.StorageSlots > 0 && !world.IsOpen(station))
            {
                Do(world, actor, new(Verb.Open, Hand.Left, Station: station));
            }
            var here = world.Items
                .Where(item => item.Place is Placed placed && placed.Station == station && item.Definition.Edible)
                .OrderBy(item => item.Id, StringComparer.Ordinal)
                .ToArray();
            foreach (var item in here)
            {
                if (!world.Execute(actor, new(Verb.Take, Hand.Left, item.Id, station)).Success) continue;
                Do(world, actor, new(Verb.Eat, Hand.Left, item.Id));
                eaten.Add(item.Id);
            }
        }
        Assert.NotEmpty(eaten);

        var snapshot = world.Capture();
        foreach (var id in eaten)
        {
            Assert.DoesNotContain(snapshot.Items, item => item.Id == id);
            Assert.Contains(Document.Supplies!.Items, seed => seed.Id == id);
        }

        var json = Json(snapshot);
        var read = JsonSerializer.Deserialize<PhysicalSnapshot>(json)!;
        var fresh = new PhysicalWorld(Map, Document.Supplies!);
        fresh.Restore(read, People(fresh));
        Assert.Equal(json, Json(fresh.Capture()));
        Assert.Equal(snapshot.Items.Count, fresh.Items.Count());
        Assert.Equal(snapshot.Revision, fresh.Revision);
    }

    // ---------- free walker snapshots ----------

    [Fact]
    public void WalkerSnapshotRoundTripsThroughDefaultJsonAndContinuesIdentically()
    {
        static bool Open(GridPosition _) => true;
        const double speed = 2.8;
        var walker = new FreeWalker(new GridPosition(0, 0), Open, speed);
        walker.Advance(0.25, 1, 1);
        walker.Advance(0.1, 0, 0);
        walker.Advance(0.4, -1, 0);
        walker.Advance(0.05, 0, 1);
        var snapshot = walker.Capture();

        var json = JsonSerializer.Serialize(snapshot);
        var read = JsonSerializer.Deserialize<WalkerSnapshot>(json)!;
        Assert.Equal(snapshot, read);

        var restored = new FreeWalker(new GridPosition(5, 5), Open, speed);
        restored.Restore(read);
        Assert.Equal(snapshot, restored.Capture());
        Assert.Equal(speed, restored.Speed);
        Assert.Equal(new GridPosition((int)Math.Floor(snapshot.X), (int)Math.Floor(snapshot.Y)), restored.Tile);

        // Moving the original on after capture must not leak into the snapshot or the restored body.
        walker.Advance(0.3, -1, 1);
        Assert.NotEqual(walker.Capture(), snapshot);

        var a = new FreeWalker(new GridPosition(5, 5), Open, speed);
        var b = new FreeWalker(new GridPosition(3, 3), Open, speed);
        a.Restore(snapshot);
        b.Restore(read);
        foreach (var (seconds, dx, dy) in new[] { (0.2, 1, 0), (0.33, 1, 1), (0.1, -1, 0), (0.5, 0, 0), (0.7, 0, 1) })
        {
            a.Advance(seconds, dx, dy);
            b.Advance(seconds, dx, dy);
            Assert.Equal(a.Capture(), b.Capture());
        }
    }

    [Fact]
    public void WalkerRestoreKeepsFacingIntoBlockedTileSeparateFromLastMotion()
    {
        var blocked = new HashSet<GridPosition>();
        bool Open(GridPosition p) => !blocked.Contains(p);
        var walker = new FreeWalker(new GridPosition(0, 0), Open, 4);
        walker.Advance(3.0 / 16.0, 1, 0); // 0.75 tiles: stops flush against the left edge of tile (1, 0)
        blocked.Add(new GridPosition(0, 0));
        walker.Advance(1, -1, 0); // blocked: faces left, last real motion stays right
        var snapshot = walker.Capture();

        Assert.Equal(new GridPosition(-1, 0), snapshot.FacingDirection);
        Assert.Equal(new GridPosition(1, 0), snapshot.LastDirection);
        Assert.Equal(1.25, snapshot.X, 12);
        Assert.Equal(0.5, snapshot.Y, 12);
        Assert.Equal(0.75, snapshot.DistanceTravelled, 12);

        var restored = new FreeWalker(new GridPosition(3, 3), Open, 4);
        restored.Restore(JsonSerializer.Deserialize<WalkerSnapshot>(JsonSerializer.Serialize(snapshot))!);
        Assert.Equal(snapshot, restored.Capture());

        foreach (var body in new[] { walker, restored })
        {
            body.Advance(0.1, 0, 0);
            body.Advance(1, -1, 0);
        }
        Assert.Equal(walker.Capture(), restored.Capture());
        Assert.Equal(new GridPosition(-1, 0), restored.FacingDirection);
        Assert.Equal(new GridPosition(1, 0), restored.LastDirection);

        walker.Advance(0.25, 0, 1);
        restored.Advance(0.25, 0, 1);
        Assert.Equal(walker.Capture(), restored.Capture());
        Assert.Equal(new GridPosition(0, 1), restored.FacingDirection);
        Assert.Equal(new GridPosition(0, 1), restored.LastDirection);
    }

    [Fact]
    public void WalkerRestoreRejectsInvalidSnapshotsWithoutChangingTheBody()
    {
        static bool Open(GridPosition p) => p != new GridPosition(5, 5);
        var walker = new FreeWalker(new GridPosition(0, 0), Open, 2.8);
        walker.Advance(0.1, 1, 0);
        var valid = walker.Capture();
        walker.Restore(valid);

        void WalkerRejects(string label, WalkerSnapshot snapshot)
        {
            var before = JsonSerializer.Serialize(walker.Capture());
            var error = Record.Exception(() => walker.Restore(snapshot));
            Assert.True(error is InvalidDataException, $"{label}: expected InvalidDataException, got {error?.GetType().Name ?? "no exception"}.");
            Assert.Equal(before, JsonSerializer.Serialize(walker.Capture()));
        }

        // Speed is a fixed setting of the body.
        WalkerRejects("different speed", valid with { Speed = 3.0 });
        WalkerRejects("negative speed", valid with { Speed = -2.8 });
        WalkerRejects("NaN speed", valid with { Speed = double.NaN });
        WalkerRejects("infinite speed", valid with { Speed = double.PositiveInfinity });

        // Position must be finite, in range and clear of obstacles.
        WalkerRejects("blocked tile", valid with { X = 5.5, Y = 5.5 });
        WalkerRejects("overlapping obstacle", valid with { X = 5.24, Y = 5.5 });
        WalkerRejects("NaN X", valid with { X = double.NaN });
        WalkerRejects("infinite Y", valid with { Y = double.PositiveInfinity });
        WalkerRejects("far outside grid", valid with { X = 1e300 });
        WalkerRejects("past grid maximum", valid with { X = int.MaxValue });

        // Directions are single steps in -1..1, and the recorded history must agree with itself.
        WalkerRejects("facing out of range", valid with { FacingDirection = new GridPosition(2, 0) });
        WalkerRejects("last direction out of range", valid with { LastDirection = new GridPosition(1, 2) });
        WalkerRejects("negative distance", valid with { DistanceTravelled = -0.1 });
        WalkerRejects("NaN distance", valid with { DistanceTravelled = double.NaN });
        WalkerRejects("infinite distance", valid with { DistanceTravelled = double.PositiveInfinity });
        WalkerRejects("last motion without distance", valid with { LastDirection = new GridPosition(1, 0), DistanceTravelled = 0 });
        WalkerRejects("distance without last motion", valid with { LastDirection = default, DistanceTravelled = 1 });
        WalkerRejects("motion without facing", valid with { FacingDirection = default, LastDirection = new GridPosition(1, 0) });

        var nullError = Record.Exception(() => walker.Restore(null!));
        Assert.IsType<ArgumentNullException>(nullError);

        // The walker is unchanged and still usable after every rejection.
        walker.Restore(valid);
        Assert.Equal(valid, walker.Capture());

        // Touching an obstacle's boundary without overlapping it is allowed.
        var touching = valid with { X = 5.25, Y = 0.5 };
        walker.Restore(touching);
        Assert.Equal(5.25, walker.X, 12);
        Assert.Equal(touching, walker.Capture());
    }

    // ---------- simulation clock snapshots ----------

    [Fact]
    public void ClockSnapshotRoundTripsThroughDefaultJsonIncludingFractionSpeedAndManualPause()
    {
        var clock = new SimulationClock(ticksPerGameMinute: 25, initialTicks: 1200);
        clock.SetSpeed(4);
        clock.AdvanceRealSeconds(0.126); // 0.126 * 20 * 4 = 10.08 ticks
        clock.SetPaused(PauseReason.Manual, true);
        var snapshot = clock.Capture();

        Assert.Equal(1210, snapshot.Ticks);
        Assert.Equal(0.08, snapshot.TickFraction, 9);
        Assert.Equal(4, snapshot.SpeedMultiplier);
        Assert.True(snapshot.ManuallyPaused);
        Assert.Equal(25, snapshot.TicksPerGameMinute);

        var json = JsonSerializer.Serialize(snapshot);
        var read = JsonSerializer.Deserialize<ClockSnapshot>(json)!;
        Assert.Equal(snapshot, read);

        var restored = new SimulationClock(ticksPerGameMinute: 25, initialTicks: 999_999);
        restored.SetSpeed(1);
        restored.Restore(read);
        Assert.Equal(snapshot, restored.Capture());
        Assert.Equal(1210, restored.Ticks);
        Assert.Equal(snapshot.TickFraction, restored.TickFraction);
        Assert.Equal(4, restored.SpeedMultiplier);
        Assert.Equal(25, restored.TicksPerGameMinute);
        Assert.True(restored.IsPaused);
        Assert.Equal(new[] { PauseReason.Manual }, restored.PauseReasons.ToArray());

        // Paused time does not advance, and after unpausing both clocks move identically.
        Assert.Equal(0, restored.AdvanceRealSeconds(5));
        clock.SetPaused(PauseReason.Manual, false);
        restored.SetPaused(PauseReason.Manual, false);
        foreach (var seconds in new[] { 0.001, 0.01, 0.1, 0.25 })
        {
            clock.AdvanceRealSeconds(seconds);
            restored.AdvanceRealSeconds(seconds);
            Assert.Equal(clock.Capture(), restored.Capture());
        }
    }

    [Fact]
    public void ClockRestoreTouchesOnlyManualPauseAndLeavesSessionPauses()
    {
        var clock = new SimulationClock(initialTicks: 500);
        clock.SetSpeed(2);
        clock.SetPaused(PauseReason.Dialogue, true);
        clock.SetPaused(PauseReason.Menu, true);

        // Dialogue and menu pauses belong to the session, not to the saved clock.
        var transient = clock.Capture();
        Assert.False(transient.ManuallyPaused);

        var restored = new SimulationClock(initialTicks: 10);
        restored.SetPaused(PauseReason.Developer, true);
        restored.SetPaused(PauseReason.Manual, true);
        restored.Restore(transient);
        Assert.Equal(new[] { PauseReason.Developer }, restored.PauseReasons.ToArray());
        Assert.True(restored.IsPaused);
        Assert.Equal(500, restored.Ticks);
        Assert.Equal(2, restored.SpeedMultiplier);

        // A saved manual pause is added without clearing the target's transient pauses.
        clock.SetPaused(PauseReason.Manual, true);
        var manual = clock.Capture();
        Assert.True(manual.ManuallyPaused);
        restored.Restore(manual);
        Assert.Equal(
            new[] { PauseReason.Manual, PauseReason.Developer }.OrderBy(reason => reason).ToArray(),
            restored.PauseReasons.OrderBy(reason => reason).ToArray());
        Assert.Equal(0, restored.AdvanceRealSeconds(10));

        // Clearing manual pause in the snapshot clears only manual pause.
        clock.SetPaused(PauseReason.Manual, false);
        restored.Restore(clock.Capture());
        Assert.Equal(new[] { PauseReason.Developer }, restored.PauseReasons.ToArray());
        Assert.Equal(0, restored.AdvanceRealSeconds(10));

        // With no session pauses left, a snapshot without manual pause runs again.
        restored.SetPaused(PauseReason.Developer, false);
        restored.Restore(clock.Capture());
        Assert.False(restored.IsPaused);
        Assert.True(restored.AdvanceRealSeconds(1) > 0);
    }

    [Fact]
    public void ClockRestoreRejectsInvalidSnapshotsWithoutChangingState()
    {
        var clock = new SimulationClock(ticksPerGameMinute: 50, initialTicks: 300);
        clock.SetSpeed(2);
        clock.SetPaused(PauseReason.Manual, true);
        clock.SetPaused(PauseReason.Menu, true);
        clock.AdvanceTicks(7);
        var valid = clock.Capture();

        void ClockRejects(string label, ClockSnapshot snapshot)
        {
            var before = JsonSerializer.Serialize(clock.Capture());
            var error = Record.Exception(() => clock.Restore(snapshot));
            Assert.True(error is InvalidDataException, $"{label}: expected InvalidDataException, got {error?.GetType().Name ?? "no exception"}.");
            Assert.Equal(before, JsonSerializer.Serialize(clock.Capture()));
        }

        ClockRejects("different settings", valid with { TicksPerGameMinute = 25 });
        ClockRejects("zero settings", valid with { TicksPerGameMinute = 0 });
        ClockRejects("negative ticks", valid with { Ticks = -1 });
        ClockRejects("negative fraction", valid with { TickFraction = -0.01 });
        ClockRejects("fraction of one", valid with { TickFraction = 1 });
        ClockRejects("fraction above one", valid with { TickFraction = 1.5 });
        ClockRejects("NaN fraction", valid with { TickFraction = double.NaN });
        ClockRejects("infinite fraction", valid with { TickFraction = double.PositiveInfinity });
        ClockRejects("zero speed", valid with { SpeedMultiplier = 0 });
        ClockRejects("unsupported speed", valid with { SpeedMultiplier = 3 });
        ClockRejects("negative speed", valid with { SpeedMultiplier = -2 });

        var nullError = Record.Exception(() => clock.Restore(null!));
        Assert.IsType<ArgumentNullException>(nullError);

        // The clock still restores its own snapshot and keeps its session pause.
        clock.Restore(valid);
        Assert.Equal(valid, clock.Capture());
        Assert.Equal(new[] { PauseReason.Manual, PauseReason.Menu }.OrderBy(reason => reason).ToArray(),
            clock.PauseReasons.OrderBy(reason => reason).ToArray());
    }
}
