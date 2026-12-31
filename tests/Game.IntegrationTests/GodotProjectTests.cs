using System.Diagnostics;

namespace ProjectEngawa.Game.IntegrationTests;

public sealed class GodotProjectTests
{
    [Fact]
    public void ClientProjectDeclaresHealthCheckScene()
    {
        var root = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(root, "src", "Game", "project.godot"));

        Assert.Contains("run/main_scene=\"res://scenes/health_check.tscn\"", project);
        Assert.True(File.Exists(Path.Combine(root, "src", "Game", "scenes", "health_check.tscn")));
        Assert.True(File.Exists(Path.Combine(root, "src", "Game", "content", "generated", "world.json")));
    }

    [Fact]
    public void GodotHeadlessHealthCheckLaunchesWhenInstalled()
    {
        var root = FindRepositoryRoot();
        var godot = FindGodot();
        if (godot is null)
        {
            // CI intentionally validates the engine-independent solution. Local machines with
            // Godot installed run the real smoke test; other machines still validate the project contract.
            return;
        }

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = godot,
            WorkingDirectory = root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "--headless", "--path", Path.Combine(root, "src", "Game"), "--quit-after", "120" }
        });
        Assert.NotNull(process);
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(30_000);

        Assert.True(process.HasExited, $"Godot did not exit. stderr: {stderr}");
        Assert.Equal(0, process.ExitCode);
        Assert.Contains("health check passed", stdout, StringComparison.OrdinalIgnoreCase);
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
