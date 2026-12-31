using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

/// <summary>Read-only observer tools. Neither the camera nor the inspector runs perception.</summary>
internal sealed class ResidentView
{
    private readonly Resident resident;
    private readonly PhysicalWorld world;
    private readonly Sprite2D sprite;
    private readonly CharacterSprite animation;
    private readonly PanelContainer panel = MovementSandbox.Panel(16, 73);
    private readonly PanelContainer bubble = MovementSandbox.Panel(0, 0);
    private readonly Label thought = new();
    private readonly Label report = new() { Name = "ResidentReport" };
    private readonly Button follow = new() { Name = "FollowAki", FocusMode = Control.FocusModeEnum.None };
    private readonly Label vitalSigns = new() { Name = "PlayerNeeds", Position = new(550, 445) };
    private long lastReport = -1;
    public bool Following { get; private set; }
    public Vector2 Centre => sprite.Position - Vector2.Down * 8;

    public ResidentView(Resident resident, PhysicalWorld world, Sprite2D sprite, int appearance, CanvasLayer hud)
    {
        this.resident = resident;
        this.world = world;
        this.sprite = sprite;
        sprite.Name = "Aki";
        animation = new(sprite, appearance, null);
        panel.Name = "ResidentInspector";
        panel.Visible = false;
        panel.CustomMinimumSize = new(302, 0);
        var box = new VBoxContainer();
        panel.AddChild(box);
        follow.Pressed += () => Follow(!Following);
        follow.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        box.AddChild(follow);
        report.AddThemeFontSizeOverride("font_size", 14);
        report.AddThemeColorOverride("font_color", new Color("e4f2ed"));
        report.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        report.CustomMinimumSize = new(278, 0);
        box.AddChild(report);
        var title = new Label { Text = "AKI    /    DECISION INSPECTOR" };
        title.AddThemeFontSizeOverride("font_size", 13);
        title.AddThemeColorOverride("font_color", new Color("ffdf99"));
        box.AddChild(title);
        box.MoveChild(title, 0);
        hud.AddChild(panel);

        bubble.Name = "AkiThought";
        bubble.MouseFilter = Control.MouseFilterEnum.Ignore;
        thought.AddThemeFontSizeOverride("font_size", 14);
        thought.AddThemeColorOverride("font_color", new Color("ffdf99"));
        bubble.AddChild(thought);
        hud.AddChild(bubble);
        vitalSigns.AddThemeFontSizeOverride("font_size", 14);
        vitalSigns.AddThemeConstantOverride("outline_size", 5);
        vitalSigns.AddThemeColorOverride("font_outline_color", new Color("112735"));
        hud.AddChild(vitalSigns);
        Follow(false);
    }

    public void Observe(bool enabled)
    {
        panel.Visible = enabled;
        vitalSigns.Visible = !enabled;
        Follow(false);
        lastReport = -1;
    }

    public void Follow(bool enabled)
    {
        Following = enabled;
        follow.Text = enabled ? "Following Aki   ·   Release" : "Follow Aki";
    }

    public void Select(Vector2 worldPosition)
    {
        if (new Rect2(sprite.Position - new Vector2(20, 66), new Vector2(40, 70)).HasPoint(worldPosition)) Follow(true);
    }

    public void Update(SimulationClock clock, Person player, long elapsed, bool visibleToCamera)
    {
        var body = resident.Actor.Body;
        if (elapsed > 0) animation.Advance(body, (double)elapsed / SimulationClock.DefaultTicksPerRealSecond);
        var x = Mathf.Lerp(resident.PreviousX, body.X, clock.TickFraction);
        var y = Mathf.Lerp(resident.PreviousY, body.Y, clock.TickFraction);
        sprite.Position = (new Vector2((float)x, (float)y) * MovementSandbox.TileSize + Vector2.Down * 8).Round();
        sprite.ZIndex = MovementSandbox.Depth(sprite.Position.Y);
        bubble.Visible = visibleToCamera && resident.Bubble.Length != 0;
        if (bubble.Visible)
        {
            thought.Text = resident.Bubble;
            bubble.ResetSize();
            var point = sprite.GetGlobalTransformWithCanvas().Origin;
            bubble.Position = (point - new Vector2(bubble.Size.X / 2, 72 * sprite.GetCanvasTransform().Scale.Y + 36)).Round();
        }
        if (vitalSigns.Visible) vitalSigns.Text = $"Hunger {player.Needs.Hunger:0}    ·    Thirst {player.Needs.Thirst:0}";
        if (!panel.Visible || lastReport == clock.Ticks) return;
        lastReport = clock.Ticks;
        var needs = resident.Actor.Needs;
        var mug = world.Items.FirstOrDefault(i => i.Id == "neighbour_cup");
        var belief = resident.Memory.Known.FirstOrDefault(s => s.ItemId == "neighbour_cup");
        var hand = world.InHand(resident.Actor, Hand.Left);
        var memory = hand?.Id == "neighbour_cup" ? "In my hand" : belief is null ? "Unknown" : belief.Stored ? "Cupboard" : "Home table";
        var actual = mug?.Place switch
        {
            Held h => h.PersonId == player.Id ? "Player’s hand" : "Aki’s hand",
            Placed p => (p.Station.House.Room.Id == "next_door" ? "Home" : "Player’s cottage") + (p.Stored ? " cupboard" : " table"),
            _ => "Unknown"
        };
        report.Text = $"Hunger {needs.Hunger:0.0}    ·    Thirst {needs.Thirst:0.0}\n" +
            $"Goal   {resident.Goal}\nPlan   {resident.Plan}\n{resident.Reason}\n{resident.Alternative}\n" +
            $"\nCoral mug   /   belief vs reality\nAki thinks   {memory}\nActual   {actual}\nHand   {hand?.Definition.Name ?? "Empty"}\n" +
            $"Last setback   {resident.LastFailure}\nDrinks {resident.Drinks}   ·   Meals {resident.Meals}   ·   Checks {resident.Inspections}";
        panel.ResetSize();
    }
}
