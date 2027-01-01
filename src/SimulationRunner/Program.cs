using ProjectEngawa.Simulation;

var clock = new SimulationClock(initialTicks: 8 * 60 * SimulationClock.DefaultTicksPerGameMinute);
clock.SetSpeed(2);
clock.AdvanceRealSeconds(300);
var pausedAt = clock.Current;
var beforePause = clock.Ticks;
clock.SetPaused(PauseReason.Manual, true);
clock.AdvanceRealSeconds(180);
var pausePreserved = beforePause == clock.Ticks;
clock.SetPaused(PauseReason.Manual, false);

var generatedPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Game/content/generated/world.json"));
var document = WorldContentJson.Read(File.ReadAllText(generatedPath));

Console.WriteLine("Project Engawa foundation runner");
Console.WriteLine($"Clock sample: {pausedAt.Hour:00}:{pausedAt.Minute:00} before paused interval; preserved={pausePreserved}.");
Console.WriteLine($"Validated generated world: {document.Rooms.Count} room(s), {document.Rooms.Sum(room => room?.Objects.Count ?? 0)} interactive object(s)");
if (document.Supplies is { } supplies)
{
    var map = new CoastalMap(document);
    var world = new PhysicalWorld(map, supplies);
    Console.WriteLine($"Physical world: {world.Items.Count()} individual items across {world.Stations.Count} fixtures.");
    var family = new Household(document);
    family.AdvanceTicks(3 * 1440 * SimulationClock.DefaultTicksPerGameMinute);
    foreach (var r in family.Residents)
        Console.WriteLine($"{r.Name} ({r.HomeRoomId}) after 3 days: meals={r.Meals}, drinks={r.Drinks}, " +
            $"sleeps={r.Naps}, conversations={r.Conversations}, hunger={r.Actor.Needs.Hunger:0}, " +
            $"thirst={r.Actor.Needs.Thirst:0}, checks={r.Inspections}; {r.Goal}: {r.Reason}");
    Console.WriteLine($"Aki and Mio joint walks: {family.FamilyWalks}.");
    foreach (var scenario in new[] { "normal", "missing mug", "no cups" })
    {
        var morning = new PhysicalWorld(map, supplies);
        var resident = new Resident(map, morning);
        if (scenario != "normal")
        {
            var home = morning.Stations.Where(s => s.House.Room.Id == "next_door").ToArray();
            var table = home.Single(s => s.Definition.SurfaceSlots > 0);
            var sink = home.Single(s => s.Definition.Tap);
            void Perform(Station at, Command command)
            {
                var player = new Person("traveller", new(at.House.World(at.Furniture.InteractionPoint), map.CanEnter));
                var result = morning.Execute(player, command);
                if (!result.Success) throw new InvalidOperationException(result.Message);
            }
            Perform(table, new(Verb.Take, Hand.Left, "neighbour_cup", table));
            if (scenario == "no cups")
            {
                Perform(sink, new(Verb.Open, Hand.Right, Station: sink));
                Perform(sink, new(Verb.Take, Hand.Right, "neighbour_spare", sink));
            }
        }
        resident.Advance(360 * SimulationClock.DefaultTicksPerGameMinute);
        Console.WriteLine($"Aki after six hours ({scenario}): drinks={resident.Drinks}, meals={resident.Meals}, " +
            $"surprises={resident.Surprises}, checks={resident.Inspections}.");
    }
}
if (!pausePreserved) Environment.ExitCode = 1;
