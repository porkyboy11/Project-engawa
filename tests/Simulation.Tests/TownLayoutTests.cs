using System.Text.Json;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class TownLayoutTests
{
    private const int Width = 30;
    private const int Height = 20;

    private static readonly RoomDefinition Kitchen = new("engawa_cottage_kitchen", 8, 6, [
        new InteractiveObjectDefinition("table", new(0, 0), new(2, 0), 2, 1)
    ]);

    private static readonly RoomDefinition NextDoor = new("next_door", 8, 6, [
        new InteractiveObjectDefinition("bed", new(5, 0), new(4, 1), 2, 3)
    ]);

    private static RoomDefinition[] Rooms => [Kitchen, NextDoor];

    private static string[] Blank(int height, int width, char fill) =>
        Enumerable.Repeat(new string(fill, width), height).ToArray();

    private static string[] Put(string[] rows, int x, int y, char value)
    {
        var copy = (string[])rows.Clone();
        var chars = copy[y].ToCharArray();
        chars[x] = value;
        copy[y] = new string(chars);
        return copy;
    }

    private static TownLayout ValidTown()
    {
        var ground = Blank(Height, Width, 'G');
        for (var y = 16; y < Height; y++) ground[y] = new string('W', Width);
        ground = Put(ground, 6, 12, 'P');
        ground = Put(ground, 22, 14, 'S');
        ground = Put(ground, 0, 0, 'R');
        ground = Put(ground, 29, 0, 'D');

        var props = Blank(Height, Width, '.');
        props = Put(props, 0, 12, 'T');
        props = Put(props, 14, 4, 'F');
        props = Put(props, 12, 12, 'B');
        props = Put(props, 20, 12, 'L');

        return new TownLayout(
            ground,
            props,
            new GridPosition(6, 12),
            new GridPosition(22, 14),
            [new CottageSite("engawa_cottage_kitchen", new(2, 2)), new CottageSite("next_door", new(18, 2))]);
    }

    private static WorldContentDocument Document(TownLayout? town) => new(1, Rooms, null, town);

    [Fact]
    public void ValidTownPassesWithAndWithoutRooms()
    {
        var town = ValidTown();

        Assert.Empty(town.Validate());
        Assert.Empty(town.Validate(Rooms));
        Assert.Empty(Document(town).Validate());
    }

    [Fact]
    public void MinimalOneByOneLayoutIsValid()
    {
        var town = new TownLayout(["G"], ["."], new(0, 0), new(0, 0), []);

        Assert.Empty(town.Validate());
    }

    [Fact]
    public void JsonRoundTripKeepsTownAndReadTownAcceptsCamelCase()
    {
        var document = Document(ValidTown());
        var json = WorldContentJson.Write(document);

        Assert.Contains("\"town\"", json);
        Assert.Contains("\"ground\"", json);
        Assert.Contains("\"roomId\": \"engawa_cottage_kitchen\"", json);

        var read = WorldContentJson.Read(json);
        Assert.NotNull(read.Town);
        Assert.Equal(Width, read.Town!.Ground[0].Length);
        Assert.Equal(Height, read.Town.Props.Length);
        Assert.Equal(new GridPosition(6, 12), read.Town.Spawn);
        Assert.Equal(new GridPosition(22, 14), read.Town.Beach);
        Assert.Equal("next_door", read.Town.Cottages[1].RoomId);
        Assert.Equal(new GridPosition(18, 2), read.Town.Cottages[1].Origin);

        var standalone = WorldContentJson.ReadTown("""
            {
              "ground": ["GPS", "WRD"],
              "props": ["...", "BTL"],
              "spawn": { "x": 0, "y": 0 },
              "beach": { "x": 2, "y": 0 },
              "cottages": []
            }
            """);
        Assert.Equal(["GPS", "WRD"], standalone.Ground);
        Assert.Equal('B', standalone.Props[1][0]);
        Assert.Equal(new GridPosition(2, 0), standalone.Beach);
        Assert.Empty(standalone.Cottages);
    }

    [Fact]
    public void InvalidGridsProduceUsefulMessages()
    {
        Assert.Contains(new TownLayout(null!, [], default, default, []).Validate(),
            error => error.Contains("missing its ground grid", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(new TownLayout([], [], default, default, []).Validate(),
            error => error.Contains("no rows", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(new TownLayout([""], ["."], default, default, []).Validate(),
            error => error.Contains("rows are empty", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(new TownLayout(["GGG", "GG"], Blank(2, 3, '.'), default, default, []).Validate(),
            error => error.Contains("row 2 is 2 tiles wide", StringComparison.OrdinalIgnoreCase) &&
                error.Contains("same number of tiles", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(new TownLayout([null!, "G"], ["."], default, default, []).Validate(),
            error => error.Contains("row 1 is missing", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(new TownLayout(["GX"], ["."], default, default, []).Validate(),
            error => error.Contains("row 1, column 2", StringComparison.OrdinalIgnoreCase) &&
                error.Contains("'X'", StringComparison.Ordinal));
        Assert.Contains(new TownLayout(["G"], ["Q"], default, default, []).Validate(),
            error => error.Contains("props row 1, column 1", StringComparison.OrdinalIgnoreCase) &&
                error.Contains("'Q'", StringComparison.Ordinal));
        Assert.Contains(new TownLayout(["G"], null!, default, default, []).Validate(),
            error => error.Contains("missing its props grid", StringComparison.OrdinalIgnoreCase));

        var mismatched = ValidTown() with { Props = Blank(Height - 1, Width, '.') };
        Assert.Contains(mismatched.Validate(),
            error => error.Contains("props grid is 30x19", StringComparison.OrdinalIgnoreCase) &&
                error.Contains("ground grid is 30x20", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DimensionsAreLimitedToBetweenOneAnd512()
    {
        var tooTall = new TownLayout(Blank(513, 1, 'G'), Blank(513, 1, '.'), new(0, 0), new(0, 0), []);
        Assert.Contains(tooTall.Validate(), error => error.Contains("513 rows tall", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("between 1 and 512", StringComparison.OrdinalIgnoreCase));

        var tooWide = new TownLayout([new string('G', 513)], [new string('.', 513)], new(0, 0), new(0, 0), []);
        Assert.Contains(tooWide.Validate(), error => error.Contains("513 tiles wide", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("between 1 and 512", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CottageReferencesAndRoomShapesAreValidated()
    {
        var town = ValidTown();

        var duplicate = town with { Cottages = [new("engawa_cottage_kitchen", new(2, 2)), new("engawa_cottage_kitchen", new(18, 2))] };
        Assert.Contains(duplicate.Validate(), error => error.Contains("listed more than once", StringComparison.OrdinalIgnoreCase));

        var unknown = town with { Cottages = [new("missing_room", new(2, 2)), new("next_door", new(18, 2))] };
        Assert.Empty(unknown.Validate());
        Assert.Contains(unknown.Validate(Rooms), error => error.Contains("references room 'missing_room'", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("not in rooms.json", StringComparison.OrdinalIgnoreCase));

        var blank = town with { Cottages = [new(" ", new(2, 2)), new("next_door", new(18, 2))] };
        Assert.Contains(blank.Validate(), error => error.Contains("has no room id", StringComparison.OrdinalIgnoreCase));

        var withNull = town with { Cottages = [null!, new("next_door", new(18, 2))] };
        Assert.Contains(withNull.Validate(), error => error.Contains("null cottage at index 0", StringComparison.OrdinalIgnoreCase));

        var tinyRoom = new RoomDefinition("tiny", 3, 4, []);
        var tiny = town with { Cottages = [new("tiny", new(2, 2)), new("next_door", new(18, 2))] };
        Assert.Contains(tiny.Validate([.. Rooms, tinyRoom]), error => error.Contains("uses room 'tiny'", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("3x4", StringComparison.Ordinal) && error.Contains("outer 5x6", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FurnitureJustInsideTheDoorIsRejected()
    {
        var blockedRoom = new RoomDefinition("blocked_door", 8, 6, [
            new InteractiveObjectDefinition("table", new(3, 5), new(2, 5))
        ]);
        var town = ValidTown() with { Cottages = [new("blocked_door", new(2, 2)), new("next_door", new(18, 2))] };

        Assert.Empty(town.Validate());
        var errors = town.Validate([blockedRoom, NextDoor]);
        Assert.Contains(errors, error => error.Contains("front door of cottage 'blocked_door'", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("'table'", StringComparison.Ordinal) && error.Contains("local 3, 5", StringComparison.Ordinal));
    }

    [Fact]
    public void CottageBoundsOverlapWaterAndEntriesAreValidated()
    {
        var town = ValidTown();

        var outside = town with { Cottages = [new("engawa_cottage_kitchen", new(25, 2)), new("next_door", new(18, 2))] };
        Assert.Contains(outside.Validate(Rooms), error => error.Contains("does not fit", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("10x8", StringComparison.OrdinalIgnoreCase));

        var negative = town with { Cottages = [new("engawa_cottage_kitchen", new(-1, 2)), new("next_door", new(18, 2))] };
        Assert.Contains(negative.Validate(Rooms), error => error.Contains("does not fit", StringComparison.OrdinalIgnoreCase));

        var overlap = town with { Cottages = [new("engawa_cottage_kitchen", new(2, 2)), new("next_door", new(8, 6))] };
        Assert.Contains(overlap.Validate(Rooms), error => error.Contains("overlap", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("engawa_cottage_kitchen", StringComparison.Ordinal) && error.Contains("next_door", StringComparison.Ordinal));

        var flooded = town with { Ground = Put(town.Ground, 4, 5, 'W') };
        Assert.Contains(flooded.Validate(Rooms), error => error.Contains("built over water at (4, 5)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("engawa_cottage_kitchen", StringComparison.Ordinal));

        var treeInside = town with { Props = Put(town.Props, 3, 3, 'T') };
        Assert.Contains(treeInside.Validate(Rooms), error => error.Contains("overlaps a tree ('T')", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("(3, 3)", StringComparison.Ordinal) && error.Contains("engawa_cottage_kitchen", StringComparison.Ordinal));

        var fenceInside = town with { Props = Put(town.Props, 20, 8, 'F') };
        Assert.Contains(fenceInside.Validate(Rooms), error => error.Contains("overlaps a fence ('F')", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("next_door", StringComparison.Ordinal));

        var waterAtDoor = town with { Ground = Put(town.Ground, 6, 10, 'W') };
        Assert.Contains(waterAtDoor.Validate(Rooms), error => error.Contains("front door of cottage 'engawa_cottage_kitchen' at (6, 10)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("water ('W')", StringComparison.OrdinalIgnoreCase));

        var treeAtDoor = town with { Props = Put(town.Props, 22, 10, 'T') };
        Assert.Contains(treeAtDoor.Validate(Rooms), error => error.Contains("front door of cottage 'next_door' at (22, 10)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("tree ('T')", StringComparison.OrdinalIgnoreCase));

        var fenceAtDoor = town with { Props = Put(town.Props, 22, 10, 'F') };
        Assert.Contains(fenceAtDoor.Validate(Rooms), error => error.Contains("front door of cottage 'next_door'", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("fence ('F')", StringComparison.OrdinalIgnoreCase));

        var coveredDoor = town with { Cottages = [new("engawa_cottage_kitchen", new(2, 2)), new("next_door", new(2, 10))] };
        Assert.Contains(coveredDoor.Validate(Rooms), error => error.Contains("front door of cottage 'engawa_cottage_kitchen' at (6, 10)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("footprint of cottage 'next_door'", StringComparison.OrdinalIgnoreCase));

        var noDoorstepRow = new TownLayout(Blank(Height, Width, 'G'), Blank(Height, Width, '.'), new(6, 12), new(22, 14),
            [new("engawa_cottage_kitchen", new(2, 2)), new("next_door", new(18, 12))]);
        Assert.Contains(noDoorstepRow.Validate(Rooms), error => error.Contains("front door of cottage 'next_door' at (22, 20)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("outside the map", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CosmeticPropsAreAllowedInsideCottagesAndOutsideWalkableLand()
    {
        var town = ValidTown();
        town = town with { Props = Put(town.Props, 4, 4, 'B') };
        town = town with { Props = Put(town.Props, 5, 5, 'L') };
        town = town with { Props = Put(town.Props, 10, 18, 'B') };
        town = town with { Props = Put(town.Props, 12, 18, 'L') };

        Assert.Empty(town.Validate(Rooms));
    }

    [Fact]
    public void SpawnAndBeachMustBeUsableAndConnected()
    {
        var town = ValidTown();

        var spawnWater = town with { Ground = Put(town.Ground, 6, 12, 'W') };
        Assert.Contains(spawnWater.Validate(), error => error.Contains("Spawn at (6, 12)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("water ('W')", StringComparison.OrdinalIgnoreCase));

        var spawnTree = town with { Props = Put(town.Props, 6, 12, 'T') };
        Assert.Contains(spawnTree.Validate(), error => error.Contains("Spawn at (6, 12)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("tree ('T')", StringComparison.OrdinalIgnoreCase));

        var spawnFence = town with { Props = Put(town.Props, 6, 12, 'F') };
        Assert.Contains(spawnFence.Validate(), error => error.Contains("Spawn at (6, 12)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("fence ('F')", StringComparison.OrdinalIgnoreCase));

        var spawnInCottage = town with { Spawn = new GridPosition(4, 4) };
        Assert.Contains(spawnInCottage.Validate(Rooms), error => error.Contains("Spawn at (4, 4)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("footprint of cottage 'engawa_cottage_kitchen'", StringComparison.OrdinalIgnoreCase));

        var beachWater = town with { Ground = Put(town.Ground, 22, 14, 'W') };
        Assert.Contains(beachWater.Validate(), error => error.Contains("Beach at (22, 14)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("water ('W')", StringComparison.OrdinalIgnoreCase));

        var beachOutside = town with { Beach = new GridPosition(99, 14) };
        Assert.Contains(beachOutside.Validate(), error => error.Contains("Beach at (99, 14)", StringComparison.OrdinalIgnoreCase) &&
            error.Contains("outside the 30x20 map", StringComparison.OrdinalIgnoreCase));

        var ground = town.Ground;
        for (var y = 0; y < 16; y++) ground = Put(ground, 16, y, 'W');
        var split = town with { Ground = ground };
        var splitErrors = split.Validate(Rooms);
        Assert.Contains(splitErrors, error => error.Contains("beach at (22, 14) cannot be reached on foot", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(splitErrors, error => error.Contains("front door of cottage 'next_door' at (22, 10) cannot be reached on foot", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(splitErrors, error => error.Contains("cottage 'engawa_cottage_kitchen'", StringComparison.OrdinalIgnoreCase));

        var fenced = town;
        fenced = fenced with { Props = Put(fenced.Props, 21, 10, 'F') };
        fenced = fenced with { Props = Put(fenced.Props, 23, 10, 'F') };
        fenced = fenced with { Props = Put(fenced.Props, 22, 11, 'F') };
        Assert.Contains(fenced.Validate(Rooms), error => error.Contains("front door of cottage 'next_door' at (22, 10) cannot be reached on foot", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CoastalMapUsesLayoutForTerrainCollisionHousesAndTrees()
    {
        var valid = ValidTown();
        var town = valid with { Props = Put(valid.Props, 29, 12, 'T') };
        var map = new CoastalMap(Document(town));

        Assert.Equal(Width, map.Width);
        Assert.Equal(Height, map.Height);
        Assert.Equal(town.Spawn, map.Spawn);
        Assert.Equal(town.Beach, map.Beach);
        Assert.Same(town, map.Layout);
        Assert.Equal(2, map.Houses.Count);
        Assert.Equal(new GridPosition(2, 2), map.Houses[0].Origin);
        Assert.Equal("engawa_cottage_kitchen", map.Houses[0].Room.Id);
        Assert.Equal(new GridPosition(18, 2), map.Houses[1].Origin);
        Assert.Equal("next_door", map.Houses[1].Room.Id);
        Assert.Equal(new GridPosition(0, 12), map.Trees[0]);
        Assert.Contains(new GridPosition(29, 12), map.Trees);

        Assert.True(map.CanEnter(new(6, 12)));  // spawn on path
        Assert.True(map.CanEnter(new(22, 14))); // beach on sand
        Assert.True(map.CanEnter(new(0, 0)));   // road
        Assert.True(map.CanEnter(new(29, 0)));  // decking
        Assert.True(map.CanEnter(new(12, 12))); // hydrangea bush
        Assert.True(map.CanEnter(new(20, 12))); // grass tuft
        Assert.False(map.CanEnter(new(14, 4))); // fence
        Assert.False(map.CanEnter(new(0, 12))); // tree
        Assert.False(map.CanEnter(new(29, 12))); // second tree
        Assert.False(map.CanEnter(new(0, 18))); // water
        Assert.False(map.CanEnter(new(-1, 0)));
        Assert.False(map.CanEnter(new(Width, 0)));
        Assert.False(map.CanEnter(new(0, Height)));

        var house = map.Houses[0];
        Assert.False(map.CanEnter(new(house.Origin.X, house.Origin.Y)));
        Assert.False(map.CanEnter(new(house.Origin.X + 1, house.Origin.Y)));
        Assert.True(map.CanEnter(house.Door));
        Assert.True(map.CanEnter(house.World(new(3, 5))));
        Assert.False(map.CanEnter(house.World(new(0, 0))));
        Assert.False(map.CanEnter(house.World(new(1, 0))));
        Assert.True(map.CanEnter(house.World(new(3, 0))));

        Assert.NotNull(GridPath.Find(map.Spawn, map.Beach, map.CanEnter));
        Assert.NotNull(GridPath.Find(map.Spawn, new GridPosition(house.Origin.X + 4, house.Origin.Y + 8), map.CanEnter));
    }

    [Fact]
    public void RoomsOnlyContentStillLoadsButCoastalMapNeedsATown()
    {
        var roomsOnly = new WorldContentDocument(1, Rooms);
        Assert.Null(roomsOnly.Town);
        Assert.Empty(roomsOnly.Validate());

        var json = WorldContentJson.Write(roomsOnly);
        Assert.DoesNotContain("\"town\"", json);
        Assert.Null(WorldContentJson.Read(json).Town);

        var error = Assert.Throws<InvalidDataException>(() => new CoastalMap(roomsOnly));
        Assert.Contains("town", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("town.json", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InvalidTownJsonIsRejectedWithUsefulMessages()
    {
        var empty = Assert.Throws<InvalidDataException>(() => WorldContentJson.ReadTown("{}"));
        Assert.Contains("ground", empty.Message, StringComparison.OrdinalIgnoreCase);

        var badCharacter = Assert.Throws<InvalidDataException>(() => WorldContentJson.ReadTown("""
            { "ground": ["GX"], "props": ["."], "spawn": {"x":0,"y":0}, "beach": {"x":0,"y":0}, "cottages": [] }
            """));
        Assert.Contains("unknown character 'X'", badCharacter.Message, StringComparison.Ordinal);

        Assert.ThrowsAny<JsonException>(() => WorldContentJson.ReadTown("not json"));

        var town = ValidTown() with { Cottages = [new("missing_room", new(2, 2)), new("next_door", new(18, 2))] };
        Assert.Empty(town.Validate());
        var crossError = Assert.Throws<InvalidDataException>(() => WorldContentJson.Write(Document(town)));
        Assert.Contains("not in rooms.json", crossError.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("missing_room", crossError.Message, StringComparison.Ordinal);
    }
}
