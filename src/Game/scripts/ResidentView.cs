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
    public Sprite2D Sprite => sprite;
    public Button Switch { get; } = new() { Flat = true, FocusMode = Control.FocusModeEnum.None };
    private readonly Sprite2D book;
    public bool Following { get; private set; }
    public Vector2 Centre => sprite.Position - Vector2.Down * 8;

    public ResidentView(Resident resident, PhysicalWorld world, Sprite2D sprite, int appearance, CanvasLayer hud)
    {
        this.resident = resident;
        this.world = world;
        this.sprite = sprite;
        sprite.Name = resident.Name;
        if (resident.IsChild)
        {
            report.Name = "MioReport";
            follow.Name = "FollowMio";
            vitalSigns.Name = "MioHiddenNeeds";
            vitalSigns.Visible = false;
        }
        animation = new(sprite, appearance, null);
        book = new() { Texture = GD.Load<Texture2D>("res://assets/original/seaside/almanac.png"), Visible = false, Position = new(5, -7) };
        sprite.AddChild(book);
        panel.Name = resident.IsChild ? "MioInspector" : "ResidentInspector";
        panel.Visible = false;
        panel.CustomMinimumSize = new(345, 0);
        var box = new VBoxContainer();
        panel.AddChild(box);
        follow.Pressed += () => Follow(!Following);
        follow.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        var nav = new HBoxContainer();
        box.AddChild(nav);
        follow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        nav.AddChild(follow);
        Switch.Text = resident.IsChild ? "Aki  →" : "Mio  →";
        nav.AddChild(Switch);
        report.AddThemeFontSizeOverride("font_size", 13);
        report.AddThemeColorOverride("font_color", new Color("e4f2ed"));
        report.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        report.CustomMinimumSize = new(278, 0);
        box.AddChild(report);
        var title = new Label { Text = resident.IsChild ? "MIO    /    AKI’S DAUGHTER" : "AKI    /    MIO’S FATHER" };
        title.AddThemeFontSizeOverride("font_size", 13);
        title.AddThemeColorOverride("font_color", new Color("ffdf99"));
        box.AddChild(title);
        box.MoveChild(title, 0);
        hud.AddChild(panel);

        bubble.Name = resident.Name + "Thought";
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

    public void Observe(bool enabled, bool selected = true)
    {
        panel.Visible = enabled && selected;
        vitalSigns.Visible = !enabled && !resident.IsChild;
        Follow(false);
        lastReport = -1;
    }

    public void Follow(bool enabled)
    {
        Following = enabled;
        follow.Text = enabled ? $"Following {resident.Name}   ·   Release" : $"Follow {resident.Name}";
    }

    public bool Hit(Vector2 worldPosition) => new Rect2(sprite.Position - new Vector2(16, resident.IsChild ? 40 : 62),
        new Vector2(32, resident.IsChild ? 44 : 66)).HasPoint(worldPosition);

    public void Update(SimulationClock clock, Person player, long elapsed, bool visibleToCamera)
    {
        var body = resident.Actor.Body;
        if (elapsed > 0) animation.Advance(body, (double)elapsed / SimulationClock.DefaultTicksPerRealSecond);
        var x = Mathf.Lerp(resident.PreviousX, body.X, clock.TickFraction);
        var y = Mathf.Lerp(resident.PreviousY, body.Y, clock.TickFraction);
        sprite.Position = (new Vector2((float)x, (float)y) * MovementSandbox.TileSize + Vector2.Down * 8).Round();
        if (resident.SleepingPlace is { } bed)
            sprite.Position = new Vector2(bed.X + 1, bed.Y + (resident.IsChild ? 1.55f : 1.95f)) * MovementSandbox.TileSize;
        sprite.ZIndex = MovementSandbox.Depth(sprite.Position.Y);
        sprite.Visible = visibleToCamera;
        book.Visible = resident.Reading;
        sprite.SelfModulate = resident.Sleeping ? new Color("afbada") : Colors.White;
        bubble.Visible = visibleToCamera && (resident.Sleeping || resident.Bubble.Length != 0);
        if (bubble.Visible)
        {
            thought.Text = resident.Sleeping ? "Zzz…" : resident.Bubble;
            bubble.ResetSize();
            var point = sprite.GetGlobalTransformWithCanvas().Origin;
            bubble.Position = (point - new Vector2(bubble.Size.X / 2, 64 * sprite.GetCanvasTransform().Scale.Y + (resident.IsChild ? 69 : 34))).Round();
        }
        if (vitalSigns.Visible) vitalSigns.Text = $"Hunger {player.Needs.Hunger:0}  Thirst {player.Needs.Thirst:0}  Tired {player.Needs.Fatigue:0}  Bored {player.Needs.Boredom:0}  Lonely {player.Needs.Loneliness:0}";
        if (!panel.Visible || lastReport == clock.Ticks) return;
        lastReport = clock.Ticks;
        var needs = resident.Actor.Needs;
        var mug = world.Items.FirstOrDefault(i => i.Id == "neighbour_cup");
        var belief = resident.Memory.Known.FirstOrDefault(s => s.ItemId == "neighbour_cup");
        var left = world.InHand(resident.Actor, Hand.Left);
        var right = world.InHand(resident.Actor, Hand.Right);
        var hand = right?.Id == "neighbour_cup" ? right : left ?? right;
        var hands = string.Join(" + ", new[] { left?.Definition.Name, right?.Definition.Name,
            world.Link?.Leader == resident.Actor.Id || world.Link?.Follower == resident.Actor.Id ? "Holding hands" : null }.OfType<string>());
        var memory = hand?.Id == "neighbour_cup" ? "In my hand" : belief is null ? "Unknown" : belief.Stored ? "Cupboard" : "Home table";
        var actual = mug?.Place switch
        {
            Held h => h.PersonId == player.Id ? "Player’s hand" : h.PersonId == "mio" ? "Mio’s hand" : "Aki’s hand",
            Placed p => (p.Station.House.Room.Id switch { "next_door" => "Home", "engawa_cottage_kitchen" => "Player’s cottage", _ => p.Station.House.Room.Id }) + (p.Stored ? " cupboard" : " table"),
            _ => "Unknown"
        };
        var walking = world.Link?.Follower == resident.Actor.Id;
        var goal = walking ? world.Link?.Leader == "traveller" ? "Walk with you" : "Walk with Dad" : resident.Goal;
        report.Text = $"Hunger {needs.Hunger:0.0}    ·    Thirst {needs.Thirst:0.0}\n" +
            $"Tired {needs.Fatigue:0}  ·  Bored {needs.Boredom:0}  ·  Lonely {needs.Loneliness:0}\n" +
            $"{resident.Interest}  ·  Chats {resident.Conversations}" + (resident.IsChild ? "" : $"  ·  p.{resident.Page}") + "\n" +
            $"Goal   {goal}\nPlan   {(walking ? "Follow · holding hands" : resident.Plan)}\n{resident.Reason}\n{resident.Alternative}\n" +
            $"\nCoral mug   /   belief vs reality\n{resident.Name} thinks   {memory}\nActual   {actual}\nHand   {(hands.Length > 0 ? hands : "Empty")}\n" +
            $"Last setback   {resident.LastFailure}\nDrinks {resident.Drinks}   ·   Meals {resident.Meals}   ·   Checks {resident.Inspections}";
        panel.ResetSize();
    }
}
