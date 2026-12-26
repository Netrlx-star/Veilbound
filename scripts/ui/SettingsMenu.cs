using Godot;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// Full-featured dark fantasy Settings and Keybindings menu.
/// Supports Master/SFX/Music sliders, Fullscreen/VSync toggles,
/// and interactive keyboard input remapping.
/// </summary>
public partial class SettingsMenu : Control
{
    private HSlider _masterSlider;
    private HSlider _sfxSlider;
    private HSlider _musicSlider;
    private CheckBox _fullscreenCheck;
    private CheckBox _vsyncCheck;
    private OptionButton _shootingModeOption;
    private VBoxContainer _keybindContainer;
    private Button _backButton;

    private string _actionAwaitingKey = null;
    private Button _activeRemapButton = null;

    [Signal] public delegate void ClosedEventHandler();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        _masterSlider = GetNode<HSlider>("%MasterSlider");
        _sfxSlider = GetNode<HSlider>("%SfxSlider");
        _musicSlider = GetNode<HSlider>("%MusicSlider");
        _fullscreenCheck = GetNode<CheckBox>("%FullscreenCheck");
        _vsyncCheck = GetNode<CheckBox>("%VsyncCheck");
        _shootingModeOption = GetNodeOrNull<OptionButton>("%ShootingModeOption");
        _keybindContainer = GetNode<VBoxContainer>("%KeybindContainer");
        _backButton = GetNode<Button>("%BackButton");

        var sm = SettingsManager.Instance;

        if (_shootingModeOption != null)
        {
            _shootingModeOption.Clear();
            _shootingModeOption.AddItem("One Key (Walk Direction)", (int)ShootingControlMode.SingleButton);
            _shootingModeOption.AddItem("Arrow Keys", (int)ShootingControlMode.FourWay);
            _shootingModeOption.AddItem("Mouse, Arrows and Key", (int)ShootingControlMode.Hybrid);

            if (sm != null)
            {
                _shootingModeOption.Selected = (int)sm.ShootingMode;
            }
            _shootingModeOption.ItemSelected += idx => sm?.SetShootingMode((ShootingControlMode)idx);
        }

        if (sm != null)
        {
            _masterSlider.Value = sm.GetBusVolume("Master");
            _sfxSlider.Value = sm.GetBusVolume("SFX");
            _musicSlider.Value = sm.GetBusVolume("Music");
            _fullscreenCheck.ButtonPressed = sm.IsFullscreen();
            _vsyncCheck.ButtonPressed = sm.IsVSync();
        }

        _masterSlider.ValueChanged += v => sm?.SetBusVolume("Master", (float)v);
        _sfxSlider.ValueChanged += v => sm?.SetBusVolume("SFX", (float)v);
        _musicSlider.ValueChanged += v => sm?.SetBusVolume("Music", (float)v);
        _fullscreenCheck.Toggled += toggled => sm?.SetFullscreen(toggled);
        _vsyncCheck.Toggled += toggled => sm?.SetVSync(toggled);

        // Low graphics (for slow laptops), right under VSync
        var lowGfx = new CheckBox
        {
            Name = "LowGraphicsCheck",
            Text = "Low Graphics (for slow PCs)",
            TooltipText = "Turns off torch lights, shadows, ambient particles and the colour grade.",
            ButtonPressed = sm?.LowGraphics ?? false
        };
        _vsyncCheck.GetParent().AddChild(lowGfx);
        _vsyncCheck.GetParent().MoveChild(lowGfx, _vsyncCheck.GetIndex() + 1);
        lowGfx.Toggled += toggled => sm?.SetLowGraphics(toggled);

