using System.Diagnostics;

namespace ProjectEngawa.Game.IntegrationTests;

public sealed class GodotProjectTests
{
    [Fact]
    public void ClientProjectDeclaresMovementScene()
    {
        var root = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(root, "src", "Game", "project.godot"));

        Assert.Contains("run/main_scene=\"res://scenes/movement_sandbox.tscn\"", project);
        Assert.True(File.Exists(Path.Combine(root, "src", "Game", "scenes", "movement_sandbox.tscn")));
        Assert.True(File.Exists(Path.Combine(root, "src", "Game", "content", "generated", "world.json")));
    }

    [Theory]
    [InlineData("health check passed", "res://scenes/health_check.tscn")]
    [InlineData("Engawa route passed", "route.gd")]
    [InlineData("Engawa character passed", "character.gd")]
    [InlineData("Engawa kitchen passed", "kitchen.gd")]
    [InlineData("Engawa resident passed", "resident.gd")]
    [InlineData("Engawa town passed", "town.gd")]
    [InlineData("Engawa canvas passed", "canvas.gd")]
    [InlineData("Engawa cottages passed", "cottages.gd")]
    [InlineData("Engawa household passed", "household.gd")]
    [InlineData("Engawa third household passed", "third_household.gd")]
    [InlineData("Engawa crossing passed", "crossing.gd")]
    [InlineData("Engawa rooms passed", "rooms.gd")]
    [InlineData("Engawa move in passed", "move_in.gd")]
    [InlineData("Engawa family view passed", "family_view.gd")]
    [InlineData("Engawa family authoring passed", "family_authoring.gd")]
    [InlineData("Engawa Town Details palette passed", "details.gd")]
    [InlineData("Engawa authoring passed", "authoring.gd")]
    [InlineData("Engawa hybrid passed", "hybrid.gd")]
    [InlineData("Engawa buildings passed", "buildings.gd")]
    [InlineData("Engawa functional furniture passed", "furniture.gd")]
    [InlineData("Engawa public places passed", "public_places.gd")]
    [InlineData("Engawa destinations passed", "destinations.gd")]
    [InlineData("Engawa object nodes passed", "object_nodes.gd")]
    public async Task GodotSceneSmokeTest(string expected, string mode)
    {
        var root = FindRepositoryRoot();
        var godot = FindGodot();
        if (godot is null)
        {
            // CI intentionally validates the engine-independent solution. Local machines with
            // Godot installed run the real smoke test; other machines still validate the project contract.
            return;
        }

        var info = new ProcessStartInfo
        {
            FileName = godot,
            WorkingDirectory = root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "--headless", "--path", Path.Combine(root, "src", "Game"), "--fixed-fps", "20", "--quit-after", "500" }
        };
        if (mode.EndsWith(".gd", StringComparison.Ordinal))
        {
            info.ArgumentList.Add("--script");
            info.ArgumentList.Add(Path.Combine(root, "tests", "Game.IntegrationTests", mode));
            info.ArgumentList.Add("--");
            info.ArgumentList.Add("--check-bindings");
        }
        else info.ArgumentList.Add(mode);
        using var process = Process.Start(info);
        Assert.NotNull(process);
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException) { process.Kill(true); throw; }
        var log = await output + "\n" + await errors;
        Assert.True(process.ExitCode == 0 && !log.Contains("ERROR:") && log.Contains(expected), log);
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "ProjectEngawa.sln"))) current = current.Parent;
        return current?.FullName ?? throw new DirectoryNotFoundException("Project Engawa repository root not found.");
    }

    private static string? FindGodot()
    {
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("ENGAWA_GODOT_PATH"),
            "C:\\Godot\\Godot_v4.8-stable_mono_win64\\Godot_v4.8-stable_mono_win64_console.exe",
            "C:\\Godot\\Godot_v4.8-stable_mono_win64\\Godot_v4.8-stable_mono_win64.exe"
        };
        return candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
    }
}
