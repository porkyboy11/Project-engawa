using ProjectEngawa.Simulation;

namespace ProjectEngawa.Simulation.Tests;

public class HouseholdTests
{
    private const int Minute = SimulationClock.DefaultTicksPerGameMinute;
    private static readonly WorldContentDocument Content = WorldContentJson.Read(File.ReadAllText(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"))));

    [Fact]
    public void ThreeDaysOfSharedMealsRestPlayAndSocialContact()
    {
        var h = new Household(Content);
        var count = h.World.Items.Count();
        h.AdvanceTicks(3 * 1440 * Minute);
        Assert.True(h.FamilyWalks > 0);
        Assert.True(h.Aki.Page > 3);
        foreach (var r in new[] {h.Aki,h.Mio})
        {
            Assert.True(r.Naps >= 2, r.Name + " didn't sleep");
            Assert.True(r.Drinks > 10 && r.Meals >= 7 && r.Conversations > 5);
            Assert.True(r.Actor.Needs.Boredom < 70);
            Assert.InRange(r.Inspections, 1, 200);
        }
        Assert.Equal(count - h.Residents.Sum(r => r.Meals), h.World.Items.Count());
        Assert.Equal("neighbour", h.World.Items.Single(i => i.Id == "tide_book").Owner);
    }

    [Fact]
    public void LoadReplaysRouteHeldCupFamilyWalkAndStaleBeliefsExactly()
    {
        var h = new Household(Content);
        var seen = new HashSet<string>();
        for (int i = 0; i < 110 * Minute; i++)
        {
            h.AdvanceTicks(1);
            var state = h.World.Link != null ? "walking together" : h.Aki.Reading ? "reading" :
                h.World.InHand(h.Aki.Actor, Hand.Left)?.Contents != null ? "cup" : h.Aki.Plan.StartsWith("Walk") ? "route" : null;
            if (state == null || !seen.Add(state)) continue;
            var saved = h.SaveJson();
            var restored = Household.Load(Content, saved);
            Assert.Equal(saved, restored.SaveJson());
            var future = Household.Load(Content, saved);
            future.AdvanceTicks(8 * Minute);
            for (int j=0;j<8;j++) restored.AdvanceTicks(Minute);
            Assert.Equal(future.SaveJson(), restored.SaveJson());
        }
        Assert.Equal(4, seen.Count);
        var continuing = Household.Load(Content, h.SaveJson());
        continuing.AdvanceTicks(1440 * Minute);
        h.AdvanceTicks(1440 * Minute);
        Assert.Equal(h.SaveJson(), continuing.SaveJson());
        Assert.Throws<InvalidDataException>(() => Household.Load(Content, "{bad json"));
    }

    [Fact]
    public void FamilyQueuesSingleFileThroughBothGatesAndDoor()
    {
        var h = new Household(Content);
        var door = h.Map.Houses.Single(a => a.Room.Id == "next_door").Door;
        bool parent = false, child = false;
        for (int i = 0; i < 60 * Minute; i++)
        {
            h.AdvanceTicks(1);
            if (h.World.Link == null) continue;
            var a = h.Aki.Actor.Body;
            var b = h.Mio.Actor.Body;
            Assert.True(h.Map.CanEnter(a.Tile) && h.Map.CanEnter(b.Tile));
            Assert.InRange(Math.Sqrt(Math.Pow(a.X-b.X, 2)+Math.Pow(a.Y-b.Y,2)), .5, 1.6);
            parent |= a.Tile == door;
            child |= b.Tile == door;
        }
        Assert.True(parent && child);
        Assert.Null(h.World.Link);
    }

    [Fact]
    public void BlockedDoorMakesFamilyYieldAndReleaseWithoutOverlappingVisitor()
    {
        var h = new Household(Content);
        var door = h.Map.Houses.Single(a => a.Room.Id == "next_door").Door;
        h.AdvanceTicks(41 * Minute);
        h.Player.Body.Restore(new WalkerSnapshot(4, door.X + .5, door.Y + .5, default, default, 0));
        bool gaveWay = false;
        for (int i = 0; i < 7 * Minute; i++)
        {
            h.AdvanceTicks(1);
            if (h.World.Link != null)
            {
                Assert.NotEqual(door, h.Aki.Actor.Body.Tile);
                Assert.NotEqual(door, h.Mio.Actor.Body.Tile);
            }
            if (h.Aki.Goal == "Wait outside") { gaveWay = true; break; }
        }
        Assert.True(gaveWay);
        Assert.Null(h.World.Link);
        h.Player.Body.Restore(new WalkerSnapshot(4, 14.5, 13.5, default, default, 0));
        h.AdvanceTicks(4 * 60 * Minute);
        Assert.True(h.Aki.Drinks > 1 && h.Mio.Drinks > 0);
    }

    [Fact]
    public void OneSharedCupStillServesBothAndAnAbsentAlmanacDoesNotGrantPages()
    {
        var h = new Household(Content);
        var table = h.World.Stations.Single(s => s.Definition.RoomId == "next_door" && s.Definition.ObjectId == "table");
        var p = h.Player;
        var point = table.House.World(table.Furniture.InteractionPoint);
        p.Body.Restore(new WalkerSnapshot(4,point.X+.5,point.Y+.5,default,default,0));
        Assert.True(h.World.Execute(p,new(Verb.Take,Hand.Right,"neighbour_cup",table)).Success);
        Assert.True(h.World.Execute(p,new(Verb.Take,Hand.Left,"tide_book",table)).Success);
        Assert.False(h.BorrowMug(h.Aki).Success);
        var reload = Household.Load(Content,h.SaveJson());
        Assert.Contains(reload.Aki.Memory.Known, m => m.ItemId == "neighbour_cup");
        Assert.Contains(reload.Mio.Memory.Known, m => m.ItemId == "neighbour_cup");
        var shore = h.Mio.Actor.Body.Tile;
        p.Body.Restore(new WalkerSnapshot(4,shore.X+.5,shore.Y+.5,default,default,0));
        Assert.True(h.BorrowMug(h.Aki).Success);
        Assert.DoesNotContain(h.Aki.Memory.Known, m => m.ItemId == "neighbour_cup");
        Assert.Contains(h.Mio.Memory.Known, m => m.ItemId == "neighbour_cup");
        h.AdvanceTicks(10 * 60 * Minute);
        Assert.True(h.Aki.Drinks > 0 && h.Mio.Drinks > 0);
        Assert.Equal(1,h.Aki.Page);
        Assert.Single(h.World.Items, i => i.Id == "neighbour_spare");
        Assert.Equal("neighbour",h.World.InHand(p,Hand.Right)!.Owner);
        Assert.Throws<InvalidDataException>(() => Household.Load(Content with { Town = Content.Town! with { Spawn = new(15,13) } },h.SaveJson()));
    }

    [Fact]
    public void ReadingRequiresThePhysicalBookAndReturningItStopsTheActivity()
    {
        var h = new Household(Content);
        var table = h.World.Stations.Single(s => s.Definition is { RoomId: "next_door", ObjectId: "table" });
        var at = table.House.World(table.Furniture.InteractionPoint);
        h.Player.Body.Restore(new WalkerSnapshot(4, at.X + .5, at.Y + .5, default, default, 0));
        Assert.True(h.World.Execute(h.Player, new(Verb.Take, Hand.Right, "tide_book", table)).Success);
        h.ToggleActivity();
        h.AdvanceTicks(3 * Minute);
        h = Household.Load(Content, h.SaveJson());
        Assert.True(h.Reading);
        Assert.Equal(3 * Minute, h.ReadTicks);
        table = h.World.Stations.Single(s => s.Definition is { RoomId: "next_door", ObjectId: "table" });
        Assert.True(h.World.Execute(h.Player, new(Verb.Place, Hand.Right, "tide_book", table)).Success);
        Assert.False(h.Reading);
        var json = h.SaveJson();
        Assert.Throws<InvalidDataException>(() => Household.Load(Content, json.Replace("\"Reading\":false", "\"Reading\":true")));
        h.AdvanceTicks(Minute);
        Assert.Equal(3 * Minute, h.ReadTicks);
    }

    [Fact]
    public void SleepReloadAndWakeAtHomeForBothGenerations()
    {
        var h = new Household(Content);
        h.AdvanceTicks(17 * 60 * Minute);
        Assert.True(h.Aki.Sleeping && h.Mio.Sleeping);
        Assert.NotEqual(h.Mio.SleepingPlace, h.Aki.SleepingPlace);
        var next = Household.Load(Content, h.SaveJson());
        Assert.Equal(h.SaveJson(), next.SaveJson());
        h.AdvanceTicks(8 * 60 * Minute);
        next.AdvanceTicks(8 * 60 * Minute);
        Assert.False(next.Aki.Sleeping || next.Mio.Sleeping);
        Assert.Equal(h.SaveJson(), next.SaveJson());
    }

    [Fact]
    public void HandholdingRejectsFullHandsAndPreventsASecondClaim()
    {
        var h = new Household(Content);
        var table = h.World.Stations.First(s=>s.Definition.RoomId == "engawa_cottage_kitchen" && s.Definition.SurfaceSlots > 0);
        var at = table.House.World(table.Furniture.InteractionPoint);
        var p = new Person("traveller", new(at,h.Map.CanEnter));
        var q = new Person("mio", new(new(at.X,at.Y+1),h.Map.CanEnter));
        var w = h.World;
        Assert.True(w.Join(p,q).Success);
        Assert.False(w.Execute(p,new(Verb.Take,Hand.Right,"blue_cup",table)).Success);
        Assert.True(w.Execute(p,new(Verb.Take,Hand.Left,"blue_cup",table)).Success);
        Assert.False(w.Execute(p,new(Verb.SwitchHand,Hand.Left,"blue_cup")).Success);
        w.Release(q);
        Assert.True(w.Execute(p,new(Verb.Take,Hand.Right,"rice_ball",table)).Success);
        Assert.False(w.Join(p,q).Success);
        Assert.Null(w.Link);
    }
}
