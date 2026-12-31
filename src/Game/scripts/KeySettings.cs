using Godot;

namespace ProjectEngawa.Game;

/// <summary>
/// Self-contained key rebinding overlay. Add it to a CanvasLayer, call
/// <see cref="Toggle"/> from the pause/escape handler, and use <see cref="IsOpen"/>
/// to suspend gameplay input while it is visible.
/// </summary>
public partial class KeySettings : PanelContainer
{
    // Integration runs use a temporary path, never the player's real bindings.
    private static readonly string SavePath = OS.GetCmdlineUserArgs().Contains("--check-bindings")
        ? $"user://test-keys-{OS.GetProcessId()}.cfg" : "user://key_bindings.cfg";
    private const string SaveSection = "bindings";
    private const string ReadyStatus = "Click a key, then press a new one to remap it.";

    private static readonly BindingDefinition[] Definitions =
    [
        new("walk_up", Key.W, "Walk up"),
        new("walk_down", Key.S, "Walk down"),
        new("walk_left", Key.A, "Walk left"),
        new("walk_right", Key.D, "Walk right"),
        new("observe", Key.O, "Observe"),
        new("home_camera", Key.Home, "Home camera"),
        new("pause_time", Key.Space, "Pause time"),
        new("speed_1", Key.Key1, "Speed x1"),
        new("speed_2", Key.Key2, "Speed x2"),
        new("speed_4", Key.Key3, "Speed x4"),
        new("speed_8", Key.Key4, "Speed x8"),
        new("interact", Key.E, "Interact"),
        new("left_hand", Key.Q, "Left hand"),
        new("right_hand", Key.R, "Right hand"),
    ];

    // Fallbacks for saves that predate a new action whose default is already in use.
    private static readonly Key[] SpareDefaultKeys =
    [
        Key.F, Key.G, Key.C, Key.V, Key.Z, Key.X, Key.T, Key.Y, Key.B, Key.H,
        Key.I, Key.J, Key.K, Key.L, Key.M, Key.N, Key.P, Key.U,
    ];

    private static readonly Dictionary<string, BindingDefinition> DefinitionsByAction =
        Definitions.ToDictionary(definition => definition.Action, StringComparer.OrdinalIgnoreCase);

    private static readonly string[] LeftColumnActions =
    [
        "walk_up", "walk_down", "walk_left", "walk_right", "interact", "left_hand", "right_hand",
    ];

    private static readonly string[] RightColumnActions =
    [
        "home_camera", "observe", "pause_time", "speed_1", "speed_2", "speed_4", "speed_8",
    ];

    // Initialised from disk so HUD KeyLabel() calls are correct even before _Ready runs.
    private static readonly Dictionary<string, Key> keys = LoadKeysFromDisk();

    private static readonly Color PanelNavy = new("0f1c2c");
    private static readonly Color PanelBorder = new("2c5964");
    private static readonly Color RowNavy = new("152639");
    private static readonly Color RowBorder = new("233b50");
    private static readonly Color RowAwaitingNavy = new("193142");
    private static readonly Color RowAwaitingBorder = new("4bb8b1");
    private static readonly Color KeyNavy = new("1f3548");
    private static readonly Color KeyHoverNavy = new("28495c");
    private static readonly Color KeyPressedNavy = new("172b3b");
    private static readonly Color KeyBorder = new("35566a");
    private static readonly Color KeyHoverBorder = new("6fd6ce");
    private static readonly Color KeyAwaitingNavy = new("26545c");
    private static readonly Color KeyAwaitingBorder = new("7be1d7");
    private static readonly Color SecondaryNavy = new("192c40");
    private static readonly Color SecondaryHoverNavy = new("224158");
    private static readonly Color SecondaryPressedNavy = new("132334");
    private static readonly Color SecondaryBorder = new("36566a");
    private static readonly Color PrimaryTeal = new("54c7bb");
    private static readonly Color PrimaryHoverTeal = new("6ed9ce");
    private static readonly Color PrimaryPressedTeal = new("3faea4");
    private static readonly Color PrimaryBorder = new("7ee2d8");
    private static readonly Color PrimaryHoverBorder = new("a0f0e8");
    private static readonly Color PrimaryPressedBorder = new("5ec6bd");
    private static readonly Color AccentTeal = new("5ac9bd");
    private static readonly Color BadgeNavy = new("16313c");
    private static readonly Color BadgeBorder = new("2b6670");
    private static readonly Color Cream = new("f4e8d2");
    private static readonly Color CreamBright = new("fff7e6");
    private static readonly Color TextMuted = new("a9bcc7");
    private static readonly Color TextMutedSoft = new("8ea5b3");
    private static readonly Color TealText = new("8fdcd4");
    private static readonly Color MintText = new("96e3c2");
    private static readonly Color ErrorText = new("ffb4a0");
    private static readonly Color NavyInk = new("0b1b29");
    private static readonly Color SeparatorLine = new(0.36f, 0.69f, 0.67f, 0.24f);

