using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

/// <summary>Shows physical locations and submits actions. Only PhysicalWorld moves items.</summary>
internal sealed class InteractionHud
{
    private readonly PhysicalWorld world;
    private readonly Node2D scene;
    private readonly Person person;
    private readonly SimulationClock clock;
    private readonly IReadOnlyDictionary<string, string> people;
    private readonly Dictionary<string, Sprite2D> props = [];
    private readonly Dictionary<string, Texture2D> icons = [];
    private readonly Dictionary<Hand, Button> hands = [];
    private readonly PanelContainer bar = MovementSandbox.Panel(546, 469);
    private readonly PanelContainer menu = MovementSandbox.Panel(590, 64);
    private readonly PanelContainer toast = MovementSandbox.Panel(16, 427);
    private readonly VBoxContainer rows = new();
    private readonly Label notice = new() { Name = "ActionResult" };
    private readonly Label heading = new();
    private readonly Label detail = new();
    private readonly Button equipment;
    private Station? focus;
    private Hand active;
    private bool handMenu;
    private double remaining;
    private long revision;
    public bool IsOpen => menu.Visible;

    public InteractionHud(Node2D scene, CanvasLayer hud, PhysicalWorld world, Person person, SimulationClock clock,
        IReadOnlyDictionary<string, string>? people = null)
    {
        this.scene = scene;
        this.world = world;
        this.person = person;
        this.clock = clock;
        this.people = people ?? new Dictionary<string, string>();
        foreach (var item in world.Items)
        {
            var art = item.Definition.Art;
            if (!icons.ContainsKey(art)) icons[art] = GD.Load<Texture2D>($"res://assets/original/seaside/{art}.png");
            var prop = new Sprite2D { Name = $"Item_{item.Id}", Texture = icons[art], Scale = Vector2.One * 2, ZIndex = -1 };
            props.Add(item.Id, prop);
            scene.AddChild(prop);
        }

        var handRow = new HBoxContainer();
        bar.AddChild(handRow);
        foreach (var hand in new[] { Hand.Left, Hand.Right })
        {
            var button = MakeButton($"{hand}Hand", "", () => ShowHand(hand));
            button.CustomMinimumSize = new(184, 42);
            button.ClipText = true;
            hands.Add(hand, button);
            handRow.AddChild(button);
        }
        menu.Visible = false;
        menu.Name = "ActionMenu";
        menu.CustomMinimumSize = new(354, 0);
        var layout = new VBoxContainer();
        var title = new HBoxContainer();
        heading.AddThemeColorOverride("font_color", new Color("ffdf99"));
        heading.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        title.AddChild(heading);
        title.AddChild(MakeButton("CloseMenu", "Close", Close));
        layout.AddChild(title);
        detail.AddThemeFontSizeOverride("font_size", 13);
        detail.AddThemeColorOverride("font_color", new Color("a9d8ce"));
        layout.AddChild(detail);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(rows);
        layout.AddChild(scroll);
        rows.MinimumSizeChanged += () =>
        {
            scroll.CustomMinimumSize = new(0, Math.Min(rows.GetCombinedMinimumSize().Y, 280));
            menu.ResetSize();
        };
        menu.AddChild(layout);
        equipment = MakeButton("Wearing", "", () => ShowHand(FreeHand()));
        equipment.Position = new(750, 16);
        equipment.CustomMinimumSize = new(194, 34);
        toast.AddChild(notice);
        toast.Visible = false;
        hud.AddChild(bar);
        hud.AddChild(menu);
        hud.AddChild(equipment);
        hud.AddChild(toast);
        Refresh();
    }

