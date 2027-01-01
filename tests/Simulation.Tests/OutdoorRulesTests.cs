using System.Text.Json;
using System.Text.Json.Nodes;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class OutdoorRulesTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static WorldContentDocument Reference() => WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    private static InteractiveObjectDefinition Object(string id, int x, int y, int ix, int iy,
        int width = 1, int height = 1, int facing = 0, string? label = null) =>
        new(id, new GridPosition(x, y), new GridPosition(ix, iy), width, height, facing, label);

    private static TownLayout FlatTown(int width, int height, params CottageSite[] cottages) => new(
        Enumerable.Repeat(new string('G', width), height).ToArray(),
        Enumerable.Repeat(new string('.', width), height).ToArray(),
        new GridPosition(1, height - 1),
        new GridPosition(width - 2, height - 1),
        cottages);

    private static RoomDefinition HomeRoom() => new("home", 8, 6, []);

    private static RoomDefinition NextDoorRoom() => new("next_door", 8, 6,
    [
        Object("bed", 0, 0, 0, 3, 2, 3),
        Object("futon", 2, 0, 2, 2, 2, 2),
        Object("table", 4, 3, 3, 3, 2, 2),
        Object("kitchen_sink", 6, 0, 6, 1)
    ]);

    private static WorldContentDocument CompileFlat(TownLayout town, params RoomDefinition[] rooms) =>
        WorldContentJson.WithTown(
            new WorldContentDocument(1, rooms, new PhysicalContent([], [], [])),
            TownJson(town, rooms));

    private static string TownJson(TownLayout town, params RoomDefinition[] rooms)
    {
        var node = JsonSerializer.SerializeToNode(town, Web)!.AsObject();
        node["interiors"] = JsonSerializer.SerializeToNode(rooms, Web);
        return node.ToJsonString();
    }

    private static InteractiveObjectDefinition OutdoorBench() =>
        Object("bench_garden", 20, 10, 20, 11, 2, 1);

    // ---------- catalog and JSON shape ----------

    [Fact]
    public void FountainIsASupportedTapOnlyOutdoorFixture()
    {
        Assert.True(FurnitureCatalog.Supports("fountain"));
        var item = Object("fountain_spring", 5, 5, 5, 6);
        var fixture = FurnitureCatalog.Fixture(OutdoorRules.RoomId, item);

        Assert.NotNull(fixture);
        Assert.Equal(OutdoorRules.RoomId, fixture.RoomId);
        Assert.Equal("fountain_spring", fixture.ObjectId);
        Assert.Equal("Fountain", fixture.Name);
        Assert.True(fixture.Tap);
        Assert.Equal(0, fixture.SurfaceSlots);
        Assert.Equal(0, fixture.StorageSlots);
        Assert.Empty(fixture.Validate());
    }

    [Fact]
    public void FacingLabelAndAllowBlockedRoundTripAndOmitDefaults()
    {
        var defaultRoom = new RoomDefinition("room_meta", 8, 6,
            [Object("chair", 1, 1, 2, 1)]);
        var defaultJson = WorldContentJson.Write(new WorldContentDocument(1, [defaultRoom]));
        Assert.DoesNotContain("\"facing\"", defaultJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"label\"", defaultJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"allowBlocked\"", defaultJson, StringComparison.Ordinal);

        var readDefault = WorldContentJson.Read(defaultJson);
        var defaultObject = Assert.Single(Assert.Single(readDefault.Rooms)!.Objects)!;
        Assert.Equal(0, defaultObject.Facing);
        Assert.Null(defaultObject.Label);
        Assert.False(Assert.Single(readDefault.Rooms)!.AllowBlocked);

        var customRoom = new RoomDefinition("room_meta", 8, 6,
            [Object("chair", 1, 1, 2, 1, facing: 3, label: "Reading chair")], AllowBlocked: true);
        var customJson = WorldContentJson.Write(new WorldContentDocument(1, [customRoom]));
        Assert.Contains("\"facing\": 3", customJson, StringComparison.Ordinal);
        Assert.Contains("\"label\": \"Reading chair\"", customJson, StringComparison.Ordinal);
        Assert.Contains("\"allowBlocked\": true", customJson, StringComparison.Ordinal);

        var readCustom = WorldContentJson.Read(customJson);
        var custom = Assert.Single(readCustom.Rooms)!;
        Assert.True(custom.AllowBlocked);
        var customObject = Assert.Single(custom.Objects)!;
        Assert.Equal(3, customObject.Facing);
        Assert.Equal("Reading chair", customObject.Label);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void FacingOutsideTheFourRendererDirectionsIsRejected(int facing)
    {
        var item = Object("chair", 1, 1, 2, 1, facing: facing);
        Assert.Contains("facing", item.ValidationError()!, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- outdoor hard validation ----------

    [Fact]
    public void ValidOutdoorFountainBenchChairAndPartitionPass()
    {
        var town = FlatTown(30, 18, new CottageSite("home", new GridPosition(2, 2))) with
        {
            OutdoorObjects =
            [
                Object("fountain_spring", 20, 10, 20, 11),
                Object("bench_garden", 22, 10, 22, 11, 2, 1),
                Object("chair_patio", 25, 10, 25, 11),
                Object("partition_garden", 26, 10, 0, 0)
            ]
        };
        var rooms = new RoomDefinition?[] { HomeRoom() };
        Assert.Empty(OutdoorRules.Validate(town, rooms));
        Assert.Empty(town.Validate(rooms));
    }

    [Fact]
    public void OutdoorPlacementRejectsTerrainBlockersSpawnBeachAndBuildings()
    {
        var rooms = new RoomDefinition?[] { HomeRoom() };
        var baseTown = FlatTown(30, 18, new CottageSite("home", new GridPosition(2, 2)));

        static string Replace(string text, int index, char value)
        {
            var chars = text.ToCharArray();
            chars[index] = value;
            return new string(chars);
        }

        void Expect(TownLayout town, InteractiveObjectDefinition item, string fragment)
        {
            var withItem = town with { OutdoorObjects = [item] };
            Assert.Contains(OutdoorRules.Validate(withItem, rooms),
                error => error.Contains(fragment, StringComparison.OrdinalIgnoreCase));
        }

        var waterRows = baseTown.Ground.ToArray();
        waterRows[10] = Replace(waterRows[10], 20, 'W');
        Expect(baseTown with { Ground = waterRows }, Object("fountain_spring", 20, 10, 20, 11), "water");

        var voidRows = baseTown.Ground.ToArray();
        voidRows[10] = Replace(voidRows[10], 20, '.');
        Expect(baseTown with { Ground = voidRows }, Object("fountain_spring", 20, 10, 20, 11), "empty canvas");

        var treeProps = baseTown.Props.ToArray();
        treeProps[10] = Replace(treeProps[10], 20, 'T');
        Expect(baseTown with { Props = treeProps }, Object("fountain_spring", 20, 10, 20, 11), "tree");

        var fenceProps = baseTown.Props.ToArray();
        fenceProps[10] = Replace(fenceProps[10], 20, 'F');
        Expect(baseTown with { Props = fenceProps }, Object("fountain_spring", 20, 10, 20, 11), "fence");

        Expect(baseTown, Object("fountain_spring", 1, 17, 2, 17), "spawn");
        Expect(baseTown, Object("fountain_spring", 28, 17, 27, 17), "beach");
        Expect(baseTown, Object("fountain_spring", 2, 2, 3, 2), "overlaps building 'home'");
    }

    [Fact]
    public void OutdoorPlacementRejectsBoundsOverlapsDuplicatesAndUnknownTemplates()
    {
        var rooms = new RoomDefinition?[] { HomeRoom() };
        var baseTown = FlatTown(30, 18, new CottageSite("home", new GridPosition(2, 2)));

        void Expect(TownLayout town, InteractiveObjectDefinition[] items, string fragment)
        {
            var withItems = town with { OutdoorObjects = items };
            Assert.Contains(OutdoorRules.Validate(withItems, rooms),
                error => error.Contains(fragment, StringComparison.OrdinalIgnoreCase));
        }

        Expect(baseTown, [Object("pot_garden", -1, 10, 0, 10)], "negative position");
        Expect(baseTown, [Object("pot_garden", 29, 10, 29, 11, 2, 1)], "does not fit");
        Expect(baseTown, [Object("pot_garden", 20, 10, 30, 10)], "outside the 30x18 map");
        Expect(baseTown, [Object("fountain_spring", 20, 10, 20, 11), Object("bench_garden", 20, 10, 20, 11, 2, 1)], "overlap");
        Expect(baseTown, [Object("pot_garden", 20, 10, 20, 11), Object("pot_garden", 22, 10, 22, 11)], "duplicate");
        Expect(baseTown, [Object("lantern_garden", 20, 10, 20, 11)], "Unknown furniture type");
    }

    [Fact]
    public void OutdoorOwnPositionPortAndBlockedDoorstepAreAllowedAndAdvisory()
    {
        var rooms = new RoomDefinition?[] { HomeRoom() };
        var town = FlatTown(30, 18, new CottageSite("home", new GridPosition(2, 2))) with
        {
            OutdoorObjects =
            [
                // Own footprint cell as an intentionally inaccessible port (advisory).
                Object("counter_blocked", 20, 10, 20, 10, 2, 1),
                // Blocks the doorstep (outside the solid building footprint): advisory only.
                Object("pot_doorstep", 6, 10, 6, 11)
            ]
        };

        var errors = OutdoorRules.Validate(town, rooms);
        Assert.DoesNotContain(errors, error => error.Contains("inside its own footprint", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(errors, error => error.Contains("front door", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(errors);

        var advisories = OutdoorRules.Advisories(town, rooms);
        Assert.Contains(advisories, note => note.Contains("counter_blocked", StringComparison.OrdinalIgnoreCase) &&
            note.Contains("blocked approach", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(advisories, note => note.Contains("pot_doorstep", StringComparison.OrdinalIgnoreCase) &&
            note.Contains("doorstep", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void UnreachableOutdoorFurnitureIsAllowedButReportedByAdvisories()
    {
        var town = FlatTown(30, 18, new CottageSite("home", new GridPosition(2, 2)));
        var props = town.Props.Select(row => row.ToCharArray()).ToArray();
        for (var y = 8; y <= 13; y++)
        for (var x = 18; x <= 23; x++)
        {
            if (x is 18 or 23 || y is 8 or 13) props[y][x] = 'F';
        }
        town = town with
        {
            Props = props.Select(row => new string(row)).ToArray(),
            OutdoorObjects =
            [
                Object("bench_garden", 20, 10, 20, 11, 2, 1),
                Object("pot_garden", 25, 10, 25, 11)
            ]
        };
        var rooms = new RoomDefinition?[] { HomeRoom() };

        Assert.Empty(OutdoorRules.Validate(town, rooms));
        var advisories = OutdoorRules.Advisories(town, rooms);
        Assert.Contains(advisories, note => note.Contains("bench_garden", StringComparison.OrdinalIgnoreCase) &&
            note.Contains("cannot be reached", StringComparison.OrdinalIgnoreCase));
    }

    // ---------- WithTown seeding, synthetic supplies room and physical stations ----------

    [Fact]
    public void WithTownSeedsOutdoorFixturesWithoutAddingOutdoorRoomAndBuildsStations()
    {
        var town = FlatTown(30, 18, new CottageSite("next_door", new GridPosition(1, 1))) with
        {
            OutdoorObjects =
            [
                Object("table_patio", 15, 10, 15, 12, 2, 2),
                Object("counter_patio", 18, 10, 18, 11, 2, 1),
                Object("cupboard_patio", 21, 10, 21, 11),
                Object("wardrobe_patio", 23, 10, 23, 11, 2, 1),
                Object("kitchen_sink_patio", 26, 10, 26, 11),
                Object("fountain_spring", 15, 14, 15, 15),
                Object("bench_garden", 20, 14, 20, 15, 2, 1),
                Object("chair_patio", 23, 14, 23, 15),
                Object("pot_patio", 26, 14, 26, 15),
                Object("partition_patio", 28, 14, 0, 0)
            ]
        };
        var room = NextDoorRoom();
        var supplies = new PhysicalContent(
            [new ItemDefinition("cup", "Blue cup", "cup_blue", CapacityMl: 250)],
            [],
            [new ItemSeed("blue_cup", "cup", OutdoorRules.RoomId, "table_patio", 0, Stored: false, Owner: "traveller")]);
        var source = new WorldContentDocument(1, [room], supplies);

        var content = WorldContentJson.WithTown(source, TownJson(town, room));
        Assert.Empty(content.Validate());
        Assert.DoesNotContain(content.Rooms.OfType<RoomDefinition>(), r => r.Id == OutdoorRules.RoomId);
        Assert.Single(content.Rooms);

        var outdoorFixtures = content.Supplies!.Fixtures
            .Where(f => f.RoomId == OutdoorRules.RoomId)
            .ToDictionary(f => f.ObjectId, StringComparer.Ordinal);
        Assert.Equal(["counter_patio", "cupboard_patio", "fountain_spring", "kitchen_sink_patio", "table_patio", "wardrobe_patio"],
            outdoorFixtures.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        Assert.True(outdoorFixtures["fountain_spring"].Tap);
        Assert.Equal(0, outdoorFixtures["fountain_spring"].SurfaceSlots);
        Assert.Equal(4, outdoorFixtures["table_patio"].SurfaceSlots);
        Assert.Equal(12, outdoorFixtures["cupboard_patio"].StorageSlots);
        Assert.Equal(8, outdoorFixtures["wardrobe_patio"].StorageSlots);
        Assert.True(outdoorFixtures["kitchen_sink_patio"].Tap);
        Assert.Contains(content.Supplies.Items, item => item.Id == "blue_cup" && item.RoomId == OutdoorRules.RoomId);

        var map = new CoastalMap(content);
        Assert.NotNull(map.OutdoorHouse);
        Assert.True(map.OutdoorHouse!.IsOutdoor);
        Assert.Equal(OutdoorRules.RoomId, map.OutdoorHouse.Room.Id);
        Assert.Equal(30, map.OutdoorHouse.Room.Width);
        Assert.Equal(18, map.OutdoorHouse.Room.Height);
        Assert.Single(map.Houses);

        var world = new PhysicalWorld(map, content.Supplies);
        var outdoorStations = world.Stations.Where(s => s.Definition.RoomId == OutdoorRules.RoomId)
            .ToDictionary(s => s.Definition.ObjectId, StringComparer.Ordinal);
        Assert.Equal(outdoorFixtures.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
            outdoorStations.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        Assert.DoesNotContain(outdoorStations.Keys, id => id is "bench_garden" or "chair_patio" or "pot_patio" or "partition_patio");
        var tableStation = outdoorStations["table_patio"];
        Assert.True(tableStation.House.IsOutdoor);
        Assert.Equal(new GridPosition(15, 10), tableStation.Origin);

        var actor = new Person("traveller", new FreeWalker(new GridPosition(15, 12), map.CanEnter));
        var take = world.Execute(actor, new Command(Verb.Take, Hand.Left, "blue_cup", tableStation));
        Assert.True(take.Success, take.Message);
        actor.Body.Restore(new WalkerSnapshot(actor.Body.Speed, 15.5, 15.5, default, default, 0));
        var fountain = outdoorStations["fountain_spring"];
        Assert.True(world.CanReach(actor, fountain));
        var fill = world.Execute(actor, new Command(Verb.Fill, Hand.Left, "blue_cup", fountain));
        Assert.True(fill.Success, fill.Message);
        Assert.Equal(250, world.InHand(actor, Hand.Left)!.Contents!.Value.VolumeMl);
    }

    [Fact]
    public void OutdoorBlockedPortIsAcceptedButCannotBeReachedInPhysicalWorld()
    {
        var town = FlatTown(30, 18, new CottageSite("next_door", new GridPosition(1, 1))) with
        {
            OutdoorObjects = [Object("counter_blocked", 15, 10, 15, 10, 2, 1)]
        };
        var room = NextDoorRoom();
        var content = CompileFlat(town, room);
        Assert.Empty(content.Validate());

        var map = new CoastalMap(content);
        var world = new PhysicalWorld(map, content.Supplies!);
        var station = world.Stations.Single(s => s.Definition.RoomId == OutdoorRules.RoomId && s.Definition.ObjectId == "counter_blocked");
        Assert.Equal(new GridPosition(15, 10), station.Origin);
        Assert.False(map.CanEnter(new GridPosition(15, 10))); // own footprint blocks the placeholder port
        Assert.True(map.CanEnter(new GridPosition(15, 11)));
        var actor = new Person("traveller", new FreeWalker(new GridPosition(15, 11), map.CanEnter));
        Assert.False(world.CanReach(actor, station));
        var result = world.Preview(actor, new Command(Verb.Place, Hand.Left, "missing", station));
        Assert.False(result.Success);
        Assert.Contains("Move closer", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- AllowBlocked indoor rooms ----------

    [Fact]
    public void AllowBlockedRelaxesConnectivityAndPortsButStillRejectsOverlapsAndBounds()
    {
        var sealedRoom = new RoomDefinition("sealed", 8, 6,
        [
            .. Enumerable.Range(0, 6).Select(y => Object($"partition_{y}", 4, y, 0, 0)),
            Object("chair_sealed", 6, 1, 6, 2)
        ]);
        Assert.Contains(sealedRoom.Validate(), e => e.Contains("disconnected open floor", StringComparison.OrdinalIgnoreCase));
        Assert.Empty((sealedRoom with { AllowBlocked = true }).Validate());

        var blockedPort = new RoomDefinition("sealed", 8, 6,
            [Object("table", 1, 1, 1, 1, 2, 1)]);
        Assert.Contains(blockedPort.Validate(), e => e.Contains("inside its own footprint", StringComparison.OrdinalIgnoreCase));
        Assert.Empty((blockedPort with { AllowBlocked = true }).Validate());

        var overlapping = new RoomDefinition("sealed", 8, 6,
        [
            Object("table", 1, 1, 1, 3, 2, 2),
            Object("pot", 2, 2, 2, 3)
        ], AllowBlocked: true);
        Assert.Contains(overlapping.Validate(), e => e.Contains("overlap", StringComparison.OrdinalIgnoreCase));

        var outside = new RoomDefinition("sealed", 8, 6,
            [Object("pot", 7, 5, 6, 5, 2, 1)], AllowBlocked: true);
        Assert.Contains(outside.Validate(), e => e.Contains("does not fit", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void WithTownAcceptsBlockedPortOnlyWhenRoomOptsInAndForbidsUsingIt()
    {
        var source = Reference();
        var town = source.Town!;
        var strictRooms = source.Rooms.Select(r => r is { Id: "next_door" }
            ? r with
            {
                Objects = r.Objects.Select(o => o is { Id: "kitchen_sink" }
                    ? o with { InteractionPoint = o.Position } : o).ToArray()
            }
            : r).ToArray();
        string Json(RoomDefinition?[] rooms)
        {
            var node = JsonSerializer.SerializeToNode(town, Web)!.AsObject();
            node["interiors"] = JsonSerializer.SerializeToNode(rooms, Web);
            return node.ToJsonString();
        }

        Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(source, Json(strictRooms)));

        var allowedRooms = strictRooms.Select(r => r is { Id: "next_door" } ? r with { AllowBlocked = true } : r).ToArray();
        var content = WorldContentJson.WithTown(source, Json(allowedRooms));
        Assert.Empty(content.Validate());
        var nextDoor = content.Rooms.OfType<RoomDefinition>().Single(r => r.Id == "next_door");
        Assert.True(nextDoor.AllowBlocked);

        var map = new CoastalMap(content);
        var world = new PhysicalWorld(map, content.Supplies!);
        var house = map.Houses.Single(h => h.Room.Id == "next_door");
        var sinkStation = world.Stations.Single(s => s.Definition.RoomId == "next_door" && s.Definition.ObjectId == "kitchen_sink");
        var sink = house.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Id == "kitchen_sink");
        var adjacent = new GridPosition(house.World(sink.Position).X, house.World(sink.Position).Y + 1);
        Assert.True(map.CanEnter(adjacent));
        var actor = new Person("traveller", new FreeWalker(adjacent, map.CanEnter));
        Assert.False(world.CanReach(actor, sinkStation));
    }

    [Fact]
    public void HouseholdValidationAllowsUnreachableBedInAllowBlockedRoomWhenOtherFloorExists()
    {
        var extraRoom = new RoomDefinition("extra", 8, 6,
        [
            .. Enumerable.Range(0, 6).Select(y => Object($"partition_{y}", 4, y, 0, 0)),
            Object("table", 0, 0, 0, 1, 2, 1),
            Object("kitchen_sink", 2, 0, 2, 1),
            Object("bed", 6, 0, 5, 1, 2, 3)
        ], AllowBlocked: true);
        Assert.Empty(extraRoom.Validate());
        var nextDoor = NextDoorRoom();
        var town = FlatTown(36, 20,
            new CottageSite("next_door", new GridPosition(1, 1)),
            new CottageSite("extra", new GridPosition(15, 1)));
        var supplies = new PhysicalContent(
            [
                new ItemDefinition("cup", "Blue cup", "cup_blue", CapacityMl: 250),
                new ItemDefinition("onigiri", "Onigiri", "onigiri", Edible: true)
            ], [], []);
        var household = new HouseholdDefinition("extra", 0,
            [new HouseholdResidentDefinition("guest", "Guest", "bed", 0, "garden", 50, 50)]);
        var source = new WorldContentDocument(1, [nextDoor, extraRoom], supplies);

        var strictRoom = extraRoom with { AllowBlocked = false };
        var strictBody = JsonSerializer.SerializeToNode(town, Web)!.AsObject();
        strictBody["interiors"] = JsonSerializer.SerializeToNode(new[] { nextDoor, strictRoom }, Web);
        strictBody["households"] = JsonSerializer.SerializeToNode(new[] { household }, Web);
        Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(source, strictBody.ToJsonString()));

        var body = JsonSerializer.SerializeToNode(town, Web)!.AsObject();
        body["interiors"] = JsonSerializer.SerializeToNode(new[] { nextDoor, extraRoom }, Web);
        body["households"] = JsonSerializer.SerializeToNode(new[] { household }, Web);
        var content = WorldContentJson.WithTown(source, body.ToJsonString());
        Assert.Empty(content.Validate());
        Assert.Empty(HouseholdRules.Validate(content));
        var world = new Household(content);
        var guest = world.Residents.Single(r => r.Actor.Id == "guest");
        Assert.True(world.Map.CanEnter(guest.Actor.Body.Tile));
    }

    [Fact]
    public void HouseholdValidationRejectsAllowBlockedRoomWithNoOpenFloorForSpawn()
    {
        // The eight non-overlapping 2x3 pieces cover every floor cell.
        var pieces = new List<InteractiveObjectDefinition?>();
        var ids = new[] { "table", "kitchen_sink", "bed_0", "bed_1", "bed_2", "bed_3", "bed_4", "bed_5" };
        var index = 0;
        for (var y = 0; y < 6; y += 3)
        for (var x = 0; x < 8; x += 2)
            pieces.Add(Object(ids[index++], x, y, x, y, 2, 3));
        var fullRoom = new RoomDefinition("extra", 8, 6, pieces, AllowBlocked: true);
        Assert.Empty(fullRoom.Validate());
        var town = FlatTown(36, 20,
            new CottageSite("next_door", new GridPosition(1, 1)),
            new CottageSite("extra", new GridPosition(15, 1)));
        var supplies = new PhysicalContent(
            [
                new ItemDefinition("cup", "Blue cup", "cup_blue", CapacityMl: 250),
                new ItemDefinition("onigiri", "Onigiri", "onigiri", Edible: true)
            ],
            [
                new FixtureDefinition("extra", "table", "Table", SurfaceSlots: 4),
                new FixtureDefinition("extra", "kitchen_sink", "Kitchen sink", StorageSlots: 4, Tap: true)
            ], []);
        var household = new HouseholdDefinition("extra", 0,
            [new HouseholdResidentDefinition("guest", "Guest", "bed_0", 0, "garden", 50, 50)]);
        var document = new WorldContentDocument(1, [NextDoorRoom(), fullRoom], supplies, town, [household]);
        var errors = HouseholdRules.Validate(document);
        Assert.Contains(errors, e => e.Contains("no open floor", StringComparison.OrdinalIgnoreCase));
    }
}
