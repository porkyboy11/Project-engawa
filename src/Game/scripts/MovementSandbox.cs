using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

public partial class MovementSandbox : Node2D
{
    [ExportGroup("Character preview")]
    [Export(PropertyHint.Range, "0,10,1")] public int PlayerAppearance { get; set; } = 1;
    [Export(PropertyHint.Range, "0,10,1")] public int NeighbourAppearance { get; set; } = 4;
    [Export] public Texture2D? PlayerSheetOverride { get; set; }

    [ExportGroup("Movement")]
    [Export(PropertyHint.Range, "1,8,0.25")] public double WalkingSpeed { get; set; } = 4;

    internal const int TileSize = 32;
    private Vector2 bounds;
    private readonly SimulationClock clock = new(initialTicks: 8 * 60 * SimulationClock.DefaultTicksPerGameMinute);
    private readonly List<(House House, Sprite2D Roof, Sprite2D Floor)> roofs = [];
    private Camera2D camera = null!;
    private KeySettings settings = null!;
    private readonly CanvasLayer hud = new();
    private Label time = null!, hint = null!;
    private readonly Dictionary<int, Button> speeds = [];
    private Button pause = null!;
    private Sprite2D player = null!;
    private FreeWalker walker = null!;
    private GridPosition? threshold;
    private bool observing, waitForRelease;
    private CharacterSprite character = null!;
    private InteractionHud interactions = null!;
    private PhysicalWorld world = null!;
    private Person traveller = null!;
    private Resident resident = null!;
    private ResidentView residentView = null!;