    private readonly StyleBoxFlat panelStyle = MakeBox(
        PanelNavy, PanelBorder, 2, 16, 0f, 0f, 0f, 0f, 20, new Color(0f, 0f, 0f, 0.4f));
    private readonly StyleBoxFlat rowNormalStyle = MakeBox(RowNavy, RowBorder, 1, 8, 12f, 4f, 6f, 4f);
    private readonly StyleBoxFlat rowAwaitingStyle = MakeBox(RowAwaitingNavy, RowAwaitingBorder, 1, 8, 12f, 4f, 6f, 4f);
    private readonly StyleBoxFlat keyNormalStyle = MakeBox(KeyNavy, KeyBorder, 1, 6, 10f, 3f, 10f, 3f);
    private readonly StyleBoxFlat keyHoverStyle = MakeBox(KeyHoverNavy, KeyHoverBorder, 1, 6, 10f, 3f, 10f, 3f);
    private readonly StyleBoxFlat keyPressedStyle = MakeBox(KeyPressedNavy, KeyAwaitingBorder, 1, 6, 10f, 3f, 10f, 3f);
    private readonly StyleBoxFlat keyAwaitingStyle = MakeBox(KeyAwaitingNavy, KeyAwaitingBorder, 1, 6, 10f, 3f, 10f, 3f);

    private readonly Dictionary<string, Button> keyButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PanelContainer> rowPanels = new(StringComparer.OrdinalIgnoreCase);
    private Label statusLabel = null!;
    private string? awaitingAction;

    public bool IsOpen => Visible;

    public KeySettings()
    {
        Name = "KeySettings";
        ProcessMode = ProcessModeEnum.Always;
        MouseFilter = Control.MouseFilterEnum.Stop;
        FocusMode = Control.FocusModeEnum.None;
        SetProcessInput(true);

        CustomMinimumSize = new Vector2(680f, 0f);
        AnchorLeft = 0.5f;
        AnchorTop = 0.5f;
        AnchorRight = 0.5f;
        AnchorBottom = 0.5f;
        OffsetLeft = 0f;
        OffsetTop = 0f;
        OffsetRight = 0f;
        OffsetBottom = 0f;
        GrowHorizontal = Control.GrowDirection.Both;
        GrowVertical = Control.GrowDirection.Both;

        AddThemeStyleboxOverride("panel", panelStyle);
        BuildUi();
        Visible = false;
    }

    public override void _Ready()
    {
        ReloadBindings();
        RegisterActions();
        RefreshBindings();
        SetStatus(ReadyStatus, StatusTone.Neutral);
    }

    public override void _Input(InputEvent @event)
    {
        if (!Visible || @event is not InputEventKey keyEvent)
        {
            return;
        }

        // Swallow every key event while the overlay is open, including echoes.
        if (!keyEvent.Pressed || keyEvent.Echo)
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        HandleKeyPressed(keyEvent);
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Opens the overlay when closed and closes it when open.</summary>
    public void Toggle()
    {
        if (Visible)
        {
            ClosePanel();
        }
        else
        {
            OpenPanel();
        }
    }

    /// <summary>Returns the display label for an action's currently bound key, e.g. "W" or "Home".</summary>
    public static string KeyLabel(string action)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return "?";
        }

