using System.Text.Json;
using System.Text.Json.Nodes;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class TownHouseholdTests
{
    private const string Fourth = "fourth_cottage";
    private const string Fifth = "fifth_cottage";
    private const long Minute = SimulationClock.DefaultTicksPerGameMinute;
    private static readonly JsonSerializerOptions Camel = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static readonly WorldContentDocument Generated = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    private static readonly RoomDefinition FourthRoom = ExtraRoom(Fourth);
    private static readonly RoomDefinition FifthRoom = ExtraRoom(Fifth);

    private static RoomDefinition ExtraRoom(string id)
    {
        var template = Generated.Rooms.OfType<RoomDefinition>().Single(r => r.Id == "third_cottage");
        return new RoomDefinition(id, template.Width, template.Height, template.Objects.ToArray());
    }

    private static readonly HouseholdResidentDefinition Yui =
        new("yui", "Yui", "bed", 3, "garden", 72, 68);
    private static readonly HouseholdResidentDefinition Ren =
        new("ren", "Ren", "futon", 7, "shore", 55, 75);

    private static HouseholdDefinition[] DefaultHouseholds() =>
    [
        new(Fourth, 12, [Yui, Ren])
    ];

    private static TownLayout ExtendedTown(TownLayout town, params (string RoomId, GridPosition Origin)[] extra)
    {
        var width = town.Ground[0].Length;
        var add = Math.Max(0, extra.Max(e => e.Origin.X + TownLayout.CottageWidth) - width);
        return town with
        {
            Ground = town.Ground.Select(row => row + new string('G', add)).ToArray(),
            Props = town.Props.Select(row => row + new string('.', add)).ToArray(),
            Cottages = [.. town.Cottages, .. extra.Select(e => new CottageSite(e.RoomId, e.Origin))]
        };
    }

    private static string TownJson(TownLayout town, IEnumerable<RoomDefinition?> interiors, object? households = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["ground"] = town.Ground,
            ["props"] = town.Props,
            ["spawn"] = new { x = town.Spawn.X, y = town.Spawn.Y },
            ["beach"] = new { x = town.Beach.X, y = town.Beach.Y },
            ["cottages"] = town.Cottages.Select(c => new { roomId = c.RoomId, origin = new { x = c.Origin.X, y = c.Origin.Y } }).ToArray(),
            ["interiors"] = interiors.Where(r => r is not null).ToArray()
        };
        if (households is not null) payload["households"] = households;
        return JsonSerializer.Serialize(payload, Camel);
    }

    private static string RawHouseholdsJson(TownLayout town, IEnumerable<RoomDefinition?> interiors, string householdsJson)
    {
        var node = JsonNode.Parse(TownJson(town, interiors))!.AsObject();
        node["households"] = JsonNode.Parse(householdsJson);
        return node.ToJsonString();
    }

    private static WorldContentDocument ContentWithFourth(WardrobeMode mode = WardrobeMode.Normal, int food = 12,
        params HouseholdResidentDefinition[] residents)
    {
        var width = Generated.Town!.Ground[0].Length;
        var town = ExtendedTown(Generated.Town!, (Fourth, new GridPosition(width + 2, 4)));
        var room = mode switch
        {
            WardrobeMode.NoTable => FourthRoom with
            {
                Objects = FourthRoom.Objects.Where(o => o?.Id != "table").ToArray()
            },
            WardrobeMode.NoSink => FourthRoom with
            {
                Objects = FourthRoom.Objects.Where(o => o?.Id != "kitchen_sink").ToArray()
            },
            WardrobeMode.SharedBedside => FourthRoom with
            {
                Objects = FourthRoom.Objects.Select(o => o?.Id == "futon"
                    ? o with { Position = new GridPosition(3, 0), InteractionPoint = new GridPosition(2, 1), Width = 2, Height = 2 }
                    : o).ToArray()
            },
            _ => FourthRoom
        };
        var interiors = Generated.Rooms.OfType<RoomDefinition>().Append(room).ToArray();
        var list = residents.Length == 0 ? [Yui, Ren] : residents;
        var households = new[] { new HouseholdDefinition(Fourth, food, list) };
        return WorldContentJson.WithTown(Generated, TownJson(town, interiors, households));
    }

    private enum WardrobeMode { Normal, NoTable, NoSink, SharedBedside }

    private static WorldContentDocument FamilyTown(params FamilyTie[] ties) =>
        ContentWithFourth(WardrobeMode.Normal, 18,
            Yui with { BedId = "futon", Hunger = 0, Thirst = 0 },
            Ren with { BedId = "bed", Hunger = 0, Thirst = 0, LifeStage = "child", Age = 9 })
            with { FamilyTies = ties.Length > 0 ? ties : null };

    private static void Put(Resident resident, GridPosition tile) => resident.Actor.Body.Restore(
        new WalkerSnapshot(resident.Actor.Body.Speed, tile.X + .5, tile.Y + .5, default, default, 0));

    private static void MeetOnBeach(Household h)
    {
        Put(h.Residents[4], h.Map.Beach);
        Put(h.Residents[5], Beside(h, h.Map.Beach));
    }

    [Fact]
    public void SeededProfilesSurviveReloadAndRejectChangedStartingFacts()
    {
        var content = ContentWithFourth(WardrobeMode.Normal, 18,
            Yui with { VaryNeeds = true, VaryLeisure = true }, Ren) with { PopulationSeed = 12345 };
        var h = new Household(content);
        h.AdvanceTicks(96 * Minute);
        var saved = h.SaveJson();
        var resumed = Household.Load(content, saved);
        h.AdvanceTicks(60 * Minute);
        resumed.AdvanceTicks(60 * Minute);
        Assert.Equal(h.SaveJson(), resumed.SaveJson());
        var broken = JsonNode.Parse(saved)!;
        broken["Social"]!["Starts"]![0]!["Leisure"]!["Novelty"] = 999;
        Assert.Throws<InvalidDataException>(() => Household.Load(content, broken.ToJsonString()));
        Assert.Throws<InvalidDataException>(() => Household.Load(content with { PopulationSeed = 987 }, saved));
    }

    [Fact]
    public void NonParentWalkUsesRealNamesAndRestoresMidJourneyWithAnotherPairWaiting()
    {
        var content = FamilyTown(new FamilyTie("yui", "caregiver", "ren"));
        var h = new Household(content);
        MeetOnBeach(h);
        h.AdvanceTicks(38 * Minute);
        Assert.Equal("yui", h.World.Link?.Leader);
        Assert.Equal("ren", h.World.Link?.Follower);
        Assert.Equal("Walk Ren home", h.Residents[4].Goal);
        Assert.Equal("Walk with Yui", h.Residents[5].Goal);
        var saved = h.SaveJson();
        var resumed = Household.Load(content, saved);
        Assert.Equal(saved, resumed.SaveJson());
        var corrupt = JsonNode.Parse(saved)!;
        corrupt["Hands"]!["Follower"] = "mio";
        Assert.Throws<InvalidDataException>(() => Household.Load(content, corrupt.ToJsonString()));
        corrupt = JsonNode.Parse(saved)!;
        corrupt["Social"]!["Walks"]![0]!["Tick"] = -1;
        Assert.Throws<InvalidDataException>(() => Household.Load(content, corrupt.ToJsonString()));
        h.AdvanceTicks(40 * Minute);
        resumed.AdvanceTicks(40 * Minute);
        Assert.Equal(h.SaveJson(), resumed.SaveJson());
        Assert.True(h.FamilyWalks >= 2);
        Assert.Null(h.World.Link);
    }

    [Theory]
    [InlineData("parent")]
    [InlineData("sibling")]
    [InlineData(null)]
    public void RelatedOrNotHousematesCanChatButDoNotAutomaticallyEscort(string? role)
    {
        var h = new Household(FamilyTown(role == null ? [] : [new FamilyTie("yui", role, "ren")]));
        var yui = h.Residents[4];
        var ren = h.Residents[5];
        var home = h.Map.Houses.Single(x => x.Room.Id == Fourth);
        Put(yui, home.InsideDoor);
        Put(ren, Beside(h, home.InsideDoor));
        h.AdvanceTicks(4 * Minute);
        Assert.Equal(1, yui.Conversations);
        Assert.Equal(1, ren.Conversations);
        Assert.DoesNotContain("Dad", ren.Bubble);
        Assert.DoesNotContain("Mio", yui.Bubble);
        MeetOnBeach(h);
        h.AdvanceTicks(36 * Minute);
        Assert.Null(h.World.Link);
        Assert.Equal(0, h.FamilyWalks);
    }

    [Fact]
    public void CrossHouseFamilyCanRecogniseOneAnotherButDoesNotShareMemoriesOrFoodRights()
    {
        var content = FamilyTown(new FamilyTie("hana", "sibling", "yui"));
        var town = content.Town!;
        var cove = new TownDestination("cove", "The cove", "shore", [town.Beach], ["watch"]);
        var h = new Household(content with { Town = town with { Destinations = [cove] } });
        var yui = h.Residents[4];
        Assert.DoesNotContain("hana", yui.Profile.OwnerIds);
        Assert.DoesNotContain(yui.Memory.Known, item => item.ItemId == "hana_cup");
        h.AdvanceTicks(2 * Minute);
        Assert.Equal(0, yui.Conversations);
        Put(yui, h.Map.Beach);
        Put(h.Hana!, Beside(h, h.Map.Beach));
        Put(h.Sachi!, h.Map.Spawn);
        h.AdvanceTicks(2 * Minute);
        Assert.Contains("game later", h.Hana!.Bubble);
        Assert.Equal(1, yui.Conversations);
        Assert.Equal(1, h.Hana.Conversations);
        Assert.DoesNotContain(yui.Memory.Known, item => item.ItemId == "hana_cup");
    }

    [Fact]
    public void CrossHomeCareIsNotAnInstructionToWalkToTheWrongHouse()
    {
        var h = new Household(FamilyTown(new FamilyTie("sachi", "caregiver", "ren")));
        var sachi = h.Sachi!;
        var ren = h.Residents[5];
        sachi.Actor.Needs.Restore(new Needs().Capture());
        Put(sachi, h.Map.Beach);
        Put(ren, Beside(h, h.Map.Beach));
        h.AdvanceTicks(41 * Minute);
        Assert.Null(h.World.Link);
        Assert.Equal(0, h.FamilyWalks);
        Assert.NotEqual(sachi.HomeRoomId, ren.HomeRoomId);
    }

    [Fact]
    public void FamilyConversationTurnsSurviveReloadWhenThreeRelativesMeet()
    {
        var content = FamilyTown(new FamilyTie("hana", "sibling", "yui"));
        var town = content.Town!;
        var cove = new TownDestination("cove", "The cove", "shore", [town.Beach], ["watch"]);
        content = content with { Town = town with { Destinations = [cove] } };
        var h = new Household(content);
        // Keep this group at the same meeting point for two social opportunities.
        var root = JsonNode.Parse(h.SaveJson())!;
        foreach (var r in root["Residents"]!.AsArray())
        {
            r!["PastimeUntil"] = 150 * Minute;
            r["Needs"]!["Hunger"] = 0;
            r["Needs"]!["Thirst"] = 0;
        }
        h = Household.Load(content, root.ToJsonString());
        Put(h.Aki, h.Map.Spawn);
        Put(h.Mio, h.Map.Spawn);
        Put(h.Hana!, town.Beach);
        Put(h.Sachi!, new(town.Beach.X - 1, town.Beach.Y));
        Put(h.Residents[4], new(town.Beach.X + 1, town.Beach.Y));
        h.AdvanceTicks(4 * Minute);
        Assert.Equal(1, h.Hana!.Conversations);
        Assert.Equal(1, h.Sachi!.Conversations);
        Assert.Equal(0, h.Residents[4].Conversations);
        var resumed = Household.Load(content, h.SaveJson());
        h.AdvanceTicks(120 * Minute);
        resumed.AdvanceTicks(120 * Minute);
        Assert.Equal(h.SaveJson(), resumed.SaveJson());
        Assert.Equal(2, h.Hana.Conversations);
        Assert.Equal(1, h.Sachi.Conversations);
        Assert.Equal(1, h.Residents[4].Conversations);
    }

    [Fact]
    public void UrgentThirstReleasesTheRealFollowerAndDoesNotLeaveAStaleJourney()
    {
        var content = FamilyTown(new FamilyTie("yui", "caregiver", "ren"));
        var h = new Household(content);
        MeetOnBeach(h);
        h.AdvanceTicks(38 * Minute);
        Assert.Equal("ren", h.World.Link?.Follower);
        var ren = h.Residents[5];
        ren.Actor.Needs.Restore(new Needs(0, 75).Capture());
        h.AdvanceTicks(2);
        Assert.Null(h.World.Link);
        Assert.Equal("Get a drink", ren.Goal);
        Assert.Equal(h.SaveJson(), Household.Load(content, h.SaveJson()).SaveJson());
    }

    [Fact]
    public void CareDoesNotSummonSomeoneOrOverruleAnUrgentNeed()
    {
        var h = new Household(FamilyTown(new FamilyTie("yui", "caregiver", "ren")));
        Put(h.Residents[4], h.Map.Beach);
        h.AdvanceTicks(38 * Minute);
        Assert.Null(h.World.Link);
        Put(h.Residents[5], Beside(h, h.Map.Beach));
        h.Residents[5].Actor.Needs.Restore(new Needs(0, 85).Capture());
        h.AdvanceTicks(1);
        Assert.Null(h.World.Link);
    }

    [Fact]
    public void FullHandsDoNotDropEitherCupOrConsumeTheWalkOpportunity()
    {
        var h = new Household(FamilyTown(new FamilyTie("yui", "caregiver", "ren")));
        var yui = h.Residents[4];
        var table = h.World.Stations.Single(s => s.House.Room.Id == Fourth && s.Definition.ObjectId == "table");
        var port = table.House.World(table.Furniture.InteractionPoint);
        Put(yui, port);
        Assert.True(h.World.Execute(yui.Actor, new(Verb.Take, Hand.Left, "yui_cup", table)).Success);
        Assert.True(h.World.Execute(yui.Actor, new(Verb.Take, Hand.Right, "ren_cup", table)).Success);
        MeetOnBeach(h);
        h.AdvanceTicks(38 * Minute);
        Assert.Null(h.World.Link);
        Assert.Equal("yui_cup", h.World.InHand(yui.Actor, Hand.Left)?.Id);
        Assert.Equal("ren_cup", h.World.InHand(yui.Actor, Hand.Right)?.Id);
        Put(yui, port);
        Assert.True(h.World.Execute(yui.Actor, new(Verb.Place, Hand.Right, "ren_cup", table)).Success);
        MeetOnBeach(h);
        h.AdvanceTicks(1);
        Assert.Equal("yui", h.World.Link?.Leader);
        Assert.Equal(Hand.Right, h.World.Link?.LeadingHand);
        Assert.Equal("yui_cup", h.World.InHand(yui.Actor, Hand.Left)?.Id);
    }

    [Fact]
    public void TwoAuthoredCaregiverPairsGetTurnsWithoutAnyoneJoiningTwice()
    {
        var width = Generated.Town!.Ground[0].Length;
        var town = ExtendedTown(Generated.Town!, (Fourth, new(width + 2, 4)), (Fifth, new(width + 16, 4)));
        var adult = Yui with { Hunger = 0, Thirst = 0 };
        var teen = Ren with { LifeStage = "teen", Hunger = 0, Thirst = 0 };
        var households = new HouseholdDefinition[]
        {
            new(Fourth, 12, [adult, teen]),
            new(Fifth, 12, [adult with { Id = "aya", Name = "Aya", LifeStage = "elder" },
                teen with { Id = "jin", Name = "Jin" }])
        };
        var snapshot = TownJson(town, [.. Generated.Rooms, FourthRoom, FifthRoom], households);
        var content = WorldContentJson.WithTown(Generated, snapshot) with
        {
            FamilyTies = [new FamilyTie("yui", "caregiver", "ren"), new FamilyTie("aya", "caregiver", "jin")]
        };
        var h = new Household(content);
        Put(h.Residents[4], new(25, 22));
        Put(h.Residents[5], new(24, 22));
        Put(h.Residents[6], new(32, 22));
        Put(h.Residents[7], new(33, 22));
        var seen = new HashSet<(string, string)>();
        for (var tick = 0; tick < 60 * Minute; tick++)
        {
            h.AdvanceTicks(1);
            if (h.World.Link is { } link) seen.Add((link.Leader, link.Follower));
        }
        Assert.Contains(("yui", "ren"), seen);
        Assert.Contains(("aya", "jin"), seen);
        Assert.Equal(seen.Count, h.FamilyWalks);
    }

    [Fact]
    public void AChildSleepsInTheirAssignedBedAndAnAdultCanUseAFuton()
    {
        var h = new Household(FamilyTown());
        h.AdvanceTicks(1080 * Minute);
        Assert.True(h.Residents[5].IsChild);
        Assert.True(h.Residents[5].Sleeping);
        Assert.Contains("bed", h.Residents[5].Reason);
        Assert.Contains("futon", h.Residents[4].Reason);
    }

    [Fact]
    public void AuthoredCaregiverAndChildCanMeetAndWalkWithoutMovingTheirBodiesByHand()
    {
        var content = ContentWithFourth(WardrobeMode.Normal, 18,
            Yui with { Interest = "shore", Hunger = 0, Thirst = 0 },
            Ren with { LifeStage = "child", Hunger = 0, Thirst = 0 })
            with { FamilyTies = [new FamilyTie("yui", "caregiver", "ren")] };
        var h = new Household(content);
        var child = h.Residents[5];
        var caregiver = h.Residents[4];
        var previous = child.Actor.Body.Capture();
        var started = false;
        for (var tick = 0; tick < 240 * Minute; tick++)
        {
            h.AdvanceTicks(1);
            var body = child.Actor.Body;
            Assert.InRange(Math.Abs(body.X - previous.X), 0, .20);
            Assert.InRange(Math.Abs(body.Y - previous.Y), 0, .20);
            previous = body.Capture();
            if (h.World.Link is { Leader: "yui", Follower: "ren" }) started = true;
            else if (started) break;
        }
        Assert.True(started, $"{caregiver.Goal} at {caregiver.Actor.Body.Tile} / {child.Goal} at {child.Actor.Body.Tile}");
        Assert.Equal(h.Map.Houses.Single(x => x.Room.Id == Fourth).InsideDoor, caregiver.Actor.Body.Tile);
        Assert.Null(h.World.Link);
    }

    private static void MovePlayerTo(Household h, GridPosition tile) =>
        h.Player.Body.Restore(new WalkerSnapshot(h.Player.Body.Speed, tile.X + .5, tile.Y + .5, default, default, 0));

    private static GridPosition Beside(Household h, GridPosition tile)
    {
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            var p = new GridPosition(tile.X + dx, tile.Y + dy);
            if (h.Map.CanEnter(p)) return p;
        }
        throw new InvalidOperationException("No free neighbour.");
    }

    [Fact]
    public void DefaultSnapshotParityKeepsHouseholdsOutOfTheCompiledDocument()
    {
        var content = WorldContentJson.WithTown(Generated, TownJson(Generated.Town!, Generated.Rooms));
        Assert.Null(content.Households);
        Assert.Equal(WorldContentJson.Write(Generated), WorldContentJson.Write(content));
        Assert.DoesNotContain("\"households\"", WorldContentJson.Write(content), StringComparison.Ordinal);

        var explicitEmpty = WorldContentJson.WithTown(Generated,
            TownJson(Generated.Town!, Generated.Rooms, Array.Empty<HouseholdDefinition>()));
        Assert.Null(explicitEmpty.Households);
        Assert.Equal(WorldContentJson.Write(Generated), WorldContentJson.Write(explicitEmpty));
        Assert.DoesNotContain("\"households\"", WorldContentJson.Write(explicitEmpty), StringComparison.Ordinal);
    }

    [Fact]
    public void AuthoredHouseholdCompilesCupsFoodBedsNeedsAndIndependentResidents()
    {
        var content = ContentWithFourth();
        Assert.Empty(content.Validate());
        Assert.NotNull(content.Households);

        var house = new Household(content);
        Assert.Equal(["neighbour", "mio", "hana", "sachi", "yui", "ren"], house.Residents.Select(r => r.Actor.Id));
        Assert.Equal([false, false, false, false, true, true], house.Residents.Select(r => r.IsAuthored));
        Assert.Equal([0, 0, 0, 0, 3, 7], house.Residents.Select(r => r.Appearance));

        var yui = house.Residents.Single(r => r.Actor.Id == "yui");
        var ren = house.Residents.Single(r => r.Actor.Id == "ren");
        Assert.Equal(("Yui", "yui", Fourth, "bed"), (yui.Name, yui.Profile.Id, yui.HomeRoomId, yui.Profile.BedObjectId));
        Assert.Equal(("Ren", "ren", Fourth, "futon"), (ren.Name, ren.Profile.Id, ren.HomeRoomId, ren.Profile.BedObjectId));
        Assert.False(yui.IsChild);
        Assert.False(ren.IsChild);
        Assert.Equal(["yui", "ren"], yui.Profile.OwnerIds);
        Assert.Equal(["yui", "ren"], ren.Profile.OwnerIds);
        Assert.True(yui.Preferences.Garden > yui.Preferences.Sea);
        Assert.True(ren.Preferences.Sea > ren.Preferences.Garden);
        Assert.Equal(0, yui.Preferences.Reading);
        Assert.Equal(0, ren.Preferences.Reading);
        Assert.Equal((72, 68), (yui.Actor.Needs.Hunger, yui.Actor.Needs.Thirst));
        Assert.Equal((55, 75), (ren.Actor.Needs.Hunger, ren.Actor.Needs.Thirst));

        var cups = content.Supplies!.Items.Where(i => i.DefinitionId == "cup" &&
            i.RoomId == Fourth && i.Owner is "yui" or "ren").ToArray();
        Assert.Equal(2, cups.Length);
        Assert.Equal(["ren", "yui"], cups.Select(i => i.Owner!).Order().ToArray());
        Assert.All(cups, cup =>
        {
            Assert.Equal("cup", cup.DefinitionId);
            Assert.False(cup.Stored);
            Assert.Equal("table", cup.ObjectId);
        });
        Assert.Equal(["ren_cup", "yui_cup"], cups.Select(c => c.Id).Order().ToArray());

        var food = content.Supplies.Items.Where(i => i.RoomId == Fourth && i.DefinitionId == "onigiri").ToArray();
        Assert.Equal(12, food.Length);
        Assert.All(food, item =>
        {
            Assert.Equal("yui", item.Owner);
            Assert.True(item.Stored);
            Assert.Equal("kitchen_sink", item.ObjectId);
        });
        Assert.Equal(Enumerable.Range(0, 12).ToArray(), food.Select(i => i.Slot).Order().ToArray());
        Assert.All(food, item => Assert.Contains("_food_", item.Id, StringComparison.Ordinal));
        Assert.True(content.Supplies.Fixtures.Single(f => f.RoomId == Fourth && f.ObjectId == "kitchen_sink").StorageSlots >= 12);

        var fourth = house.Map.Houses.Single(h => h.Room.Id == Fourth);
        var bed = fourth.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Id == "bed");
        var futon = fourth.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Id == "futon");
        Assert.Equal(fourth.World(bed.InteractionPoint), yui.Actor.Body.Tile);
        Assert.Equal(fourth.World(futon.InteractionPoint), ren.Actor.Body.Tile);
        Assert.NotEqual(yui.Actor.Body.Tile, ren.Actor.Body.Tile);
        Assert.Equal(house.Residents.Count, house.Residents.Select(r => r.Actor.Body.Tile).Distinct().Count());
        foreach (var resident in new[] { yui, ren })
        {
            Assert.True(house.Map.CanEnter(resident.Actor.Body.Tile));
            Assert.NotNull(GridPath.Find(resident.Actor.Body.Tile, house.Map.Beach, house.Map.CanEnter,
                house.Map.Width * house.Map.Height));
            Assert.All(resident.Memory.Known, m => Assert.Equal(Fourth, m.Station.House.Room.Id));
        }
        Assert.Contains(yui.Memory.Known, m => m.ItemId == "yui_cup");
        Assert.Contains(yui.Memory.Known, m => m.ItemId == "ren_cup");

        var roundTrip = WorldContentJson.Read(WorldContentJson.Write(content));
        Assert.Single(roundTrip.Households!);
        Assert.Equal(WorldContentJson.Write(content), WorldContentJson.Write(roundTrip));
        Assert.Contains("\"households\"", WorldContentJson.Write(content), StringComparison.Ordinal);
    }

    [Fact]
    public void BoundariesAllowEmptyFoodAndFullFoodAndRepeatedNames()
    {
        var noFood = ContentWithFourth(food: 0);
        Assert.DoesNotContain(noFood.Supplies!.Items, i => i.RoomId == Fourth && i.DefinitionId == "onigiri");
        Assert.Equal(2, noFood.Supplies.Items.Count(i => i.RoomId == Fourth && i.DefinitionId == "cup"));

        var full = ContentWithFourth(food: 36, residents:
        [
            Yui with { Appearance = 0, Hunger = 0, Thirst = 100, Name = "Same" },
            Ren with { Appearance = 10, Hunger = 100, Thirst = 0, Name = "Same" }
        ]);
        Assert.Equal(36, full.Supplies!.Items.Count(i => i.RoomId == Fourth && i.DefinitionId == "onigiri"));
        Assert.Equal(36, full.Supplies.Fixtures.Single(f => f.RoomId == Fourth && f.ObjectId == "kitchen_sink").StorageSlots);
        var h = new Household(full);
        Assert.Equal(["Same", "Same"], h.Residents.Where(r => r.IsAuthored).Select(r => r.Name));
        Assert.Equal([0, 10], h.Residents.Where(r => r.IsAuthored).Select(r => r.Appearance));
        Assert.Equal((0, 100), h.Residents.Single(r => r.Actor.Id == "yui") is var y ? (y.Actor.Needs.Hunger, y.Actor.Needs.Thirst) : default);
        Assert.Equal((100, 0), h.Residents.Single(r => r.Actor.Id == "ren") is var r ? (r.Actor.Needs.Hunger, r.Actor.Needs.Thirst) : default);
    }

    [Fact]
    public void AuthoredResidentsEatDrinkSleepAndAreGreetedAndInvited()
    {
        var content = ContentWithFourth();
        var h = new Household(content);
        var yui = h.Residents.Single(r => r.Actor.Id == "yui");
        var ren = h.Residents.Single(r => r.Actor.Id == "ren");
        for (var i = 0; i < 180 * Minute; i++)
        {
            h.AdvanceTicks(1);
            if (h.World.Link is { } link)
                Assert.DoesNotContain("yui", new[] { link.Leader, link.Follower });
            if (h.World.Link is { } other)
                Assert.DoesNotContain("ren", new[] { other.Leader, other.Follower });
        }
        Assert.True(yui.Drinks > 0 && yui.Meals > 0);
        Assert.True(ren.Drinks > 0 && ren.Meals > 0);
        Assert.Equal(12 - yui.Meals - ren.Meals,
            h.World.Items.Count(i => i.Definition.Id == "onigiri" && i.Owner == "yui" && i.Place is Placed p && p.Station.House.Room.Id == Fourth));
        Assert.All(h.World.Items.Where(i => i.Owner is "yui" or "ren"), item =>
        {
            if (item.Place is Placed placed) Assert.Equal(Fourth, placed.Station.House.Room.Id);
            else if (item.Place is Held held) Assert.Contains(held.PersonId, new[] { "yui", "ren" });
        });
        Assert.All(yui.Memory.Known.Concat(ren.Memory.Known), m => Assert.Equal(Fourth, m.Station.House.Room.Id));

        var greetingHouse = new Household(content);
        var guest = greetingHouse.Residents.Single(r => r.Actor.Id == "ren");
        MovePlayerTo(greetingHouse, Beside(greetingHouse, guest.Actor.Body.Tile));
        var greeting = greetingHouse.Greet(guest);
        Assert.True(greeting.Success, greeting.Message);
        Assert.Equal(1, greetingHouse.Greetings);
        Assert.NotEmpty(greeting.Message);
        var invite = greetingHouse.Invite(guest);
        Assert.True(invite.Success, invite.Message);
        Assert.Equal("ren", greetingHouse.World.Link?.Follower);
        greetingHouse.LetGo();
        Assert.Null(greetingHouse.World.Link);

        var sleepHouse = new Household(content);
        sleepHouse.AdvanceTicks(17 * 60 * Minute);
        var sleepyYui = sleepHouse.Residents.Single(r => r.Actor.Id == "yui");
        var sleepyRen = sleepHouse.Residents.Single(r => r.Actor.Id == "ren");
        Assert.True(sleepyYui.Sleeping && sleepyRen.Sleeping);
        var fourth = sleepHouse.Map.Houses.Single(home => home.Room.Id == Fourth);
        var objects = fourth.Room.Objects.OfType<InteractiveObjectDefinition>().ToArray();
        Assert.Equal(fourth.World(objects.Single(o => o.Id == "bed").Position), sleepyYui.SleepingPlace);
        Assert.Equal(fourth.World(objects.Single(o => o.Id == "futon").Position), sleepyRen.SleepingPlace);
        Assert.NotEqual(sleepyYui.SleepingPlace, sleepyRen.SleepingPlace);
    }

    [Fact]
    public void SixthResidentSaveLoadContinuesDeterministically()
    {
        var content = ContentWithFourth();
        var h = new Household(content);
        h.AdvanceTicks(75 * Minute);
        var saved = h.SaveJson();
        var restored = Household.Load(content, saved);
        Assert.Equal(saved, restored.SaveJson());
        Assert.Equal(6, restored.Residents.Count);
        Assert.Equal(["yui", "ren"], restored.Residents.Where(r => r.IsAuthored).Select(r => r.Actor.Id));
        Assert.Equal(saved, Household.Load(content, saved).SaveJson());
        var future = Household.Load(content, saved);
        future.AdvanceTicks(120 * Minute);
        restored.AdvanceTicks(120 * Minute);
        Assert.Equal(future.SaveJson(), restored.SaveJson());
        Assert.All(restored.Residents, r => Assert.True(r.Meals > 0 && r.Drinks > 0, r.Name));
        Assert.Equal(3, restored.Residents.Single(r => r.Actor.Id == "yui").Appearance);
        Assert.Equal(7, restored.Residents.Single(r => r.Actor.Id == "ren").Appearance);
        Assert.Throws<InvalidDataException>(() => Household.Load(Generated, saved));
    }

    [Fact]
    public void RepeatedWithTownIsIdempotentAndDeletionMoveOrRemovalLeavesNoStaleItems()
    {
        var width = Generated.Town!.Ground[0].Length;
        var town = ExtendedTown(Generated.Town!, (Fourth, new GridPosition(width + 2, 4)),
            (Fifth, new GridPosition(width + 16, 4)));
        var interiors = Generated.Rooms.OfType<RoomDefinition>().Append(FourthRoom).Append(FifthRoom).ToArray();
        var households = DefaultHouseholds();

        var first = WorldContentJson.WithTown(Generated, TownJson(town, interiors, households));
        var second = WorldContentJson.WithTown(first, TownJson(town, interiors, households));
        Assert.Equal(WorldContentJson.Write(first), WorldContentJson.Write(second));
        Assert.Equal(first.Supplies!.Items.Count, first.Supplies.Items.Select(i => i.Id).Distinct().Count());
        Assert.Equal(2, first.Supplies.Items.Count(i => i.RoomId == Fourth && i.DefinitionId == "cup"));
        Assert.Equal(12, first.Supplies.Items.Count(i => i.RoomId == Fourth && i.DefinitionId == "onigiri"));

        var changed = new[]
        {
            new HouseholdDefinition(Fourth, 5, [Yui with { Appearance = 9, Name = "Yui Again" }, new("kaito", "Kaito", "futon", 4, "shore", 60, 60)])
        };
        var edited = WorldContentJson.WithTown(first, TownJson(town, interiors, changed));
        Assert.DoesNotContain(edited.Supplies!.Items, i => i.Id == "ren_cup");
        Assert.DoesNotContain(edited.Supplies.Items, i => i.Id.StartsWith("yui_food_", StringComparison.Ordinal) && i.Slot >= 5);
        Assert.Equal(5, edited.Supplies.Items.Count(i => i.RoomId == Fourth && i.DefinitionId == "onigiri"));
        Assert.Contains(edited.Supplies.Items, i => i.Id == "kaito_cup" && i.Owner == "kaito");
        Assert.Equal(edited.Supplies.Items.Count, edited.Supplies.Items.Select(i => i.Id).Distinct().Count());
        Assert.Equal(["neighbour", "mio", "hana", "sachi", "yui", "kaito"],
            new Household(edited).Residents.Select(r => r.Actor.Id));
        Assert.Equal("Yui Again", new Household(edited).Residents.Single(r => r.Actor.Id == "yui").Name);

        var movedDefinition = new[] { new HouseholdDefinition(Fifth, 7, [Yui, Ren]) };
        var moved = WorldContentJson.WithTown(edited, TownJson(town, interiors, movedDefinition));
        Assert.DoesNotContain(moved.Supplies!.Items, i => i.RoomId == Fourth);
        Assert.DoesNotContain(moved.Supplies.Items, i => i.Owner == "kaito");
        Assert.Equal(7, moved.Supplies.Items.Count(i => i.RoomId == Fifth && i.DefinitionId == "onigiri"));
        Assert.Equal(2, moved.Supplies.Items.Count(i => i.RoomId == Fifth && i.DefinitionId == "cup"));
        Assert.Equal(moved.Supplies.Items.Count, moved.Supplies.Items.Select(i => i.Id).Distinct().Count());
        var movedHouse = new Household(moved);
        Assert.All(movedHouse.Residents.Where(r => r.IsAuthored), r => Assert.Equal(Fifth, r.HomeRoomId));
        Assert.All(movedHouse.Residents.Where(r => r.IsAuthored), r => Assert.Equal(new GridPosition(width + 16, 4),
            movedHouse.Map.Houses.Single(h => h.Room.Id == Fifth).Origin));

        var removed = WorldContentJson.WithTown(moved, TownJson(town, interiors, Array.Empty<HouseholdDefinition>()));
        Assert.Null(removed.Households);
        Assert.DoesNotContain("\"households\"", WorldContentJson.Write(removed), StringComparison.Ordinal);
        Assert.DoesNotContain(removed.Supplies!.Items, i => i.RoomId == Fourth || i.RoomId == Fifth);
        Assert.Equal(["neighbour", "mio", "hana", "sachi"], new Household(removed).Residents.Select(r => r.Actor.Id));
        var baseline = WorldContentJson.WithTown(Generated, TownJson(town, interiors));
        Assert.Equal(WorldContentJson.Write(baseline), WorldContentJson.Write(removed));
    }

    [Fact]
    public void MalformedHouseholdsAreRejectedWithInvalidDataException()
    {
        var width = Generated.Town!.Ground[0].Length;
        var town = ExtendedTown(Generated.Town!, (Fourth, new GridPosition(width + 2, 4)));
        var interiors = Generated.Rooms.OfType<RoomDefinition>().Append(FourthRoom).ToArray();

        void Rejects(HouseholdDefinition?[] households)
        {
            Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(Generated, TownJson(town, interiors, households)));
        }
        void RejectsRaw(string raw)
        {
            Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(Generated, RawHouseholdsJson(town, interiors, raw)));
        }

        var valid = DefaultHouseholds();
        Assert.Empty(WorldContentJson.WithTown(Generated, TownJson(town, interiors, valid)).Validate());

        foreach (var room in new[] { "engawa_cottage_kitchen", "next_door", "third_cottage", "missing_cottage" })
            Rejects([new(room, 2, [Yui, Ren])]);
        Rejects([new(Fourth, 2, [Yui, Ren]), new(Fourth, 3, [new("other", "Other", "bed", 0, "garden", 50, 50)])]);
        Rejects([null]);
        Rejects([new(Fourth, -1, [Yui, Ren])]);
        Rejects([new(Fourth, 37, [Yui, Ren])]);
        Rejects([new(Fourth, 2, null)]);
        Rejects([new(Fourth, 2, [])]);
        Rejects([new(Fourth, 2, [null])]);

        foreach (var bad in new[]
        {
            Yui with { Appearance = -1 }, Yui with { Appearance = 11 },
            Yui with { Hunger = -1 }, Yui with { Hunger = 101 },
            Yui with { Thirst = -1 }, Yui with { Thirst = 101 },
            Yui with { Interest = "reading" }, Yui with { Interest = "" }, Yui with { Interest = "Garden" },
            Yui with { Name = "" }, Yui with { Name = "   " },
            Yui with { Id = "" }, Yui with { Id = "Yui" }, Yui with { Id = "1yui" }, Yui with { Id = "yui-x" },
            Yui with { Id = "traveller" }, Yui with { Id = "neighbour" }, Yui with { Id = "mio" },
            Yui with { Id = "hana" }, Yui with { Id = "sachi" },
            Yui with { BedId = "" }, Yui with { BedId = "table" }, Yui with { BedId = "missing_bed" }
        })
        {
            Rejects([new(Fourth, 2, [bad, Ren])]);
        }
        Rejects([new(Fourth, 2, [Yui, Yui with { Name = "Other" }])]);
        Rejects([new(Fourth, 2, [Yui, Ren with { BedId = "bed" }])]);
        Rejects([new(Fourth, 2, [Yui, Ren]), new(Fifth, 2, [Yui, Ren])]);

        RejectsRaw("""{"roomId":"fourth_cottage","food":"many","residents":[]}""");
        RejectsRaw("""{"roomId":"fourth_cottage","food":2,"residents":"none"}""");
        RejectsRaw("""{"roomId":"fourth_cottage","food":2,"residents":[{"id":"yui","name":"Yui","bedId":"bed","appearance":"three","interest":"garden","hunger":50,"thirst":50}]}""");
        Assert.Throws<InvalidDataException>(() =>
            WorldContentJson.WithTown(Generated, RawHouseholdsJson(town, interiors, "\"not an array\"")));

        var noTableTown = ExtendedTown(Generated.Town!, (Fourth, new GridPosition(width + 2, 4)));
        var noTableRoom = FourthRoom with { Objects = FourthRoom.Objects.Where(o => o?.Id != "table").ToArray() };
        Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(Generated,
            TownJson(noTableTown, Generated.Rooms.OfType<RoomDefinition>().Append(noTableRoom).ToArray(),
                new[] { new HouseholdDefinition(Fourth, 2, [Yui, Ren]) })));
        var noSinkRoom = FourthRoom with { Objects = FourthRoom.Objects.Where(o => o?.Id != "kitchen_sink").ToArray() };
        Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(Generated,
            TownJson(noTableTown, Generated.Rooms.OfType<RoomDefinition>().Append(noSinkRoom).ToArray(),
                new[] { new HouseholdDefinition(Fourth, 2, [Yui, Ren]) })));

        Assert.Throws<InvalidDataException>(() => ContentWithFourth(WardrobeMode.SharedBedside));
    }

    [Fact]
    public void InvalidManualHouseholdContentIsRejectedByHouseholdConstructor()
    {
        var content = ContentWithFourth();
        var broken = content with
        {
            Households = [new HouseholdDefinition(Fourth, 12, [Yui with { Id = "traveller" }, Ren])]
        };
        Assert.Throws<InvalidDataException>(() => new Household(broken));
    }
}
