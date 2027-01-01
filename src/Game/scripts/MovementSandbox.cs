using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

public partial class MovementSandbox : Node2D
{
    [ExportGroup("Character preview")]
    [Export(PropertyHint.Range, "0,10,1")] public int PlayerAppearance { get; set; } = 1;
    [Export(PropertyHint.Range, "0,10,1")] public int NeighbourAppearance { get; set; } = 4;
    [Export(PropertyHint.Range, "0,10,1")] public int HanaAppearance { get; set; }
    [Export(PropertyHint.Range, "0,10,1")] public int SachiAppearance { get; set; }
    [Export] public Texture2D? PlayerSheetOverride { get; set; }

    [ExportGroup("Movement")]
    [Export(PropertyHint.Range, "1,8,0.25")] public double WalkingSpeed { get; set; } = 4;

    internal const int TileSize = 32;
    private Vector2 bounds;
    private Household family = null!;
    private WorldContentDocument document = null!;
    private SimulationClock clock => family.Clock;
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
    private readonly List<ResidentView> views = [];
    private readonly Dictionary<string, ResidentView> viewsById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> residentNames = new(StringComparer.Ordinal);
    private ResidentView selected = null!;
    private Label playerNeeds = null!;
    private SeasideLight light = null!;
    private TownAudio audio = null!;
    private int weather;

