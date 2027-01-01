using System.Text.Json;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class FurnitureCatalogTests
{
    private const string NextDoor = "next_door";
    private const string Annex = "catalog_annex";

    private static readonly JsonSerializerOptions Camel = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly ItemDefinition Cup = new("cup", "Blue cup", "cup_blue", CapacityMl: 250);
    private static readonly ItemDefinition Cloth = new("cloth", "Folded cloth", "cloth");

    // ---------- catalog unit tests ----------

    [Theory]
    [InlineData("table", "Table", 4, 0, false)]
    [InlineData("kitchen_sink", "Kitchen sink", 0, 4, true)]
    [InlineData("counter", "Counter", 4, 0, false)]
    [InlineData("cupboard", "Cupboard", 0, 12, false)]
    [InlineData("wardrobe", "Wardrobe", 0, 8, false)]
    public void FixtureReturnsDefaultSlotsAndTapForPhysicalFurniture(string template, string name,
        int surfaceSlots, int storageSlots, bool tap)
    {
        foreach (var id in new[] { template, $"{template}_2" })
        {
            var item = new InteractiveObjectDefinition(id, new(0, 0), new(0, 1));
            var fixture = FurnitureCatalog.Fixture("kitchen", item);

            Assert.NotNull(fixture);
            Assert.Equal("kitchen", fixture.RoomId);
            Assert.Equal(id, fixture.ObjectId);
            Assert.Equal(name, fixture.Name);
            Assert.Equal(surfaceSlots, fixture.SurfaceSlots);
            Assert.Equal(storageSlots, fixture.StorageSlots);
            Assert.Equal(tap, fixture.Tap);
            Assert.Empty(fixture.Validate());
        }
    }

    [Theory]
    [InlineData("bed")]
    [InlineData("futon")]
    [InlineData("pot")]
    [InlineData("partition")]
    [InlineData("chair")]
    [InlineData("bench")]
    public void FixtureIsNullForSupportedFurnitureWithoutPhysicalSlots(string template)
    {
        Assert.True(FurnitureCatalog.Supports(template));

        foreach (var id in new[] { template, $"{template}_2" })
        {
            var item = new InteractiveObjectDefinition(id, new(0, 0), new(0, 1));
            Assert.Null(FurnitureCatalog.Fixture("kitchen", item));
        }
    }

    [Fact]
    public void FixtureRejectsMissingEmptyAndUnknownObjects()
    {
        Assert.Null(FurnitureCatalog.Fixture(Annex, null!));
        Assert.Null(FurnitureCatalog.Fixture(Annex, new InteractiveObjectDefinition("", new(0, 0), new(0, 1))));
        Assert.Null(FurnitureCatalog.Fixture(Annex, new InteractiveObjectDefinition(" ", new(0, 0), new(0, 1))));
        Assert.Null(FurnitureCatalog.Fixture(Annex, new InteractiveObjectDefinition("lantern", new(0, 0), new(0, 1))));
        Assert.Null(FurnitureCatalog.Fixture(Annex, new InteractiveObjectDefinition("lantern_2", new(0, 0), new(0, 1))));
    }

    [Theory]
    [InlineData("table")]
    [InlineData("kitchen_sink")]
    [InlineData("bed")]
    [InlineData("futon")]
    [InlineData("pot")]
    [InlineData("partition")]
    [InlineData("chair")]
    [InlineData("bench")]
    [InlineData("counter")]
    [InlineData("cupboard")]
    [InlineData("wardrobe")]
    public void SupportsRecognisesExistingAndNewTemplates(string template) =>
        Assert.True(FurnitureCatalog.Supports(template));

    [Theory]
    [InlineData("lantern")]
    [InlineData("Counter")]
    [InlineData("TABLE")]
    [InlineData("counters")]
    [InlineData("seat")]
    public void SupportsRejectsUnknownAndCaseMismatchedTemplates(string template) =>
        Assert.False(FurnitureCatalog.Supports(template));

    [Fact]
    public void SupportsRejectsMissingOrBlankTemplates()
    {
        Assert.False(FurnitureCatalog.Supports(null!));
        Assert.False(FurnitureCatalog.Supports(""));
        Assert.False(FurnitureCatalog.Supports(" "));
    }

    [Theory]
    [InlineData("chair", true)]
    [InlineData("bench", true)]
    [InlineData("table", false)]
    [InlineData("kitchen_sink", false)]
    [InlineData("bed", false)]
    [InlineData("futon", false)]
    [InlineData("pot", false)]
    [InlineData("partition", false)]
    [InlineData("counter", false)]
    [InlineData("cupboard", false)]
    [InlineData("wardrobe", false)]
    [InlineData("lantern", false)]
    [InlineData("Chair", false)]
    public void IsSeatMatchesOnlyChairAndBench(string template, bool expected) =>
        Assert.Equal(expected, FurnitureCatalog.IsSeat(template));

    [Fact]
    public void IsSeatRejectsMissingOrBlankTemplates()
    {
        Assert.False(FurnitureCatalog.IsSeat(null!));
        Assert.False(FurnitureCatalog.IsSeat(""));
        Assert.False(FurnitureCatalog.IsSeat(" "));
    }

    // ---------- WithTown integration ----------

    private static InteractiveObjectDefinition Furniture(string id, int x, int y, int ix, int iy,
        int width = 1, int height = 1) =>
        new(id, new GridPosition(x, y), new GridPosition(ix, iy), width, height);

    private static RoomDefinition NextDoorRoom() => new(NextDoor, 8, 6,
    [
        Furniture("bed", 0, 0, 2, 2, 2, 3),
        Furniture("futon", 2, 0, 3, 2, 2, 2),
        Furniture("table", 4, 3, 3, 3, 2, 2),
        Furniture("kitchen_sink", 5, 0, 5, 1)
    ]);

    private static RoomDefinition AnnexRoom() => new(Annex, 8, 6,
    [
        Furniture("counter", 0, 0, 0, 1, 3, 1),
        Furniture("cupboard", 3, 0, 3, 1, 2, 1),
        Furniture("wardrobe", 5, 0, 5, 1, 2, 1),
        Furniture("chair", 0, 3, 0, 4),
        Furniture("bench", 2, 3, 2, 4, 2, 1)
    ]);

    private static TownLayout Town()
    {
        const int width = 28;
        const int height = 14;
        return new TownLayout(
            Enumerable.Repeat(new string('G', width), height).ToArray(),
            Enumerable.Repeat(new string('.', width), height).ToArray(),
            new GridPosition(0, 0),
            new GridPosition(width - 1, height - 1),
            [
                new CottageSite(NextDoor, new GridPosition(1, 1)),
                new CottageSite(Annex, new GridPosition(14, 1))
            ]);
    }

    private static string TownJson(TownLayout town, params RoomDefinition[] interiors) =>
        JsonSerializer.Serialize(new
        {
            ground = town.Ground,
            props = town.Props,
            spawn = new { x = town.Spawn.X, y = town.Spawn.Y },
            beach = new { x = town.Beach.X, y = town.Beach.Y },
            cottages = town.Cottages.Select(c => new { roomId = c.RoomId, origin = new { x = c.Origin.X, y = c.Origin.Y } }).ToArray(),
            interiors
        }, Camel);

    private static PhysicalContent Supplies(params ItemSeed[] seeds) => new([Cup, Cloth], [], seeds);

    private static ItemSeed Seed(string id, string definitionId, string objectId, int slot,
        bool stored = false, string owner = "traveller") =>
        new(id, definitionId, Annex, objectId, slot, Stored: stored, Owner: owner);

    private static WorldContentDocument Compile(PhysicalContent supplies)
    {
        var town = Town();
        var rooms = new[] { NextDoorRoom(), AnnexRoom() };
        var source = new WorldContentDocument(1, rooms, supplies, town);
        return WorldContentJson.WithTown(source, TownJson(town, rooms));
    }

    private static ItemSeed[] InventorySeeds()
    {
        var seeds = new List<ItemSeed>
        {
            Seed("blue_cup", "cup", "counter", 0),
            Seed("counter_cloth_1", "cloth", "counter", 1),
            Seed("counter_cloth_2", "cloth", "counter", 2),
            Seed("counter_cloth_3", "cloth", "counter", 3)
        };
        for (var slot = 0; slot < 12; slot++)
        {
            seeds.Add(Seed($"pantry_{slot:00}", "cloth", "cupboard", slot, stored: true,
                owner: slot == 1 ? "neighbour" : "traveller"));
        }
        for (var slot = 0; slot < 8; slot++)
        {
            seeds.Add(Seed($"garment_{slot:00}", "cloth", "wardrobe", slot, stored: true, owner: "neighbour"));
        }
        return seeds.ToArray();
    }

    private static Station Find(PhysicalWorld world, string objectId) =>
        world.Stations.Single(station => station.Definition.RoomId == Annex && station.Definition.ObjectId == objectId);

    private static Person Actor(CoastalMap map, string id, Station station) =>
        new(id, new FreeWalker(station.House.World(station.Furniture.InteractionPoint), map.CanEnter));

    private static (CoastalMap Map, PhysicalWorld World, Station Counter, Station Cupboard, Station Wardrobe) AnnexWorld(
        PhysicalContent supplies)
    {
        var content = Compile(supplies);
        Assert.Empty(content.Validate());
        var map = new CoastalMap(content);
        var world = new PhysicalWorld(map, content.Supplies!);
        return (map, world, Find(world, "counter"), Find(world, "cupboard"), Find(world, "wardrobe"));
    }

    private static void Do(PhysicalWorld world, Person actor, Command command)
    {
        var outcome = world.Execute(actor, command);
        Assert.True(outcome.Success, outcome.Message);
    }

    private static void Reject(PhysicalWorld world, Person actor, Command command, string messagePart)
    {
        var before = JsonSerializer.Serialize(world.Capture());
        var revision = world.Revision;

        var outcome = world.Execute(actor, command);

        Assert.False(outcome.Success, $"Expected failure mentioning '{messagePart}', but got: {outcome.Message}");
        Assert.Contains(messagePart, outcome.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, JsonSerializer.Serialize(world.Capture()));
        Assert.Equal(revision, world.Revision);
    }

    [Fact]
    public void WithTownAddsCatalogFixturesForNewPhysicalFurnitureAndNotForSeats()
    {
        var content = Compile(Supplies());

        Assert.Empty(content.Validate());
        var annex = content.Rooms.OfType<RoomDefinition>().Single(room => room.Id == Annex);
        var annexFixtures = content.Supplies!.Fixtures
            .Where(fixture => fixture.RoomId == Annex)
            .ToDictionary(fixture => fixture.ObjectId, StringComparer.Ordinal);

        Assert.Equal(3, annexFixtures.Count);
        foreach (var id in new[] { "counter", "cupboard", "wardrobe" })
        {
            Assert.True(annexFixtures.TryGetValue(id, out var fixture));
            var furniture = annex.Objects.OfType<InteractiveObjectDefinition>().Single(item => item.Id == id);
            Assert.Equal(FurnitureCatalog.Fixture(Annex, furniture), fixture);
            Assert.Empty(fixture.Validate());
        }
        Assert.DoesNotContain("chair", annexFixtures.Keys);
        Assert.DoesNotContain("bench", annexFixtures.Keys);

        var family = content.Rooms.OfType<RoomDefinition>().Single(room => room.Id == NextDoor);
        foreach (var id in new[] { "table", "kitchen_sink" })
        {
            var furniture = family.Objects.OfType<InteractiveObjectDefinition>().Single(item => item.Id == id);
            var fixture = content.Supplies.Fixtures.Single(f => f.RoomId == NextDoor && f.ObjectId == id);
            Assert.Equal(FurnitureCatalog.Fixture(NextDoor, furniture), fixture);
        }

        var world = new PhysicalWorld(new CoastalMap(content), content.Supplies!);
        Assert.DoesNotContain(world.Stations,
            station => station.Definition.RoomId == Annex && (station.Definition.ObjectId is "chair" or "bench"));
        Assert.All(world.Stations, station => Assert.Empty(station.Definition.Validate()));
    }

    [Fact]
    public void CounterSurfaceTakesAndPlacesAndRejectsWhenFullWithoutMutation()
    {
        var supplies = Supplies(
            Seed("counter_cloth_0", "cloth", "counter", 0),
            Seed("counter_cloth_1", "cloth", "counter", 1),
            Seed("counter_cloth_2", "cloth", "counter", 2),
            Seed("counter_cloth_3", "cloth", "counter", 3),
            Seed("cupboard_spare", "cloth", "cupboard", 0, stored: true));
        var (map, world, counter, cupboard, _) = AnnexWorld(supplies);
        var atCounter = Actor(map, "traveller", counter);
        var atCupboard = Actor(map, "traveller", cupboard);

        Assert.Equal(4, counter.Definition.SurfaceSlots);
        Assert.Equal(0, counter.Definition.StorageSlots);
        Assert.False(counter.Definition.Tap);

        Do(world, atCounter, new(Verb.Take, Hand.Left, "counter_cloth_0", counter));
        var held = world.InHand(atCounter, Hand.Left)!;
        Assert.Equal(("counter_cloth_0", "traveller"), (held.Id, held.Owner!));
        Assert.Null(world.At(new Placed(counter, 0, false)));

        Do(world, atCupboard, new(Verb.Open, Hand.Right, Station: cupboard));
        Do(world, atCupboard, new(Verb.Take, Hand.Right, "cupboard_spare", cupboard));
        Assert.Equal("cupboard_spare", world.InHand(atCupboard, Hand.Right)!.Id);
        Do(world, atCounter, new(Verb.Place, Hand.Right, "cupboard_spare", counter));
        Assert.Equal("cupboard_spare", world.At(new Placed(counter, 0, false))!.Id);
        Assert.Equal(4, world.Items.Count(item => item.Place is Placed placed && placed.Station == counter && !placed.Stored));

        Reject(world, atCounter, new(Verb.Place, Hand.Left, "counter_cloth_0", counter), "Surface is full.");
        Reject(world, atCounter, new(Verb.Store, Hand.Left, "counter_cloth_0", counter), "No suitable space here.");

        Assert.Equal("counter_cloth_0", world.InHand(atCounter, Hand.Left)!.Id);
        Assert.Equal("traveller", world.InHand(atCounter, Hand.Left)!.Owner);

        Do(world, atCounter, new(Verb.Take, Hand.Right, "counter_cloth_1", counter));
        Do(world, atCounter, new(Verb.Place, Hand.Left, "counter_cloth_0", counter));
        Assert.Equal("counter_cloth_0", world.At(new Placed(counter, 1, false))!.Id);
        Assert.Equal("counter_cloth_1", world.InHand(atCounter, Hand.Right)!.Id);
        Assert.Equal(5, world.Items.Count());
    }

    [Fact]
    public void CupboardHasTwelveStorageSlotsAndRejectsClosedAndFullActions()
    {
        var seeds = new List<ItemSeed>();
        for (var slot = 0; slot < 12; slot++)
        {
            seeds.Add(Seed($"pantry_{slot:00}", "cloth", "cupboard", slot, stored: true));
        }
        seeds.Add(Seed("counter_cloth", "cloth", "counter", 0));
        var (map, world, counter, cupboard, _) = AnnexWorld(Supplies(seeds.ToArray()));
        var atCounter = Actor(map, "traveller", counter);
        var atCupboard = Actor(map, "traveller", cupboard);

        Assert.Equal(12, cupboard.Definition.StorageSlots);
        Assert.Equal(0, cupboard.Definition.SurfaceSlots);
        Assert.False(cupboard.Definition.Tap);

        Reject(world, atCupboard, new(Verb.Take, Hand.Left, "pantry_00", cupboard), "Open the cupboard first.");
        Do(world, atCounter, new(Verb.Take, Hand.Right, "counter_cloth", counter));
        Reject(world, atCupboard, new(Verb.Store, Hand.Right, "counter_cloth", cupboard), "Open the cupboard first.");

        Do(world, atCupboard, new(Verb.Open, Hand.Left, Station: cupboard));
        Assert.True(world.IsOpen(cupboard));
        Reject(world, atCupboard, new(Verb.Open, Hand.Right, Station: cupboard), "already");

        Do(world, atCupboard, new(Verb.Take, Hand.Left, "pantry_00", cupboard));
        var held = world.InHand(atCupboard, Hand.Left)!;
        Assert.Equal(("pantry_00", "traveller"), (held.Id, held.Owner!));
        Assert.Null(world.At(new Placed(cupboard, 0, true)));

        Do(world, atCupboard, new(Verb.Store, Hand.Right, "counter_cloth", cupboard));
        Assert.Equal("counter_cloth", world.At(new Placed(cupboard, 0, true))!.Id);
        Assert.Equal(12, world.Items.Count(item => item.Place is Placed placed && placed.Station == cupboard && placed.Stored));

        Reject(world, atCupboard, new(Verb.Store, Hand.Left, "pantry_00", cupboard), "Cupboard is full.");

        Do(world, atCupboard, new(Verb.Take, Hand.Right, "pantry_11", cupboard));
        Assert.Equal("pantry_11", world.InHand(atCupboard, Hand.Right)!.Id);
        Reject(world, atCupboard, new(Verb.Close, Hand.Left, Station: cupboard), "Free a hand");
        Do(world, atCupboard, new(Verb.Store, Hand.Right, "pantry_11", cupboard));
        Do(world, atCupboard, new(Verb.Close, Hand.Left, Station: cupboard));
        Assert.False(world.IsOpen(cupboard));

        Reject(world, atCupboard, new(Verb.Take, Hand.Right, "pantry_11", cupboard), "Open the cupboard first.");
        Assert.Equal("pantry_00", world.InHand(atCupboard, Hand.Left)!.Id);
        Assert.Equal("traveller", world.InHand(atCupboard, Hand.Left)!.Owner);
        Assert.Equal(12, world.Items.Count(item => item.Place is Placed placed && placed.Station == cupboard && placed.Stored));
        Assert.Equal(13, world.Items.Count());
    }

    [Fact]
    public void WardrobeHasEightStorageSlotsAndRejectsClosedAndFullActions()
    {
        var seeds = new List<ItemSeed>();
        for (var slot = 0; slot < 8; slot++)
        {
            seeds.Add(Seed($"coat_{slot:00}", "cloth", "wardrobe", slot, stored: true));
        }
        seeds.Add(Seed("counter_cloth", "cloth", "counter", 0));
        var (map, world, counter, _, wardrobe) = AnnexWorld(Supplies(seeds.ToArray()));
        var atCounter = Actor(map, "traveller", counter);
        var atWardrobe = Actor(map, "traveller", wardrobe);

        Assert.Equal(8, wardrobe.Definition.StorageSlots);
        Assert.Equal(0, wardrobe.Definition.SurfaceSlots);
        Assert.False(wardrobe.Definition.Tap);

        Reject(world, atWardrobe, new(Verb.Take, Hand.Left, "coat_00", wardrobe), "Open the cupboard first.");
        Do(world, atCounter, new(Verb.Take, Hand.Right, "counter_cloth", counter));
        Reject(world, atWardrobe, new(Verb.Store, Hand.Right, "counter_cloth", wardrobe), "Open the cupboard first.");

        Do(world, atWardrobe, new(Verb.Open, Hand.Left, Station: wardrobe));
        Assert.True(world.IsOpen(wardrobe));
        Do(world, atWardrobe, new(Verb.Take, Hand.Left, "coat_00", wardrobe));
        Assert.Equal("coat_00", world.InHand(atWardrobe, Hand.Left)!.Id);
        Do(world, atWardrobe, new(Verb.Store, Hand.Right, "counter_cloth", wardrobe));
        Assert.Equal("counter_cloth", world.At(new Placed(wardrobe, 0, true))!.Id);
        Assert.Equal(8, world.Items.Count(item => item.Place is Placed placed && placed.Station == wardrobe && placed.Stored));

        Reject(world, atWardrobe, new(Verb.Store, Hand.Left, "coat_00", wardrobe), "Cupboard is full.");
        Reject(world, atWardrobe, new(Verb.Place, Hand.Left, "coat_00", wardrobe), "No suitable space here.");

        Do(world, atWardrobe, new(Verb.Take, Hand.Right, "coat_07", wardrobe));
        Do(world, atWardrobe, new(Verb.Store, Hand.Right, "coat_07", wardrobe));
        Do(world, atWardrobe, new(Verb.Close, Hand.Left, Station: wardrobe));
        Assert.False(world.IsOpen(wardrobe));

        Reject(world, atWardrobe, new(Verb.Take, Hand.Right, "coat_07", wardrobe), "Open the cupboard first.");
        Assert.Equal(("coat_00", "traveller"), (world.InHand(atWardrobe, Hand.Left)!.Id, world.InHand(atWardrobe, Hand.Left)!.Owner!));
        Assert.Equal("counter_cloth", world.At(new Placed(wardrobe, 0, true))!.Id);
        for (var slot = 1; slot < 8; slot++)
        {
            Assert.Equal($"coat_{slot:00}", world.At(new Placed(wardrobe, slot, true))!.Id);
        }
        Assert.Equal(8, world.Items.Count(item => item.Place is Placed placed && placed.Station == wardrobe && placed.Stored));
        Assert.Equal(9, world.Items.Count());
    }

    [Fact]
    public void MovedItemsKeepIdentityOwnersAndStateThroughSnapshotRoundTrip()
    {
        var supplies = Supplies(InventorySeeds());
        var (map, world, counter, cupboard, wardrobe) = AnnexWorld(supplies);
        var travellerAtCounter = Actor(map, "traveller", counter);
        var travellerAtCupboard = Actor(map, "traveller", cupboard);
        var neighbourAtWardrobe = Actor(map, "neighbour", wardrobe);

        Do(world, travellerAtCounter, new(Verb.Take, Hand.Left, "blue_cup", counter));
        Do(world, travellerAtCupboard, new(Verb.Open, Hand.Right, Station: cupboard));
        Do(world, travellerAtCupboard, new(Verb.Take, Hand.Right, "pantry_01", cupboard));
        Do(world, travellerAtCupboard, new(Verb.Store, Hand.Left, "blue_cup", cupboard));
        Do(world, travellerAtCupboard, new(Verb.Close, Hand.Left, Station: cupboard));
        Do(world, travellerAtCounter, new(Verb.Place, Hand.Right, "pantry_01", counter));
        Do(world, neighbourAtWardrobe, new(Verb.Open, Hand.Right, Station: wardrobe));
        Do(world, neighbourAtWardrobe, new(Verb.Take, Hand.Right, "garment_03", wardrobe));

        var snapshot = world.Capture();
        Assert.Equal(8, snapshot.Revision);
        Assert.Equal(24, snapshot.Items.Count);
        Assert.Equal(new[] { new StationSnapshot(Annex, "wardrobe") }, snapshot.OpenStations);

        var storedCup = world.At(new Placed(cupboard, 1, true))!;
        Assert.Equal(("blue_cup", "traveller", "cup"), (storedCup.Id, storedCup.Owner!, storedCup.Definition.Id));
        Assert.Equal(0, storedCup.Contents!.Value.VolumeMl);
        Assert.Null(storedCup.Contents!.Value.Liquid);
        var movedCloth = world.At(new Placed(counter, 0, false))!;
        Assert.Equal(("pantry_01", "neighbour"), (movedCloth.Id, movedCloth.Owner!));
        var carriedCloth = world.InHand(neighbourAtWardrobe, Hand.Right)!;
        Assert.Equal(("garment_03", "neighbour"), (carriedCloth.Id, carriedCloth.Owner!));
        Assert.Null(world.At(new Placed(wardrobe, 3, true)));
        Assert.True(world.IsOpen(wardrobe));
        Assert.False(world.IsOpen(cupboard));

        var json = JsonSerializer.Serialize(snapshot);
        var read = JsonSerializer.Deserialize<PhysicalSnapshot>(json)!;
        Assert.Equal(json, JsonSerializer.Serialize(read));

        var freshContent = Compile(Supplies(InventorySeeds()));
        var freshMap = new CoastalMap(freshContent);
        var freshWorld = new PhysicalWorld(freshMap, freshContent.Supplies!);
        var freshCounter = Find(freshWorld, "counter");
        var freshCupboard = Find(freshWorld, "cupboard");
        var freshWardrobe = Find(freshWorld, "wardrobe");
        var freshTraveller = Actor(freshMap, "traveller", freshCounter);
        var freshNeighbour = Actor(freshMap, "neighbour", freshWardrobe);
        freshWorld.Restore(read, [freshTraveller, freshNeighbour]);

        Assert.Equal(json, JsonSerializer.Serialize(freshWorld.Capture()));
        Assert.Equal(snapshot.Revision, freshWorld.Revision);
        Assert.Equal(24, freshWorld.Items.Count());

        var restoredCup = freshWorld.At(new Placed(freshCupboard, 1, true))!;
        Assert.Equal(("blue_cup", "traveller", "cup"), (restoredCup.Id, restoredCup.Owner!, restoredCup.Definition.Id));
        Assert.Equal(0, restoredCup.Contents!.Value.VolumeMl);
        var restoredCloth = freshWorld.At(new Placed(freshCounter, 0, false))!;
        Assert.Equal(("pantry_01", "neighbour"), (restoredCloth.Id, restoredCloth.Owner!));
        var restoredCarried = freshWorld.InHand(freshNeighbour, Hand.Right)!;
        Assert.Equal(("garment_03", "neighbour"), (restoredCarried.Id, restoredCarried.Owner!));
        Assert.Equal("counter_cloth_1", freshWorld.At(new Placed(freshCounter, 1, false))!.Id);
        Assert.Equal("pantry_00", freshWorld.At(new Placed(freshCupboard, 0, true))!.Id);
        Assert.Null(freshWorld.At(new Placed(freshWardrobe, 3, true)));
        Assert.True(freshWorld.IsOpen(freshWardrobe));
        Assert.False(freshWorld.IsOpen(freshCupboard));
        Assert.Null(freshWorld.InHand(freshTraveller, Hand.Left));
        Assert.Null(freshWorld.InHand(freshTraveller, Hand.Right));

        // Continuing from the restored state matches continuing from the original world.
        Do(world, neighbourAtWardrobe, new(Verb.Store, Hand.Right, "garment_03", wardrobe));
        Do(world, neighbourAtWardrobe, new(Verb.Close, Hand.Left, Station: wardrobe));
        Do(freshWorld, freshNeighbour, new(Verb.Store, Hand.Right, "garment_03", freshWardrobe));
        Do(freshWorld, freshNeighbour, new(Verb.Close, Hand.Left, Station: freshWardrobe));

        Assert.Equal(10, world.Revision);
        Assert.Equal(10, freshWorld.Revision);
        Assert.Equal(JsonSerializer.Serialize(world.Capture()), JsonSerializer.Serialize(freshWorld.Capture()));
        Assert.Empty(freshWorld.Capture().OpenStations);
        var returned = freshWorld.At(new Placed(freshWardrobe, 3, true))!;
        Assert.Equal(("garment_03", "neighbour"), (returned.Id, returned.Owner!));
        Assert.Null(freshWorld.InHand(freshNeighbour, Hand.Right));

        // A rejected command after restoring does not mutate state or advance the revision.
        Reject(freshWorld, freshNeighbour, new(Verb.Take, Hand.Left, "garment_03", freshWardrobe), "Open the cupboard first.");
        Assert.Equal(10, freshWorld.Revision);
    }

    [Fact]
    public void RestoreRejectsSlotsBeyondCounterCupboardAndWardrobeCapacities()
    {
        var content = Compile(Supplies(InventorySeeds()));
        var map = new CoastalMap(content);
        var world = new PhysicalWorld(map, content.Supplies!);
        var snapshot = world.Capture();

        static PhysicalSnapshot Move(PhysicalSnapshot source, string itemId, string objectId, int slot, bool stored) =>
            source with
            {
                Items = source.Items.Select(item => item.Id == itemId
                    ? item with { Place = item.Place! with { ObjectId = objectId, Slot = slot, Stored = stored } }
                    : item).ToArray()
            };

        (CoastalMap Map, PhysicalWorld World) Fresh()
        {
            var freshContent = Compile(Supplies(InventorySeeds()));
            var freshMap = new CoastalMap(freshContent);
            var freshWorld = new PhysicalWorld(freshMap, freshContent.Supplies!);
            freshWorld.Restore(snapshot,
            [
                Actor(freshMap, "traveller", Find(freshWorld, "counter")),
                Actor(freshMap, "neighbour", Find(freshWorld, "wardrobe"))
            ]);
            Assert.Equal(JsonSerializer.Serialize(snapshot), JsonSerializer.Serialize(freshWorld.Capture()));
            return (freshMap, freshWorld);
        }

        void Rejects(string label, PhysicalSnapshot invalid, string messagePart)
        {
            var (freshMap, freshWorld) = Fresh();
            var before = JsonSerializer.Serialize(freshWorld.Capture());
            var error = Record.Exception(() => freshWorld.Restore(invalid,
            [
                Actor(freshMap, "traveller", Find(freshWorld, "counter")),
                Actor(freshMap, "neighbour", Find(freshWorld, "wardrobe"))
            ]));
            Assert.True(error is InvalidDataException,
                $"{label}: expected InvalidDataException, got {error?.GetType().Name ?? "no exception"}.");
            Assert.Contains(messagePart, error!.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(before, JsonSerializer.Serialize(freshWorld.Capture()));
        }

        Rejects("counter slot four", Move(snapshot, "counter_cloth_1", "counter", 4, stored: false),
            "outside the 4 surface slot(s)");
        Rejects("storage on counter", Move(snapshot, "counter_cloth_1", "counter", 0, stored: true),
            "outside the 0 storage slot(s)");
        Rejects("cupboard slot twelve", Move(snapshot, "pantry_00", "cupboard", 12, stored: true),
            "outside the 12 storage slot(s)");
        Rejects("wardrobe slot eight", Move(snapshot, "garment_00", "wardrobe", 8, stored: true),
            "outside the 8 storage slot(s)");
    }
}
