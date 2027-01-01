using System.Text.Json.Nodes;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class SecondHouseholdTests
{
    private const string Kitchen = "engawa_cottage_kitchen";
    private const string NextDoor = "next_door";
    private const string Third = "third_cottage";
    private const long Minute = SimulationClock.DefaultTicksPerGameMinute;

    private static readonly WorldContentDocument Generated = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    // Keep the original two-room baseline isolated from whatever extra cottages the
    // generated world contains today, so the synthetic third cottage never duplicates
    // an exported third_cottage and the two-room compatibility assertions stay meaningful.
    private static readonly WorldContentDocument BaseContent = IsolateTwoRoomWorld(Generated);
    private static readonly WorldContentDocument Content = WithThirdCottage();
    private static readonly CoastalMap Map = new(Content);

    private static WorldContentDocument IsolateTwoRoomWorld(WorldContentDocument source)
    {
        var rooms = new HashSet<string>(StringComparer.Ordinal) { Kitchen, NextDoor };
        var keptRooms = source.Rooms.Where(r => r is not null && rooms.Contains(r.Id)).ToArray();
        var supplies = source.Supplies ?? throw new InvalidDataException("Generated world is missing supplies.");
        var town = source.Town ?? throw new InvalidDataException("Generated world is missing its town.");
        var keptFixtures = supplies.Fixtures.Where(f => rooms.Contains(f.RoomId)).ToArray();
        var keptItems = supplies.Items.Where(i => rooms.Contains(i.RoomId)).ToArray();
        var keptCottages = town.Cottages.Where(c => c is not null && rooms.Contains(c.RoomId)).ToArray();
        if (keptRooms.Length != 2 || keptCottages.Length != 2)
            throw new InvalidDataException("Generated world is missing the original two-room baseline.");
        return source with
        {
            Rooms = keptRooms,
            Supplies = supplies with { Fixtures = keptFixtures, Items = keptItems },
            Town = town with
            {
                Ground = town.Ground.Select(row => row[..44]).ToArray(),
                Props = town.Props.Select(row => row[..44]).ToArray(),
                Cottages = keptCottages
            }
        };
    }

    private static WorldContentDocument WithThirdCottage()
    {
        var baseRoom = BaseContent.Rooms.OfType<RoomDefinition>().Single(r => r.Id == NextDoor);
        var room = new RoomDefinition(Third, baseRoom.Width, baseRoom.Height, baseRoom.Objects);
        var supplies = BaseContent.Supplies!;
        var fixtures = new List<FixtureDefinition>(supplies.Fixtures)
        {
            new(Third, "table", "Table", SurfaceSlots: 4),
            new(Third, "kitchen_sink", "Kitchen sink", StorageSlots: 40, Tap: true)
        };
        var items = new List<ItemSeed>(supplies.Items)
        {
            new("hana_cup", "mug", Third, "table", 0, Owner: "hana"),
            new("sachi_cup", "cup", Third, "table", 1, Owner: "sachi"),
            new("hana_onigiri", "onigiri", Third, "table", 2, Owner: "hana"),
            new("sachi_onigiri", "onigiri", Third, "table", 3, Owner: "sachi"),
            new("hana_spare", "mug", Third, "kitchen_sink", 0, Stored: true, Owner: "hana"),
            new("sachi_spare", "cup", Third, "kitchen_sink", 1, Stored: true, Owner: "sachi")
        };
        for (var i = 0; i < 18; i++)
            items.Add(new($"hana_pantry_{i:00}", "onigiri", Third, "kitchen_sink", 2 + i, Stored: true, Owner: "hana"));
        for (var i = 0; i < 18; i++)
            items.Add(new($"sachi_pantry_{i:00}", "onigiri", Third, "kitchen_sink", 20 + i, Stored: true, Owner: "sachi"));

        var town = BaseContent.Town!;
        var width = town.Ground[0].Length;
        var extended = town with
        {
            Ground = town.Ground.Select(row => row + new string('G', 16)).ToArray(),
            Props = town.Props.Select(row => row + new string('.', 16)).ToArray(),
            Cottages = [.. town.Cottages, new CottageSite(Third, new GridPosition(width + 2, 4))]
        };
        return BaseContent with
        {
            Rooms = [.. BaseContent.Rooms, room],
            Supplies = supplies with { Fixtures = fixtures, Items = items },
            Town = extended
        };
    }

    private static Station Find(PhysicalWorld world, string room, string objectId) =>
        world.Stations.Single(s => s.Definition.RoomId == room && s.Definition.ObjectId == objectId);

    private static void MovePlayerTo(Household h, GridPosition tile) =>
        h.Player.Body.Restore(new WalkerSnapshot(h.Player.Body.Speed, tile.X + .5, tile.Y + .5, default, default, 0));

    private static string AsVersionOne(string v2Json)
    {
        var node = JsonNode.Parse(v2Json)!.AsObject();
        var residents = node["Residents"]!.AsArray();
        var legacy = new JsonObject { ["Version"] = 1 };
        foreach (var key in new[] { "WorldDefinition", "Clock", "World", "Player", "PlayerNeeds" })
            legacy[key] = node[key]!.DeepClone();
        legacy["Aki"] = residents[0]!.DeepClone();
        legacy["Mio"] = residents[1]!.DeepClone();
        foreach (var key in new[] { "Hands", "Trail", "Walks", "Greetings", "NextWalk", "BorrowedId",
            "PlayerResting", "WatchingTide", "Reading", "ReadTicks" })
            legacy[key] = node.TryGetPropertyValue(key, out var value) ? value?.DeepClone() : null;
        return legacy.ToJsonString();
    }

    [Fact]
    public void TwoRoomWorldKeepsOriginalHouseholdWithoutAddingNewcomers()
    {
        Assert.Empty(Content.Validate());
        var h = new Household(BaseContent);
        Assert.Equal(["neighbour", "mio"], h.Residents.Select(r => r.Actor.Id).ToArray());
        Assert.Null(h.Hana);
        Assert.Null(h.Sachi);
        Assert.All(h.Residents, r => Assert.Equal(NextDoor, r.HomeRoomId));
        Assert.Equal(2, JsonNode.Parse(h.SaveJson())!["Version"]!.GetValue<int>());
    }

    [Fact]
    public void ThirdCottageAddsHanaAndSachiWithOwnHomeBedsNeedsAndMemories()
    {
        var h = new Household(Content);
        Assert.Equal(["neighbour", "mio", "hana", "sachi"], h.Residents.Select(r => r.Actor.Id).ToArray());
        Assert.NotNull(h.Hana);
        Assert.NotNull(h.Sachi);
        Assert.Equal(("Aki", NextDoor), (h.Aki.Name, h.Aki.HomeRoomId));
        Assert.Equal(("Mio", NextDoor), (h.Mio.Name, h.Mio.HomeRoomId));
        Assert.Equal(("Hana", Third), (h.Hana!.Name, h.Hana.HomeRoomId));
        Assert.Equal(("Sachi", Third), (h.Sachi!.Name, h.Sachi.HomeRoomId));
        Assert.Equal(4, h.Residents.Select(r => (r.Actor.Needs.Hunger, r.Actor.Needs.Thirst)).Distinct().Count());
        Assert.Equal(0, h.Hana.Preferences.Reading);
        Assert.Equal(0, h.Sachi.Preferences.Reading);
        Assert.NotEqual(h.Hana.Preferences, h.Sachi.Preferences);

        var firstItems = new[] { "neighbour_cup", "neighbour_onigiri", "tide_book" };
        var thirdItems = new[] { "hana_cup", "sachi_cup", "hana_onigiri", "sachi_onigiri" };
        foreach (var resident in new[] { h.Aki, h.Mio })
        {
            Assert.All(resident.Memory.Known, m => Assert.Equal(NextDoor, m.Station.House.Room.Id));
            Assert.Contains(resident.Memory.Known, m => m.ItemId == "neighbour_cup");
            Assert.DoesNotContain(resident.Memory.Known, m => thirdItems.Contains(m.ItemId));
        }
        foreach (var resident in new[] { h.Hana, h.Sachi })
        {
            Assert.All(resident.Memory.Known, m => Assert.Equal(Third, m.Station.House.Room.Id));
            Assert.Equal(thirdItems.Order().ToArray(), resident.Memory.Known.Select(m => m.ItemId).Order().ToArray());
            Assert.DoesNotContain(resident.Memory.Known, m => firstItems.Contains(m.ItemId));
        }
    }

    [Fact]
    public void ResidentConstructorAcceptsExplicitIdentityHomeAndBed()
    {
        var world = new PhysicalWorld(Map, Content.Supplies!);
        var profile = new ResidentProfile("guest", "Guest", Third, "futon", 58, 50,
            new LeisureProfile(50, 50, 50, 0, 30), ["hana", "sachi"]);
        var guest = new Resident(Map, world, null, profile);
        Assert.Equal(("guest", "Guest", Third), (guest.Actor.Id, guest.Name, guest.HomeRoomId));
        Assert.All(guest.Memory.Known, m => Assert.Equal(Third, m.Station.House.Room.Id));
        Assert.DoesNotContain(guest.Memory.Known, m => m.ItemId == "neighbour_cup");
        guest.Advance(120 * Minute);
        Assert.True(guest.Drinks > 0 && guest.Meals > 0);
        Assert.All(world.Items.Where(i => i.Place is Placed p && p.Station.House.Room.Id == Third),
            i => Assert.StartsWith(i.Owner == "hana" ? "hana" : "sachi", i.Id));
    }

    [Fact]
    public void TwoHouseholdsUseOwnGoodsAndBedsWithoutForcingLinksOnNewcomers()
    {
        var h = new Household(Content);
        var linkedNewcomer = false;
        for (var i = 0; i < 3 * 60 * Minute; i++)
        {
            h.AdvanceTicks(1);
            if (h.World.Link is { } link && new[] { link.Leader, link.Follower }.Any(id => id is "hana" or "sachi"))
                linkedNewcomer = true;
        }
        Assert.False(linkedNewcomer);
        foreach (var resident in h.Residents)
        {
            Assert.True(resident.Drinks > 0, resident.Name + " did not drink");
            Assert.True(resident.Meals > 0, resident.Name + " did not eat");
            var home = resident.HomeRoomId;
            Assert.All(resident.Memory.Known, m => Assert.Equal(home, m.Station.House.Room.Id));
        }
        foreach (var item in h.World.Items)
        {
            if (item.Place is Placed placed)
            {
                if (placed.Station.House.Room.Id == Third)
                    Assert.True(item.Owner is "hana" or "sachi");
                if (item.Owner is "hana" or "sachi")
                    Assert.Equal(Third, placed.Station.House.Room.Id);
            }
            else if (item.Place is Held held && item.Owner is "hana" or "sachi")
                Assert.True(held.PersonId is "hana" or "sachi");
        }

        var sleeping = new Household(Content);
        sleeping.AdvanceTicks(17 * 60 * Minute);
        Assert.True(sleeping.Hana!.Sleeping && sleeping.Sachi!.Sleeping);
        Assert.True(sleeping.Aki.Sleeping && sleeping.Mio.Sleeping);
        var third = Map.Houses.Single(house => house.Room.Id == Third);
        var objects = third.Room.Objects.OfType<InteractiveObjectDefinition>().ToArray();
        Assert.Equal(third.World(objects.Single(o => o.Id == "bed").Position), sleeping.Hana.SleepingPlace);
        Assert.Equal(third.World(objects.Single(o => o.Id == "futon").Position), sleeping.Sachi.SleepingPlace);
        Assert.NotEqual(sleeping.Hana.SleepingPlace, sleeping.Sachi.SleepingPlace);
        Assert.NotEqual(sleeping.Aki.SleepingPlace, sleeping.Hana.SleepingPlace);
        var saved = sleeping.SaveJson();
        var reload = Household.Load(Content, saved);
        Assert.Equal(saved, reload.SaveJson());
        sleeping.AdvanceTicks(8 * 60 * Minute);
        reload.AdvanceTicks(8 * 60 * Minute);
        Assert.NotNull(reload.Hana);
        Assert.NotNull(reload.Sachi);
        Assert.False(reload.Hana!.Sleeping || reload.Sachi!.Sleeping);
        Assert.Equal(sleeping.SaveJson(), reload.SaveJson());
    }

    [Fact]
    public void ChangedFirstHouseCupIsUnseenBySecondHousehold()
    {
        var h = new Household(Content);
        var firstTable = Find(h.World, NextDoor, "table");
        var kitchenTable = Find(h.World, Kitchen, "table");
        MovePlayerTo(h, firstTable.House.World(firstTable.Furniture.InteractionPoint));
        Assert.True(h.World.Execute(h.Player, new(Verb.Take, Hand.Left, "neighbour_cup", firstTable)).Success);
        MovePlayerTo(h, kitchenTable.House.World(kitchenTable.Furniture.InteractionPoint));
        Assert.True(h.World.Execute(h.Player, new(Verb.Place, Hand.Left, "neighbour_cup", kitchenTable)).Success);

        Assert.Contains(h.Aki.Memory.Known, m => m.ItemId == "neighbour_cup");
        Assert.Contains(h.Mio.Memory.Known, m => m.ItemId == "neighbour_cup");
        Assert.DoesNotContain(h.Hana!.Memory.Known, m => m.ItemId == "neighbour_cup");
        Assert.DoesNotContain(h.Sachi!.Memory.Known, m => m.ItemId == "neighbour_cup");

        h.AdvanceTicks(90 * Minute);

        Assert.True(h.Aki.Surprises > 0);
        Assert.Equal(kitchenTable, Assert.IsType<Placed>(h.World.Items.Single(i => i.Id == "neighbour_cup").Place).Station);
        foreach (var resident in new[] { h.Hana, h.Sachi })
        {
            Assert.DoesNotContain(resident.Memory.Known, m => m.ItemId == "neighbour_cup");
            Assert.All(resident.Memory.Known, m => Assert.Equal(Third, m.Station.House.Room.Id));
        }
    }

    [Fact]
    public void ThirdHouseholdSaveReloadsAllResidentsAndContinuesIdentically()
    {
        var h = new Household(Content);
        h.AdvanceTicks(75 * Minute);
        var saved = h.SaveJson();
        var restored = Household.Load(Content, saved);
        Assert.Equal(saved, restored.SaveJson());
        Assert.Equal(4, restored.Residents.Count);
        var future = Household.Load(Content, saved);
        future.AdvanceTicks(120 * Minute);
        restored.AdvanceTicks(120 * Minute);
        Assert.Equal(future.SaveJson(), restored.SaveJson());
        Assert.All(restored.Residents, r => Assert.True(r.Meals > 0 && r.Drinks > 0, r.Name));
    }

    [Fact]
    public void ThirdHouseholdSaveRejectsInvalidRostersAndFixturesWithoutChangingLiveState()
    {
        var h = new Household(Content);
        h.AdvanceTicks(30 * Minute);
        var saved = h.SaveJson();
        var before = h.SaveJson();

        void Rejects(string json)
        {
            Assert.Throws<InvalidDataException>(() => Household.Load(Content, json));
            Assert.Equal(before, h.SaveJson());
        }

        JsonObject Parse() => JsonNode.Parse(saved)!.AsObject();

        var missing = Parse();
        missing["Residents"]!.AsArray().RemoveAt(3);
        Rejects(missing.ToJsonString());

        var duplicate = Parse();
        var duplicateResidents = duplicate["Residents"]!.AsArray();
        duplicateResidents.Add(duplicateResidents[2]!.DeepClone());
        Rejects(duplicate.ToJsonString());

        var ghost = Parse();
        ghost["Residents"]!.AsArray()[2]!["Id"] = "ghost";
        Rejects(ghost.ToJsonString());

        var nullState = Parse();
        nullState["Residents"]!.AsArray()[2] = null;
        Rejects(nullState.ToJsonString());

        var nullRoster = Parse();
        nullRoster["Residents"] = null;
        Rejects(nullRoster.ToJsonString());

        var staleTick = Parse();
        staleTick["Residents"]!.AsArray()[2]!["Tick"] = 0;
        Rejects(staleTick.ToJsonString());

        var foreignFixture = Parse();
        foreignFixture["Residents"]!.AsArray()[2]!["Destination"] = "bed";
        Rejects(foreignFixture.ToJsonString());

        var foreignMemory = Parse();
        foreignMemory["Residents"]!.AsArray()[2]!["Memory"]!.AsArray()[0]!["Fixture"] = "bed";
        Rejects(foreignMemory.ToJsonString());

        var unsupported = Parse();
        unsupported["Version"] = 99;
        Rejects(unsupported.ToJsonString());

        Assert.Throws<InvalidDataException>(() => Household.Load(BaseContent, saved));
        Assert.Throws<InvalidDataException>(() => Household.Load(Content, new Household(BaseContent).SaveJson()));
    }

    [Fact]
    public void VersionOneSaveLoadsForUnchangedTwoRoomWorldAndIsRejectedForThirdCottage()
    {
        var h = new Household(BaseContent);
        h.AdvanceTicks(65 * Minute);
        var v2 = h.SaveJson();
        var legacy = AsVersionOne(v2);
        Assert.Contains("\"Version\":1", legacy);

        var loaded = Household.Load(BaseContent, legacy);
        Assert.Equal(v2, loaded.SaveJson());
        loaded.AdvanceTicks(2 * 60 * Minute);
        h.AdvanceTicks(2 * 60 * Minute);
        Assert.Equal(h.SaveJson(), loaded.SaveJson());

        var third = new Household(Content);
        third.AdvanceTicks(20 * Minute);
        var thirdV1 = AsVersionOne(third.SaveJson());
        Assert.Throws<InvalidDataException>(() => Household.Load(Content, thirdV1));
        Assert.Throws<InvalidDataException>(() => Household.Load(Content, legacy));
        Assert.Throws<InvalidDataException>(() => Household.Load(BaseContent, "{bad json"));
        Assert.Throws<InvalidDataException>(() => Household.Load(BaseContent, "{}"));
    }

    [Fact]
    public void EatenItemMemorySurvivesReloadAgainstSeedIdentity()
    {
        var h = new Household(BaseContent);
        var table = Find(h.World, NextDoor, "table");
        MovePlayerTo(h, table.House.World(table.Furniture.InteractionPoint));
        Assert.True(h.World.Execute(h.Player, new(Verb.Take, Hand.Left, "neighbour_onigiri", table)).Success);
        Assert.True(h.World.Execute(h.Player, new(Verb.Eat, Hand.Left, "neighbour_onigiri")).Success);
        Assert.DoesNotContain(h.World.Items, i => i.Id == "neighbour_onigiri");
        Assert.Contains(h.Aki.Memory.Known, m => m.ItemId == "neighbour_onigiri");
        MovePlayerTo(h, h.Map.Spawn);

        var saved = h.SaveJson();
        var restored = Household.Load(BaseContent, saved);
        Assert.Equal(saved, restored.SaveJson());
        var remembered = restored.Aki.Memory.Known.Single(m => m.ItemId == "neighbour_onigiri");
        Assert.Equal("Onigiri", remembered.Definition.Name);
        Assert.Equal(NextDoor, remembered.Station.House.Room.Id);
        restored.AdvanceTicks(60 * Minute);
        Assert.True(restored.Aki.Drinks > 0);
        Assert.DoesNotContain(restored.Aki.Memory.Known, m => m.ItemId == "neighbour_onigiri");
    }
}
