using System.Text.Json.Nodes;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class DoorwayTrafficTests
{
    private const long Minute = SimulationClock.DefaultTicksPerGameMinute;
    private const string Third = "third_cottage";
    private const string NextDoor = "next_door";
    private static readonly WorldContentDocument Content = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    private static JsonObject Root(Household h) => JsonNode.Parse(h.SaveJson())!.AsObject();

    private static JsonObject ResidentNode(JsonObject root, string id) =>
        root["Residents"]!.AsArray().Single(n => n!["Id"]!.GetValue<string>() == id)!.AsObject();

    private static void SetBody(JsonObject resident, GridPosition tile)
    {
        var body = resident["Body"]!.AsObject();
        body["X"] = tile.X + .5;
        body["Y"] = tile.Y + .5;
        body["FacingDirection"] = new JsonObject { ["X"] = 0, ["Y"] = 0 };
        body["LastDirection"] = new JsonObject { ["X"] = 0, ["Y"] = 0 };
        body["DistanceTravelled"] = 0;
    }

    private static void SetRoute(JsonObject resident, IReadOnlyList<GridPosition> route)
    {
        resident["Route"] = new JsonArray(route
            .Select(p => (JsonNode)new JsonObject { ["X"] = p.X, ["Y"] = p.Y }).ToArray());
        resident["YieldAt"] = null;
        resident["Detours"] = 0;
        resident["Action"] = 0;
        resident["Destination"] = null;
        resident["NextAction"] = 0;
        resident["Candidate"] = null;
        resident["Water"] = false;
        resident["Opened"] = false;
        resident["Sleeping"] = false;
    }

    private static void SetNeeds(JsonObject resident, double hunger, double thirst)
    {
        var needs = resident["Needs"]!.AsObject();
        needs["Hunger"] = (long)Math.Round(hunger * 250, MidpointRounding.AwayFromZero);
        needs["Thirst"] = (long)Math.Round(thirst * 250, MidpointRounding.AwayFromZero);
        needs["Tired"] = 0;
        needs["Bored"] = 0;
        needs["Lonely"] = 0;
    }

    private static void Place(JsonObject root, string id, GridPosition tile,
        IReadOnlyList<GridPosition> route, double hunger, double thirst, long? pastimeUntil = null)
    {
        var resident = ResidentNode(root, id);
        SetBody(resident, tile);
        SetRoute(resident, route);
        SetNeeds(resident, hunger, thirst);
        if (pastimeUntil is { } until) resident["PastimeUntil"] = until;
    }

    private static IReadOnlyList<GridPosition> FindPath(CoastalMap map, GridPosition from, GridPosition to) =>
        GridPath.Find(from, to, map.CanEnter, map.Width * map.Height)
            ?? throw new InvalidOperationException($"No path from {from} to {to}.");

    private static double Step(Household h, Dictionary<string, (double X, double Y)> previous, Resident resident)
    {
        var body = resident.Actor.Body;
        var before = previous[resident.Actor.Id];
        previous[resident.Actor.Id] = (body.X, body.Y);
        return Math.Sqrt((body.X - before.X) * (body.X - before.X) + (body.Y - before.Y) * (body.Y - before.Y));
    }

    private static void AssertNoDoorwayOverlap(Household h, House house)
    {
        var centre = new GridPosition(house.Door.X, house.Door.Y);
        foreach (var a in h.Residents)
        foreach (var b in h.Residents)
        {
            if (string.CompareOrdinal(a.Actor.Id, b.Actor.Id) >= 0) continue;
            var pa = a.Actor.Body;
            var pb = b.Actor.Body;
            var near = Math.Abs(pa.X - centre.X - .5) + Math.Abs(pa.Y - centre.Y - .5) <= 3 ||
                       Math.Abs(pb.X - centre.X - .5) + Math.Abs(pb.Y - centre.Y - .5) <= 3;
            if (!near) continue;
            Assert.False(Math.Abs(pa.X - pb.X) < .5 - 1e-6 && Math.Abs(pa.Y - pb.Y) < .5 - 1e-6,
                $"{a.Name} ({a.Plan}) and {b.Name} ({b.Plan}) overlap at ({pa.X:0.00},{pa.Y:0.00}) / ({pb.X:0.00},{pb.Y:0.00}) link {h.World.Link?.Leader}->{h.World.Link?.Follower}");
        }
    }

    [Fact]
    public void OpposingResidentsAtOneTileDoorPassWithoutOverlapOrTeleportAndResumeRoutines()
    {
        var seed = new Household(Content);
        var third = seed.Map.Houses.Single(h => h.Room.Id == Third);
        var inner = new GridPosition(third.Door.X, third.Door.Y - 1);
        var outer = new GridPosition(third.Door.X, third.Door.Y + 1);
        var table = seed.World.Stations.Single(s => s.Definition.RoomId == Third && s.Definition.ObjectId == "table");
        var tableSpot = third.World(table.Furniture.InteractionPoint);
        var shore = new GridPosition(30, 21);
        var hanaRoute = FindPath(seed.Map, outer, tableSpot);
        var sachiRoute = FindPath(seed.Map, inner, shore);
        Assert.Equal(third.Door, hanaRoute[0]);
        Assert.Equal(third.Door, sachiRoute[0]);

        var root = Root(seed);
        Place(root, "hana", outer, hanaRoute, 95, 95);
        Place(root, "sachi", inner, sachiRoute, 0, 0);
        var h = Household.Load(Content, root.ToJsonString());
        var hana = h.Hana!;
        var sachi = h.Sachi!;
        var previous = h.Residents.ToDictionary(r => r.Actor.Id, r => (r.Actor.Body.X, r.Actor.Body.Y));
        var hanaEntered = false;
        var sachiCrossed = false;
        for (var i = 0; i < 20 * Minute; i++)
        {
            h.AdvanceTicks(1);
            foreach (var resident in h.Residents)
                Assert.InRange(Step(h, previous, resident), 0.0, 0.2);
            AssertNoDoorwayOverlap(h, third);
            Assert.False(hana.Actor.Body.Tile == third.Door && sachi.Actor.Body.Tile == third.Door);
            hanaEntered |= hana.Actor.Body.Tile == inner;
            sachiCrossed |= sachi.Actor.Body.Tile == shore;
        }
        Assert.True(hanaEntered, "Hana should reach the inside of her door.");
        Assert.True(sachiCrossed, "Sachi should recover her route and reach the shore.");
        Assert.True(hana.Drinks > 0, "Hana should resume her interrupted errand.");
        Assert.InRange(hana.Actor.Needs.Thirst, 0, 100);
    }

    [Fact]
    public void YieldingAtTheDoorstepIsVisibleBoundedAndBothNeighboursRecover()
    {
        var seed = new Household(Content);
        var third = seed.Map.Houses.Single(h => h.Room.Id == Third);
        var inner = new GridPosition(third.Door.X, third.Door.Y - 1);
        var outside = new GridPosition(third.Door.X, third.Door.Y + 2);
        var table = seed.World.Stations.Single(s => s.Definition.RoomId == Third && s.Definition.ObjectId == "table");
        var tableSpot = third.World(table.Furniture.InteractionPoint);
        var shore = new GridPosition(30, 21);
        var hanaRoute = FindPath(seed.Map, outside, tableSpot);
        var sachiRoute = FindPath(seed.Map, inner, shore);

        var root = Root(seed);
        Place(root, "hana", outside, hanaRoute, 95, 95);
        Place(root, "sachi", inner, sachiRoute, 0, 0);
        var h = Household.Load(Content, root.ToJsonString());
        var hana = h.Hana!;
        var sachi = h.Sachi!;
        var previous = h.Residents.ToDictionary(r => r.Actor.Id, r => (r.Actor.Body.X, r.Actor.Body.Y));
        var gaveWay = false;
        var waitingStreak = 0;
        var longestWait = 0;
        for (var i = 0; i < 20 * Minute; i++)
        {
            h.AdvanceTicks(1);
            foreach (var resident in h.Residents)
                Assert.InRange(Step(h, previous, resident), 0.0, 0.2);
            AssertNoDoorwayOverlap(h, third);
            if (hana.Plan == "Give way")
            {
                gaveWay = true;
                waitingStreak++;
                longestWait = Math.Max(longestWait, waitingStreak);
            }
            else waitingStreak = 0;
        }
        Assert.True(gaveWay, "The outside resident should visibly give way.");
        Assert.InRange(longestWait, 1, 200);
        Assert.True(hana.Drinks > 0, "Hana should enter and finish her errand after waiting.");
        Assert.Equal(shore, sachi.Actor.Body.Tile);
    }

    [Fact]
    public void LinkedFamilyWalkPassesResidentRestingOnTheDoorstepWithoutOverlapOrTeleport()
    {
        var h = new Household(Content);
        h.AdvanceTicks(41 * Minute);
        var second = h.Map.Houses.Single(house => house.Room.Id == NextDoor);
        var doorstep = new GridPosition(second.Door.X, second.Door.Y + 1);
        var root = Root(h);
        Place(root, "hana", doorstep, [], 0, 0, 60 * Minute);
        var sitting = Household.Load(Content, root.ToJsonString());
        var hana = sitting.Hana!;
        var previous = sitting.Residents.ToDictionary(r => r.Actor.Id, r => (r.Actor.Body.X, r.Actor.Body.Y));
        var movedAside = false;
        var parentThrough = false;
        var childThrough = false;
        for (var i = 0; i < 15 * Minute; i++)
        {
            sitting.AdvanceTicks(1);
            foreach (var resident in sitting.Residents)
                Assert.InRange(Step(sitting, previous, resident), 0.0, 0.2);
            AssertNoDoorwayOverlap(sitting, second);
            if (hana.Actor.Body.Tile != doorstep) movedAside = true;
            if (sitting.World.Link is { Leader: "neighbour", Follower: "mio" })
            {
                parentThrough |= sitting.Aki.Actor.Body.Tile == second.Door;
                childThrough |= sitting.Mio.Actor.Body.Tile == second.Door;
            }
        }
        Assert.True(sitting.FamilyWalks > 0);
        Assert.True(movedAside, "The resting resident should step aside from the doorway, not be teleported.");
        Assert.True(parentThrough && childThrough, "The linked pair should still pass through the door.");
        Assert.Null(sitting.World.Link);
        Assert.InRange(Math.Sqrt(
            Math.Pow(sitting.Aki.Actor.Body.X - sitting.Mio.Actor.Body.X, 2) +
            Math.Pow(sitting.Aki.Actor.Body.Y - sitting.Mio.Actor.Body.Y, 2)), .5, 1.6);
    }

    [Fact]
    public void LinkedPairAndOpposingResidentBothPassWithoutOverlap()
    {
        var seed = new Household(Content);
        var second = seed.Map.Houses.Single(house => house.Room.Id == NextDoor);
        var inner = new GridPosition(second.Door.X, second.Door.Y - 1);
        var outside = new GridPosition(second.Door.X, second.Door.Y + 2);
        var followerSpot = new GridPosition(second.Door.X, second.Door.Y + 3);
        var shore = new GridPosition(30, 21);
        var root = Root(seed);
        var pairRoute = FindPath(seed.Map, outside, inner);
        var hanaRoute = FindPath(seed.Map, inner, shore);
        Assert.Equal(second.Door, pairRoute[^2]);
        Assert.Equal(second.Door, hanaRoute[0]);

        var aki = ResidentNode(root, "neighbour");
        SetBody(aki, outside);
        SetRoute(aki, pairRoute);
        SetNeeds(aki, 0, 0);
        aki["Action"] = 11;
        var mio = ResidentNode(root, "mio");
        SetBody(mio, followerSpot);
        SetRoute(mio, []);
        SetNeeds(mio, 0, 0);
        mio["Action"] = 11;
        Place(root, "hana", inner, hanaRoute, 0, 0);
        root["Hands"] = new JsonObject
        {
            ["Leader"] = "neighbour",
            ["LeadingHand"] = 1,
            ["Follower"] = "mio",
            ["FollowingHand"] = 1
        };

        var h = Household.Load(Content, root.ToJsonString());
        var previous = h.Residents.ToDictionary(r => r.Actor.Id, r => (r.Actor.Body.X, r.Actor.Body.Y));
        var parentThrough = false;
        var childThrough = false;
        var hanaLeft = false;
        for (var i = 0; i < 10 * Minute; i++)
        {
            h.AdvanceTicks(1);
            foreach (var resident in h.Residents)
                Assert.InRange(Step(h, previous, resident), 0.0, 0.2);
            AssertNoDoorwayOverlap(h, second);
            if (h.World.Link is { Leader: "neighbour", Follower: "mio" })
            {
                parentThrough |= h.Aki.Actor.Body.Tile == second.Door;
                childThrough |= h.Mio.Actor.Body.Tile == second.Door;
            }
            hanaLeft |= h.Hana!.Actor.Body.Tile == shore;
        }
        Assert.True(parentThrough && childThrough);
        Assert.True(hanaLeft);
        Assert.Null(h.World.Link);
    }

    [Fact]
    public void DoorwayConflictIsDeterministicAndSurvivesMidEncounterSaveReload()
    {
        static Household Scenario()
        {
            var seed = new Household(Content);
            var third = seed.Map.Houses.Single(h => h.Room.Id == Third);
            var inner = new GridPosition(third.Door.X, third.Door.Y - 1);
            var outer = new GridPosition(third.Door.X, third.Door.Y + 1);
            var table = seed.World.Stations.Single(s => s.Definition.RoomId == Third && s.Definition.ObjectId == "table");
            var root = Root(seed);
            Place(root, "hana", outer, FindPath(seed.Map, outer, third.World(table.Furniture.InteractionPoint)), 95, 95);
            Place(root, "sachi", inner, FindPath(seed.Map, inner, new GridPosition(30, 21)), 0, 0);
            return Household.Load(Content, root.ToJsonString());
        }

        var first = Scenario();
        var second = Scenario();
        first.AdvanceTicks(120);
        second.AdvanceTicks(120);
        Assert.Equal(first.SaveJson(), second.SaveJson());
        var saved = first.SaveJson();
        var resumed = Household.Load(Content, saved);
        Assert.Equal(saved, resumed.SaveJson());
        first.AdvanceTicks(600);
        resumed.AdvanceTicks(600);
        Assert.Equal(first.SaveJson(), resumed.SaveJson());
    }

    [Fact]
    public void OrdinaryHouseholdBaselineKeepsFamilyWalksMealsAndSleepWithoutDoorwayOverlap()
    {
        var h = new Household(Content);
        var previous = h.Residents.ToDictionary(r => r.Actor.Id, r => (r.Actor.Body.X, r.Actor.Body.Y));
        for (var i = 0; i < 2 * 1440 * Minute; i++)
        {
            h.AdvanceTicks(1);
            foreach (var resident in h.Residents)
                Assert.InRange(Step(h, previous, resident), 0.0, 0.2);
            foreach (var house in h.Map.Houses) AssertNoDoorwayOverlap(h, house);
        }
        Assert.True(h.FamilyWalks > 0);
        foreach (var resident in h.Residents)
        {
            Assert.True(resident.Drinks > 0, resident.Name + " did not drink");
            Assert.True(resident.Meals > 0, resident.Name + " did not eat");
        }
        Assert.All(h.Residents, resident => Assert.True(resident.Naps > 0, resident.Name + " did not sleep"));
    }
}
