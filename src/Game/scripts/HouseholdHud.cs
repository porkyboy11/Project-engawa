using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

public partial class MovementSandbox
{
    private static Household? pending;
    private PanelContainer dialogue = null!;
    private Label speech = null!;
    private Button hold = null!, nearby = null!, activity = null!, borrow = null!;
    private Resident? speaking;
    private Line2D joined = null!;
    // The 4.0 household-v1.json is left untouched on disk: multi-household
    // saves use the version-2 roster format under their own filename.
    private static string SavePath => ProjectSettings.GlobalizePath(OS.GetCmdlineUserArgs().Contains("--check-bindings")
        ? $"user://household-test-{OS.GetProcessId()}.json" : "user://household-v2.json");

    private void SaveGame()
    {
        if (dialogue.Visible || settings.IsOpen) return;
        try
        {
            var path = SavePath;
            File.WriteAllText(path + ".tmp", family.SaveJson());
            if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
            else File.Move(path + ".tmp", path);
            Result(true, "Saved this moment · " + time.Text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Result(false, "Could not write the save."); }
    }

    private void LoadGame()
    {
        if (dialogue.Visible || settings.IsOpen) return;
        try
        {
            if (!File.Exists(SavePath)) { Result(false, "No saved day yet."); return; }
            pending = Household.Load(document, File.ReadAllText(SavePath), WalkingSpeed);
            if (GetTree().ReloadCurrentScene() != Error.Ok) { pending = null; Result(false, "Could not reopen this scene."); }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            pending = null;
            Result(false, "Damaged save or different town. Day unchanged.");
        }
    }

    private void Result(bool success, string text)
    {
        audio.Cue(success ? "confirm" : "unavailable");
        interactions.Notify(new(success, text));
    }

    private void BuildFamilyHud()
    {
        joined = new Line2D { Name = "Handhold", Width = 4, DefaultColor = new Color("ffc599") };
        AddChild(joined);
        dialogue = Panel(202, 306);
        dialogue.Name = "Conversation";
        dialogue.Visible = false;
        var column = new VBoxContainer();
        dialogue.AddChild(column);
        speech = new Label { Name = "Speech", CustomMinimumSize = new(510, 54), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(speech);
        var row = new HBoxContainer();
        column.AddChild(row);
        Button Choice(string name, string text, Action click)
        {
            var b = new Button { Name = name, Text = text, FocusMode = Control.FocusModeEnum.None };
            b.Pressed += click;
            row.AddChild(b);
            return b;
        }
        Choice("Ask", "How are you?", () =>
        {
            if (speaking is not { } r) return;
            speech.Text = r.Name + "\n" + (r.Actor.Needs.Thirsty ? "I could really use a drink." : r.Actor.Needs.Hungry ?
                "A rice ball sounds good right now." : r.IsChild ? "Can you hear the sea from your house, too?" : $"{r.Reason}");
        });
        hold = Choice("WalkTogether", "Hold hands", () =>
        {
            if (speaking == null) return;
            var result = family.Invite(speaking);
            if (result.Success) EndChat(); else speech.Text = speaking.Name + "\n" + result.Message;
        });
        borrow = Choice("BorrowMug", "Borrow mug?", () =>
        {
            if (speaking != null) speech.Text = speaking.Name + "\n" + family.BorrowMug(speaking).Message;
        });
        Choice("Bye", "See you!", EndChat);
        hud.AddChild(dialogue);
        nearby = new Button { Name = "Talk", Position = new(16, 375), FocusMode = Control.FocusModeEnum.None };
        nearby.Pressed += () =>
        {
            if (family.Companion != null) { if (!clock.IsPaused) family.LetGo(); }
            else if (Nearest() is { } r) Talk(r);
        };
        hud.AddChild(nearby);
        activity = new Button { Name = "RestHere", Position = new(16, 330), FocusMode = Control.FocusModeEnum.None };
        activity.Pressed += () =>
        {
            if (clock.IsPaused || observing) return;
            family.ToggleActivity();
            audio.Cue("select");
        };
        hud.AddChild(activity);
        // One shared player-needs label: every adult resident used to create
        // its own copy at this position.
        playerNeeds = new Label { Name = "PlayerNeeds", Position = new(550, 445) };
        playerNeeds.AddThemeFontSizeOverride("font_size", 14);
        playerNeeds.AddThemeConstantOverride("outline_size", 5);
        playerNeeds.AddThemeColorOverride("font_outline_color", new Color("112735"));
        hud.AddChild(playerNeeds);
    }

    private Resident? Nearest()
    {
        Resident? best = null;
        var bestDistance = double.PositiveInfinity;
        foreach (var candidate in family.Residents)
        {
            if (!world.Beside(traveller, candidate.Actor)) continue;
            var dx = traveller.Body.X - candidate.Actor.Body.X;
            var dy = traveller.Body.Y - candidate.Actor.Body.Y;
            var distance = dx * dx + dy * dy;
            if (best is null || !candidate.Sleeping && best.Sleeping ||
                candidate.Sleeping == best.Sleeping && distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }
        return best;
    }

    private bool Talk(Resident who)
    {
        if (!world.Beside(traveller, who.Actor) || who.Sleeping || observing) return false;
        interactions.Close();
        threshold = null;
        speaking = who;
        if (!clock.IsPaused) family.StopActivity();
        // Only Aki owns the coral mug loan; other neighbours never offer it.
        borrow.Visible = who == family.Aki && world.Items.Any(i => i.Id == "neighbour_cup" && i.Place is Held { PersonId: "traveller" });
        audio.Cue("select");
        speech.Text = who.Name + "\n" + (clock.IsPaused ? "Let’s talk when time is running again." : family.Greet(who).Message);
        hold.Disabled = clock.IsPaused || world.Link != null || !who.Available;
        borrow.Disabled = clock.IsPaused;
        clock.SetPaused(PauseReason.Dialogue, true);
        dialogue.Visible = true;
        return true;
    }

    private Sprite2D? SpriteFor(string personId) => personId == traveller.Id ? player
        : viewsById.TryGetValue(personId, out var view) ? view.Sprite : null;

    private void EndChat()
    {
        dialogue.Visible = false;
        speaking = null;
        audio.Cue("back");
        clock.SetPaused(PauseReason.Dialogue, false);
        waitForRelease = true;
    }

    private void UpdateFamilyHud()
    {
        var canAct = !observing && !settings.IsOpen && !dialogue.Visible && !interactions.IsOpen;
        var nearest = Nearest();
        nearby.Visible = canAct && (nearest is { Sleeping: false } || family.Companion != null);
        nearby.Disabled = family.Companion != null && clock.IsPaused;
        nearby.Text = family.Companion != null ? "Let go" : $"Talk to {nearest?.Name}";
        var seat = family.Companion == null && family.AtSeat();
        activity.Visible = canAct && !clock.IsPaused && (seat || family.PlayerSitting || family.AtBed() && family.Companion == null || family.AtShore() || family.HasBook);
        activity.Text = family.PlayerSitting ? family.Reading ? $"Stand up · p.{family.ReadTicks / 150 + 1}" : "Stand up"
            : seat && !family.Reading ? family.HasBook ? "Sit and read" : "Sit down"
            : family.PlayerResting ? "Wake up" : family.WatchingTide ? "Stop watching" : family.Reading ?
            $"Close book · p.{family.ReadTicks / 150 + 1}" : family.HasBook ? "Read the almanac" : family.AtShore() ? "Watch the tide" : "Sleep";
        joined.Visible = false;
        if (world.Link is not { } link) return;
        if (SpriteFor(link.Leader) is not { } a || SpriteFor(link.Follower) is not { } b) return;
        joined.Visible = a.Visible && b.Visible;
        joined.ZIndex = Math.Max(a.ZIndex, b.ZIndex);
        var direction = a.Position.DirectionTo(b.Position);
        joined.Points = [a.Position + direction * 8 + Vector2.Up * 16, b.Position - direction * 8 + Vector2.Up * 13];
    }
}
