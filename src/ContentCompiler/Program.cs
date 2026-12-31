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
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, WorldContentJson.Write(document));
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
