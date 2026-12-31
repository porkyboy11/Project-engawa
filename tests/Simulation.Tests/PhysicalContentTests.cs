using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class PhysicalContentTests
{
    private static readonly ItemDefinition[] Definitions =
    [
        new("cup", "Cup", "cup_blue", 250),
        new("hat", "Straw hat", "hat", Wear: WearSlot.Head)
    ];

    private static readonly FixtureDefinition[] Fixtures =
    [
        new("kitchen", "table", "Table", SurfaceSlots: 4),
        new("kitchen", "sink", "Kitchen sink", StorageSlots: 4, Tap: true)
    ];

    private static readonly RoomDefinition[] Rooms =
    [
        new("kitchen", 8, 6, [
            new InteractiveObjectDefinition("table", new(1, 1), new(1, 3), 2, 2),
            new InteractiveObjectDefinition("sink", new(5, 0), new(5, 1))
        ])
    ];

    private static PhysicalContent Valid(params ItemSeed[] items) =>
        new(Definitions, Fixtures, items.Length == 0 ? new[] { new ItemSeed("blue_cup", "cup", "kitchen", "table", 0) } : items);

    [Fact]
    public void ValidContentPassesWithAndWithoutRooms()
    {
        var content = Valid(
            new ItemSeed("blue_cup", "cup", "kitchen", "table", 0, Owner: "traveller"),
            new ItemSeed("second_cup", "cup", "kitchen", "table", 1),
            new ItemSeed("straw_hat", "hat", "kitchen", "sink", 0, Stored: true));

        Assert.Empty(content.Validate());
        Assert.Empty(content.Validate(Rooms));
    }

    [Fact]
    public void NullCollectionsAndEntriesAreRejected()
    {
        var content = new PhysicalContent(null!, [null!], [null!]);

        var errors = content.Validate();
        Assert.Contains(errors, error => error.Contains("definitions list", StringComparison.OrdinalIgnoreCase));
        Assert.Contains((content with { Definitions = [null!] }).Validate(),
            error => error.Contains("null item definition", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("null fixture", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("null item", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void EmptyIdsAndNamesAreRejected()
    {
        var content = new PhysicalContent(
            [new ItemDefinition("", " ", "cup_blue")],
            [new FixtureDefinition("kitchen", " ", "", SurfaceSlots: 1)],
            [new ItemSeed(" ", "cup", "", "table", 0)]);

        var errors = content.Validate();
        Assert.Contains(errors, error => error.Contains("definition id is required", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("must have a name", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("object id is required", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("Item id is required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DuplicateDefinitionFixtureAndItemIdsAreRejected()
    {
        var content = new PhysicalContent(
            [new ItemDefinition("cup", "Cup", "cup_blue"), new ItemDefinition("cup", "Cup again", "cup_blue")],
            [
                new FixtureDefinition("kitchen", "table", "Table", SurfaceSlots: 4),
                new FixtureDefinition("kitchen", "table", "Table again", SurfaceSlots: 4),
                new FixtureDefinition("other", "table", "Table", SurfaceSlots: 4)
            ],
            [
                new ItemSeed("blue_cup", "cup", "kitchen", "table", 0),
                new ItemSeed("blue_cup", "cup", "kitchen", "table", 1)
            ]);

        var errors = content.Validate();
        Assert.Contains(errors, error => error.Contains("duplicate item definition id 'cup'", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("duplicate fixture 'kitchen/table'", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("duplicate item id 'blue_cup'", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(errors, error => error.Contains("duplicate fixture 'other/table'", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FixturesMustReferenceExistingRoomFurniture()
    {
        var content = new PhysicalContent(
            [],
            [
                new FixtureDefinition("missing_room", "table", "Table", SurfaceSlots: 4),
                new FixtureDefinition("kitchen", "pot", "Pot", StorageSlots: 1)
            ],
            []);

        Assert.Empty(content.Validate());
        var errors = content.Validate(Rooms);
        Assert.Contains(errors, error => error.Contains("unknown room 'missing_room'", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("unknown object 'pot' in room 'kitchen'", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FixtureSlotLimitsAndEmptyFixturesAreRejected()
    {
        var content = new PhysicalContent(
            [],
            [
                new FixtureDefinition("kitchen", "table", "Table", SurfaceSlots: 5, StorageSlots: -1),
                new FixtureDefinition("kitchen", "sink", "Kitchen sink")
            ],
            []);

        var errors = content.Validate();
        Assert.Contains(errors, error => error.Contains("surface slots must be between 0 and 4", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("storage slots must be between 0 and 48", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("must provide a tap, surface slots, or storage slots", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CapacityAndWearAreValidated()
    {
        var content = new PhysicalContent(
            [
                new ItemDefinition("big", "Big flask", "flask", CapacityMl: 10001),
                new ItemDefinition("negative", "Negative flask", "flask", CapacityMl: -1),
                new ItemDefinition("bad_wear", "Mystery garment", "hat", Wear: (WearSlot)99),
                new ItemDefinition("ok", "Straw hat", "hat", CapacityMl: 10000, Wear: WearSlot.Outerwear)
            ],
            [],
            []);

        var errors = content.Validate();
        Assert.Contains(errors, error => error.Contains("'big' capacity must be between 0 and 10000", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("'negative' capacity must be between 0 and 10000", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, error => error.Contains("'bad_wear' has an invalid wear slot", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(errors, error => error.Contains("'ok'", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("../hat")]
    [InlineData("folder/hat")]
    [InlineData("folder\\hat")]
    [InlineData("C:\\art\\hat")]
    [InlineData("/hat")]
    [InlineData("..")]
    [InlineData("hat.png:stream")]
    public void ArtMustBeAPlainName(string art)
    {
        var content = new PhysicalContent([new ItemDefinition("hat", "Straw hat", art)], [], []);

        Assert.Contains(content.Validate(), error =>
            error.Contains("art", StringComparison.OrdinalIgnoreCase) && error.Contains("path", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ItemReferencesSlotsAndOwnersAreValidated()
    {
        var content = new PhysicalContent(
            Definitions,
            Fixtures,
            [
                new ItemSeed("unknown_definition", "missing", "kitchen", "table", 0),
                new ItemSeed("unknown_fixture", "cup", "kitchen", "pot", 0),
                new ItemSeed("bad_surface", "cup", "kitchen", "table", 4),
                new ItemSeed("bad_storage", "cup", "kitchen", "sink", 4, Stored: true),
                new ItemSeed("negative_slot", "cup", "kitchen", "table", -1),
                new ItemSeed("blank_owner", "cup", "kitchen", "table", 0, Owner: " "),
                new ItemSeed("duplicate_a", "cup", "kitchen", "table", 1),
                new ItemSeed("duplicate_b", "hat", "kitchen", "table", 1),
                new ItemSeed("stored_ok", "hat", "kitchen", "sink", 0, Stored: true)
            ]);

        var errors = content.Validate();
        Assert.Contains(errors, error => error.Contains("unknown_definition") && error.Contains("unknown item definition 'missing'"));
        Assert.Contains(errors, error => error.Contains("unknown_fixture") && error.Contains("unknown fixture 'kitchen/pot'"));
        Assert.Contains(errors, error => error.Contains("bad_surface") && error.Contains("slot 4 is outside the 4 surface slot(s)"));
        Assert.Contains(errors, error => error.Contains("bad_storage") && error.Contains("slot 4 is outside the 4 storage slot(s)"));
        Assert.Contains(errors, error => error.Contains("negative_slot") && error.Contains("slot must not be negative"));
        Assert.Contains(errors, error => error.Contains("blank_owner") && error.Contains("owner must not be blank"));
        Assert.Contains(errors, error => error.Contains("duplicate_b") && error.Contains("shares surface slot 1"));
        Assert.DoesNotContain(errors, error => error.Contains("stored_ok"));
    }

    [Fact]
    public void WorldContentDocumentValidatesOptionalSupplies()
    {
        var room = Rooms[0];
        var withoutSupplies = new WorldContentDocument(1, [room]);
        Assert.Null(withoutSupplies.Supplies);
        Assert.Empty(withoutSupplies.Validate());

        var invalid = new WorldContentDocument(1, [room], new PhysicalContent([], [new FixtureDefinition("kitchen", "pot", "Pot", StorageSlots: 1)], []));
        Assert.Contains(invalid.Validate(), error => error.Contains("unknown object 'pot'", StringComparison.OrdinalIgnoreCase));

        var valid = new WorldContentDocument(1, [room], Valid());
        Assert.Empty(valid.Validate());
    }

    [Fact]
    public void JsonRoundTripKeepsOptionalSupplies()
    {
        var document = new WorldContentDocument(
            1,
            [Rooms[0]],
            Valid(new ItemSeed("blue_cup", "cup", "kitchen", "table", 0, Owner: "traveller")));

        var json = WorldContentJson.Write(document);
        Assert.Contains("\"supplies\"", json);
        Assert.Contains("\"capacityMl\": 250", json);
        Assert.Contains("\"wear\": \"Head\"", json);

        var read = WorldContentJson.Read(json);
        Assert.NotNull(read.Supplies);
        Assert.Equal(2, read.Supplies!.Definitions.Count);
        Assert.Equal(WearSlot.Head, read.Supplies.Definitions[1].Wear);
        Assert.Equal("blue_cup", read.Supplies.Items[0].Id);
        Assert.Equal(0, read.Supplies.Items[0].Slot);
        Assert.Equal("traveller", read.Supplies.Items[0].Owner);
        Assert.Equal(4, read.Supplies.Fixtures[0].SurfaceSlots);
        Assert.True(read.Supplies.Fixtures[1].Tap);
    }

    [Fact]
    public void JsonWithoutSuppliesStillReads()
    {
        var json = WorldContentJson.Write(new WorldContentDocument(1, [Rooms[0]]));

        var read = WorldContentJson.Read(json);
        Assert.Null(read.Supplies);
    }

    [Fact]
    public void JsonWithInvalidSuppliesIsRejected()
    {
        var document = new WorldContentDocument(
            1,
            [Rooms[0]],
            new PhysicalContent([], [new FixtureDefinition("kitchen", "pot", "Pot", StorageSlots: 1)], []));

        Assert.Throws<InvalidDataException>(() => WorldContentJson.Write(document));
    }
}