        // Reading comfort: text size, font, HUD corner panels (all apply live)
        var content = _vsyncCheck.GetParent();
        int at = lowGfx.GetIndex() + 1;
        AddOptionRow(content, at++, "Text Size", new[] { "Small", "Normal", "Large" },
            (int)(sm?.TextSize ?? UiFonts.TextSize.Normal),
            i => sm?.SetTextSize((UiFonts.TextSize)i));
        AddOptionRow(content, at++, "Font", new[] { "Pixel", "Clear (easier to read)" },
            (int)(sm?.FontChoice ?? UiFonts.FontChoice.Pixel),
            i => sm?.SetFontChoice((UiFonts.FontChoice)i));
        AddOptionRow(content, at++, "HUD Corners", new[] { "Solid", "Fade when covered", "Always translucent" },
            (int)(sm?.HudCorners ?? HudCornerMode.FadeWhenCovered),
            i => sm?.SetHudCorners((HudCornerMode)i),
            "How the top-left status panel and the minimap sit over the game.");
        HSlider shake = null;
        OptionButton flashes = null, effects = null;
        AddButtonRow(content, at++, "Calm Picture", "Set", () =>
        {
            sm?.SetCalmPicture();
            // Show what was set; the slider's own signal writes the same value again
            shake.Value = sm?.ScreenShake ?? shake.Value;
            flashes.Selected = (int)(sm?.ScreenFlashes ?? ScreenFlashMode.Reduced);
            effects.Selected = (int)(sm?.HitEffects ?? HitEffectsMode.Fewer);
        }, "Sets Screen Shake to 30%, Screen Flashes to Reduced and Hit Effects to Fewer. You can change each of them again.");
        shake = AddShakeRow(content, at++, sm);
        flashes = AddOptionRow(content, at++, "Screen Flashes", new[] { "Off", "Reduced", "Full" },
            (int)(sm?.ScreenFlashes ?? ScreenFlashMode.Full),
            i => sm?.SetScreenFlashes((ScreenFlashMode)i),
            "Hit flashes and full-screen flashes. The gold flash before a strike you can parry always stays.");
        effects = AddOptionRow(content, at++, "Hit Effects", new[] { "Fewer", "Full" },
            (int)(sm?.HitEffects ?? HitEffectsMode.Full),
            i => sm?.SetHitEffects((HitEffectsMode)i),
            "How many sparks, splinters and puffs hits and powers throw. Warnings, bullets and the sign of a power always stay.");
        AddButtonRow(content, at++, "Show Hints Again", "Set", () => sm?.ShowHintsAgain(),
            "Brings back the key marks in the first room and the short hints, for example for a friend.");
        AddOptionRow(content, at++, "Boss Damage Numbers", new[] { "Off", "On" },
            sm?.BossDamageNumbers == false ? 0 : 1,
            i => sm?.SetBossDamageNumbers(i == 1));
        AddOptionRow(content, at++, "Low-health Heartbeat", new[] { "Off", "On" },
            sm?.LowHealthBeat == false ? 0 : 1,
            i => sm?.SetLowHealthBeat(i == 1),
            "The quiet heartbeat when you are nearly dead. The dark edge of the screen always stays.");
        if (!Showcase.Requested) AddPlayLogRows(content, ref at, sm);
        _backButton.Pressed += OnBackPressed;

