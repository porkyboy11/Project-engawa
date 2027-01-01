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
    private readonly IReadOnlyDictionary<string, string> people;
    private readonly PopulationRoster roster;
    private readonly string profileText;
    private readonly bool tracksMug;
    private long lastReport = -1;
    public Sprite2D Sprite => sprite;
    public Resident Resident => resident;
    public string Name => resident.Name;
    public Button Switch { get; } = new() { Flat = true, FocusMode = Control.FocusModeEnum.None };
    private readonly Sprite2D book;
    public bool Following { get; private set; }
    public Vector2 Centre => sprite.Position - Vector2.Down * 8;

    public ResidentView(Resident resident, PhysicalWorld world, Sprite2D sprite, int appearance, CanvasLayer hud,
        IReadOnlyDictionary<string, string> people, PopulationRoster roster)
    {
        this.resident = resident;
        this.world = world;
        this.sprite = sprite;
        this.people = people;
        this.roster = roster;
        profileText = $"{StageLine(resident.Profile)}\nHome   {HomeName(resident.HomeRoomId)}   ·   Household: {HouseholdLine(resident)}\n" +
            $"Ties   {TieLine(resident)}\n";
        // Only the household that owns the coral mug compares belief with its
        // actual location. Other residents never see that dollhouse report.
        tracksMug = resident.Profile.OwnerIds.Contains("neighbour");
        var first = resident.Actor.Id == ResidentProfiles.Aki.Id;
        // Display names can repeat and include punctuation. Never use an
        // authored name as a Godot path or as the identity of a resident.
        var authored = resident.IsAuthored;
        var key = authored ? "Resident_" + resident.Actor.Id : resident.Name;
        sprite.Name = key;
        report.Name = first ? "ResidentReport" : key + "Report";
        follow.Name = "Follow" + key;
        Switch.Name = key + "Switch";
        if (resident.IsChild) hud.AddChild(new Label { Name = key + "HiddenNeeds", Visible = false });
        // Local numbered walk sheets are adult-sized. Children use the small
        // silhouette and their appearance number selects a clothing palette.
        animation = new(sprite, resident.IsChild ? 0 : appearance, null);
        if (authored && sprite.Hframes == 1) ApplyOutfit(sprite, appearance, resident.IsChild);
        book = new() { Texture = GD.Load<Texture2D>("res://assets/original/seaside/almanac.png"), Visible = false, Position = new(5, -7) };
        sprite.AddChild(book);
        panel.Name = first ? "ResidentInspector" : key + "Inspector";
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
        Switch.Text = "Next  →";
        nav.AddChild(Switch);
        report.AddThemeFontSizeOverride("font_size", 13);
        report.AddThemeColorOverride("font_color", new Color("e4f2ed"));
        report.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        report.CustomMinimumSize = new(278, 0);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        report.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(report);
        box.AddChild(scroll);
        report.MinimumSizeChanged += () => scroll.CustomMinimumSize = new(0, Math.Min(340, report.GetCombinedMinimumSize().Y));
        var title = new Label { Name = first ? "ResidentTitle" : key + "Title", Text = TitleFor(resident),
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        title.AddThemeFontSizeOverride("font_size", 13);
        title.AddThemeColorOverride("font_color", new Color("ffdf99"));
        box.AddChild(title);
        box.MoveChild(title, 0);
        hud.AddChild(panel);

        bubble.Name = key + "Thought";
        bubble.MouseFilter = Control.MouseFilterEnum.Ignore;
        thought.AddThemeFontSizeOverride("font_size", 14);
        thought.AddThemeColorOverride("font_color", new Color("ffdf99"));
        bubble.AddChild(thought);
        hud.AddChild(bubble);
        Follow(false);
    }

    // Optional local sheets are not part of a checkout. Recolour just the
    // shirt tones on the original 16×24 body, never skin or outlines. The
    // authored child fallback reuses Mio's silhouette, so recolour only her
    // yellow dress tones and leave the original Mio untouched.
    private static void ApplyOutfit(Sprite2D sprite, int appearance, bool child)
    {
        string[] shirts = ["c16a54", "789750", "557daa", "c68a40", "876697", "498e80",
            "b15b79", "617495", "997251", "937caa", "4f918f"];
        var shirt = new Color(shirts[Math.Clamp(appearance, 0, shirts.Length - 1)]);
        // The headless renderer can return the shared imported image. Never
        // recolour the source that Mio or a later newcomer will sample.
        var image = (Image)sprite.Texture.GetImage().Duplicate();
        if (image.IsCompressed() && image.Decompress() != Error.Ok) return;
        (uint From, Color To)[] palette = child
            ? [(0xffce51ff, shirt), (0xef993cff, shirt.Darkened(.32f)), (0xfff1adff, shirt.Lightened(.42f))]
            : [(0x31928dff, shirt), (0x205264ff, shirt.Darkened(.38f))];
        for (var y = 0; y < image.GetHeight(); y++)
        for (var x = 0; x < image.GetWidth(); x++)
        {
            var pixel = image.GetPixel(x, y).ToRgba32();
            foreach (var (from, to) in palette)
                if (pixel == from) { image.SetPixel(x, y, to); break; }
        }
        sprite.Texture = ImageTexture.CreateFromImage(image);
    }

    private string TitleFor(Resident resident)
    {
        var name = resident.Name.ToUpperInvariant();
        if (resident.Actor.Id == ResidentProfiles.Aki.Id) return $"{name}    /    MIO'S FATHER";
        if (resident.Actor.Id == ResidentProfiles.Mio.Id) return $"{name}    /    AKI'S DAUGHTER";
        // Only an authored parent link gives another child a family title.
        if (resident.IsChild)
        {
            var parents = roster.Profiles
                .Where(p => p.Id != resident.Actor.Id && roster.HasTie(p.Id, "parent", resident.Actor.Id))
                .Select(p => p.Name.ToUpperInvariant()).ToArray();
            if (parents.Length > 0)
            {
                var joined = string.Join(" & ", parents);
                return $"{name}    /    {joined}{Possessive(joined)} CHILD";
            }
        }
        return $"{name}    /    {Words(resident.HomeRoomId)}";
    }

    private static string Possessive(string name) => name.EndsWith('s') || name.EndsWith('S') ? "'" : "'S";

    private static string Words(string id) => string.Join(' ', id.Split('_', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    private static string HomeName(string id)
    {
        if (id == "engawa_cottage_kitchen") return "Player’s cottage";
        if (id == "__outdoors") return "Outside";
        var words = id.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? id
            : string.Join(' ', words.Select(word => char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant()));
    }

    // The inspector is an author/debug view: stage, age and occupation come
    // from the compiled profile, never from a resident's name or sprite.
    private static string StageLine(ResidentProfile profile)
    {
        var stage = string.IsNullOrWhiteSpace(profile.LifeStage) ? "adult" : profile.LifeStage.Trim().ToLowerInvariant();
        var parts = new List<string> { char.ToUpperInvariant(stage[0]) + stage[1..] };
        if (profile.Age > 0) parts.Add($"Age {profile.Age}");
        if (!string.IsNullOrWhiteSpace(profile.Occupation)) parts.Add(profile.Occupation.Trim());
        return string.Join("   ·   ", parts);
    }

    private string HouseholdLine(Resident resident)
    {
        var members = roster.Profiles
            .Where(p => p.HomeRoomId == resident.HomeRoomId && p.Id != "traveller" && !string.IsNullOrWhiteSpace(p.Name))
            .Select(p => p.Name).ToArray();
        return members.Length > 0 ? string.Join(", ", members) : resident.Name;
    }

    // Keep the resident's own side of the link short enough for the HUD.
    private string TieLine(Resident resident)
    {
        var id = resident.Actor.Id;
        var links = new List<string>();
        foreach (var tie in roster.Ties)
        {
            if (tie.FromId != id && tie.ToId != id) continue;
            var forward = tie.FromId == id;
            var other = forward ? tie.ToId : tie.FromId;
            var name = PersonName(other);
            if (people.Count(p => p.Value == name) > 1) name += $" ({other})";
            var role = tie.Kind switch
            {
                "parent" => forward ? "parent of" : "child of",
                "grandparent" => forward ? "grandparent of" : "grandchild of",
                "caregiver" => forward ? "caregiver for" : "cared for by",
                _ => $"{tie.Kind} of"
            };
            links.Add($"{role} {name}");
        }
        return links.Count == 0 ? "None recorded" : string.Join(" · ", links);
    }

    private string PersonName(string id) => id == "traveller" ? "Player" : people.TryGetValue(id, out var name) ? name : id;

    private static string RoomName(string id) => id switch
    {
        "next_door" => "Home",
        "__outdoors" => "Outside",
        "engawa_cottage_kitchen" => "Player’s cottage",
        _ => string.Join(' ', id.Split('_', StringSplitOptions.RemoveEmptyEntries)) is { Length: > 0 } words
            ? char.ToUpperInvariant(words[0]) + words[1..].ToLowerInvariant() : id
    };

    public void Observe(bool enabled, bool selected = true)
    {
        panel.Visible = enabled && selected;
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

    public void Update(SimulationClock clock, long elapsed, bool visibleToCamera)
    {
        var body = resident.Actor.Body;
        if (elapsed > 0) animation.Advance(body, (double)elapsed / SimulationClock.DefaultTicksPerRealSecond);
        var x = Mathf.Lerp(resident.PreviousX, body.X, clock.TickFraction);
        var y = Mathf.Lerp(resident.PreviousY, body.Y, clock.TickFraction);
        sprite.Position = (new Vector2((float)x, (float)y) * MovementSandbox.TileSize + Vector2.Down * 8).Round();
        if (resident.SleepingPlace is { } bed)
            sprite.Position = new Vector2(bed.X + 1, bed.Y + (resident.IsChild ? 1.55f : 1.95f)) * MovementSandbox.TileSize;
        else if (resident.SeatPlace is { } seat)
            sprite.Position = MovementSandbox.SeatedFeet(seat);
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
        if (!panel.Visible || lastReport == clock.Ticks) return;
        lastReport = clock.Ticks;
        var needs = resident.Actor.Needs;
        var left = world.InHand(resident.Actor, Hand.Left);
        var right = world.InHand(resident.Actor, Hand.Right);
        var hands = string.Join(" + ", new[] { left?.Definition.Name, right?.Definition.Name,
            world.Link?.Leader == resident.Actor.Id || world.Link?.Follower == resident.Actor.Id ? "Holding hands" : null }.OfType<string>());
        var walking = world.Link?.Follower == resident.Actor.Id;
        var leader = world.Link?.Leader;
        var goal = walking ? leader == "traveller" ? "Walk with you"
            : resident.Actor.Id == ResidentProfiles.Mio.Id && leader == ResidentProfiles.Aki.Id ? "Walk with Dad"
            : $"Walk with {PersonName(leader ?? "")}" : resident.Goal;
        var page = resident.Preferences.Reading > 0 ? $"  ·  p.{resident.Page}" : "";
        var text = $"Hunger {needs.Hunger:0.0}    ·    Thirst {needs.Thirst:0.0}\n" +
            $"Tired {needs.Fatigue:0}  ·  Bored {needs.Boredom:0}  ·  Lonely {needs.Loneliness:0}\n" +
            $"{resident.Interest}  ·  Chats {resident.Conversations}{page}\n" +
            $"Goal   {goal}\nPlan   {(walking ? "Follow · holding hands" : resident.Plan)}\n{resident.Reason}\n{resident.Alternative}\n";
        text += "\n" + profileText;
        if (tracksMug)
        {
            var mug = world.Items.FirstOrDefault(i => i.Id == "neighbour_cup");
            var belief = resident.Memory.Known.FirstOrDefault(s => s.ItemId == "neighbour_cup");
            var hand = right?.Id == "neighbour_cup" ? right : left ?? right;
            var memory = hand?.Id == "neighbour_cup" ? "In my hand" : belief is null ? "Unknown" : belief.Stored ? "Cupboard" : "Home table";
            var actual = mug?.Place switch
            {
                Held h => h.PersonId == "traveller" ? "Player’s hand" : h.PersonId == "mio" ? "Mio’s hand" : $"{PersonName(h.PersonId)}’s hand",
                Placed p => RoomName(p.Station.House.Room.Id) + " " + (p.Station.Furniture.Template switch
                {
                    "kitchen_sink" => "cupboard",
                    "counter" => "counter",
                    "wardrobe" => "wardrobe",
                    _ => p.Stored ? "cupboard" : "table"
                }),
                _ => "Unknown"
            };
            text += $"\nCoral mug   /   belief vs reality\n{resident.Name} thinks   {memory}\nActual   {actual}\nHand   {(hands.Length > 0 ? hands : "Empty")}\n";
        }
        else text += $"\nHand   {(hands.Length > 0 ? hands : "Empty")}\n";
        text += $"Last setback   {resident.LastFailure}\nDrinks {resident.Drinks}   ·   Meals {resident.Meals}   ·   Checks {resident.Inspections}";
        if (resident.KnowsPlaces) text += "\n\nPlaces\n" + resident.DestinationReport.Replace(" | ", "\n");
        if (resident.KnownPublicTaps > 0) text += $"\nPublic taps found   {resident.KnownPublicTaps}";
        report.Text = text;
        panel.ResetSize();
    }
}
