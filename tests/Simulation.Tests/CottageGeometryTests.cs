using System.Text.Json;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class CottageGeometryTests
{
    private const long Minute = SimulationClock.DefaultTicksPerGameMinute;
    private static readonly JsonSerializerOptions Camel = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static TownLayout FlatTown(int width, int height, params CottageSite[] cottages) =>
        new(
            Enumerable.Repeat(new string('G', width), height).ToArray(),
            Enumerable.Repeat(new string('.', width), height).ToArray(),
            new GridPosition(width - 2, height - 2),
            new GridPosition(width - 1, height - 1),
            cottages);

    private static string TownJson(TownLayout town, params RoomDefinition[] interiors)
    {
        var payload = new Dictionary<string, object?>
        {
            ["ground"] = town.Ground,
            ["props"] = town.Props,
            ["spawn"] = new { x = town.Spawn.X, y = town.Spawn.Y },
            ["beach"] = new { x = town.Beach.X, y = town.Beach.Y },
            ["cottages"] = town.Cottages.Select(c => new
            {
                roomId = c.RoomId,
                origin = new { x = c.Origin.X, y = c.Origin.Y },
                entranceX = c.EntranceX,
                purpose = c.Purpose,
                displayName = c.DisplayName
            }).ToArray(),
            ["interiors"] = interiors
        };
        return JsonSerializer.Serialize(payload, Camel);
    }

    [Fact]
    public void MixedSizeCottagesUsePerRoomFootprintsDoorsAndCollision()
    {
        var small = new RoomDefinition("small", 4, 4, []);
        var wide = new RoomDefinition("wide", 12, 8, []);
        var deep = new RoomDefinition("deep", 6, 18, []);
        var rooms = new RoomDefinition[] { small, wide, deep };
        var town = FlatTown(60, 30,
            new CottageSite("small", new GridPosition(2, 2)),
            new CottageSite("wide", new GridPosition(12, 2), EntranceX: 2, Purpose: "public", DisplayName: "Hall"),
            new CottageSite("deep", new GridPosition(30, 2), EntranceX: 6));

        Assert.Empty(town.Validate());
        Assert.Empty(town.Validate(rooms));

        var document = new WorldContentDocument(1, rooms, null, town);
        Assert.Empty(document.Validate());
        var map = new CoastalMap(document);
        var houses = map.Houses.ToDictionary(h => h.Room.Id, StringComparer.Ordinal);

        var smallHouse = houses["small"];
        var wideHouse = houses["wide"];
        var deepHouse = houses["deep"];
        Assert.Equal(new GridPosition(6, 7), smallHouse.Door);
        Assert.Equal(new GridPosition(14, 11), wideHouse.Door);
        Assert.Equal(new GridPosition(36, 21), deepHouse.Door);
        Assert.Equal(new GridPosition(6, 6), smallHouse.InsideDoor);
        Assert.Equal(new GridPosition(14, 10), wideHouse.InsideDoor);
        Assert.Equal(new GridPosition(36, 20), deepHouse.InsideDoor);
        Assert.Equal(new GridPosition(6, 8), smallHouse.Doorstep);
        Assert.Equal(new GridPosition(14, 12), wideHouse.Doorstep);
        Assert.Equal(new GridPosition(36, 22), deepHouse.Doorstep);

        foreach (var house in houses.Values)
        {
            Assert.True(map.CanEnter(house.Door), house.Room.Id);
            Assert.True(map.CanEnter(house.InsideDoor), house.Room.Id);
            Assert.True(map.CanEnter(house.Doorstep), house.Room.Id);
            Assert.True(map.CanEnter(house.World(new GridPosition(0, 0))), house.Room.Id);
            Assert.False(map.CanEnter(new GridPosition(house.Origin.X, house.Origin.Y)), house.Room.Id);
            Assert.False(map.CanEnter(new GridPosition(house.Origin.X, house.Origin.Y + house.Room.Height + 1)), house.Room.Id);
        }

        // The old fixed 8x6 default door columns are solid wall on the custom shells.
        Assert.False(map.CanEnter(new GridPosition(12 + 4, 2 + 8 + 1)));
        Assert.False(map.CanEnter(new GridPosition(30 + 4, 2 + 18 + 1)));
        Assert.True(map.CanEnter(new GridPosition(14, 11)));
        Assert.True(map.CanEnter(new GridPosition(36, 21)));

        Assert.NotNull(GridPath.Find(map.Spawn, smallHouse.Doorstep, map.CanEnter));
        Assert.NotNull(GridPath.Find(map.Spawn, wideHouse.Doorstep, map.CanEnter));
        Assert.NotNull(GridPath.Find(map.Spawn, deepHouse.Doorstep, map.CanEnter));

        // ReadTown has no rooms yet, so mixed-size geometry must be deferred rather than
        // guessed with the old default footprint.
        var readTown = WorldContentJson.ReadTown(JsonSerializer.Serialize(town, Camel));
        Assert.Equal(3, readTown.Cottages.Length);
        Assert.Equal(2, readTown.Cottages[1].EntranceX);
        Assert.Equal("public", readTown.Cottages[1].Purpose);
        Assert.Equal("Hall", readTown.Cottages[1].DisplayName);
    }

    [Fact]
    public void InvalidDimensionsAndEntrancesAreRejected()
    {
        var tooSmall = new RoomDefinition("too_small", 3, 4, []);
        var tooWide = new RoomDefinition("too_wide", 23, 4, []);
        var tooDeep = new RoomDefinition("too_deep", 4, 19, []);
        var normal = new RoomDefinition("normal", 8, 6, []);

        var smallTown = FlatTown(40, 24, new CottageSite("too_small", new GridPosition(2, 2), EntranceX: 2));
        Assert.Contains(smallTown.Validate([tooSmall]), error =>
            error.Contains("uses room 'too_small'", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("3x4", StringComparison.Ordinal) &&
            error.Contains("outer 5x6", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(tooSmall.Validate(), error => error.Contains("outer 5x6", StringComparison.OrdinalIgnoreCase));

        var wideTown = FlatTown(40, 24, new CottageSite("too_wide", new GridPosition(2, 2)));
        Assert.Contains(wideTown.Validate([tooWide]), error =>
            error.Contains("23x4", StringComparison.Ordinal) &&
            error.Contains("outer 25x6", StringComparison.OrdinalIgnoreCase));

        var deepTown = FlatTown(40, 24, new CottageSite("too_deep", new GridPosition(2, 2)));
        Assert.Contains(deepTown.Validate([tooDeep]), error =>
            error.Contains("4x19", StringComparison.Ordinal) &&
            error.Contains("outer 6x21", StringComparison.OrdinalIgnoreCase));

        // Minimum 6x6 and maximum 24x20 outer footprints are both accepted.
        var minRoom = new RoomDefinition("min_room", 4, 4, []);
        var maxRoom = new RoomDefinition("max_room", 22, 18, []);
        var extremes = FlatTown(60, 30,
            new CottageSite("min_room", new GridPosition(2, 2)),
            new CottageSite("max_room", new GridPosition(10, 2), EntranceX: 1));
        Assert.Empty(extremes.Validate([minRoom, maxRoom]));

        var lowEntrance = FlatTown(40, 24, new CottageSite("normal", new GridPosition(2, 2), EntranceX: 0));
        Assert.Contains(lowEntrance.Validate([normal]), error =>
            error.Contains("entranceX 0", StringComparison.Ordinal) &&
            error.Contains("1..8", StringComparison.Ordinal));

        var highEntrance = FlatTown(40, 24, new CottageSite("normal", new GridPosition(2, 2), EntranceX: 9));
        Assert.Contains(highEntrance.Validate([normal]), error =>
            error.Contains("entranceX 9", StringComparison.Ordinal) &&
            error.Contains("1..8", StringComparison.Ordinal));

        var edgeEntrances = FlatTown(40, 24,
            new CottageSite("normal", new GridPosition(2, 2), EntranceX: 8),
            new CottageSite("min_room", new GridPosition(16, 2), EntranceX: 1));
        Assert.Empty(edgeEntrances.Validate([normal, minRoom]));

        var composed = new RoomDefinition("composed", 8, 6, [
            new InteractiveObjectDefinition("table", new(6, 5), new(6, 4))
        ]);
        var customDoor = FlatTown(30, 20, new CottageSite("composed", new GridPosition(2, 2), EntranceX: 7));
        Assert.Contains(customDoor.Validate([composed]), error =>
            error.Contains("opens onto 'table'", StringComparison.Ordinal) &&
            error.Contains("local 6, 5", StringComparison.Ordinal));

        // Without rooms the entrance range is deferred too; with rooms it is enforced.
        Assert.NotNull(WorldContentJson.ReadTown(JsonSerializer.Serialize(highEntrance, Camel)));
        Assert.NotEmpty(new WorldContentDocument(1, [normal], null, highEntrance).Validate());
    }

    [Fact]
    public void MovesUseEachRoomsOwnFootprintAndUpdateDoorCollision()
    {
        var first = new RoomDefinition("first", 4, 4, []);
        var second = new RoomDefinition("second", 4, 4, []);
        var rooms = new RoomDefinition[] { first, second };

        // Two 6x6 shells can sit side by side at x=2 and x=8, unlike the old 10x8 default.
        var adjacent = FlatTown(30, 20,
            new CottageSite("first", new GridPosition(2, 2)),
            new CottageSite("second", new GridPosition(8, 2)));
        Assert.Empty(adjacent.Validate(rooms));

        var overlapping = FlatTown(30, 20,
            new CottageSite("first", new GridPosition(2, 2)),
            new CottageSite("second", new GridPosition(6, 4)));
        Assert.Contains(overlapping.Validate(rooms), error =>
            error.Contains("overlap", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("6x6", StringComparison.Ordinal) &&
            error.Contains("first", StringComparison.Ordinal));

        var originalTown = FlatTown(40, 24,
            new CottageSite("first", new GridPosition(2, 2), EntranceX: 1),
            new CottageSite("second", new GridPosition(12, 2)));
        var originalMap = new CoastalMap(new WorldContentDocument(1, rooms, null, originalTown));
        var originalFirst = originalMap.Houses.Single(h => h.Room.Id == "first");
        var oldDoor = originalFirst.Door;
        Assert.Equal(new GridPosition(3, 7), oldDoor);
        Assert.True(originalMap.CanEnter(oldDoor));

        var movedTown = originalTown with
        {
            Cottages =
            [
                new CottageSite("first", new GridPosition(26, 2), EntranceX: 4),
                new CottageSite("second", new GridPosition(12, 2))
            ]
        };
        Assert.Empty(movedTown.Validate(rooms));
        var movedMap = new CoastalMap(new WorldContentDocument(1, rooms, null, movedTown));
        var movedFirst = movedMap.Houses.Single(h => h.Room.Id == "first");
        Assert.Equal(new GridPosition(30, 7), movedFirst.Door);
        Assert.True(movedMap.CanEnter(movedFirst.Door));
        Assert.True(movedMap.CanEnter(movedFirst.InsideDoor));
        Assert.True(movedMap.CanEnter(movedFirst.Doorstep));
        Assert.False(movedMap.CanEnter(new GridPosition(26, 2)));
        Assert.True(movedMap.CanEnter(oldDoor)); // the old site is open ground again
    }

    [Fact]
    public void HouseholdValidationUsesActualEntranceDoor()
    {
        var room = new RoomDefinition("custom_house", 10, 5, [
            new InteractiveObjectDefinition("table", new(0, 0), new(0, 1)),
            new InteractiveObjectDefinition("kitchen_sink", new(1, 0), new(1, 1)),
            new InteractiveObjectDefinition("futon", new(2, 0), new(2, 1)),
            new InteractiveObjectDefinition("bed", new(4, 0), new(3, 2), 2, 5)
        ]);
        var supplies = new PhysicalContent(
            [
                new ItemDefinition("cup", "Cup", "cup_blue", CapacityMl: 250),
                new ItemDefinition("onigiri", "Onigiri", "onigiri", Edible: true)
            ],
            [
                new FixtureDefinition("custom_house", "table", "Table", SurfaceSlots: 4),
                new FixtureDefinition("custom_house", "kitchen_sink", "Kitchen sink", StorageSlots: 4, Tap: true)
            ],
            []);
        var household = new HouseholdDefinition("custom_house", 0,
            [new HouseholdResidentDefinition("guest", "Guest", "bed", 0, "garden", 50, 50)]);

        var leftDoorTown = FlatTown(24, 16, new CottageSite("custom_house", new GridPosition(2, 2), EntranceX: 1));
        var leftDoor = new WorldContentDocument(1, [room], supplies, leftDoorTown, [household]);
        Assert.Empty(leftDoor.Validate());
        Assert.Empty(HouseholdRules.Validate(leftDoor));

        var rightDoorTown = FlatTown(24, 16, new CottageSite("custom_house", new GridPosition(2, 2), EntranceX: 9));
        var rightDoor = new WorldContentDocument(1, [room], supplies, rightDoorTown, [household]);
        var errors = HouseholdRules.Validate(rightDoor);
        Assert.Contains(errors, error =>
            error.Contains("cannot reach 'bed' from the cottage door", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void WithTownPortsUseActualEntranceDoor()
    {
        // A full-height bed splits the room. The only entrance is on the right;
        // every fixture marker is reachable from that door, but not from the old
        // default port column at local (3, 4).
        var room = new RoomDefinition("next_door", 10, 5, [
            new InteractiveObjectDefinition("bed", new(4, 0), new(6, 2), 2, 5),
            new InteractiveObjectDefinition("futon", new(6, 0), new(7, 2), 2, 2),
            new InteractiveObjectDefinition("table", new(8, 0), new(8, 2), 2, 2),
            new InteractiveObjectDefinition("kitchen_sink", new(8, 3), new(9, 3))
        ]);
        Assert.Empty(room.Validate());
        var town = FlatTown(30, 20, new CottageSite("next_door", new GridPosition(2, 2), EntranceX: 9));
        Assert.Empty(town.Validate([room]));

        var source = new WorldContentDocument(1, [room], new PhysicalContent([], [], []));
        var exported = WorldContentJson.WithTown(source, TownJson(town, room));
        var exportedRoom = Assert.Single(exported.Rooms)!;
        Assert.Equal("next_door", exportedRoom.Id);
        Assert.Contains(exported.Supplies!.Fixtures, f => f.RoomId == "next_door" && f.ObjectId == "table");
        Assert.Contains(exported.Supplies.Fixtures, f => f.RoomId == "next_door" && f.ObjectId == "kitchen_sink");
        Assert.Equal(new GridPosition(11, 9),
            new CoastalMap(exported).Houses.Single().Doorstep); // origin (2,2) + entrance 9, outer height 7
    }

    [Fact]
    public void PastimesFamilyWalkHomeUsesActualDoorInsideCell()
    {
        // The custom 10x7 floor has its entrance on the left at shell offset 1.
        // The old fixed family target local (3, 5) is deliberately covered by the bed.
        var home = new RoomDefinition("next_door", 10, 7, [
            new InteractiveObjectDefinition("bed", new(3, 3), new(2, 3), 2, 3),
            new InteractiveObjectDefinition("futon", new(0, 0), new(2, 0), 2, 2),
            new InteractiveObjectDefinition("table", new(5, 0), new(5, 2), 2, 2),
            new InteractiveObjectDefinition("kitchen_sink", new(8, 4), new(8, 5))
        ]);
        var supplies = new PhysicalContent(
            [
                new ItemDefinition("cup", "Cup", "cup_blue", CapacityMl: 250),
                new ItemDefinition("onigiri", "Onigiri", "onigiri", Edible: true)
            ],
            [
                new FixtureDefinition("next_door", "table", "Table", SurfaceSlots: 4),
                new FixtureDefinition("next_door", "kitchen_sink", "Kitchen sink", StorageSlots: 40, Tap: true)
            ],
            [
                new ItemSeed("neighbour_cup", "cup", "next_door", "table", 0, Owner: "neighbour"),
                new ItemSeed("mio_cup", "cup", "next_door", "table", 1, Owner: "mio"),
                new ItemSeed("neighbour_onigiri", "onigiri", "next_door", "table", 2, Owner: "neighbour"),
                .. Enumerable.Range(0, 20).Select(i =>
                    new ItemSeed($"neighbour_pantry_{i:00}", "onigiri", "next_door", "kitchen_sink", i, Stored: true, Owner: "neighbour"))
            ]);
        var town = FlatTown(30, 22, new CottageSite("next_door", new GridPosition(2, 2), EntranceX: 1));
        var content = new WorldContentDocument(1, [home], supplies, town);
        Assert.Empty(content.Validate());

        var h = new Household(content);
        var house = h.Map.Houses.Single();
        Assert.Equal(new GridPosition(3, 10), house.Door);
        Assert.Equal(new GridPosition(3, 9), house.InsideDoor);
        Assert.False(h.Map.CanEnter(house.World(new GridPosition(3, 5))));

        var parentThroughDoor = false;
        var childThroughDoor = false;
        for (var tick = 0; tick < 3 * 1440 * Minute && !(parentThroughDoor && childThroughDoor); tick++)
        {
            h.AdvanceTicks(1);
            if (h.World.Link is null) continue;
            parentThroughDoor |= h.Aki.Actor.Body.Tile == house.Door;
            childThroughDoor |= h.Mio.Actor.Body.Tile == house.Door;
        }

        Assert.True(h.FamilyWalks > 0);
        Assert.True(parentThroughDoor, "Aki did not walk through the actual front door.");
        Assert.True(childThroughDoor, "Mio did not walk through the actual front door.");
    }

    [Fact]
    public void CottageMetadataRoundTripsAndNullFieldsStayOmitted()
    {
        var room = new RoomDefinition("room_meta", 8, 6, []);
        var defaultTown = FlatTown(24, 16, new CottageSite("room_meta", new GridPosition(2, 2)));
        var defaultJson = WorldContentJson.Write(new WorldContentDocument(1, [room], null, defaultTown));
        Assert.DoesNotContain("entranceX", defaultJson, StringComparison.Ordinal);
        Assert.DoesNotContain("effectiveEntranceX", defaultJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"purpose\"", defaultJson, StringComparison.Ordinal);
        Assert.DoesNotContain("\"displayName\"", defaultJson, StringComparison.Ordinal);

        var defaultRead = WorldContentJson.Read(defaultJson);
        var defaultSite = Assert.Single(defaultRead.Town!.Cottages);
        Assert.Null(defaultSite.EntranceX);
        Assert.Null(defaultSite.Purpose);
        Assert.Null(defaultSite.DisplayName);
        Assert.Equal(TownLayout.DefaultEntranceX, defaultSite.EffectiveEntranceX);

        var customTown = FlatTown(24, 16,
            new CottageSite("room_meta", new GridPosition(2, 2), EntranceX: 2, Purpose: "public", DisplayName: "Town Hall"));
        var customJson = WorldContentJson.Write(new WorldContentDocument(1, [room], null, customTown));
        Assert.Contains("\"entranceX\": 2", customJson, StringComparison.Ordinal);
        Assert.Contains("\"purpose\": \"public\"", customJson, StringComparison.Ordinal);
        Assert.Contains("\"displayName\": \"Town Hall\"", customJson, StringComparison.Ordinal);

        var read = WorldContentJson.Read(customJson);
        var site = Assert.Single(read.Town!.Cottages);
        Assert.Equal(2, site.EntranceX);
        Assert.Equal("public", site.Purpose);
        Assert.Equal("Town Hall", site.DisplayName);
    }
}
