using System.Text.Json;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class PartitionedCottageTests
{
    private const string Home = "next_door";
    private static readonly GridPosition Origin = new(2, 2);
    private static readonly JsonSerializerOptions CamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static InteractiveObjectDefinition Partition(int number, int x, int y, GridPosition dummyPoint) =>
        new(number == 1 ? "partition" : $"partition_{number}", new(x, y), dummyPoint, 1, 1);

    // An 8x6 cottage: an empty entry hall on the bottom row pair, a partition
    // wall along y=3, and a main room above it with table, sink, bed and futon.
    // The wall has a one-tile doorway at (4, 3) unless the room is sealed.
    private static RoomDefinition Room(bool includeGap = true)
    {
        var objects = new List<InteractiveObjectDefinition?>
        {
            new InteractiveObjectDefinition("bed", new(0, 0), new(2, 2), 2, 3),
            new InteractiveObjectDefinition("futon", new(2, 0), new(3, 2), 2, 2),
            new InteractiveObjectDefinition("table", new(4, 0), new(5, 2), 2, 2),
            new InteractiveObjectDefinition("kitchen_sink", new(6, 0), new(6, 1)),
            // Placeholder markers are deliberately negative, out of bounds,
            // inside furniture or inside another partition. None of them matter.
            Partition(1, 0, 3, new(-1, -1)),
            Partition(2, 1, 3, new(0, 0)),
            Partition(3, 2, 3, new(2, 3)),
            Partition(4, 3, 3, new(8, 3)),
            Partition(5, 5, 3, new(6, 3)),
            Partition(6, 6, 3, new(6, 2)),
            Partition(7, 7, 3, new(7, 3))
        };
        if (!includeGap) objects.Add(Partition(8, 4, 3, new(4, 3)));
        return new RoomDefinition(Home, 8, 6, objects);
    }

    private static PhysicalContent Supplies() => new(
        [
            new ItemDefinition("cup", "Cup", "cup_blue", CapacityMl: 250),
            new ItemDefinition("onigiri", "Onigiri", "onigiri", Edible: true)
        ],
        [
            new FixtureDefinition(Home, "table", "Table", SurfaceSlots: 4),
            new FixtureDefinition(Home, "kitchen_sink", "Kitchen sink", StorageSlots: 4, Tap: true)
        ],
        [
            new ItemSeed("cup", "cup", Home, "table", 0, Owner: "guest"),
            new ItemSeed("onigiri", "onigiri", Home, "table", 1, Owner: "guest")
        ]);

    private static TownLayout Town()
    {
        const int size = 16;
        var ground = Enumerable.Repeat(new string('G', size), size).ToArray();
        var props = Enumerable.Repeat(new string('.', size), size).ToArray();
        return new TownLayout(
            ground,
            props,
            new GridPosition(13, 10),
            new GridPosition(1, 14),
            [new CottageSite(Home, Origin)]);
    }

    private static string TownJson(TownLayout town, params RoomDefinition[] interiors) =>
        JsonSerializer.Serialize(new
        {
            ground = town.Ground,
            props = town.Props,
            spawn = new { x = town.Spawn.X, y = town.Spawn.Y },
            beach = new { x = town.Beach.X, y = town.Beach.Y },
            cottages = town.Cottages.Select(c => new { roomId = c.RoomId, origin = new { x = c.Origin.X, y = c.Origin.Y } }),
            interiors
        }, CamelCase);

    private static WorldContentDocument ValidDocument(RoomDefinition? room = null) =>
        new(1, [room ?? Room()], Supplies(), Town());

    [Fact]
    public void PartitionedMultiRoomHouseWithGapPassesValidationAndExport()
    {
        var room = Room(includeGap: true);

        Assert.Empty(room.Validate());
        Assert.All(room.Objects.OfType<InteractiveObjectDefinition>().Where(o => o.IsPartition),
            partition =>
            {
                Assert.Equal("partition", partition.Template);
                Assert.Equal((1, 1), (partition.Width, partition.Height));
            });

        var document = ValidDocument(room);
        Assert.Empty(document.Validate());

        // The compiler's town export path accepts partitions, creates no
        // fixture for them, and does not ask their placeholder markers to be
        // adjacent or reachable. Normal fixtures are still auto-created.
        var exported = WorldContentJson.WithTown(new WorldContentDocument(1, [room], Supplies()), TownJson(Town(), room));
        var exportedRoom = Assert.Single(exported.Rooms)!;
        Assert.Equal(7, exportedRoom.Objects.OfType<InteractiveObjectDefinition>().Count(o => o.IsPartition));
        Assert.DoesNotContain(exported.Supplies!.Fixtures, fixture => fixture.ObjectId.StartsWith("partition", StringComparison.Ordinal));
        Assert.Contains(exported.Supplies.Fixtures, fixture => fixture.ObjectId == "table");
        Assert.Contains(exported.Supplies.Fixtures, fixture => fixture.ObjectId == "kitchen_sink");

        // Placeholder membership stays out of the portable JSON shape.
        Assert.DoesNotContain("isPartition", WorldContentJson.Write(exported), StringComparison.Ordinal);
    }

    [Fact]
    public void PartitionWallWithoutGapSealsTheRoomAndIsRejected()
    {
        var sealedRoom = Room(includeGap: false);

        Assert.Contains(sealedRoom.Validate(), error =>
            error.Contains("disconnected open floor", StringComparison.OrdinalIgnoreCase) &&
            error.Contains(Home, StringComparison.Ordinal) &&
            error.Contains("partition", StringComparison.OrdinalIgnoreCase));

        Assert.Contains(ValidDocument(sealedRoom).Validate(), error =>
            error.Contains("disconnected open floor", StringComparison.OrdinalIgnoreCase));

        var source = new WorldContentDocument(1, [Room(includeGap: true)], Supplies());
        var error = Assert.Throws<InvalidDataException>(() => WorldContentJson.WithTown(source, TownJson(Town(), sealedRoom)));
        Assert.Contains("disconnected open floor", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PartitionsCannotSealAnEmptyFloorPocketEvenWhenEveryFixtureStaysReachable()
    {
        // Two partitions fence off the empty (0, 0) corner. Table and sink are
        // still reachable from the door, so only floor connectivity can catch it.
        var room = new RoomDefinition("pocket", 8, 6,
        [
            new InteractiveObjectDefinition("table", new(3, 0), new(5, 1), 2, 2),
            new InteractiveObjectDefinition("kitchen_sink", new(6, 0), new(6, 1)),
            Partition(1, 1, 0, new(0, 0)),
            Partition(2, 0, 1, new(0, 0))
        ]);

        Assert.Contains(room.Validate(), error =>
            error.Contains("Room 'pocket' has a disconnected open floor area", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void GapsArePassableWallsBlockAndDoorAndPortRulesStillApply()
    {
        var open = Room(includeGap: true);
        var sealedRoom = Room(includeGap: false);
        var openMap = new CoastalMap(ValidDocument(open));
        var sealedMap = new CoastalMap(ValidDocument(sealedRoom));
        var house = openMap.Houses.Single();
        var doorTile = house.World(new GridPosition(3, 5));
        var doorway = house.World(new GridPosition(4, 3));
        var tableSpot = house.World(new GridPosition(5, 2));

        // Partitions are solid collision tiles; a gap in the wall is walkable.
        Assert.False(openMap.CanEnter(house.World(new GridPosition(4, 0))));
        Assert.True(openMap.CanEnter(doorway));
        Assert.NotNull(GridPath.Find(doorTile, tableSpot, openMap.CanEnter));
        Assert.False(sealedMap.CanEnter(doorway));
        Assert.Null(GridPath.Find(doorTile, tableSpot, sealedMap.CanEnter));

        // A partition in front of the door is still reported as blocking it.
        var blockedDoor = new RoomDefinition(Home, 8, 6,
            [Partition(1, 3, 5, new(3, 4)), new InteractiveObjectDefinition("table", new(5, 0), new(5, 1), 2, 2)]);
        Assert.Contains(Town().Validate([blockedDoor]), error =>
            error.Contains("front door of cottage 'next_door'", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("'partition'", StringComparison.Ordinal) &&
            error.Contains("local 3, 5", StringComparison.OrdinalIgnoreCase));

        // Footprints still collide and must fit inside the room.
        var overlap = new RoomDefinition("overlap", 8, 6,
        [
            new InteractiveObjectDefinition("bed", new(0, 0), new(2, 2), 2, 3),
            Partition(1, 1, 2, new(0, 0))
        ]);
        Assert.Contains(overlap.Validate(), error => error.Contains("overlap", StringComparison.OrdinalIgnoreCase));
        var outside = new RoomDefinition("outside", 8, 6,
            [new InteractiveObjectDefinition("partition", new(7, 5), new(0, 0), 2, 1)]);
        Assert.Contains(outside.Validate(), error => error.Contains("does not fit", StringComparison.OrdinalIgnoreCase));

        // A normal fixture still cannot have its marker covered by a partition.
        var blockedPort = new RoomDefinition("blocked_port", 8, 6,
        [
            new InteractiveObjectDefinition("table", new(3, 0), new(2, 2), 2, 2),
            Partition(1, 2, 2, new(0, 0))
        ]);
        Assert.Contains(blockedPort.Validate(), error => error.Contains("'table' interaction point overlaps 'partition'"));

        // Reachability of normal fixtures is still enforced by the export path.
        var unreachable = Room(includeGap: true) with
        {
            Objects = Room(includeGap: true).Objects.Select(o =>
                o is { Id: "bed" } ? o with { InteractionPoint = new GridPosition(3, 2) } : o).ToArray()
        };
        var reachError = Assert.Throws<InvalidDataException>(() =>
            WorldContentJson.WithTown(new WorldContentDocument(1, [unreachable], Supplies()), TownJson(Town(), unreachable)));
        Assert.Contains("leave a reachable square beside bed", reachError.Message, StringComparison.OrdinalIgnoreCase);

        // Unknown templates are still rejected rather than silently treated as walls.
        var unknown = Room(includeGap: false) with
        {
            Objects = Room(includeGap: false).Objects.Select(o =>
                o is { Id: "partition_8" } ? o with { Id = "lantern_8" } : o).ToArray()
        };
        var templateError = Assert.Throws<InvalidDataException>(() =>
            WorldContentJson.WithTown(new WorldContentDocument(1, [unknown], Supplies()), TownJson(Town(), unknown)));
        Assert.Contains("Unknown furniture type", templateError.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ResidentCrossesInternalDoorwayForSuppliesAndBedInIndependentHouse()
    {
        var content = ValidDocument();
        Assert.Empty(content.Validate());
        var map = new CoastalMap(content);
        var world = new PhysicalWorld(map, content.Supplies!);
        var profile = new ResidentProfile("guest", "Guest", Home, "bed", 68, 78,
            new LeisureProfile(50, 50, 50, 0, 30), ["guest"]);
        var resident = new Resident(map, world, null, profile);
        var house = map.Houses.Single();

        var doorway = house.World(new GridPosition(4, 3));
        var tableSpot = house.World(new GridPosition(5, 2));
        var sinkSpot = house.World(new GridPosition(6, 1));
        var bedSpot = house.World(new GridPosition(2, 2));
        var bedPlace = house.World(new GridPosition(0, 0));
        Assert.True(map.CanEnter(doorway));
        Assert.False(map.CanEnter(house.World(new GridPosition(4, 0))));

        var crossedDoorway = false;
        var visitedTable = false;
        var visitedSink = false;
        var visitedBedSpot = false;
        var sleptInBed = false;
        var stayedOnOpenFloor = true;
        for (var tick = 0; tick < 50_000; tick++)
        {
            resident.Advance(1);
            var tile = resident.Actor.Body.Tile;
            stayedOnOpenFloor &= map.CanEnter(tile);
            if (tile == doorway) crossedDoorway = true;
            if (tile == tableSpot) visitedTable = true;
            if (tile == sinkSpot) visitedSink = true;
            if (tile == bedSpot) visitedBedSpot = true;
            if (resident.Sleeping && resident.SleepingPlace == bedPlace) sleptInBed = true;
        }

        Assert.True(stayedOnOpenFloor);
        Assert.True(crossedDoorway);
        Assert.True(visitedTable && visitedSink && visitedBedSpot);
        Assert.True(resident.Drinks > 0);
        Assert.True(resident.Meals > 0);
        Assert.True(resident.Naps > 0);
        Assert.True(sleptInBed);
    }
}
