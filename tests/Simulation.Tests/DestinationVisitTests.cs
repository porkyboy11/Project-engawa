using System.Text.Json;
using System.Text.Json.Nodes;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class DestinationVisitTests
{
    private const long Minute = SimulationClock.DefaultTicksPerGameMinute;
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static WorldContentDocument Reference() => WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    private static TownDestination Place(string id, string name, string kind, GridPosition[] arrivals,
        string[] activities, bool isPublic = true, bool familiar = true) =>
        new(id, name, kind, arrivals, activities, isPublic, familiar);

    private static InteractiveObjectDefinition OutdoorBench() =>
        new("bench_outdoor1", new GridPosition(31, 13), new GridPosition(31, 12), 2, 1);

    private static WorldContentDocument Build(TownDestination[]? destinations = null,
        InteractiveObjectDefinition[]? outdoor = null, bool publicCottage = false)
    {
        var source = Reference();
        var town = source.Town!;
        var rooms = source.Rooms.ToList();
        if (publicCottage)
        {
            var rows = town.Props.Select(r => r.ToCharArray()).ToArray();
            for (var y = 0; y < Math.Min(16, rows.Length); y++)
            for (var x = 0; x < Math.Min(16, rows[y].Length); x++)
                if (rows[y][x] is 'T' or 'F') rows[y][x] = '.';
            town = town with
            {
                Props = rows.Select(r => new string(r)).ToArray(),
                Cottages =
                [
                    .. town.Cottages,
                    new CottageSite("public_room", new GridPosition(0, 0), 4, "public", "Public reading room")
                ]
            };
            rooms.Add(new RoomDefinition("public_room", 8, 6,
            [
                new InteractiveObjectDefinition("chair_public", new GridPosition(0, 0), new GridPosition(1, 0), 1, 1)
            ]));
        }
        town = town with { Destinations = destinations, OutdoorObjects = outdoor };
        var json = JsonSerializer.SerializeToNode(town, Web)!.AsObject();
        json["interiors"] = JsonSerializer.SerializeToNode(rooms, Web);
        return WorldContentJson.WithTown(source, json.ToJsonString());
    }

    private static JsonObject Root(Household h) => JsonNode.Parse(h.SaveJson())!.AsObject();

    private static JsonObject ResidentNode(JsonObject root, string id) =>
        root["Residents"]!.AsArray().Single(n => n!["Id"]!.GetValue<string>() == id)!.AsObject();

    private static string TargetOf(Resident resident)
    {
        var report = resident.DestinationReport;
        const string label = "Destination: ";
        var start = report.IndexOf(label, StringComparison.Ordinal);
        if (start < 0) return "";
        start += label.Length;
        var end = report.IndexOf(" |", start, StringComparison.Ordinal);
        return end < 0 ? report[start..] : report[start..end];
    }

    private static string RecentOf(Resident resident)
    {
        var report = resident.DestinationReport;
        const string label = "Recent visits: ";
        var start = report.IndexOf(label, StringComparison.Ordinal);
        if (start < 0) return "";
        start += label.Length;
        var end = report.IndexOf(" |", start, StringComparison.Ordinal);
        return end < 0 ? report[start..] : report[start..end];
    }

    // Make a fresh morning where every resident is free to choose a pastime on
    // the very next tick, without changing their identity, home or possessions.
    private static Household Fresh(WorldContentDocument content, Household seed, Action<JsonObject>? tweak = null)
    {
        var root = Root(seed);
        foreach (var node in root["Residents"]!.AsArray())
        {
            var resident = node!.AsObject();
            resident["PastimeUntil"] = 0;
            resident["NextAction"] = 0;
            resident["Route"] = new JsonArray();
            resident["Destination"] = null;
            resident["Candidate"] = null;
            resident["Water"] = false;
            resident["Opened"] = false;
            resident["Sleeping"] = false;
            resident["Seat"] = null;
            resident["SeatAttempts"] = 0;
            var needs = resident["Needs"]!.AsObject();
            needs["Hunger"] = 10 * 250;
            needs["Thirst"] = 10 * 250;
            needs["Tired"] = 0;
            needs["Bored"] = 0;
            needs["Lonely"] = 0;
        }
        tweak?.Invoke(root);
        return Household.Load(content, root.ToJsonString());
    }

    private static void MovePlayerTo(Household h, GridPosition tile) =>
        h.Player.Body.Restore(new WalkerSnapshot(h.Player.Body.Speed, tile.X + .5, tile.Y + .5, default, default, 0));

    [Fact]
    public void ThirstInterruptsTheJourneyBeforeReachingTheShop()
    {
        var content = Build(publicCottage: true);
        var h = Fresh(content, new Household(content));
        h.AdvanceTicks(1);
        Assert.Equal("Public reading room", TargetOf(h.Aki));
        Assert.NotEmpty(h.Aki.Capture().Route);
        h.Aki.Actor.Needs.Restore(new Needs(0, 76).Capture());
        var resumed = Household.Load(content, h.SaveJson());
        h.AdvanceTicks(Minute);
        resumed.AdvanceTicks(Minute);
        Assert.Equal(h.SaveJson(), resumed.SaveJson());
        Assert.Equal("none", TargetOf(h.Aki));
        Assert.Equal("Get a drink", h.Aki.Goal);
        Assert.DoesNotContain("Public reading room", RecentOf(h.Aki));
    }

    [Fact]
    public void EmptyDestinationMapKeepsRoutineSaveShapeAndReadOnlyReport()
    {
        var content = Reference();
        var h = new Household(content);
        Assert.Empty(h.Map.Destinations);
        var save = h.SaveJson();
        Assert.DoesNotContain("\"Destinations\"", save);
        Assert.Contains("Destination: none", h.Aki.DestinationReport);
        Assert.Contains("Recent visits: none", h.Aki.DestinationReport);
        Assert.Equal(save, Household.Load(content, save).SaveJson());
        for (var i = 0; i < 90 * Minute; i++) h.AdvanceTicks(1);
        Assert.DoesNotContain("\"Destinations\"", h.SaveJson());
        Assert.Equal(h.SaveJson(), Household.Load(content, h.SaveJson()).SaveJson());
    }

    private static WorldContentDocument BlockedBedContent()
    {
        var source = Reference();
        var rooms = source.Rooms.Select(r => r is { Id: "next_door" }
            ? r with
            {
                AllowBlocked = true,
                Objects = r.Objects.Select(o => o is { Id: "bed" } ? o with { InteractionPoint = o.Position } : o).ToArray()
            }
            : r).ToArray();
        var json = JsonSerializer.SerializeToNode(source.Town, Web)!.AsObject();
        json["interiors"] = JsonSerializer.SerializeToNode(rooms, Web);
        return WorldContentJson.WithTown(source, json.ToJsonString());
    }

    private static GridPosition DiscoverOnlyByAki(Household probe)
    {
        var aki = probe.Aki.Actor.Body.Tile;
        var mio = probe.Mio.Actor.Body.Tile;
        for (var dy = -3; dy <= 3; dy++)
        for (var dx = -3; dx <= 3; dx++)
        {
            if (Math.Abs(dx) + Math.Abs(dy) is 0 or > 3) continue;
            var p = new GridPosition(aki.X + dx, aki.Y + dy);
            if (probe.Map.CanEnter(p) && Math.Abs(p.X - mio.X) + Math.Abs(p.Y - mio.Y) > 3) return p;
        }
        throw new InvalidOperationException("No arrival near Aki and away from Mio.");
    }

    [Fact]
    public void FamiliarPublicPlacesAreKnownInitiallyWhileUnfamiliarRequiresProximityAndPrivateIsIgnored()
    {
        var probe = new Household(Reference());
        var hiddenArrival = DiscoverOnlyByAki(probe);
        var content = Build(
        [
            Place("orchard", "Orchard garden", "garden", [new GridPosition(30, 13)], ["walk"]),
            Place("hidden", "Hidden cove", "shore", [hiddenArrival], ["watch"], familiar: false),
            Place("far", "Far lighthouse", "viewpoint", [probe.Map.Spawn], ["watch"], familiar: false),
            Place("secret", "Secret shed", "public", [hiddenArrival], ["rest"], isPublic: false)
        ]);
        var h = new Household(content);
        var akiBefore = h.Aki.DestinationReport;
        Assert.Contains("Orchard garden", akiBefore);
        Assert.DoesNotContain("Hidden cove", akiBefore);
        Assert.DoesNotContain("Far lighthouse", akiBefore);
        Assert.DoesNotContain("Secret shed", akiBefore);
        h.AdvanceTicks(1);
        var aki = h.Aki.DestinationReport;
        var mio = h.Mio.DestinationReport;
        Assert.Contains("Hidden cove", aki);
        Assert.DoesNotContain("Far lighthouse", aki);
        Assert.DoesNotContain("Secret shed", aki);
        Assert.Contains("Orchard garden", mio);
        Assert.DoesNotContain("Hidden cove", mio);
        Assert.DoesNotContain("Secret shed", mio);
        var saved = h.SaveJson();
        Assert.Equal(saved, Household.Load(content, saved).SaveJson());
    }

    [Fact]
    public void PreferencesChooseBetweenEqualPlacesAndRecentVisitsMakeRoomForNovelty()
    {
        var destinations = new[]
        {
            Place("shore_place", "Shore path", "shore", [new GridPosition(30, 13)], ["walk"]),
            Place("garden_place", "Flower garden", "garden", [new GridPosition(30, 13)], ["walk"])
        };
        var content = Build(destinations);
        var seed = new Household(content);
        var fresh = Fresh(content, seed);
        fresh.AdvanceTicks(1);
        Assert.Equal("Shore path", TargetOf(fresh.Aki));
        Assert.Equal("Flower garden", TargetOf(fresh.Hana!));

        // Remembering a very recent visit to the shore makes its novelty cost
        // outweigh its preference advantage, so Aki tries the garden instead.
        var recent = Fresh(content, seed, root =>
        {
            var aki = ResidentNode(root, "neighbour");
            var state = aki["Destinations"]!.AsObject();
            state["Visits"] = new JsonArray(new JsonObject
            {
                ["Id"] = "shore_place",
                ["LastTick"] = 0,
                ["Count"] = 1
            });
        });
        recent.AdvanceTicks(1);
        Assert.Equal("Flower garden", TargetOf(recent.Aki));
        Assert.Contains("Shore path", RecentOf(recent.Aki));
    }

    [Fact]
    public void BlockedDestinationFallsBackToReachablePlaceAndAllBlockedFallsBackToHomeRoutine()
    {
        var destinations = new[]
        {
            Place("cliff", "Cliff shore", "shore", [new GridPosition(1, 25)], ["watch"]),
            Place("quiet", "Quiet garden", "garden", [new GridPosition(30, 13)], ["walk"])
        };
        var content = Build(destinations);
        var seed = new Household(content);
        Assert.False(seed.Map.CanEnter(new GridPosition(1, 25)));
        var h = Fresh(content, seed);
        h.AdvanceTicks(1);
        Assert.Equal("Quiet garden", TargetOf(h.Aki));
        for (var i = 0; i < 30 * Minute && !RecentOf(h.Aki).Contains("Quiet garden", StringComparison.Ordinal); i++)
            h.AdvanceTicks(1);
        Assert.Contains("Quiet garden", RecentOf(h.Aki));
        Assert.DoesNotContain("Cliff shore", RecentOf(h.Aki));

        var blockedOnly = Build([destinations[0]]);
        var blockedSeed = new Household(blockedOnly);
        var blocked = Fresh(blockedOnly, blockedSeed);
        var start = blocked.Aki.Actor.Body.Tile;
        blocked.AdvanceTicks(1);
        Assert.Equal("none", TargetOf(blocked.Aki));
        Assert.Equal("No destination was reachable.", blocked.Aki.LastFailure);
        for (var i = 0; i < 5 * Minute && blocked.Aki.Actor.Body.Tile == start; i++) blocked.AdvanceTicks(1);
        Assert.NotEqual(start, blocked.Aki.Actor.Body.Tile);
    }

    [Fact]
    public void OutdoorBenchSeatIsOccupiedLocallySurvivesReloadAndRejectsDoubleBooking()
    {
        var content = Build(
            [Place("bench", "Garden bench", "garden", [new GridPosition(30, 13)], ["sit"])],
            [OutdoorBench()]);
        var h = new Household(content);
        Assert.NotNull(h.Map.OutdoorHouse);
        var benchPort = new GridPosition(31, 12);
        var benchAnchor = new GridPosition(31, 13);
        Assert.True(h.Map.CanEnter(benchPort));

        MovePlayerTo(h, benchPort);
        Assert.True(h.AtSeat());
        h.ToggleActivity();
        Assert.True(h.PlayerSitting);
        Assert.Equal(benchAnchor, h.PlayerSeatPlace);
        var playerSaved = h.SaveJson();
        var playerLoaded = Household.Load(content, playerSaved);
        Assert.Equal(playerSaved, playerLoaded.SaveJson());
        Assert.True(playerLoaded.PlayerSitting);
        Assert.Equal(benchAnchor, playerLoaded.PlayerSeatPlace);
        h.ToggleActivity();
        Assert.False(h.PlayerSitting);

        var residents = Fresh(content, new Household(content));
        for (var i = 0; i < 20 * Minute && !residents.Residents.Any(r => r.SeatPlace is not null); i++)
            residents.AdvanceTicks(1);
        var seated = residents.Residents.Where(r => r.SeatPlace is not null).ToArray();
        Assert.Single(seated);
        Assert.Equal(benchAnchor, seated[0].SeatPlace);
        Assert.Equal(benchPort, seated[0].Actor.Body.Tile);
        // Let the others arrive, find the bench taken and choose a fallback. The
        // first occupant stays for their whole visit while the others sort it out.
        for (var i = 0; i < 8 * Minute &&
            !residents.Residents.Any(r => !ReferenceEquals(r, seated[0]) &&
                r.LastFailure.Contains("seat", StringComparison.OrdinalIgnoreCase)); i++)
        {
            residents.AdvanceTicks(1);
            Assert.Single(residents.Residents, r => r.SeatPlace is not null);
            Assert.Equal(benchAnchor, seated[0].SeatPlace);
        }
        Assert.Equal(benchAnchor, seated[0].SeatPlace);
        var takers = residents.Residents.Where(r => !ReferenceEquals(r, seated[0])).ToArray();
        Assert.All(takers, r => Assert.Null(r.SeatPlace));
        Assert.Contains(takers, r => r.LastFailure.Contains("seat", StringComparison.OrdinalIgnoreCase));
        var other = takers.First(r => r.LastFailure.Contains("seat", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("none", TargetOf(other));
        for (var i = 0; i < 5 * Minute && other.Actor.Body.Tile == benchPort; i++) residents.AdvanceTicks(1);
        Assert.NotEqual(benchPort, other.Actor.Body.Tile);

        var saved = residents.SaveJson();
        var loaded = Household.Load(content, saved);
        Assert.Equal(saved, loaded.SaveJson());
        Assert.Single(loaded.Residents, r => r.SeatPlace == benchAnchor);
        Assert.Equal("bench", loaded.Map.Destinations.Single().Id);

        // A second resident cannot be restored onto the same outdoor seat.
        var tampered = JsonNode.Parse(saved)!.AsObject();
        var seatedNode = ResidentNode(tampered, seated[0].Actor.Id);
        var otherNode = ResidentNode(tampered, other.Actor.Id);
        var body = otherNode["Body"]!.AsObject();
        body["X"] = benchPort.X + .5;
        body["Y"] = benchPort.Y + .5;
        body["FacingDirection"] = new JsonObject { ["X"] = 0, ["Y"] = 0 };
        body["LastDirection"] = new JsonObject { ["X"] = 0, ["Y"] = 0 };
        body["DistanceTravelled"] = 0;
        otherNode["Seat"] = seatedNode["Seat"]!.DeepClone();
        otherNode["SeatAttempts"] = 0;
        otherNode["Action"] = seatedNode["Action"]!.DeepClone();
        otherNode["Route"] = new JsonArray();
        otherNode["Destination"] = null;
        otherNode["Sleeping"] = false;
        otherNode["Destinations"] = seatedNode["Destinations"]!.DeepClone();
        otherNode["PastimeUntil"] = seatedNode["PastimeUntil"]!.DeepClone();
        Assert.Throws<InvalidDataException>(() => Household.Load(content, tampered.ToJsonString()));
    }

    [Fact]
    public void PublicBuildingDestinationUsesItsIndoorSeatAndSurvivesReload()
    {
        var content = Build(publicCottage: true);
        var h = new Household(content);
        var destination = Assert.Single(h.Map.Destinations);
        Assert.Equal("public_room", destination.Id);
        Assert.Equal("Public reading room", destination.Name);
        Assert.Contains(h.Map.Destinations, d => d.Public && d.Familiar);
        var house = h.Map.Houses.Single(x => x.Room.Id == "public_room");
        var chair = house.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Template == "chair");
        var port = house.World(chair.InteractionPoint);
        var anchor = house.World(chair.Position);
        var fresh = Fresh(content, h);
        for (var i = 0; i < 50 * Minute && !fresh.Residents.Any(r => r.SeatPlace == anchor); i++)
            fresh.AdvanceTicks(1);
        var seated = fresh.Residents.Single(r => r.SeatPlace == anchor);
        Assert.Equal(port, seated.Actor.Body.Tile);
        Assert.Contains("sit", seated.DestinationReport, StringComparison.OrdinalIgnoreCase);
        var saved = fresh.SaveJson();
        var loaded = Household.Load(content, saved);
        Assert.Equal(saved, loaded.SaveJson());
        Assert.Equal(anchor, loaded.Residents.Single(r => r.Actor.Id == seated.Actor.Id).SeatPlace);
    }

    [Fact]
    public void HeldBookIsReadAtDestinationAndThenReturnedWhileNeedsStayValid()
    {
        var content = Build(
            [Place("reading_garden", "Reading garden", "garden", [new GridPosition(30, 13)], ["read"])]);
        var seed = new Household(content);
        var table = seed.World.Stations.Single(s => s.House.Room.Id == "next_door" && s.Definition.ObjectId == "table");
        var at = table.House.World(table.Furniture.InteractionPoint);
        seed.Aki.Actor.Body.Restore(new WalkerSnapshot(seed.Aki.Actor.Body.Speed, at.X + .5, at.Y + .5, default, default, 0));
        Assert.True(seed.World.Execute(seed.Aki.Actor, new(Verb.Take, Hand.Left, "tide_book", table)).Success);
        Assert.Equal("book", seed.World.InHand(seed.Aki.Actor, Hand.Left)?.Definition.Id);

        var h = Fresh(content, seed);
        Assert.Equal("book", h.World.InHand(h.Aki.Actor, Hand.Left)?.Definition.Id);
        h.AdvanceTicks(1);
        Assert.Equal("Reading garden", TargetOf(h.Aki));
        for (var i = 0; i < 40 * Minute && h.Aki.Page < 2; i++) h.AdvanceTicks(1);
        Assert.Equal("Reading garden", TargetOf(h.Aki));
        Assert.Contains("read", h.Aki.DestinationReport, StringComparison.OrdinalIgnoreCase);
        Assert.True(h.Aki.Page >= 2, h.Aki.DestinationReport + " | " + h.Aki.LastFailure);
        Assert.True(h.Aki.Reading);
        var saved = h.SaveJson();
        var loaded = Household.Load(content, saved);
        Assert.Equal(saved, loaded.SaveJson());
        Assert.True(loaded.Aki.Reading);
        h.AdvanceTicks(Minute);
        loaded.AdvanceTicks(Minute);
        Assert.Equal(h.SaveJson(), loaded.SaveJson());

        for (var i = 0; i < 90 * Minute && h.World.InHand(h.Aki.Actor, Hand.Left)?.Definition.Id == "book"; i++)
            h.AdvanceTicks(1);
        Assert.NotEqual("book", h.World.InHand(h.Aki.Actor, Hand.Left)?.Definition.Id);
        Assert.InRange(h.Aki.Actor.Needs.Hunger, 0, 100);
        Assert.InRange(h.Aki.Actor.Needs.Thirst, 0, 100);
    }

    [Fact]
    public void DestinationMemoryValidatesTamperingAndLegacySavesWithoutTheFieldStillLoad()
    {
        var content = Build(
        [
            Place("garden_place", "Flower garden", "garden", [new GridPosition(30, 13)], ["walk"]),
            Place("secret", "Secret shed", "public", [new GridPosition(30, 13)], ["rest"], isPublic: false)
        ],
        [OutdoorBench()]);
        var h = new Household(content);
        var saved = h.SaveJson();
        var before = h.SaveJson();
        void Rejects(Action<JsonObject> change)
        {
            var root = JsonNode.Parse(saved)!.AsObject();
            change(root);
            Assert.Throws<InvalidDataException>(() => Household.Load(content, root.ToJsonString()));
            Assert.Equal(before, h.SaveJson());
        }
        Rejects(root =>
        {
            var state = ResidentNode(root, "neighbour")["Destinations"]!.AsObject();
            state["Known"] = new JsonArray("garden_place", "missing_place");
        });
        Rejects(root =>
        {
            var state = ResidentNode(root, "neighbour")["Destinations"]!.AsObject();
            state["Known"] = new JsonArray("garden_place", "secret");
        });
        Rejects(root =>
        {
            var state = ResidentNode(root, "neighbour")["Destinations"]!.AsObject();
            state["Target"] = "garden_place";
            state["Activity"] = "dance";
            state["Tried"] = new JsonArray("garden_place");
            var resident = ResidentNode(root, "neighbour");
            resident["Action"] = 12; // Task.Visit
        });
        Rejects(root =>
        {
            var state = ResidentNode(root, "neighbour")["Destinations"]!.AsObject();
            state["Target"] = "garden_place";
            state["Activity"] = "walk";
            state["Arrived"] = true;
            state["SeatTarget"] = new JsonObject { ["RoomId"] = "next_door", ["ObjectId"] = "bed" };
            var resident = ResidentNode(root, "neighbour");
            resident["Action"] = 12;
        });

        // A save written before destination knowledge existed restores the
        // familiar public places and re-saves with the same initial state.
        var legacy = JsonNode.Parse(saved)!.AsObject();
        foreach (var node in legacy["Residents"]!.AsArray())
            node!.AsObject().Remove("Destinations");
        var loaded = Household.Load(content, legacy.ToJsonString());
        Assert.Equal(saved, loaded.SaveJson());
    }

    [Fact]
    public void BlockedBedSpawnUsesThePassedFreeOverrideAndIgnoresTheInaccessibleBed()
    {
        var content = BlockedBedContent();
        var map = new CoastalMap(content);
        var world = new PhysicalWorld(map, content.Supplies!);
        var home = map.Houses.Single(h => h.Room.Id == "next_door");
        var blockedBed = home.World(home.Room.Objects.OfType<InteractiveObjectDefinition>().Single(o => o.Id == "bed").InteractionPoint);
        Assert.False(map.CanEnter(blockedBed));
        var free = home.World(new GridPosition(3, 4));
        Assert.True(map.CanEnter(free));
        var profile = ResidentProfiles.Aki with { IsAuthored = true };
        Assert.Throws<InvalidDataException>(() => new Resident(map, world, null, profile));
        Assert.Throws<InvalidDataException>(() => new Resident(map, world, null, profile, blockedBed));
        var resident = new Resident(map, world, null, profile, free);
        Assert.Equal(free, resident.Actor.Body.Tile);
        Assert.Null(resident.SleepingPlace);
        Assert.NotNull(new Household(content).Aki);
    }

    [Fact]
    public void StrollFollowsTheAuthoredBankAndRestoresMidWalk()
    {
        var west = new GridPosition(27, 22);
        var east = new GridPosition(34, 22);
        var content = Build([Place("bank", "Willow bank", "garden", [west, east], ["walk"])]);
        var h = Fresh(content, new Household(content));
        h.AdvanceTicks(3 * Minute);
        Assert.Equal(west, h.Aki.Actor.Body.Tile);
        h.AdvanceTicks(3 * Minute);
        var resumed = Household.Load(content, h.SaveJson());
        h.AdvanceTicks(3 * Minute);
        resumed.AdvanceTicks(3 * Minute);
        Assert.Equal(east, h.Aki.Actor.Body.Tile);
        Assert.Equal(h.SaveJson(), resumed.SaveJson());
    }

    [Fact]
    public void MultiDayVisitsPreserveNeedsSleepAndDeterministicReload()
    {
        var content = Build(
        [
            Place("shore_path", "Shore path", "shore", [new GridPosition(30, 13)], ["watch", "walk"]),
            Place("flower_garden", "Flower garden", "garden", [new GridPosition(30, 13)], ["walk", "sit"]),
            Place("hidden_orchard", "Hidden orchard", "garden", [new GridPosition(30, 22)], ["walk"], familiar: false),
            Place("secret", "Secret shed", "public", [new GridPosition(30, 13)], ["rest"], isPublic: false)
        ],
        [OutdoorBench()]);
        var h = new Household(content);
        h.AdvanceTicks(1440 * Minute);
        Assert.InRange(h.Aki.Actor.Needs.Hunger, 0, 100);
        Assert.InRange(h.Aki.Actor.Needs.Thirst, 0, 100);
        Assert.All(h.Residents, r => Assert.DoesNotContain("Secret shed", r.DestinationReport));
        Assert.True(h.Residents.Count(r => !RecentOf(r).Equals("none", StringComparison.Ordinal)) >= 2);
        var saved = h.SaveJson();
        var resumed = Household.Load(content, saved);
        Assert.Equal(saved, resumed.SaveJson());
        Assert.Equal(h.Aki.DestinationReport, resumed.Aki.DestinationReport);

        h.AdvanceTicks(1440 * Minute);
        resumed.AdvanceTicks(1440 * Minute);
        Assert.Equal(h.SaveJson(), resumed.SaveJson());
        Assert.Equal(h.Aki.DestinationReport, resumed.Aki.DestinationReport);
        foreach (var resident in h.Residents)
        {
            Assert.InRange(resident.Actor.Needs.Hunger, 0, 100);
            Assert.InRange(resident.Actor.Needs.Thirst, 0, 100);
            Assert.InRange(resident.Actor.Needs.Boredom, 0, 100);
            Assert.True(resident.Naps >= 1, resident.Name + " did not sleep across two days.");
            Assert.True(resident.Meals > 0, resident.Name + " did not eat.");
            Assert.True(resident.Drinks > 0, resident.Name + " did not drink.");
            Assert.DoesNotContain("Secret shed", resident.DestinationReport);
        }
        Assert.True(h.Residents.Count(r => !RecentOf(r).Equals("none", StringComparison.Ordinal)) >= 2);
        Assert.Contains(h.Residents, r => RecentOf(r).Contains("Flower garden", StringComparison.Ordinal) ||
            RecentOf(r).Contains("Shore path", StringComparison.Ordinal));
    }
}
