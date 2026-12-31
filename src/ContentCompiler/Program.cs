using ProjectEngawa.Simulation;

var repositoryRoot = FindRepositoryRoot();
var inputPath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.Combine(repositoryRoot, "src", "Game", "content", "authored", "rooms.json");
var outputPath = args.Length > 1
    ? Path.GetFullPath(args[1])
    : Path.Combine(repositoryRoot, "src", "Game", "content", "generated", "world.json");

var authored = File.ReadAllText(inputPath);
var document = WorldContentJson.Read(authored);
var suppliesPath = Path.Combine(Path.GetDirectoryName(inputPath)!, "supplies.json");
if (File.Exists(suppliesPath))
{
    document = document with { Supplies = WorldContentJson.ReadSupplies(File.ReadAllText(suppliesPath)) };
}
var townPath = Path.Combine(Path.GetDirectoryName(inputPath)!, "town.json");
if (File.Exists(townPath))
{
    document = document with { Town = WorldContentJson.ReadTown(File.ReadAllText(townPath)) };
}
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
// The tracked content must be identical on Windows and on Unix checkouts.
File.WriteAllText(outputPath, WorldContentJson.Write(document).ReplaceLineEndings("\n") + "\n");
Console.WriteLine($"Validated and generated {document.Rooms.Count} room(s) from {inputPath} to {outputPath}.");

static string FindRepositoryRoot()
{
    var current = new DirectoryInfo(AppContext.BaseDirectory);
    while (current is not null && !File.Exists(Path.Combine(current.FullName, "ProjectEngawa.sln")))
    {
        current = current.Parent;
    }

    return current?.FullName ?? throw new DirectoryNotFoundException("Could not locate the Project Engawa repository root.");
}
