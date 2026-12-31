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
    var world = new PhysicalWorld(new CoastalMap(document), supplies);
    Console.WriteLine($"Physical world: {world.Items.Count()} individual items across {world.Stations.Count} fixtures.");
}
if (!pausePreserved) Environment.ExitCode = 1;