        return keys.TryGetValue(action, out var key) ? FormatKey(key) : "?";
    }

    private void OpenPanel()
    {
        awaitingAction = null;
        Visible = true;
        if (IsInsideTree())
        {
            MoveToFront();
        }

        RefreshBindings();
        SetStatus(ReadyStatus, StatusTone.Neutral);
    }

    private void ClosePanel()
    {
        awaitingAction = null;
        Visible = false;
        RefreshBindings();
    }

    private void HandleKeyPressed(InputEventKey keyEvent)
    {
        var key = ReadEventKey(keyEvent);

        if (awaitingAction is null)
        {
            if (key == Key.Escape)
            {
                ClosePanel();
            }

            return;
        }

        if (key == Key.Escape)
        {
            CancelRemap();
            return;
        }

        if (!IsBindableKey(key))
        {
            SetStatus("That key can't be bound. Press another key, or Esc to cancel.", StatusTone.Error);
            return;
        }

        TryRemap(awaitingAction, key);
    }

    private void BeginRemap(string action)
    {
        if (!DefinitionsByAction.TryGetValue(action, out var definition))
        {
            return;
        }

        awaitingAction = action;
        RefreshBindings();
        SetStatus($"Press a physical key for {definition.DisplayName}. Esc cancels.", StatusTone.Info);
    }

    private void CancelRemap()
    {
        if (awaitingAction is null || !DefinitionsByAction.TryGetValue(awaitingAction, out var definition))
        {
            awaitingAction = null;
            RefreshBindings();
            return;
        }

        awaitingAction = null;
        RefreshBindings();
        SetStatus($"Remap cancelled. {definition.DisplayName} is still {FormatKey(keys[definition.Action])}.", StatusTone.Neutral);
    }

    private void TryRemap(string action, Key key)
    {
        foreach (var other in Definitions)
        {
            if (other.Action == action)
            {
                continue;
            }

            if (keys[other.Action] == key)
            {
                SetStatus(
                    $"{FormatKey(key)} is already used by {other.DisplayName}. Press another key, or Esc to cancel.",
                    StatusTone.Error);
                return;
            }
        }

        var definition = DefinitionsByAction[action];
        keys[action] = key;
        awaitingAction = null;
        RegisterActions();
        RefreshBindings();

        SaveAndReport($"{definition.DisplayName} is now {FormatKey(key)}.");
    }

    private void ResetDefaults()
    {
        awaitingAction = null;
        foreach (var definition in Definitions)
        {
            keys[definition.Action] = definition.DefaultKey;
        }

        RegisterActions();
        RefreshBindings();
        SaveAndReport("Default keys restored.");
    }

    private void SaveAndReport(string successMessage)
    {
        var error = SaveBindings();
        if (error == Error.Ok)
        {
            SetStatus(successMessage, StatusTone.Success);
        }
        else
        {
            SetStatus($"Keys changed for this session, but saving failed ({error}).", StatusTone.Error);
        }
    }

    private void RefreshBindings()
    {
        foreach (var definition in Definitions)
        {
            if (!keyButtons.TryGetValue(definition.Action, out var button))
            {
                continue;
            }

            var waiting = awaitingAction == definition.Action;
            button.Text = waiting ? "Press a key..." : FormatKey(keys[definition.Action]);
            ApplyKeyButtonStyle(button, waiting);

            if (rowPanels.TryGetValue(definition.Action, out var row))
            {
                row.AddThemeStyleboxOverride("panel", waiting ? rowAwaitingStyle : rowNormalStyle);
            }
        }
    }

    private void ApplyKeyButtonStyle(Button button, bool awaiting)
    {
        ApplyButtonStyle(
            button,
            awaiting ? keyAwaitingStyle : keyNormalStyle,
            awaiting ? keyAwaitingStyle : keyHoverStyle,
            awaiting ? keyAwaitingStyle : keyPressedStyle,
            awaiting ? CreamBright : Cream,
            CreamBright,
            awaiting ? CreamBright : TealText,
            14);
    }

    private void SetStatus(string message, StatusTone tone)
    {
        statusLabel.Text = message;
        statusLabel.AddThemeColorOverride(
            "font_color",
            tone switch
            {
                StatusTone.Info => TealText,
                StatusTone.Error => ErrorText,
                StatusTone.Success => MintText,
                _ => TextMuted,
            });
    }

    private static void ApplyButtonStyle(
        Button button,
        StyleBoxFlat normal,
        StyleBoxFlat hover,
        StyleBoxFlat pressed,
        Color fontColor,
        Color hoverFontColor,
        Color pressedFontColor,
        int fontSize)
    {
        // Buttons must never keep focus: Space is a gameplay key and must not re-trigger UI.
        button.FocusMode = Control.FocusModeEnum.None;
        button.MouseFilter = Control.MouseFilterEnum.Stop;
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", pressed);
        button.AddThemeStyleboxOverride("disabled", normal);
        button.AddThemeColorOverride("font_color", fontColor);
        button.AddThemeColorOverride("font_hover_color", hoverFontColor);
        button.AddThemeColorOverride("font_pressed_color", pressedFontColor);
        button.AddThemeColorOverride("font_hover_pressed_color", pressedFontColor);
        button.AddThemeColorOverride("font_focus_color", fontColor);
        button.AddThemeColorOverride("font_disabled_color", fontColor);
        button.AddThemeFontSizeOverride("font_size", fontSize);
    }

    private static StyleBoxFlat MakeBox(
        Color background,
        Color border,
        int borderWidth,
        int radius,
        float padLeft,
        float padTop,
        float padRight,
        float padBottom,
        int shadowSize = 0,
        Color shadowColor = default)
    {
        var box = new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            ContentMarginLeft = padLeft,
            ContentMarginTop = padTop,
            ContentMarginRight = padRight,
            ContentMarginBottom = padBottom,
        };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(radius);

        if (shadowSize > 0)
        {
            box.ShadowSize = shadowSize;
            box.ShadowColor = shadowColor;
            box.ShadowOffset = new Vector2(0f, 6f);
        }

        return box;
    }

    private static Dictionary<string, Key> CreateDefaultKeys()
    {
        var defaults = new Dictionary<string, Key>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in Definitions)
        {
            defaults[definition.Action] = definition.DefaultKey;
        }

        return defaults;
    }

    private static Dictionary<string, Key> LoadKeysFromDisk()
    {
        var loaded = CreateDefaultKeys();
        var config = new ConfigFile();
        if (config.Load(SavePath) != Error.Ok)
        {
            return loaded;
        }

        var saved = new Dictionary<string, Key>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<Key>();
        foreach (var definition in Definitions)
        {
            if (!config.HasSectionKey(SaveSection, definition.Action))
            {
                continue;
            }

            var raw = config.GetValue(SaveSection, definition.Action, Variant.From((long)definition.DefaultKey));
            if (raw.VariantType != Variant.Type.Int)
            {
                return CreateDefaultKeys();
            }

            var key = NormalizeKey((Key)raw.AsInt64());
            if (!IsBindableKey(key) || !seen.Add(key))
            {
                return CreateDefaultKeys();
            }

            saved[definition.Action] = key;
        }

        foreach (var definition in Definitions)
        {
            loaded[definition.Action] = saved.TryGetValue(definition.Action, out var key)
                ? key
                : AllocateUnusedDefaultKey(definition.DefaultKey, seen);
        }

        return loaded;
    }

    private static Key AllocateUnusedDefaultKey(Key preferred, HashSet<Key> used)
    {
        if (IsBindableKey(preferred) && used.Add(preferred))
        {
            return preferred;
        }

        foreach (var candidate in SpareDefaultKeys)
        {
            if (used.Add(candidate))
            {
                return candidate;
            }
        }

        return Key.None;
    }

    private static void ReloadBindings()
    {
        var loaded = LoadKeysFromDisk();
        foreach (var definition in Definitions)
        {
            keys[definition.Action] = loaded[definition.Action];
        }
    }

    private static Error SaveBindings()
    {
        var config = new ConfigFile();
        foreach (var definition in Definitions)
        {
            config.SetValue(SaveSection, definition.Action, (long)keys[definition.Action]);
        }

        return config.Save(SavePath);
    }

    private static void RegisterActions()
    {
        foreach (var definition in Definitions)
        {
            if (!InputMap.HasAction(definition.Action))
            {
                InputMap.AddAction(definition.Action, 0.5f);
            }

            InputMap.ActionSetDeadzone(definition.Action, 0.5f);
            InputMap.ActionEraseEvents(definition.Action);
            InputMap.ActionAddEvent(
                definition.Action,
                new InputEventKey { PhysicalKeycode = keys[definition.Action] });
        }
    }

    private static Key ReadEventKey(InputEventKey keyEvent)
    {
        var physical = NormalizeKey(keyEvent.PhysicalKeycode);
        if (physical is not Key.None and not Key.Unknown)
        {
            return physical;
        }

        return NormalizeKey(keyEvent.Keycode);
    }

    private static Key NormalizeKey(Key key) => (Key)((long)key & (long)KeyModifierMask.CodeMask);

    private static bool IsBindableKey(Key key) =>
        key is not Key.None
            and not Key.Escape
            and not Key.Unknown
            and not Key.Shift
            and not Key.Ctrl
            and not Key.Alt
            and not Key.Meta;

    private static string FormatKey(Key key)
    {
        key = NormalizeKey(key);
        var code = (long)key;

        var digit0 = (long)Key.Key0;
        if (code >= digit0 && code <= (long)Key.Key9)
        {
            return ((char)('0' + (code - digit0))).ToString();
        }

        var letterA = (long)Key.A;
        if (code >= letterA && code <= (long)Key.Z)
        {
            return ((char)('A' + (code - letterA))).ToString();
        }

        var f1 = (long)Key.F1;
        if (code >= f1 && code <= (long)Key.F35)
        {
            return $"F{code - f1 + 1}";
        }

        var num0 = (long)Key.Kp0;
        if (code >= num0 && code <= (long)Key.Kp9)
        {
            return "Num " + ((char)('0' + (code - num0))).ToString();
        }

        return key switch
        {
            Key.Space => "Space",
            Key.Tab => "Tab",
            Key.Backtab => "Backtab",
            Key.Backspace => "Backspace",
            Key.Enter => "Enter",
            Key.KpEnter => "Num Enter",
            Key.Insert => "Insert",
            Key.Delete => "Delete",
            Key.Pause => "Pause",
            Key.Print => "Print",
            Key.Sysreq => "SysRq",
            Key.Clear => "Clear",
            Key.Home => "Home",
            Key.End => "End",
            Key.Pageup => "Page Up",
            Key.Pagedown => "Page Down",
            Key.Left => "Left",
            Key.Right => "Right",
            Key.Up => "Up",
            Key.Down => "Down",
            Key.Shift => "Shift",
            Key.Ctrl => "Ctrl",
            Key.Alt => "Alt",
            Key.Meta => "Meta",
            Key.Capslock => "Caps Lock",
            Key.Numlock => "Num Lock",
            Key.Scrolllock => "Scroll Lock",
            Key.Menu => "Menu",
            Key.Minus => "-",
            Key.Equal => "=",
            Key.Comma => ",",
            Key.Period => ".",
            Key.Slash => "/",
            Key.Backslash => "\\",
            Key.Semicolon => ";",
            Key.Apostrophe => "'",
            Key.Bracketleft => "[",
            Key.Bracketright => "]",
            Key.Quoteleft => "`",
            Key.KpMultiply => "Num *",
            Key.KpDivide => "Num /",
            Key.KpSubtract => "Num -",
            Key.KpAdd => "Num +",
            Key.KpPeriod => "Num .",
            _ => key == Key.Unknown ? "?" : key.ToString(),
        };
    }

    private void BuildUi()
    {
        var margin = new MarginContainer { Name = "ContentMargin" };
        margin.AddThemeConstantOverride("margin_left", 24);
        margin.AddThemeConstantOverride("margin_top", 16);
        margin.AddThemeConstantOverride("margin_right", 24);
        margin.AddThemeConstantOverride("margin_bottom", 14);
        AddChild(margin);

        var layout = new VBoxContainer
        {
            Name = "Layout",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        layout.AddThemeConstantOverride("separation", 7);
        margin.AddChild(layout);

        layout.AddChild(BuildHeader());
        layout.AddChild(BuildSubtitle());
        layout.AddChild(new ColorRect
        {
            Color = SeparatorLine,
            CustomMinimumSize = new Vector2(0f, 1f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        });
        layout.AddChild(BuildColumns());

        statusLabel = new Label
        {
            Name = "StatusLabel",
            Text = ReadyStatus,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            ClipText = true,
        };
        statusLabel.AddThemeFontSizeOverride("font_size", 14);
        statusLabel.AddThemeColorOverride("font_color", TextMuted);
        layout.AddChild(statusLabel);

        layout.AddChild(BuildFooter());
        RefreshBindings();
    }

    private static Control BuildHeader()
    {
        var header = new HBoxContainer { Name = "Header" };
        header.AddThemeConstantOverride("separation", 10);

        header.AddChild(new ColorRect
        {
            Color = AccentTeal,
            CustomMinimumSize = new Vector2(4f, 0f),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        var title = new Label
        {
            Text = "Key Settings",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 26);
        title.AddThemeColorOverride("font_color", Cream);
        header.AddChild(title);

        var badge = new Label
        {
            Text = "ESC",
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            VerticalAlignment = VerticalAlignment.Center,
        };
        badge.AddThemeFontSizeOverride("font_size", 14);
        badge.AddThemeColorOverride("font_color", TealText);
        badge.AddThemeStyleboxOverride("normal", MakeBox(BadgeNavy, BadgeBorder, 1, 10, 10f, 4f, 10f, 4f));
        header.AddChild(badge);

        return header;
    }

    private static Control BuildSubtitle()
    {
        var subtitle = new Label
        {
            Text = "Click a binding, then press a new key. Esc cancels or closes.",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        subtitle.AddThemeFontSizeOverride("font_size", 14);
        subtitle.AddThemeColorOverride("font_color", TextMuted);
        return subtitle;
    }

    private Control BuildColumns()
    {
        var columns = new HBoxContainer
        {
            Name = "Columns",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        columns.AddThemeConstantOverride("separation", 20);
        columns.AddChild(BuildColumn("MOVEMENT & INTERACTION", LeftColumnActions));
        columns.AddChild(BuildColumn("TIME & CAMERA", RightColumnActions));
        return columns;
    }

    private Control BuildColumn(string headingText, string[] actions)
    {
        var column = new VBoxContainer
        {
            Name = headingText,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        column.AddThemeConstantOverride("separation", 5);

        var heading = new Label { Text = headingText };
        heading.AddThemeFontSizeOverride("font_size", 14);
        heading.AddThemeColorOverride("font_color", TealText);

        var headingPad = new MarginContainer();
        headingPad.AddThemeConstantOverride("margin_left", 2);
        headingPad.AddThemeConstantOverride("margin_bottom", 1);
        headingPad.AddChild(heading);
        column.AddChild(headingPad);

        foreach (var action in actions)
        {
            column.AddChild(BuildBindingRow(DefinitionsByAction[action]));
        }

        return column;
    }

    private Control BuildBindingRow(BindingDefinition definition)
    {
        var action = definition.Action;
        var row = new PanelContainer
        {
            Name = $"Row_{action}",
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        row.AddThemeStyleboxOverride("panel", rowNormalStyle);

        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 8);

        var label = new Label
        {
            Text = definition.DisplayName,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeColorOverride("font_color", Cream);
        line.AddChild(label);

        var button = new Button
        {
            Name = $"KeyButton_{action}",
            Text = FormatKey(keys[action]),
            CustomMinimumSize = new Vector2(116f, 28f),
            FocusMode = Control.FocusModeEnum.None,
            TooltipText = "Click, then press a new physical key.",
        };
        button.Pressed += () => BeginRemap(action);
        ApplyKeyButtonStyle(button, false);
        line.AddChild(button);

        row.AddChild(line);
        keyButtons[action] = button;
        rowPanels[action] = row;
        return row;
    }

    private Control BuildFooter()
    {
        var footer = new HBoxContainer
        {
            Name = "Footer",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        footer.AddThemeConstantOverride("separation", 10);

        var hint = new Label
        {
            Text = "Changes are saved automatically",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
        };
        hint.AddThemeFontSizeOverride("font_size", 14);
        hint.AddThemeColorOverride("font_color", TextMutedSoft);
        footer.AddChild(hint);

        var resetButton = new Button
        {
            Name = "ResetButton",
            Text = "Reset defaults",
            CustomMinimumSize = new Vector2(132f, 32f),
        };
        ApplyButtonStyle(
            resetButton,
            MakeBox(SecondaryNavy, SecondaryBorder, 1, 8, 14f, 5f, 14f, 5f),
            MakeBox(SecondaryHoverNavy, KeyHoverBorder, 1, 8, 14f, 5f, 14f, 5f),
            MakeBox(SecondaryPressedNavy, KeyAwaitingBorder, 1, 8, 14f, 5f, 14f, 5f),
            Cream,
            CreamBright,
            TealText,
            14);
        resetButton.Pressed += ResetDefaults;
        footer.AddChild(resetButton);

        var doneButton = new Button
        {
            Name = "DoneButton",
            Text = "Done",
            CustomMinimumSize = new Vector2(88f, 32f),
        };
        ApplyButtonStyle(
            doneButton,
            MakeBox(PrimaryTeal, PrimaryBorder, 1, 8, 16f, 5f, 16f, 5f),
            MakeBox(PrimaryHoverTeal, PrimaryHoverBorder, 1, 8, 16f, 5f, 16f, 5f),
            MakeBox(PrimaryPressedTeal, PrimaryPressedBorder, 1, 8, 16f, 5f, 16f, 5f),
            NavyInk,
            NavyInk,
            NavyInk,
            15);
        doneButton.Pressed += ClosePanel;
        footer.AddChild(doneButton);

        return footer;
    }

    private enum StatusTone
    {
        Neutral,
        Info,
        Error,
        Success,
    }

    private sealed record BindingDefinition(string Action, Key DefaultKey, string DisplayName);
}