    public override void _Ready()
    {
        // The scene is authoritative even before the next headless export.
        // Only room contents and supplies come from the compiled snapshot here.
        CoastalMap map;
        try
        {
            var content = WorldContentJson.Read(Godot.FileAccess.GetFileAsString("res://content/generated/world.json"));
            var scene = GetNode("Town");
            var warnings = scene.Call("paint_warnings").AsStringArray();
            if (warnings.Length > 0) throw new InvalidDataException(warnings[0]);
            var town = WorldContentJson.ReadTown(Json.Stringify(scene.Call("snapshot")));
            map = new CoastalMap(content with { Town = town });
            world = new(map, content.Supplies ?? new([], [], []));
        }
        catch (InvalidDataException error)
        {
            SetProcess(false);
            SetProcessUnhandledInput(false);
            AddChild(hud);
            var panel = Panel(35, 50);
            hud.AddChild(panel);
            panel.AddChild(new Label
            {
                Name = "TownError", CustomMinimumSize = new(840, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Text = "Check world/town.tscn before playing  ·  Stop with F8\n\n" + string.Join("\n", error.Message.Split('\n').Take(4))
            });
            GD.Print("Invalid town: " + error.Message);
            return;
        }
        bounds = new(map.Width * TileSize, map.Height * TileSize);
        walker = new(map.Spawn, map.CanEnter, WalkingSpeed);
        traveller = new("traveller", walker) { Needs = new(hunger: 30, thirst: 35) };
        resident = new(map, world, traveller);
        BuildWorld(map);
        camera = new() { Name = "Camera", PositionSmoothingEnabled = true, PositionSmoothingSpeed = 18, Zoom = Vector2.One * .75f };
        AddChild(camera);
        AddChild(hud);
        interactions = new(this, hud, world, traveller, clock);
        residentView = new(resident, world, Sprite("aki", Vector2.Zero, 0), NeighbourAppearance, hud);
        BuildHud();
        UpdateView();
        camera.ResetSmoothing();
        GD.Print($"Project Engawa town loaded: {map.Width} × {map.Height}");
    }

    // Keep depths in the canvas range even on a 512-row town.
    internal static int Depth(float footY) => Math.Clamp((int)(footY / 8), 0, 4095);

    private GridPosition? DoorInReach()
    {
        foreach (var (house, _, _) in roofs)
            if (walker.Tile.X == house.Door.X && Math.Abs(walker.Tile.Y - house.Door.Y) == 1)
                return house.Door;
        return null;
    }

    private Sprite2D Sprite(string art, Vector2 topLeft, int depth)
    {
        var sprite = new Sprite2D
        {
            Texture = GD.Load<Texture2D>($"res://assets/original/seaside/{art}.png"),
            Position = topLeft, Scale = Vector2.One * 2, Centered = false, ZIndex = depth
        };
        AddChild(sprite);
        return sprite;
    }

    private void BuildWorld(CoastalMap map)
    {
        foreach (var house in map.Houses)
        {
            var top = new Vector2(house.Origin.X, house.Origin.Y) * TileSize;
            var floor = Sprite("inside", top, -3);
            foreach (var item in house.Room.Objects.OfType<InteractiveObjectDefinition>())
            {
                var at = house.World(item.Position);
                var prop = Sprite(item.Id == "kitchen_sink" ? "sink" : item.Id, Vector2.Zero, -2);
                prop.Position = new Vector2(at.X, at.Y + item.Height) * TileSize - Vector2.Down * prop.Texture.GetHeight() * 2;
            }
            var facade = house.Room.Id == "next_door" ? "neighbour" : "cottage";
            var roof = Sprite(facade, top - new Vector2(16, 32), Depth((house.Door.Y + 1) * TileSize));
            roof.Name = facade;
            roofs.Add((house, roof, floor));
        }
        player = Sprite("traveller", Vector2.Zero, 0);
        player.Name = "Traveller";
        character = new(player, PlayerAppearance, PlayerSheetOverride);
    }

    public override void _Process(double delta)
    {
        var dx = Axis("walk_left", "walk_right");
        var dy = Axis("walk_up", "walk_down");
        if (!AnyMovementHeld() && !settings.IsOpen) waitForRelease = false;
        var elapsed = clock.AdvanceRealSeconds(delta);
        traveller.Needs.Advance(elapsed);
        resident.Advance(elapsed);
        if (observing && !settings.IsOpen)
        {
            if (dx != 0 || dy != 0) residentView.Follow(false);
            camera.Position += new Vector2(dx, dy).Normalized() * (float)delta * 430 / camera.Zoom.X;
        }
        else if (!clock.IsPaused && !observing && !waitForRelease)
        {
            // Keep player controls comfortable even while fast-forwarding the calendar.
            if (dx != 0 || dy != 0) threshold = null;
            if (threshold is { } door) ApproachDoor(door, delta);
            else walker.Advance(delta, dx, dy);
        }
        if (!clock.IsPaused) character.Advance(walker, delta);
        interactions.Update(delta, dx != 0 || dy != 0);
        UpdateView(elapsed);
    }

    private static bool AnyMovementHeld() => Input.IsActionPressed("walk_left") || Input.IsActionPressed("walk_right") ||
        Input.IsActionPressed("walk_up") || Input.IsActionPressed("walk_down");
    private static int Axis(string minus, string plus) => (Input.IsActionPressed(plus) ? 1 : 0) - (Input.IsActionPressed(minus) ? 1 : 0);

    // E is an optional short assist. Line up with the opening, then step onto
    // the threshold with the same collision checks as walking. WASD cancels it.
    private void ApproachDoor(GridPosition door, double delta)
    {
        var dx = door.X + .5 - walker.X;
        var dy = door.Y + .5 - walker.Y;
        var align = Math.Abs(dx) > 1e-8;
        var distance = Math.Abs(align ? dx : dy);
        var before = walker.DistanceTravelled;
        walker.Advance(Math.Min(delta, distance / walker.Speed), align ? Math.Sign(dx) : 0, align ? 0 : Math.Sign(dy));
        if (walker.DistanceTravelled == before || (!align && distance <= delta * walker.Speed)) threshold = null;
    }

    private void UpdateView(long elapsed = 0)
    {
        var centre = new Vector2((float)walker.X, (float)walker.Y) * TileSize;
        player.Position = (centre + Vector2.Down * (float)(TileSize * FreeWalker.HalfSize)).Round();
        player.ZIndex = Depth(player.Position.Y);
        var hidden = false;
        foreach (var (house, roof, floor) in roofs)
        {
            roof.Visible = !observing && !house.Contains(walker.Tile);
            floor.Visible = !roof.Visible;
            if (roof.Visible && house.Contains(resident.Actor.Body.Tile)) hidden = true;
        }
        residentView.Update(clock, traveller, elapsed, !hidden);
        if (!observing) camera.Position = centre;
        else if (residentView.Following) camera.Position = residentView.Centre;
        var half = GetViewportRect().Size / (2 * camera.Zoom.X);
        var margin = half.Min(bounds / 2);
        camera.Position = camera.Position.Clamp(margin, bounds - margin);

        var t = clock.Current;
        time.Text = $"DAY {t.TotalGameMinutes / 1440 + 1}    {t.Hour:00}:{t.Minute:00}";
        pause.Text = clock.IsPaused ? "Play" : "Pause";
        foreach (var (speed, button) in speeds)
            button.Modulate = speed == clock.SpeedMultiplier ? Colors.White : new Color("8fabad");
        var target = interactions.Nearby();
        hint.Text = observing ? $"{(residentView.Following ? "FOLLOWING AKI" : "OBSERVING")}    Drag or pan   ·   {KeySettings.KeyLabel("home_camera")} return   ·   Wheel zoom"
            : interactions.IsOpen ? "Click an action   ·   Walk or Esc to close"
            : DoorInReach() is not null ? $"{KeySettings.KeyLabel("interact")}   Step onto threshold"
            : target is not null ? $"{KeySettings.KeyLabel("interact")}   {target.Definition.Name}   ·   Click to interact"
            : $"{KeySettings.KeyLabel("walk_up")} {KeySettings.KeyLabel("walk_left")} {KeySettings.KeyLabel("walk_down")} {KeySettings.KeyLabel("walk_right")}   Walk   ·   {KeySettings.KeyLabel("interact")}   Interact   ·   {KeySettings.KeyLabel("observe")}   Observe   ·   Esc   Controls";
    }

    private void Observe(bool enabled)
    {
        observing = enabled;
        interactions.SetObserving(enabled);
        residentView.Observe(enabled);
        threshold = null;
        character.Advance(walker, 0);
        waitForRelease = true;
        camera.PositionSmoothingEnabled = !enabled;
        UpdateView();
        camera.ResetSmoothing();
    }

    private void TogglePause() => clock.SetPaused(PauseReason.Manual, !clock.PauseReasons.Contains(PauseReason.Manual));

    public override void _UnhandledInput(InputEvent e)
    {
        if (settings.IsOpen) return;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.Escape && interactions.IsOpen) interactions.Close();
            else if (key.Keycode == Key.Escape) settings.Toggle();
            else if (e.IsActionPressed("observe")) Observe(!observing);
            else if (e.IsActionPressed("home_camera")) Observe(false);
            else if (e.IsActionPressed("pause_time")) TogglePause();
            else if (!observing && !clock.IsPaused && (e.IsActionPressed("left_hand") || e.IsActionPressed("right_hand")))
            {
                threshold = null;
                interactions.ShowHand(e.IsActionPressed("left_hand") ? Hand.Left : Hand.Right);
            }
            else if (e.IsActionPressed("interact") && !observing && !clock.IsPaused && !AnyMovementHeld())
            {
                if (interactions.IsOpen) { interactions.Close(); return; }
                var door = DoorInReach();
                if (door is null) interactions.Interact(interactions.Nearby());
                else if (world.HasFreeHand(traveller)) threshold = door;
                else interactions.Notify(new(false, "Free a hand to use the doorway assist."));
            }
            else foreach (var speed in speeds.Keys)
                if (e.IsActionPressed($"speed_{speed}")) clock.SetSpeed(speed);
        }
        if (e is InputEventMouseButton { Pressed: true } mouse)
        {
            if (observing && mouse.ButtonIndex == MouseButton.Left)
                residentView.Select(GetCanvasTransform().AffineInverse() * mouse.Position);
            if (mouse.ButtonIndex is MouseButton.Left or MouseButton.Right && !clock.IsPaused && !observing)
            {
                threshold = null;
                interactions.ClickWorld(GetCanvasTransform().AffineInverse() * mouse.Position);
                return;
            }
            var step = mouse.ButtonIndex switch { MouseButton.WheelUp => .25f, MouseButton.WheelDown => -.25f, _ => 0f };
            camera.Zoom = Vector2.One * Math.Clamp(camera.Zoom.X + step, .75f, 2f);
        }
        if (observing && e is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Middle))
        {
            residentView.Follow(false);
            camera.Position -= motion.Relative / camera.Zoom.X;
        }
    }

    internal static PanelContainer Panel(float x, float y)
    {
        var style = new StyleBoxFlat { BgColor = new("132835ee"), ContentMarginLeft = 12, ContentMarginRight = 12,
            ContentMarginTop = 6, ContentMarginBottom = 6, BorderColor = new("729b90") };
        style.SetCornerRadiusAll(8);
        style.SetBorderWidthAll(1);
        var panel = new PanelContainer { Position = new(x, y) };
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    private void BuildHud()
    {
        settings = new();
        time = new();
        hint = new();
        var bar = Panel(16, 16);
        var row = new HBoxContainer();
        hud.AddChild(bar);
        bar.AddChild(row);
        time.AddThemeColorOverride("font_color", new Color("ffdf99"));
        time.Name = "Clock";
        row.AddChild(time);
        Button AddButton(string text, Action click)
        {
            var button = new Button { Text = text, Flat = true, FocusMode = Control.FocusModeEnum.None,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            button.Pressed += click;
            row.AddChild(button);
            return button;
        }
        pause = AddButton("Pause", TogglePause);
        foreach (var speed in new[] { 1, 2, 4, 8 }) speeds[speed] = AddButton($"{speed}×", () => clock.SetSpeed(speed));
        var help = Panel(16, 487);
        hint.AddThemeFontSizeOverride("font_size", 14);
        hud.AddChild(help);
        help.AddChild(hint);
        var shade = new ColorRect { Color = new Color("111b2988"), Size = new Vector2(960, 540), Visible = false };
        hud.AddChild(shade);
        hud.AddChild(settings);
        settings.VisibilityChanged += () =>
        {
            shade.Visible = settings.IsOpen;
            threshold = null;
            clock.SetPaused(PauseReason.Menu, settings.IsOpen);
            if (!settings.IsOpen) interactions.RefreshBindings();
            waitForRelease = true;
        };
    }
}