        BuildKeybindUI();
        Visible = false;
    }

    /// <summary>A "label ........ [dropdown]" row like the Shooting Control Mode one.</summary>
    private static OptionButton AddOptionRow(Node parent, int index, string label, string[] items,
        int selected, System.Action<int> onSelected, string tooltip = "")
    {
        var row = new HBoxContainer { Name = label.Replace(" ", "") + "Row" };
        row.AddChild(new Label { Text = label, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = tooltip, MouseFilter = Control.MouseFilterEnum.Pass });
        var option = new OptionButton { Name = label.Replace(" ", "") + "Option", TooltipText = tooltip };
        foreach (var item in items) option.AddItem(item);
        option.Selected = Mathf.Clamp(selected, 0, items.Length - 1);
        option.ItemSelected += i => onSelected((int)i);
        row.AddChild(option);
        parent.AddChild(row);
        parent.MoveChild(row, Mathf.Min(index, parent.GetChildCount() - 1));
        return option;
    }

    private static void AddPlayLogRows(Node content, ref int at, SettingsManager sm)
    {
        var letter = new LineEdit
        {
            Name = "PlayLogLetter", Text = sm?.PlayLogLetter ?? "A", MaxLength = 1, CustomMinimumSize = new Vector2(44, 0), Alignment = HorizontalAlignment.Center,
            TooltipText = "The player's letter, for the file names."
        };
        var on = AddOptionRow(content, at++, "Play Log", new[] { "Off", "On" }, sm?.PlayLogOn == true ? 1 : 0, i => sm?.SetPlayLog(i == 1, letter.Text),
            "Writes what happens in each run into a text file on this PC, from the next run on. Nothing is sent, and no name is in it.");
        letter.TextChanged += text => sm?.SetPlayLog(on.Selected == 1, text);
        on.GetParent().AddChild(letter);
        AddButtonRow(content, at++, "Play Log Folder", "Open", PlayLog.OpenFolder, "Opens the folder with the text files.");
    }

    /// <summary>The camera shake slider, with its value in the label.</summary>
    private static HSlider AddShakeRow(Node parent, int index, SettingsManager sm)
    {
        float shake = sm?.ScreenShake ?? 1f;
        string Text(double v) => v <= 0 ? "Screen Shake: Off" : $"Screen Shake: {v * 100:0}%";
        var row = new HBoxContainer { Name = "ScreenShakeRow" };
        var label = new Label { Text = Text(shake), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var slider = new HSlider
        {
            Name = "ScreenShakeSlider", MaxValue = 1, Step = 0.05, Value = shake,
            CustomMinimumSize = new Vector2(160, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter
        };
        slider.ValueChanged += v => { sm?.SetScreenShake((float)v); label.Text = Text(v); };
        row.AddChild(label);
        row.AddChild(slider);
        parent.AddChild(row);
        parent.MoveChild(row, Mathf.Min(index, parent.GetChildCount() - 1));
        return slider;
    }

    /// <summary>A "label ........ [button]" row.</summary>
    private static void AddButtonRow(Node parent, int index, string label, string text, System.Action onPressed, string tooltip)
    {
        string name = label.Replace(" ", "");
        var row = new HBoxContainer { Name = name + "Row" };
        row.AddChild(new Label { Text = label, SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = tooltip, MouseFilter = MouseFilterEnum.Pass });
        var button = new Button { Name = name + "Button", Text = text, TooltipText = tooltip, CustomMinimumSize = new Vector2(100, 0) };
        button.Pressed += onPressed;
        row.AddChild(button);
        parent.AddChild(row);
        parent.MoveChild(row, Mathf.Min(index, parent.GetChildCount() - 1));
    }

    public void Open()
    {
        Visible = true;
        UiAnim.PopPanel(this); // panel springs in as the window fades in
        _backButton?.GrabFocus();

        Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetIgnoreTimeScale();
        tween.TweenProperty(this, "modulate:a", 1.0f, 0.2);
    }

    private void BuildKeybindUI()
    {
        foreach (Node child in _keybindContainer.GetChildren())
            child.QueueFree();

        var sm = SettingsManager.Instance;

        foreach (var action in SettingsManager.ConfigurableActions)
        {
            var row = new HBoxContainer();
            row.CustomMinimumSize = new Vector2(0, 34);

            var label = new Label
            {
                Text = FormatActionName(action),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                VerticalAlignment = VerticalAlignment.Center
            };
            label.AddThemeColorOverride("font_color", new Color(0.85f, 0.82f, 0.90f));

            var remapBtn = new Button
            {
                Text = sm?.GetActionKeyName(action) ?? "Unbound",
                CustomMinimumSize = new Vector2(130, 28)
            };

            string capturedAction = action;
            remapBtn.Pressed += () => StartListeningForKey(capturedAction, remapBtn);

            row.AddChild(label);
            row.AddChild(remapBtn);
            _keybindContainer.AddChild(row);
        }
    }

    private void StartListeningForKey(string action, Button button)
    {
        if (_actionAwaitingKey != null && _activeRemapButton != null)
        {
            _activeRemapButton.Text = SettingsManager.Instance?.GetActionKeyName(_actionAwaitingKey) ?? "";
        }

        _actionAwaitingKey = action;
        _activeRemapButton = button;
        button.Text = "Press key...";
    }

    /// <summary>Catches the new key before the game does: this window can be open while the game runs, and
    /// then the map, stats and pause keys would act instead of being bound.</summary>
    public override void _Input(InputEvent @event)
    {
        if (_actionAwaitingKey == null) return;

        if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
        {
            GetViewport().SetInputAsHandled();

            Key key = keyEvent.PhysicalKeycode != Key.None ? keyEvent.PhysicalKeycode : keyEvent.Keycode;

            if (key == Key.Escape)
            {
                _activeRemapButton.Text = SettingsManager.Instance?.GetActionKeyName(_actionAwaitingKey) ?? "";
            }
            else
            {
                SettingsManager.Instance?.ApplyKeybind(_actionAwaitingKey, key);
                _activeRemapButton.Text = OS.GetKeycodeString(key);
            }

            _actionAwaitingKey = null;
            _activeRemapButton = null;
        }
    }

    private static string FormatActionName(string action) => action switch
    {
        "move_up" => "Move Up",
        "move_down" => "Move Down",
        "move_left" => "Move Left",
        "move_right" => "Move Right",
        "shoot_facing" => "Shoot (Walk Dir / 1-Btn)",
        "shoot_up" => "Shoot Up (4-Way)",
        "shoot_down" => "Shoot Down (4-Way)",
        "shoot_left" => "Shoot Left (4-Way)",
        "shoot_right" => "Shoot Right (4-Way)",
        "use_item" => "Use Active Item",
        "use_omen" => "Use Omen",
        "dash" => "Dodge Dash",
        "place_bomb" => "Place Bomb",
        "toggle_stats" => "Toggle Stats & Guide",
        "toggle_map" => "Toggle Map",
        _ => action.Replace("_", " ")
    };

    private void OnBackPressed()
    {
        if (_actionAwaitingKey != null)   // leaving without choosing a key keeps the old one
        {
            _activeRemapButton.Text = SettingsManager.Instance?.GetActionKeyName(_actionAwaitingKey) ?? "";
            _actionAwaitingKey = null;
            _activeRemapButton = null;
        }
        SettingsManager.Instance?.SaveSettings();
        Visible = false;
        EmitSignal(SignalName.Closed);
    }
}
