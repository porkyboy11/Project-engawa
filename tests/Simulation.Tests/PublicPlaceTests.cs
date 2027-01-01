using System.Text.Json;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public sealed class PublicPlaceTests
{
    private static WorldContentDocument Reference() => WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    private static WorldContentDocument Spring(bool blockSink)
    {
        var source = Reference();
        var town = source.Town!;
        var beach = town.Beach;
        var snapshot = town with { OutdoorObjects = [new("fountain_spring", new(beach.X, beach.Y - 1), beach)] };
        var json = JsonSerializer.SerializeToNode(snapshot, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.AsObject();
        var rooms = source.Rooms.Select(r => r is { Id: "next_door" } && blockSink
            ? r with { AllowBlocked = true, Objects = r.Objects.Select(o => o is { Id: "kitchen_sink" }
                ? o with { InteractionPoint = o.Position } : o).ToArray() } : r);
        json["interiors"] = JsonSerializer.SerializeToNode(rooms);
        return WorldContentJson.WithTown(source, json.ToJsonString());
    }

    [Fact]
    public void BlockedHomeTapMakesAnObservedSpringUsefulWithTheSameCup()
    {
        var content = Spring(true);
        var h = new Household(content);
        var filling = false;
        h.World.Committed += (person, command, _) =>
        {
            if (person == h.Aki.Actor && command.Verb == Verb.Fill && command.Station?.Furniture.Id == "fountain_spring")
                filling = true;
        };
        string? enRoute = null;
        for (var minute = 0; minute < 360 && !filling; minute++)
        {
            for (var tick = 0; tick < SimulationClock.DefaultTicksPerGameMinute; tick++)
            {
                h.AdvanceTicks(1);
                if (enRoute is null && h.Aki.Capture().Destination == "fountain_spring") enRoute = h.SaveJson();
            }
        }
        Assert.True(filling, h.Aki.LastFailure);
        Assert.NotNull(enRoute);
        var resumed = Household.Load(content, enRoute);
        resumed.AdvanceTicks(h.Elapsed - resumed.Elapsed);
        Assert.Equal(h.SaveJson(), resumed.SaveJson());
    }

    [Fact]
    public void ASealedHouseRetainsItsFurnitureWithoutPermittingRemoteUse()
    {
        var source = Reference();
        var room = source.Rooms.Single(r => r?.Id == "next_door")!;
        var marker = new GridPosition(3, 5);
        var sealedRoom = room with { AllowBlocked = true, Objects = [..room.Objects, new("partition_entry", marker, marker)] };
        var content = source with { Rooms = source.Rooms.Select(r => r == room ? sealedRoom : r).ToArray() };
        Assert.Empty(content.Validate());
        var h = new Household(content);
        var house = h.Map.Houses.Single(b => b.Room.Id == room.Id);
        Assert.False(h.Map.CanEnter(house.InsideDoor));
        h.AdvanceTicks(5 * 60 * SimulationClock.DefaultTicksPerGameMinute);
        Assert.Equal(0, h.Aki.Drinks);
        Assert.Equal(0, h.Aki.Meals);
        Assert.False(house.Contains(h.Aki.Actor.Body.Tile));
        Assert.IsType<Placed>(h.World.Items.Single(i => i.Id == "neighbour_cup").Place);
        Assert.Equal(h.SaveJson(), Household.Load(content, h.SaveJson()).SaveJson());
        var wrong = sealedRoom with { Objects = [..sealedRoom.Objects, new("chair_far", new(0, 0), new(4, 5))] };
        Assert.Contains(wrong.Validate(), e => e.Contains("adjacent interaction point"));
    }

    [Fact]
    public void BuildingPurposeUsesItsMovedDoorAndOnlyPublicSitesAreListed()
    {
        var sites = new CottageSite[] {
            new("reading_room", new(0, 0), 2, "public", "Reading room"),
            new("private_store", new(12, 0), 4, "storage"),
            new("home", new(24, 0)) };
        var layout = new TownLayout(Enumerable.Repeat(new string('G', 40), 12).ToArray(),
            Enumerable.Repeat(new string('.', 40), 12).ToArray(), new(3,9), new(8,9), sites);
        var rooms = sites.Select(s => new RoomDefinition(s.RoomId, 8, 6, [])).ToArray();
        var map = new CoastalMap(new(1, rooms, Town: layout));
        var hall = Assert.Single(map.Destinations);
        Assert.Equal("Reading room", hall.Name);
        Assert.Equal(new GridPosition(2,6), Assert.Single(hall.Arrivals));
        var duplicate = layout with { Destinations = [hall] };
        Assert.Contains(duplicate.Validate(rooms), e => e.Contains("Duplicate destination"));
        var outside = layout with { Destinations = [hall with { Id = "pond", Arrivals = [new(-1,0)] }] };
        Assert.Contains(outside.Validate(rooms), e => e.Contains("outside the town"));
    }

    [Fact]
    public void NeighboursGreetOnlyAtAPublicMeetingPoint()
    {
        var source = Reference();
        var town = source.Town!;
        var cove = new TownDestination("cove", "The cove", "shore", [town.Beach], ["watch"]);
        foreach (var isPublic in new[] { false, true })
        {
            var h = new Household(source with { Town = town with { Destinations = [cove with { Public = isPublic }] } });
            h.AdvanceTicks(4 * SimulationClock.DefaultTicksPerGameMinute);
            Assert.Equal(isPublic ? 1 : 0, h.Hana!.Conversations);
            Assert.Equal(isPublic ? 1 : 0, h.Sachi!.Conversations);
        }
    }

    [Fact]
    public void PublicTapKnowledgeComesFromApproachAndSurvivesReload()
    {
        var content = Spring(false);
        var household = new Household(content);
        Assert.All(household.Residents, r => Assert.Equal(0, r.KnownPublicTaps));
        _ = household.Aki.DestinationReport;
        Assert.Equal(0, household.Aki.KnownPublicTaps);
        household.AdvanceTicks(1);
        Assert.Equal(1, household.Aki.KnownPublicTaps);
        Assert.Equal(0, household.Mio.KnownPublicTaps);
        var save = household.SaveJson();
        var loaded = Household.Load(content, save);
        Assert.Equal(1, loaded.Aki.KnownPublicTaps);
        Assert.Equal(0, loaded.Mio.KnownPublicTaps);
        Assert.Equal(save, loaded.SaveJson());
    }
}