    private static Button MakeButton(string name, string text, Action onClick)
    {
        var button = new Button { Name = name, Text = text, Alignment = HorizontalAlignment.Left,
            FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeConstantOverride("icon_max_width", 24);
        button.AddThemeConstantOverride("h_separation", 8);
        button.Pressed += onClick;
        return button;
    }

    private static string Describe(PhysicalItem item) => item.Contents is { } v
        ? $"{item.Definition.Name}   {v.VolumeMl}/{v.CapacityMl} ml" : item.Definition.Name;

    private void Refresh()
    {
        revision = world.Revision;
        foreach (var prop in props.Values) prop.Visible = false;
        foreach (var item in world.Items)
        {
            if (item.Place is not Placed { Stored: false } p) continue;
            var prop = props[item.Id];
            var origin = p.Station.Origin;
            var size = new Vector2(p.Station.Furniture.Width, p.Station.Furniture.Height);
            var offset = p.Station.Furniture.Template == "counter"
                ? size.X > size.Y ? new Vector2((p.Slot + .5f) / 4, .03f) : new Vector2(.5f, (p.Slot + .25f) / 4)
                : new Vector2(.28f + .44f * (p.Slot % 2), .21f + .37f * (p.Slot / 2));
            prop.ZIndex = p.Station.House.IsOutdoor
                ? MovementSandbox.Depth((origin.Y + size.Y) * MovementSandbox.TileSize) : -1;
            prop.Position = ((new Vector2(origin.X, origin.Y) + size * offset) * MovementSandbox.TileSize).Round();
            prop.Visible = true;
        }
        foreach (var (hand, button) in hands)
        {
            var item = world.InHand(person, hand);
            var key = KeySettings.KeyLabel(hand == Hand.Left ? "left_hand" : "right_hand");
            button.Text = world.Linked(person, hand) ? $"{key}   Holding hands" : item is null ? $"{key}   {hand} hand\nEmpty" : $"{key}   {hand} hand\n{Describe(item)}";
            button.Icon = item is null ? null : icons[item.Definition.Art];
            button.TooltipText = item is null ? "View hand and equipment" : $"{Describe(item)} · Click for actions";
        }
        var worn = Equipped().ToArray();
        equipment.Visible = bar.Visible && worn.Length > 0;
        equipment.Text = worn.Length == 1 ? $"Wearing  ·  {worn[0].Definition.Name}" : $"Wearing  ·  {worn.Length} items";
        equipment.Icon = worn.Length > 0 ? icons[worn[0].Definition.Art] : null;
    }

    private IEnumerable<PhysicalItem> Equipped() => world.Items.Where(i => i.Place is Worn w && w.PersonId == person.Id);

    private Hand FreeHand() => !world.HandFree(person, active) && world.HasFreeHand(person)
        ? active == Hand.Left ? Hand.Right : Hand.Left : active;

    public Station? Nearby()
    {
        Station? nearest = null;
        var distance = double.PositiveInfinity;
        foreach (var station in world.Stations)
        {
            var d = station.DistanceTo(person);
            if (d >= distance || !world.CanReach(person, station)) continue;
            distance = d;
            nearest = station;
        }
        return nearest;
    }

    public void ShowHand(Hand hand)
    {
        if (clock.IsPaused || !bar.Visible) return;
        if (IsOpen && handMenu && active == hand) { Close(); return; }
        active = hand;
        handMenu = true;
        focus = Nearby();
        BuildMenu();
    }

    public void Interact(Station? station)
    {
        if (clock.IsPaused || !bar.Visible) return;
        if (station is null) { ShowHand(active); return; }
        if (!world.CanReach(person, station)) { Close(); Notify(new(false, "Move closer first.")); return; }
        focus = station;
        handMenu = false;
        BuildMenu();
    }

    public void ClickWorld(Vector2 position)
    {
        foreach (var station in world.Stations)
        {
            var origin = station.Origin;
            var size = new Vector2(station.Furniture.Width, station.Furniture.Height);
            if (!station.House.Contains(person.Body.Tile) ||
                !new Rect2(new Vector2(origin.X, origin.Y), size).HasPoint(position / MovementSandbox.TileSize)) continue;
            Interact(station);
            return;
        }
        Close();
    }

    public void Close() => menu.Visible = false;

    public void SetObserving(bool observing)
    {
        bar.Visible = !observing;
        Close();
        remaining = 0;
        Refresh();
    }

    public void Update(double delta, bool walking)
    {
        if (IsOpen && (clock.IsPaused || walking)) Close();
        if (revision != world.Revision)
        {
            Refresh();
            if (IsOpen) BuildMenu();
        }
        remaining -= delta;
        toast.Visible = remaining > 0;
    }

    public void RefreshBindings() => Refresh();

    public void Notify(Outcome result)
    {
        toast.Position = bar.Visible ? new(16,427) : new(375,427);
        remaining = 2.7;
        notice.Text = result.Message;
        notice.AddThemeColorOverride("font_color", new Color(result.Success ? "a0ead1" : "ffb69e"));
        toast.ResetSize();
    }

    private void Offer(string label, Command command, PhysicalItem? item = null)
    {
        var preview = world.Preview(person, command);
        var button = MakeButton($"{command.Verb}_{command.Hand}_{command.ItemId}", label, () =>
        {
            if (!IsOpen || clock.IsPaused || !bar.Visible) return;
            var result = world.Execute(person, command);
            Notify(result);
            Refresh();
            BuildMenu();
        });
        button.CustomMinimumSize = new(0, 30);
        button.ClipText = true;
        if (item is not null) button.Icon = icons[item.Definition.Art];
        if (!preview.Success)
        {
            button.Disabled = true;
            button.TooltipText = preview.Message;
            button.Text += "  ·  " + preview.Message;
            button.AddThemeColorOverride("font_disabled_color", new Color("b8acaa"));
        }
        rows.AddChild(button);
    }

    private void BuildMenu()
    {
        // Keep the table and character visible even when the camera is clamped at the coast.
        var at = new Vector2((float)person.Body.X, (float)person.Body.Y) * MovementSandbox.TileSize;
        if (focus is not null)
            at = new Vector2(focus.Origin.X + focus.Furniture.Width / 2f, focus.Origin.Y) * MovementSandbox.TileSize;
        menu.Position = new((scene.GetCanvasTransform() * at).X > 480 ? 16 : 590, 64);
        foreach (var old in rows.GetChildren()) { rows.RemoveChild(old); old.QueueFree(); }
        var hand = handMenu ? active : FreeHand();
        var held = world.InHand(person, hand);
        heading.Text = handMenu ? $"{hand} hand" : focus!.Definition.Name;
        detail.Text = handMenu ? held is null ? world.Linked(person, hand) ? "Holding hands" : "Empty hand" : Describe(held) + OwnerLabel(held.Owner)
            : !world.HasFreeHand(person) ? "Both hands full  ·  set something down first" : $"Picking up with your {hand.ToString().ToLowerInvariant()} hand";
        if (handMenu)
        {
            if (held is not null)
            {
                if (held.Contents is { } cup)
                {
                    Offer(cup.VolumeMl > 0 ? $"Drink {Math.Min(50, cup.VolumeMl)} ml" : "Drink", new(Verb.Drink, hand, held.Id, AmountMl: 50));
                    var other = world.InHand(person, hand == Hand.Left ? Hand.Right : Hand.Left);
                    if (other?.Contents is { } into)
                    {
                        var amount = Math.Min(100, Math.Min(cup.VolumeMl, into.CapacityMl - into.VolumeMl));
                        Offer(amount > 0 ? $"Pour {amount} ml into {other.Definition.Name}" : "Pour", new(Verb.Pour, hand, held.Id, TargetId: other.Id), other);
                    }
                }
                if (held.Definition.Edible) Offer($"Eat {held.Definition.Name}", new(Verb.Eat, hand, held.Id));
                if (held.Definition.Wear is { } slot) Offer($"Wear on {slot}", new(Verb.Wear, hand, held.Id));
                Offer("Move to other hand", new(Verb.SwitchHand, hand, held.Id));
            }
            foreach (var worn in Equipped()) Offer($"Remove {worn.Definition.Name}", new(Verb.Remove, hand, worn.Id), worn);
        }
        if (focus is not null) StationActions(focus, hand);
        if (rows.GetChildCount() == 0) rows.AddChild(new Label { Text = focus is null
            ? "Approach a surface or cupboard."
            : focus.Definition.Tap ? "Hold a cup to fill it here." : "Nothing here yet." });
        menu.Visible = true;
        menu.ResetSize();
    }

    private string OwnerLabel(string? owner) => owner is null || owner == person.Id ? ""
        : "  ·  " + (people.TryGetValue(owner, out var name) ? name : owner) + "’s";

    private void StationActions(Station station, Hand pickup)
    {
        var fixture = station.Definition;
        var open = world.IsOpen(station);
        foreach (var hand in hands.Keys)
        {
            if (handMenu && hand != active) continue;
            var item = world.InHand(person, hand);
            if (item is null) continue;
            var label = handMenu || world.HasFreeHand(person) ? item.Definition.Name : $"{item.Definition.Name} ({hand})";
            if (fixture.Tap && item.Contents is { } cup)
            {
                Offer($"Fill {label}  ·  {cup.CapacityMl} ml", new(Verb.Fill, hand, item.Id, station), item);
                if (cup.VolumeMl > 0) Offer($"Empty {label} here", new(Verb.Empty, hand, item.Id, station), item);
            }
            if (fixture.SurfaceSlots > 0) Offer($"Set down {label}", new(Verb.Place, hand, item.Id, station), item);
            if (open) Offer($"Store {label}", new(Verb.Store, hand, item.Id, station), item);
        }
        if (fixture.StorageSlots > 0)
        {
            var noun = station.Furniture.Template == "wardrobe" ? "wardrobe" : "cupboard";
            Offer((open ? "Close " : "Open ") + noun, new(open ? Verb.Close : Verb.Open, pickup, Station: station));
        }
        if (handMenu && world.InHand(person, active) is not null) return;
        var available = world.Items.Where(i => i.Place is Placed p && p.Station == station && (!p.Stored || open));
        foreach (var group in available.GroupBy(i => i.Definition.Edible && i.Place is Placed { Stored: true } ? (i.Definition.Id, i.Owner) : (i.Id, i.Owner)))
        {
            var item = group.First();
            var count = group.Count();
            Offer($"Take {Describe(item)}" + (count > 1 ? $"   ·   {count} left" : ""), new(Verb.Take, pickup, item.Id, station), item);
        }
    }
}
