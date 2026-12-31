using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

public partial class HealthCheck : Node2D
{
    private readonly SimulationClock clock = new();
    private int roomCount;

    public override void _Ready()
    {
        var json = Godot.FileAccess.GetFileAsString("res://content/generated/world.json");
        var document = WorldContentJson.Read(json);
        roomCount = document.Rooms.Count;

        QueueRedraw();
        GD.Print("Project Engawa health check passed: Godot client loaded Simulation core and validated room content.");
    }

    public override void _Draw()
    {
        var panel = new Rect2(48, 48, 864, 444);
        DrawRect(panel, new Color("182334"), true);
        DrawRect(new Rect2(72, 72, 816, 396), new Color("26384b"), true);
        DrawString(ThemeDB.FallbackFont, new Vector2(104, 140), "PROJECT ENGAWA", HorizontalAlignment.Left, -1, 32, new Color("f5e0c3"));
        DrawString(ThemeDB.FallbackFont, new Vector2(104, 190), "Milestone 0 · engineering foundation", HorizontalAlignment.Left, -1, 22, new Color("a9c7c9"));
        DrawString(ThemeDB.FallbackFont, new Vector2(104, 250), "Godot client connected to the standalone Simulation core.", HorizontalAlignment.Left, -1, 18, Colors.White);
        DrawString(ThemeDB.FallbackFont, new Vector2(104, 286), $"Generated world data: {roomCount} room(s), valid", HorizontalAlignment.Left, -1, 18, new Color("92d6a7"));
        DrawString(ThemeDB.FallbackFont, new Vector2(104, 322), $"Clock: {clock.Current.Hour:00}:{clock.Current.Minute:00} · paused: {clock.IsPaused}", HorizontalAlignment.Left, -1, 18, new Color("f1c75b"));
        DrawString(ThemeDB.FallbackFont, new Vector2(104, 390), "No town has been built yet. This is a foundation check, not gameplay.", HorizontalAlignment.Left, -1, 16, new Color("a7afbd"));
    }
}