    public override void _Ready()
    {
        if (pending != null && OS.GetCmdlineUserArgs().Contains("--check-bindings")) PlayerAppearance = NeighbourAppearance = 0;
        // The scene is authoritative even before the next headless export.
        // Furniture, markers and terrain come from the scene; supplies from the compiler.
        CoastalMap map;
        try
        {
            var content = WorldContentJson.Read(Godot.FileAccess.GetFileAsString("res://content/generated/world.json"));
            var scene = GetNode("Town");
            var warnings = scene.Call("paint_warnings").AsStringArray();
            if (warnings.Length > 0) throw new InvalidDataException(warnings[0]);
            document = WorldContentJson.WithTown(content, Json.Stringify(scene.Call("snapshot")));
            var restored = pending;
            pending = null;
            family = restored ?? new Household(document, WalkingSpeed);
            map = family.Map;
            world = family.World;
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
        traveller = family.Player;
        walker = traveller.Body;
        foreach (var person in family.Residents) residentNames[person.Actor.Id] = person.Name;
        BuildWorld(map);
        camera = new() { Name = "Camera", PositionSmoothingEnabled = true, PositionSmoothingSpeed = 18, Zoom = Vector2.One * .75f };
        AddChild(camera);
        AddChild(hud);
        interactions = new(this, hud, world, traveller, clock, residentNames);
        foreach (var person in family.Residents)
        {
            var (art, appearance) = ResidentArt(person);
            var view = new ResidentView(person, world, Sprite(art, Vector2.Zero, 0), appearance, hud, residentNames, family.Roster);
            views.Add(view);
            viewsById[person.Actor.Id] = view;
        }
        // Additional residents join the same cycle in roster order.
        for (var i = 0; i < views.Count; i++)
        {
            var view = views[i];
            var next = views[(i + 1) % views.Count];
            view.Switch.Text = $"{next.Name}  →";
            view.Switch.Pressed += () => SelectResident(next);
        }
        selected = views[0];
        BuildHud();
        BuildFamilyHud();
        light = new(this, map, roofs, [player, .. views.Select(view => view.Sprite)]);
        audio = new();
        AddChild(audio);
        audio.Start(hud, map, world, clock, traveller, [.. family.Residents.Select(resident => resident.Actor)]);
        UpdateView();
        camera.ResetSmoothing();
        GD.Print($"Project Engawa town loaded: {map.Width} × {map.Height}");
    }

    // Newcomers use distinct original placeholder sprites even in a fresh
    // checkout without optional local character sheets.
    private (string Art, int Appearance) ResidentArt(Resident person)
    {
        if (person == family.Aki) return ("aki", NeighbourAppearance);
        if (person == family.Mio) return ("mio", 0);
        if (person == family.Hana) return ("hana", HanaAppearance);
        if (person == family.Sachi) return ("sachi", SachiAppearance);
        // Children use the existing child silhouette, recoloured to their own
        // appearance by ResidentView, so a new child never gets adult artwork.
        if (person.IsChild) return ("mio", person.Appearance);
        return ("aki", person.Appearance);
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

    private Sprite2D Sprite(string art, Vector2 topLeft, int depth, Texture2D? texture = null)
    {
        var sprite = new Sprite2D
        {
            Texture = texture ?? GD.Load<Texture2D>($"res://assets/original/seaside/{art}.png"),
            Position = topLeft, Scale = Vector2.One * 2, Centered = false, ZIndex = depth
        };
        AddChild(sprite);
        return sprite;
    }

    private void BuildWorld(CoastalMap map)
    {
        var town = GetNode("Town");
        var art = GD.Load<GDScript>("res://world/object_art.gd");
        Texture2D Artwork(InteractiveObjectDefinition item) =>
            (Texture2D)art.Call("texture", item.Template, item.Facing).AsGodotObject();
        if (map.OutdoorHouse is { } outdoors)
        {
            foreach (var item in outdoors.Room.Objects.OfType<InteractiveObjectDefinition>())
            {
                var texture = Artwork(item);
                var bottom = (item.Position.Y + item.Height) * TileSize;
                var topLeft = new Vector2(item.Position.X * TileSize, bottom - texture.GetHeight() * 2);
                // Keep a seated character and goods on a surface above the object.
                var depth = Depth(bottom) - (FurnitureCatalog.IsSeat(item.Template) ? 2 : 1);
                var prop = Sprite(item.Template, topLeft, depth, texture);
                prop.Name = "Outdoor_" + item.Id;
            }
        }
        foreach (var house in map.Houses)
        {
            var top = new Vector2(house.Origin.X, house.Origin.Y) * TileSize;
            var interior = town.HasMethod("interior_texture")
                ? town.Call("interior_texture", house.Room.Id).AsGodotObject() as Texture2D : null;
            var floor = Sprite("inside", top, -3, interior);
            foreach (var item in house.Room.Objects.OfType<InteractiveObjectDefinition>())
            {
                var at = house.World(item.Position);
                var prop = Sprite(item.Template, Vector2.Zero, -2, Artwork(item));
                // Only the back row can rise into the outer wall. A tall panel
                // elsewhere would paint over a one-cell doorway directly behind it.
                var height = item.IsPartition && item.Position.Y > 0 ? TileSize : prop.Texture.GetHeight() * 2;
                prop.Position = new Vector2(at.X, at.Y + item.Height) * TileSize - Vector2.Down * height;
                prop.Reparent(floor, false);
                prop.Scale = new(1, height / (2f * prop.Texture.GetHeight()));
                prop.Position = (prop.Position - top) / 2;
                prop.ZIndex = 1;
            }
            var nextDoor = house.Room.Id == "next_door";
            var facade = nextDoor ? "neighbour" : house.Room.Id == "engawa_cottage_kitchen" ? "cottage" : house.Room.Id;
            var texture = town.Call("house_texture", house.Room.Id).AsGodotObject() as Texture2D ?? FacadeFallback(facade);
            var roof = Sprite(facade, top - new Vector2(16, 32), Depth((house.Door.Y + 1) * TileSize), texture);
            roof.Name = facade;
            roofs.Add((house, roof, floor));
        }
        player = Sprite("traveller", Vector2.Zero, 0);
        player.Name = "Traveller";
        character = new(player, PlayerAppearance, PlayerSheetOverride);
    }

    private static Texture2D FacadeFallback(string art)
    {
        var path = art == "third_cottage" ? "res://assets/original/locales/cottage_farmhouse.png"
            : $"res://assets/original/seaside/{art}.png";
        if (!ResourceLoader.Exists(path)) path = "res://assets/original/seaside/neighbour.png";
        return GD.Load<Texture2D>(path);
    }

    public override void _Process(double delta)
    {
        var dx = Axis("walk_left", "walk_right");
        var dy = Axis("walk_up", "walk_down");
        if (!AnyMovementHeld() && !settings.IsOpen) waitForRelease = false;
        var elapsed = family.Advance(delta);
        if (observing && !settings.IsOpen)
        {
            if (dx != 0 || dy != 0) selected.Follow(false);
            camera.Position += new Vector2(dx, dy).Normalized() * (float)delta * 430 / camera.Zoom.X;
        }
        else if (!clock.IsPaused && !observing && !waitForRelease)
        {
            // Keep player controls comfortable even while fast-forwarding the calendar.
            if (dx != 0 || dy != 0) { threshold = null; family.StopActivity(); }
            if (threshold is { } door) ApproachDoor(door, delta);
            else walker.Advance(delta, dx, dy);
        }
        if (!clock.IsPaused) character.Advance(walker, delta);
        interactions.Update(delta, dx != 0 || dy != 0);
        UpdateView(elapsed);
        audio.Update(delta, camera.GetScreenCenterPosition(), settings.IsOpen || dialogue.Visible || interactions.IsOpen);
        light.Update(clock, camera, delta, weather, !observing && roofs.Any(r => !r.Roof.Visible));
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
        if (family.PlayerSeatPlace is { } seat) player.Position = SeatedFeet(seat);
        player.ZIndex = Depth(player.Position.Y);
        foreach (var (house, roof, floor) in roofs)
        {
            roof.Visible = !observing && !house.Contains(walker.Tile);
            floor.Visible = !roof.Visible;
        }
        foreach (var view in views)
        {
            var hidden = false;
            foreach (var (house, roof, _) in roofs)
                if (roof.Visible && house.Contains(view.Resident.Actor.Body.Tile)) { hidden = true; break; }
            view.Update(clock, elapsed, !hidden);
        }
        playerNeeds.Visible = !observing;
        if (playerNeeds.Visible)
            playerNeeds.Text = $"Hunger {traveller.Needs.Hunger:0}  Thirst {traveller.Needs.Thirst:0}  Tired {traveller.Needs.Fatigue:0}  Bored {traveller.Needs.Boredom:0}  Lonely {traveller.Needs.Loneliness:0}";
        UpdateFamilyHud();
        // Leave sight of the beach above the hand HUD on the cottage path.
        if (!observing) camera.Position = centre + Vector2.Down * (42 / camera.Zoom.Y);
        else if (selected.Following) camera.Position = selected.Centre;
        var half = GetViewportRect().Size / (2 * camera.Zoom.X);
        var margin = half.Min(bounds / 2);
        camera.Position = camera.Position.Clamp(margin, bounds - margin);

        var t = clock.Current;
        time.Text = $"DAY {t.TotalGameMinutes / 1440 + 1}    {t.Hour:00}:{t.Minute:00}";
        pause.Text = clock.IsPaused ? "Play" : "Pause";
        foreach (var (speed, button) in speeds)
            button.Modulate = speed == clock.SpeedMultiplier ? Colors.White : new Color("8fabad");
        var target = interactions.Nearby();
        if (family.BorrowedId != null && !observing && !interactions.IsOpen && target == null && DoorInReach() == null)
        {
            hint.Text = "Borrowed · Return Aki’s coral mug to his table";
            return;
        }
        hint.Text = observing ? $"{(selected.Following ? $"FOLLOWING {selected.Name.ToUpperInvariant()}" : "OBSERVING")}    Drag or pan   ·   {KeySettings.KeyLabel("home_camera")} return   ·   Wheel zoom"
            : interactions.IsOpen ? "Click an action   ·   Walk or Esc to close"
            : DoorInReach() is not null ? $"{KeySettings.KeyLabel("interact")}   Step onto threshold"
            : target is not null ? $"{KeySettings.KeyLabel("interact")}   {target.Definition.Name}   ·   Click to interact"
            : $"{KeySettings.KeyLabel("walk_up")} {KeySettings.KeyLabel("walk_left")} {KeySettings.KeyLabel("walk_down")} {KeySettings.KeyLabel("walk_right")}   Walk   ·   {KeySettings.KeyLabel("interact")}   Interact   ·   {KeySettings.KeyLabel("observe")}   Observe   ·   Esc   Controls";
    }

    // The walker stays at the approach marker; only the picture sits on the seat.
    internal static Vector2 SeatedFeet(GridPosition cell) => new((cell.X + .5f) * TileSize, (cell.Y + .8f) * TileSize);

    private void Observe(bool enabled)
    {
        observing = enabled;
        interactions.SetObserving(enabled);
        selected = views[0];
        for (var i = 0; i < views.Count; i++) views[i].Observe(enabled, i == 0);
        threshold = null;
        character.Advance(walker, 0);
        waitForRelease = true;
        camera.PositionSmoothingEnabled = !enabled;
        UpdateView();
        camera.ResetSmoothing();
    }

    private void SelectResident(ResidentView view)
    {
        selected.Observe(true, false);
        selected = view;
        selected.Observe(true);
        selected.Follow(true);
    }

    private void TogglePause()
    {
        clock.SetPaused(PauseReason.Manual, !clock.PauseReasons.Contains(PauseReason.Manual));
        audio.Cue(clock.IsPaused ? "pause" : "resume");
    }

    private void Speed(int speed)
    {
        clock.SetSpeed(speed);
        audio.Cue("speed_change");
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (settings.IsOpen) return;
        if (dialogue.Visible)
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) EndChat();
            return;
        }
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
                if (e.IsActionPressed($"speed_{speed}")) Speed(speed);
        }
        if (e is InputEventMouseButton { Pressed: true } mouse)
        {
            var at = GetCanvasTransform().AffineInverse() * mouse.Position;
            if (mouse.ButtonIndex == MouseButton.Left)
            {
                ResidentView? hit = null;
                foreach (var view in views)
                    if (view.Sprite.Visible && view.Hit(at) && (hit is null || view.Sprite.ZIndex >= hit.Sprite.ZIndex)) hit = view;
                if (hit != null && observing) { SelectResident(hit); return; }
                if (hit != null && Talk(hit.Resident)) return;
            }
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
            selected.Follow(false);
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
        hint = new() { Name = "Hint" };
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
            button.Pressed += () => { if (!dialogue.Visible && !settings.IsOpen) click(); };
            row.AddChild(button);
            return button;
        }
        pause = AddButton("Pause", TogglePause);
        foreach (var speed in new[] { 1, 2, 4, 8 }) speeds[speed] = AddButton($"{speed}×", () => Speed(speed));
        AddButton("Save", SaveGame).Name = "SaveGame";
        AddButton("Load", LoadGame).Name = "LoadGame";
        var conditions = new OptionButton { Name = "Weather", FocusMode = Control.FocusModeEnum.None, TooltipText = "Preview weather" };
        foreach (var sky in new[] { "Auto", "Clear", "Rain", "Mist" }) conditions.AddItem(sky);
        conditions.ItemSelected += index => weather = (int)index;
        row.AddChild(conditions);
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
