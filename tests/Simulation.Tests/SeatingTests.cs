using System.Text.Json.Nodes;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class SeatingTests
{
    private const string Kitchen = "engawa_cottage_kitchen";
    private const string NextDoor = "next_door";
    private const int Minute = SimulationClock.DefaultTicksPerGameMinute;

    private static readonly WorldContentDocument Generated = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    private static WorldContentDocument WithoutSeats(WorldContentDocument source) => source with
    {
        Rooms = source.Rooms.Select(room => room is null ? null : room with
        {
            Objects = room.Objects.Where(o => o is null || (o.Template != "chair" && o.Template != "bench")).ToArray()
        }).ToArray()
    };

    private static bool Blocked(RoomDefinition room, int x, int y) =>
        room.Objects.OfType<InteractiveObjectDefinition>().Any(o =>
            x >= o.Position.X && x < o.Position.X + o.Width &&
            y >= o.Position.Y && y < o.Position.Y + o.Height);

    private static bool FloorConnected(RoomDefinition room, int doorX)
    {
        var door = new GridPosition(doorX, room.Height - 1);
        if (Blocked(room, door.X, door.Y)) return false;
        var seen = new HashSet<GridPosition> { door };
        var queue = new Queue<GridPosition>();
        queue.Enqueue(door);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var next = new GridPosition(at.X + dx, at.Y + dy);
                if (next.X < 0 || next.X >= room.Width || next.Y < 0 || next.Y >= room.Height) continue;
                if (Blocked(room, next.X, next.Y) || !seen.Add(next)) continue;
                queue.Enqueue(next);
            }
        }
        for (var y = 0; y < room.Height; y++)
        for (var x = 0; x < room.Width; x++)
            if (!Blocked(room, x, y) && !seen.Contains(new GridPosition(x, y))) return false;
        return true;
    }

    private static WorldContentDocument WithSeats(WorldContentDocument source, params (string RoomId, string Template)[] requests)
    {
        var stripped = WithoutSeats(source);
        var rooms = stripped.Rooms.Select(r => r is null ? null : r with { Objects = r.Objects.ToArray() }).ToList();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var room in rooms)
        {
            if (room is null) continue;
            foreach (var item in room.Objects.OfType<InteractiveObjectDefinition>()) ids.Add(item.Id);
        }
        var index = 0;
        foreach (var request in requests)
        {
            var roomIndex = rooms.FindIndex(r => r?.Id == request.RoomId);
            if (roomIndex < 0) throw new InvalidOperationException($"Unknown room {request.RoomId}.");
            var room = rooms[roomIndex]!;
            var width = request.Template == "bench" ? 2 : 1;
            var id = $"{request.Template}_{index++}";
            while (!ids.Add(id)) id = $"{request.Template}_{index++}";
            InteractiveObjectDefinition? placed = null;
            for (var y = 0; y < room.Height && placed is null; y++)
            for (var x = 0; x + width <= room.Width && placed is null; x++)
            {
                if (room.Objects.OfType<InteractiveObjectDefinition>().Any(o =>
                    x < o.Position.X + o.Width && x + width > o.Position.X &&
                    y < o.Position.Y + o.Height && y + 1 > o.Position.Y)) continue;
                for (var ax = x; ax < x + width && placed is null; ax++)
                foreach (var (dx, dy) in new[] { (0, 1), (1, 0), (-1, 0), (0, -1) })
                {
                    var marker = new GridPosition(ax + dx, y + dy);
                    if (marker.X < 0 || marker.X >= room.Width || marker.Y < 0 || marker.Y >= room.Height) continue;
                    if (marker.X >= x && marker.X < x + width && marker.Y == y) continue;
                    if (Blocked(room, marker.X, marker.Y)) continue;
                    if (room.Objects.OfType<InteractiveObjectDefinition>().Any(o => o.InteractionPoint == marker)) continue;
                    var candidate = new InteractiveObjectDefinition(id, new GridPosition(x, y), marker, width, 1);
                    var updated = room with { Objects = [.. room.Objects, candidate] };
                    if (updated.Validate().Count > 0) continue;
                    var site = source.Town!.Cottages.Single(c => c.RoomId == room.Id);
                    if (!FloorConnected(updated, site.EffectiveEntranceX - 1)) continue;
                    placed = candidate;
                    break;
                }
            }
            if (placed is null) throw new InvalidOperationException($"No free seat square in {request.RoomId}.");
            rooms[roomIndex] = room with { Objects = [.. room.Objects, placed] };
        }
        return stripped with { Rooms = rooms.ToArray() };
    }

    private static (GridPosition Interaction, GridPosition Anchor, InteractiveObjectDefinition Furniture) SeatIn(
        WorldContentDocument content, string roomId, string template)
    {
        var house = new CoastalMap(content).Houses.Single(h => h.Room.Id == roomId);
        var furniture = house.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Template == template);
        var point = furniture.InteractionPoint;
        var anchor = house.World(new GridPosition(
            Math.Clamp(point.X, furniture.Position.X, furniture.Position.X + furniture.Width - 1),
            Math.Clamp(point.Y, furniture.Position.Y, furniture.Position.Y + furniture.Height - 1)));
        return (house.World(point), anchor, furniture);
    }

    private static void MovePlayerTo(Household h, GridPosition tile) =>
        h.Player.Body.Restore(new WalkerSnapshot(h.Player.Body.Speed, tile.X + .5, tile.Y + .5, default, default, 0));

    private static JsonObject Root(Household h) => JsonNode.Parse(h.SaveJson())!.AsObject();

    private static JsonObject ResidentNode(JsonObject root, string id) =>
        root["Residents"]!.AsArray().Single(n => n!["Id"]!.GetValue<string>() == id)!.AsObject();

    private static void SetWalker(JsonObject body, GridPosition tile)
    {
        body["X"] = tile.X + .5;
        body["Y"] = tile.Y + .5;
        body["FacingDirection"] = new JsonObject { ["X"] = 0, ["Y"] = 0 };
        body["LastDirection"] = new JsonObject { ["X"] = 0, ["Y"] = 0 };
        body["DistanceTravelled"] = 0;
    }

    private static void SetBody(JsonObject resident, GridPosition tile) =>
        SetWalker(resident["Body"]!.AsObject(), tile);

    private static void SetNeeds(JsonObject resident, double hunger, double thirst, double tired = 0)
    {
        var needs = resident["Needs"]!.AsObject();
        needs["Hunger"] = (long)Math.Round(hunger * 250, MidpointRounding.AwayFromZero);
        needs["Thirst"] = (long)Math.Round(thirst * 250, MidpointRounding.AwayFromZero);
        needs["Tired"] = (long)Math.Round(tired * 500, MidpointRounding.AwayFromZero);
        needs["Bored"] = 0;
        needs["Lonely"] = 0;
    }

    private static void PlaceAtSeatForSettle(JsonObject resident, GridPosition seatTile)
    {
        SetBody(resident, seatTile);
        resident["Route"] = new JsonArray();
        resident["YieldAt"] = null;
        resident["Detours"] = 0;
        resident["Action"] = 10; // Task.Settle
        resident["Destination"] = null;
        resident["NextAction"] = 0;
        resident["Candidate"] = null;
        resident["Water"] = false;
        resident["Opened"] = false;
        resident["Sleeping"] = false;
        resident["Seat"] = null;
        resident["SeatAttempts"] = 0;
        SetNeeds(resident, 10, 10);
    }

    private static Household HouseholdWithResidentsAtSeat(WorldContentDocument content, GridPosition seatTile, params string[] ids)
    {
        var seed = new Household(content);
        var root = Root(seed);
        foreach (var id in ids) PlaceAtSeatForSettle(ResidentNode(root, id), seatTile);
        return Household.Load(content, root.ToJsonString());
    }

    [Fact]
    public void PlayerSitsOnChairReducesBoredomKeepsWalkerAtPortAndCancelsOnMovement()
    {
        var content = WithSeats(Generated, (Kitchen, "chair"));
        var (port, anchor, furniture) = SeatIn(content, Kitchen, "chair");
        Assert.Equal((1, 1), (furniture.Width, furniture.Height));
        var h = new Household(content);
        MovePlayerTo(h, port);
        h.AdvanceTicks(100);
        Assert.True(h.AtSeat());
        Assert.False(h.PlayerSitting);
        Assert.Null(h.PlayerSeatPlace);
        var before = h.SaveJson();
        var body = h.Player.Body.Capture();
        var boredom = h.Player.Needs.Boredom;

        h.ToggleActivity();
        Assert.True(h.PlayerSitting);
        Assert.True(h.AtSeat());
        Assert.Equal(anchor, h.PlayerSeatPlace);
        Assert.Equal(body, h.Player.Body.Capture());
        Assert.False(h.Reading);

        h.AdvanceTicks(100);
        Assert.True(h.PlayerSitting);
        Assert.Equal(body, h.Player.Body.Capture());
        Assert.True(h.Player.Needs.Boredom < boredom);

        var saved = h.SaveJson();
        var restored = Household.Load(content, saved);
        Assert.Equal(saved, restored.SaveJson());
        Assert.True(restored.PlayerSitting);
        Assert.Equal(anchor, restored.PlayerSeatPlace);
        restored.AdvanceTicks(Minute);
        h.AdvanceTicks(Minute);
        Assert.Equal(h.SaveJson(), restored.SaveJson());

        // Normal movement cancels sitting and frees the seat for the next use.
        var step = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }
            .Select(d => new GridPosition(port.X + d.Item1, port.Y + d.Item2))
            .First(p => h.Map.CanEnter(p));
        var dx = step.X - port.X;
        var dy = step.Y - port.Y;
        h.Player.Body.Advance(0.3, dx, dy);
        h.AdvanceTicks(1);
        Assert.False(h.PlayerSitting);
        Assert.Null(h.PlayerSeatPlace);
        Assert.False(h.AtSeat());

        MovePlayerTo(h, port);
        h.ToggleActivity();
        Assert.True(h.PlayerSitting);
        Assert.Equal(anchor, h.PlayerSeatPlace);
        h.ToggleActivity();
        Assert.False(h.PlayerSitting);
        Assert.Null(h.PlayerSeatPlace);
        Assert.NotEqual(before, h.SaveJson());
        h.ToggleActivity();
        Assert.True(h.PlayerSitting);
        Assert.True(h.Reading || !h.HasBook);
    }

    [Fact]
    public void PlayerReadsBookWhileSeatedAndStopActivityReleasesTheSeat()
    {
        var content = WithSeats(Generated, (Kitchen, "chair"));
        var (port, anchor, _) = SeatIn(content, Kitchen, "chair");
        var h = new Household(content);
        var table = h.World.Stations.Single(s => s.Definition is { RoomId: NextDoor, ObjectId: "table" });
        MovePlayerTo(h, table.House.World(table.Furniture.InteractionPoint));
        Assert.True(h.World.Execute(h.Player, new(Verb.Take, Hand.Right, "tide_book", table)).Success);
        MovePlayerTo(h, port);
        Assert.True(h.AtSeat());
        h.ToggleActivity();
        Assert.True(h.PlayerSitting && h.Reading);
        Assert.Equal(anchor, h.PlayerSeatPlace);
        h.AdvanceTicks(3 * Minute);
        Assert.Equal(3 * Minute, h.ReadTicks);
        Assert.True(h.PlayerSitting && h.Reading);
        var saved = h.SaveJson();
        var restored = Household.Load(content, saved);
        Assert.Equal(saved, restored.SaveJson());
        Assert.True(restored.PlayerSitting && restored.Reading);
        Assert.Equal(anchor, restored.PlayerSeatPlace);
        Assert.Equal(3 * Minute, restored.ReadTicks);

        h.ToggleActivity();
        Assert.False(h.PlayerSitting || h.Reading);
        Assert.Null(h.PlayerSeatPlace);
        Assert.True(Household.Load(content, saved).PlayerSitting);

        MovePlayerTo(h, h.Map.Spawn);
        MovePlayerTo(h, port);
        Assert.True(h.AtSeat());
        h.ToggleActivity();
        Assert.True(h.PlayerSitting && h.Reading);
        MovePlayerTo(h, h.Map.Spawn);
        h.AdvanceTicks(1);
        Assert.False(h.PlayerSitting);
        Assert.Null(h.PlayerSeatPlace);
    }

    [Fact]
    public void BenchOffersOneSeatAnchoredToTheCellMatchingItsInteractionPoint()
    {
        var content = WithSeats(Generated, (NextDoor, "bench"));
        var (nextDoorPort, nextDoorAnchor, nextDoorFurniture) = SeatIn(content, NextDoor, "bench");
        Assert.Equal((2, 1), (nextDoorFurniture.Width, nextDoorFurniture.Height));
        var point = nextDoorFurniture.InteractionPoint;
        Assert.Equal(1, Math.Abs(point.X - Math.Clamp(point.X, nextDoorFurniture.Position.X, nextDoorFurniture.Position.X + 1)) +
            Math.Abs(point.Y - Math.Clamp(point.Y, nextDoorFurniture.Position.Y, nextDoorFurniture.Position.Y)));
        var h = HouseholdWithResidentsAtSeat(content, nextDoorPort, "neighbour");
        h.AdvanceTicks(1);
        Assert.Equal(nextDoorAnchor, h.Aki.SeatPlace);
        Assert.Equal(nextDoorPort, h.Aki.Actor.Body.Tile);
        Assert.Null(h.Mio.SeatPlace);

        MovePlayerTo(h, nextDoorPort);
        Assert.False(h.AtSeat());
        h.ToggleActivity();
        Assert.False(h.PlayerSitting);
        Assert.Null(h.PlayerSeatPlace);
        Assert.Equal(nextDoorAnchor, h.Aki.SeatPlace);
        var saved = h.SaveJson();
        Assert.Equal(saved, Household.Load(content, saved).SaveJson());
    }

    [Fact]
    public void ResidentsChooseOnlyTheirOwnHomeSeatsAndNeverDoubleOccupyOneSeat()
    {
        // A seat outside Aki and Mio's home is never discovered by a remote map search.
        var otherHomeOnly = WithSeats(Generated, (Kitchen, "chair"), (NextDoor, "chair"));
        var (nextDoorPort, nextDoorAnchor, _) = SeatIn(otherHomeOnly, NextDoor, "chair");
        var (kitchenPort, _, _) = SeatIn(otherHomeOnly, Kitchen, "chair");
        var h = HouseholdWithResidentsAtSeat(otherHomeOnly, nextDoorPort, "neighbour", "mio");
        h.AdvanceTicks(1);
        Assert.Equal(nextDoorAnchor, h.Aki.SeatPlace);
        Assert.Null(h.Mio.SeatPlace);
        Assert.Equal(nextDoorPort, h.Aki.Actor.Body.Tile);
        Assert.NotEqual(kitchenPort, h.Aki.Actor.Body.Tile);
        Assert.Single(h.Residents, r => r.SeatPlace is not null);
        Assert.False(h.PlayerSitting);

        // Two residents arriving for the same home seat contend locally; one wins.
        var contention = HouseholdWithResidentsAtSeat(otherHomeOnly, nextDoorPort, "neighbour", "mio");
        contention.AdvanceTicks(1);
        var seated = contention.Residents.Where(r => r.SeatPlace is not null).ToArray();
        Assert.Single(seated);
        Assert.Equal(nextDoorAnchor, seated[0].SeatPlace);
        Assert.All(contention.Residents, r => Assert.True(r.SeatPlace is null || r.Actor.Body.Tile == nextDoorPort));
        var saved = contention.SaveJson();
        var reload = Household.Load(otherHomeOnly, saved);
        Assert.Equal(saved, reload.SaveJson());
        Assert.Single(reload.Residents, r => r.SeatPlace is not null);
    }

    [Fact]
    public void ResidentRoutineUsesHomeSeatReleasesForInterruptionAndSleepAndResumes()
    {
        var content = WithSeats(Generated, (NextDoor, "chair"));
        var (port, anchor, _) = SeatIn(content, NextDoor, "chair");

        // A resident in another home ignores next_door's chair entirely.
        var hanaOnlyOtherHome = WithSeats(Generated, (NextDoor, "chair"));
        var neighbors = new Household(hanaOnlyOtherHome);
        for (var i = 0; i < 4 * 60 * Minute; i++)
        {
            neighbors.AdvanceTicks(1);
            Assert.Null(neighbors.Hana!.SeatPlace);
            Assert.Null(neighbors.Sachi!.SeatPlace);
        }

        // Natural routine: at least one of Aki and Mio sits on the home chair,
        // stays physically at the port while seated, then releases it.
        var routine = new Household(content);
        var sawSeated = false;
        var sawReleased = false;
        var wasSeated = false;
        for (var i = 0; i < 8 * 60 * Minute; i++)
        {
            routine.AdvanceTicks(1);
            foreach (var resident in routine.Residents)
            {
                if (resident.SeatPlace is { } place)
                {
                    Assert.Equal(anchor, place);
                    Assert.Equal(port, resident.Actor.Body.Tile);
                    Assert.False(resident.Sleeping);
                    sawSeated = true;
                }
                if (resident.Sleeping) Assert.Null(resident.SeatPlace);
            }
            var seatedNow = routine.Residents.Any(r => r.SeatPlace is not null);
            if (wasSeated && !seatedNow) sawReleased = true;
            wasSeated = seatedNow;
        }
        Assert.True(sawSeated, "A resident should relax on the home chair.");
        Assert.True(sawReleased, "The chair should be released when the visit ends or is interrupted.");
        Assert.True(routine.SaveJson().Length > 0);

        // Hunger interrupts a seated resident and frees the seat.
        var hungry = HouseholdWithResidentsAtSeat(content, port, "neighbour");
        hungry.AdvanceTicks(1);
        Assert.Equal(anchor, hungry.Aki.SeatPlace);
        var root = Root(hungry);
        var aki = ResidentNode(root, "neighbour");
        SetNeeds(aki, 95, 10);
        var interrupted = Household.Load(content, root.ToJsonString());
        Assert.Equal(anchor, interrupted.Aki.SeatPlace);
        interrupted.AdvanceTicks(1);
        Assert.Null(interrupted.Aki.SeatPlace);
        for (var i = 0; i < 5 * Minute && interrupted.Aki.Actor.Body.Tile == port; i++) interrupted.AdvanceTicks(1);
        Assert.NotEqual(port, interrupted.Aki.Actor.Body.Tile);

        // Sleep interrupts sitting, releases the chair, and the resident sleeps at home.
        var sleepy = HouseholdWithResidentsAtSeat(content, port, "neighbour");
        sleepy.AdvanceTicks(1);
        Assert.Equal(anchor, sleepy.Aki.SeatPlace);
        root = Root(sleepy);
        aki = ResidentNode(root, "neighbour");
        SetNeeds(aki, 10, 10, tired: 99);
        var bedtime = Household.Load(content, root.ToJsonString());
        Assert.Equal(anchor, bedtime.Aki.SeatPlace);
        bedtime.AdvanceTicks(1);
        Assert.Null(bedtime.Aki.SeatPlace);
        for (var i = 0; i < 20 * Minute && !bedtime.Aki.Sleeping; i++) bedtime.AdvanceTicks(1);
        Assert.True(bedtime.Aki.Sleeping);
        Assert.Null(bedtime.Aki.SeatPlace);
        Assert.NotNull(bedtime.Aki.SleepingPlace);
        Assert.NotEqual(anchor, bedtime.Aki.SleepingPlace);
        var saved = bedtime.SaveJson();
        var reload = Household.Load(content, saved);
        Assert.Equal(saved, reload.SaveJson());
        bedtime.AdvanceTicks(2 * Minute);
        reload.AdvanceTicks(2 * Minute);
        Assert.Equal(bedtime.SaveJson(), reload.SaveJson());
    }

    [Fact]
    public void SeatingSavesValidateOccupancyAndOldSavesWithoutFieldsStillLoad()
    {
        var content = WithSeats(Generated, (Kitchen, "chair"), (NextDoor, "chair"));
        var (kitchenPort, kitchenAnchor, kitchenFurniture) = SeatIn(content, Kitchen, "chair");
        var (nextDoorPort, nextDoorAnchor, nextDoorFurniture) = SeatIn(content, NextDoor, "chair");

        var playerHouse = new Household(content);
        MovePlayerTo(playerHouse, kitchenPort);
        playerHouse.ToggleActivity();
        Assert.True(playerHouse.PlayerSitting);
        var playerSaved = playerHouse.SaveJson();
        var playerBefore = playerHouse.SaveJson();
        void RejectsPlayer(string json)
        {
            Assert.Throws<InvalidDataException>(() => Household.Load(content, json));
            Assert.Equal(playerBefore, playerHouse.SaveJson());
        }
        JsonObject PlayerRoot() => JsonNode.Parse(playerSaved)!.AsObject();

        var noSeat = PlayerRoot();
        noSeat["PlayerSeat"] = null;
        RejectsPlayer(noSeat.ToJsonString());

        var noSitting = PlayerRoot();
        noSitting["PlayerSitting"] = false;
        RejectsPlayer(noSitting.ToJsonString());

        var unknownSeat = PlayerRoot();
        unknownSeat["PlayerSeat"] = new JsonObject { ["RoomId"] = Kitchen, ["ObjectId"] = "table" };
        RejectsPlayer(unknownSeat.ToJsonString());

        var wrongRoom = PlayerRoot();
        wrongRoom["PlayerSeat"] = new JsonObject { ["RoomId"] = "missing_room", ["ObjectId"] = kitchenFurniture.Id };
        RejectsPlayer(wrongRoom.ToJsonString());

        var movedBody = PlayerRoot();
        SetWalker(movedBody["Player"]!.AsObject(), playerHouse.Map.Spawn);
        RejectsPlayer(movedBody.ToJsonString());

        var restingSeat = PlayerRoot();
        restingSeat["PlayerResting"] = true;
        RejectsPlayer(restingSeat.ToJsonString());

        var linkedSeat = PlayerRoot();
        linkedSeat["Hands"] = new JsonObject
        {
            ["Leader"] = "traveller", ["LeadingHand"] = 1, ["Follower"] = "mio", ["FollowingHand"] = 1
        };
        RejectsPlayer(linkedSeat.ToJsonString());

        var residentHouse = HouseholdWithResidentsAtSeat(content, nextDoorPort, "neighbour");
        residentHouse.AdvanceTicks(1);
        Assert.Equal(nextDoorAnchor, residentHouse.Aki.SeatPlace);
        var residentSaved = residentHouse.SaveJson();
        var residentBefore = residentHouse.SaveJson();
        void RejectsResident(string json)
        {
            Assert.Throws<InvalidDataException>(() => Household.Load(content, json));
            Assert.Equal(residentBefore, residentHouse.SaveJson());
        }
        JsonObject ResidentRoot() => JsonNode.Parse(residentSaved)!.AsObject();

        var duplicate = ResidentRoot();
        var mio = ResidentNode(duplicate, "mio");
        PlaceAtSeatForSettle(mio, nextDoorPort);
        mio["Seat"] = new JsonObject { ["RoomId"] = NextDoor, ["ObjectId"] = nextDoorFurniture.Id };
        RejectsResident(duplicate.ToJsonString());

        var missingObject = ResidentRoot();
        ResidentNode(missingObject, "neighbour")["Seat"] = new JsonObject { ["RoomId"] = NextDoor, ["ObjectId"] = "table" };
        RejectsResident(missingObject.ToJsonString());

        var foreignRoom = ResidentRoot();
        var foreignAki = ResidentNode(foreignRoom, "neighbour");
        SetBody(foreignAki, kitchenPort);
        foreignAki["Seat"] = new JsonObject { ["RoomId"] = Kitchen, ["ObjectId"] = kitchenFurniture.Id };
        RejectsResident(foreignRoom.ToJsonString());

        var wrongAction = ResidentRoot();
        ResidentNode(wrongAction, "neighbour")["Action"] = 0;
        RejectsResident(wrongAction.ToJsonString());

        var residentMoved = ResidentRoot();
        SetBody(ResidentNode(residentMoved, "neighbour"), NeighborOrThrow(residentHouse, nextDoorPort));
        RejectsResident(residentMoved.ToJsonString());

        var sleepingSeat = ResidentRoot();
        ResidentNode(sleepingSeat, "neighbour")["Sleeping"] = true;
        RejectsResident(sleepingSeat.ToJsonString());

        var linkedResident = ResidentRoot();
        linkedResident["Hands"] = new JsonObject
        {
            ["Leader"] = "neighbour", ["LeadingHand"] = 1, ["Follower"] = "mio", ["FollowingHand"] = 1
        };
        RejectsResident(linkedResident.ToJsonString());

        var badAttempts = ResidentRoot();
        ResidentNode(badAttempts, "neighbour")["SeatAttempts"] = -1;
        RejectsResident(badAttempts.ToJsonString());

        // A save written before seating fields existed still loads unchanged.
        var baseline = new Household(WithoutSeats(Generated));
        baseline.AdvanceTicks(30 * Minute);
        var modern = baseline.SaveJson();
        var legacy = JsonNode.Parse(modern)!.AsObject();
        legacy.Remove("PlayerSitting");
        legacy.Remove("PlayerSeat");
        foreach (var node in legacy["Residents"]!.AsArray())
        {
            node!.AsObject().Remove("Seat");
            node.AsObject().Remove("SeatAttempts");
        }
        var loadedLegacy = Household.Load(WithoutSeats(Generated), legacy.ToJsonString());
        Assert.Equal(modern, loadedLegacy.SaveJson());
        Assert.False(loadedLegacy.PlayerSitting);
    }

    private static GridPosition NeighborOrThrow(Household h, GridPosition port)
    {
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            var p = new GridPosition(port.X + dx, port.Y + dy);
            if (h.Map.CanEnter(p)) return p;
        }
        throw new InvalidOperationException("No free neighbour.");
    }

    [Fact]
    public void MapsWithoutSeatsKeepOldRoutinesAndNeverSit()
    {
        var baseline = WithoutSeats(Generated);
        var h = new Household(baseline);
        Assert.False(h.AtSeat());
        Assert.False(h.PlayerSitting);
        Assert.Null(h.PlayerSeatPlace);
        for (var i = 0; i < 2 * 1440 * Minute; i++)
        {
            h.AdvanceTicks(1);
            Assert.False(h.AtSeat());
            Assert.False(h.PlayerSitting);
            Assert.Null(h.PlayerSeatPlace);
            Assert.All(h.Residents, r => Assert.Null(r.SeatPlace));
        }
        Assert.True(h.FamilyWalks > 0);
        Assert.True(h.Aki.Page > 0);
        Assert.All(h.Residents, r => Assert.True(r.Drinks > 0 && r.Meals > 0 && r.Naps > 0, r.Name));
        var saved = h.SaveJson();
        Assert.Equal(saved, Household.Load(baseline, saved).SaveJson());
    }
}
