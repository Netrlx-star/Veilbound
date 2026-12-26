using Godot;
using System;

namespace Veilbound.Systems;

public enum ShootingControlMode
{
    SingleButton = 0,   // Shoot with 1 button in walking direction
    FourWay = 1,        // Shoot with 4 directional buttons
    Hybrid = 2          // Both active simultaneously
}

/// <summary>How the HUD's top corner panels (status, minimap) sit over the game.</summary>
public enum HudCornerMode
{
    Solid = 0,            // always fully opaque
    FadeWhenCovered = 1,  // see-through while the player/enemies/bullets/items are underneath
    AlwaysTranslucent = 2 // always slightly see-through
}

/// <summary>How bright hit flashes and full-screen flashes are.</summary>
public enum ScreenFlashMode { Off = 0, Reduced = 1, Full = 2 }

/// <summary>How many decorative pieces hits, powers and kills throw.</summary>
public enum HitEffectsMode { Fewer = 0, Full = 1 }

/// <summary>
/// Global Settings and Keybindings manager singleton.
/// Handles audio volume (dB math), video modes (Fullscreen/VSync),
/// and dynamic keyboard input remapping persisted to user://settings.cfg.
/// </summary>
public partial class SettingsManager : Node
{
    public static SettingsManager Instance { get; private set; }

    [Signal] public delegate void ShootingModeChangedEventHandler(int mode);

    private const string ConfigPath = "user://settings.cfg";
    private readonly ConfigFile _config = new();

    public static readonly string[] ConfigurableActions = new[]
    {
        "move_up", "move_down", "move_left", "move_right",
        "shoot_facing",
        "shoot_up", "shoot_down", "shoot_left", "shoot_right",
        "use_item",
        "use_omen",
        "dash",
        "place_bomb",
        "toggle_stats",
        "toggle_map"
    };

    public ShootingControlMode ShootingMode { get; private set; } = ShootingControlMode.Hybrid;
    private const int ControlsVersion = 2;   // 2: arrows and F both attack

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
        LoadSettings();
    }

    public void LoadSettings()
    {
        var err = _config.Load(ConfigPath);
        if (err != Error.Ok)
        {
            ApplyDefaults();
            SaveSettings();
            return;
        }
        Apply();
    }

    private void Apply()
    {
        // Gameplay
        // The first launch used to write the old default into the file, so a file without the marker moves once; a later choice stays
        if ((int)_config.GetValue("Gameplay", "ControlsVersion", 1) < ControlsVersion)
        {
            _config.SetValue("Gameplay", "ShootingMode", (int)ShootingControlMode.Hybrid);
            _config.SetValue("Gameplay", "ControlsVersion", ControlsVersion);
            SaveSettings();
        }
        ShootingMode = (ShootingControlMode)(long)_config.GetValue("Gameplay", "ShootingMode", (long)ShootingControlMode.Hybrid);

        // Audio
        SetBusVolume("Master", (float)_config.GetValue("Audio", "MasterVolume", 0.8f));
        SetBusVolume("SFX", (float)_config.GetValue("Audio", "SFXVolume", 0.8f));
        SetBusVolume("Music", (float)_config.GetValue("Audio", "MusicVolume", 0.7f));

        // Video
        bool fullscreen = (bool)_config.GetValue("Video", "Fullscreen", false);
        bool vsync = (bool)_config.GetValue("Video", "VSync", true);
        SetFullscreen(fullscreen);
        SetVSync(vsync);
        LowGraphics = (bool)_config.GetValue("Video", "LowGraphics", false);

        // Reading comfort
        SetTextSize((UI.UiFonts.TextSize)(long)_config.GetValue("Video", "TextSize", (long)UI.UiFonts.TextSize.Normal));
        SetFontChoice((UI.UiFonts.FontChoice)(long)_config.GetValue("Video", "Font", (long)UI.UiFonts.FontChoice.Pixel));
        SetHudCorners((HudCornerMode)(long)_config.GetValue("Video", "HudCorners", (long)HudCornerMode.FadeWhenCovered));

        // Comfort
        ScreenShake = Mathf.Clamp((float)_config.GetValue("Comfort", "ScreenShake", 1.0f), 0f, 1f);
        ScreenFlashes = (ScreenFlashMode)Mathf.Clamp((int)_config.GetValue("Comfort", "ScreenFlashes", (int)ScreenFlashMode.Full), 0, 2);
        HitEffects = (HitEffectsMode)Mathf.Clamp((int)_config.GetValue("Comfort", "HitEffects", (int)HitEffectsMode.Full), 0, 1);
        BossDamageNumbers = (bool)_config.GetValue("Comfort", "BossDamageNumbers", true);
        LowHealthBeat = (bool)_config.GetValue("Comfort", "LowHealthBeat", true);
        PlayLogOn = (bool)_config.GetValue("PlayLog", "On", false);
        PlayLogLetter = LetterFrom((string)_config.GetValue("PlayLog", "Letter", "A"));
        ParryHintsLeft = Mathf.Clamp((int)_config.GetValue("Hints", "ParryHintsLeft", MaxParryHints), 0, MaxParryHints);

        // Keybindings
        foreach (var action in ConfigurableActions)
        {
            if (_config.HasSectionKey("Keybindings", action))
            {
                var keycode = (Key)(long)_config.GetValue("Keybindings", action, (long)Key.None);
                if (keycode != Key.None)
                {
                    ApplyKeybind(action, keycode, persist: false);
                }
            }
        }

        // Migrate legacy configs where shoot_facing occupied Space before use_item existed
        if (GetActionKeycode("shoot_facing") == Key.Space && !_config.HasSectionKey("Keybindings", "use_item"))
        {
            ApplyKeybind("shoot_facing", Key.F);
            ApplyKeybind("use_item", Key.Space);
        }

        // Players who had put the stats on M opened the map with Tab, which was fixed then: keep it there
        if (GetActionKeycode("toggle_stats") == Key.M && !_config.HasSectionKey("Keybindings", "toggle_map"))
            ApplyKeybind("toggle_map", Key.Tab);

        // Ensure core actions remain bound cleanly
        if (!InputMap.HasAction("shoot_facing") || GetActionKeycode("shoot_facing") == Key.None)
        {
            ApplyKeybind("shoot_facing", Key.F, persist: false);
        }
        if (!InputMap.HasAction("use_omen") || GetActionKeycode("use_omen") == Key.None)
            ApplyKeybind("use_omen", Key.Q, persist: false);
        if (!InputMap.HasAction("use_item") || GetActionKeycode("use_item") == Key.None)
        {
            ApplyKeybind("use_item", Key.Space, persist: false);
        }
        if (!InputMap.HasAction("dash") || GetActionKeycode("dash") == Key.None)
        {
            ApplyKeybind("dash", Key.Shift, persist: false);
        }
    }

    // ── Account convenience: remember only the last username (never the password) ──
    public string LastUsername => (string)_config.GetValue("Account", "LastUsername", "");

    public void SetLastUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return;
        _config.SetValue("Account", "LastUsername", username.Trim());
        SaveSettings();
    }

    public void SetShootingMode(ShootingControlMode mode)
    {
        ShootingMode = mode;
        _config.SetValue("Gameplay", "ShootingMode", (int)mode);
        SaveSettings();
        EmitSignal(SignalName.ShootingModeChanged, (int)mode);
    }

    // ── Play Log ──
    public bool PlayLogOn { get; private set; }
    /// <summary>Stands for the player in the file names, so no name is needed.</summary>
    public string PlayLogLetter { get; private set; } = "A";

    public void SetPlayLog(bool on, string letter)
    {
        PlayLogOn = on;
        PlayLogLetter = LetterFrom(letter);
        _config.SetValue("PlayLog", "On", on);
        _config.SetValue("PlayLog", "Letter", PlayLogLetter);
        SaveSettings();
    }

    // It goes into a file name, and the settings file can be edited by hand
    private static string LetterFrom(string text) => text is { Length: 1 } && char.IsAsciiLetterOrDigit(text[0]) ? text.ToUpperInvariant() : "A";

    public void SaveSettings()
    {
        if (_ownBeforeDemo == null) _config.Save(ConfigPath);
    }

    // ── Showcase: settings and hints change in memory only ──
    private string _ownBeforeDemo;   // the player's settings while the demo profile is on

    /// <summary>From now on nothing is written, until <see cref="EndDemo"/> brings the player's own settings back.</summary>
    public void BeginDemo()
    {
        if (_ownBeforeDemo != null) return;
        _ownBeforeDemo = _config.EncodeToText();
        ShowHintsAgain();
    }

    public void EndDemo()
    {
        if (_ownBeforeDemo == null) return;
        Restore(_ownBeforeDemo, true);
        _ownBeforeDemo = null;
    }

    /// <summary>All settings and hints as they are now, for <see cref="Restore"/>.</summary>
    public string Snapshot() => _config.EncodeToText();

    /// <summary>Puts every setting and key back as it was. Nothing is applied when nothing changed, unless <paramref name="always"/>:
    /// after <see cref="FreeKeys"/> the keys differ from the settings.</summary>
    public void Restore(string snapshot, bool always = false)
    {
        if (!always && _config.EncodeToText() == snapshot) return;
        _config.Clear();
        _config.Parse(snapshot);
        InputMap.LoadFromProjectSettings();   // a key that was never rebound is not in the settings
        Apply();
        SeeAimKeys();
        GraphicsQuality.ApplyAll(GetTree());
        EmitSignal(SignalName.ShootingModeChanged, (int)ShootingMode);
    }

    private void ApplyDefaults()
    {
        ShootingMode = ShootingControlMode.Hybrid;
        _config.SetValue("Gameplay", "ShootingMode", (int)ShootingControlMode.Hybrid);
        _config.SetValue("Gameplay", "ControlsVersion", ControlsVersion);

        SetBusVolume("Master", 0.8f);
        SetBusVolume("SFX", 0.8f);
        SetBusVolume("Music", 0.7f);
        SetFullscreen(false);
        SetVSync(true);
        SetTextSize(UI.UiFonts.TextSize.Normal);
        SetFontChoice(UI.UiFonts.FontChoice.Pixel);
        SetHudCorners(HudCornerMode.FadeWhenCovered);

        if (!InputMap.HasAction("shoot_facing"))
        {
            ApplyKeybind("shoot_facing", Key.F, persist: false);
        }
        if (!InputMap.HasAction("use_item"))
        {
            ApplyKeybind("use_item", Key.Space, persist: false);
        }
        if (!InputMap.HasAction("dash"))
        {
            ApplyKeybind("dash", Key.Shift, persist: false);
        }
    }

    // ── Audio ──
    public float GetBusVolume(string busName)
    {
        int busIndex = AudioServer.GetBusIndex(busName);
        if (busIndex < 0) return 0.8f;
        if (AudioServer.IsBusMute(busIndex)) return 0.0f;

        float db = AudioServer.GetBusVolumeDb(busIndex);
        return Mathf.DbToLinear(db);
    }

    public void SetBusVolume(string busName, float linearVolume)
    {
        linearVolume = Mathf.Clamp(linearVolume, 0.0f, 1.0f);
        int busIndex = AudioServer.GetBusIndex(busName);

        if (busIndex >= 0)
        {
            if (linearVolume <= 0.001f)
            {
                AudioServer.SetBusMute(busIndex, true);
                AudioServer.SetBusVolumeDb(busIndex, -80.0f);
            }
            else
            {
                AudioServer.SetBusMute(busIndex, false);
                AudioServer.SetBusVolumeDb(busIndex, Mathf.LinearToDb(linearVolume));
            }
        }

        _config.SetValue("Audio", $"{busName}Volume", linearVolume);
    }

    // ── Video ──
    public bool IsFullscreen()
    {
        return DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
    }

    public void SetFullscreen(bool enable)
    {
        var mode = enable ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
        if (enable != IsFullscreen()) DisplayServer.WindowSetMode(mode);   // a maximised window stays as it is
        _config.SetValue("Video", "Fullscreen", enable);
    }

    public bool IsVSync()
    {
        return DisplayServer.WindowGetVsyncMode() == DisplayServer.VSyncMode.Enabled;
    }

    public void SetVSync(bool enable)
    {
        var mode = enable ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled;
        DisplayServer.WindowSetVsyncMode(mode);
        _config.SetValue("Video", "VSync", enable);
    }

    /// <summary>Low graphics for slow PCs: decorative lights/particles and the colour grade off.</summary>
    public bool LowGraphics { get; private set; }

    public void SetLowGraphics(bool enable)
    {
        LowGraphics = enable;
        _config.SetValue("Video", "LowGraphics", enable);
        GraphicsQuality.ApplyAll(GetTree());
    }

    // ── Reading comfort: text size, font, HUD corner panels ──

    public UI.UiFonts.TextSize TextSize { get; private set; } = UI.UiFonts.TextSize.Normal;
    public UI.UiFonts.FontChoice FontChoice { get; private set; } = UI.UiFonts.FontChoice.Pixel;
    public HudCornerMode HudCorners { get; private set; } = HudCornerMode.FadeWhenCovered;

    public void SetTextSize(UI.UiFonts.TextSize size)
    {
        TextSize = size;
        _config.SetValue("Video", "TextSize", (int)size);
        UI.UiFonts.SetTextSize(size, GetTree());
    }

    public void SetFontChoice(UI.UiFonts.FontChoice choice)
    {
        FontChoice = choice;
        _config.SetValue("Video", "Font", (int)choice);
        UI.UiFonts.ApplyFontChoice(choice, GetTree());
    }

    /// <summary>How the HUD's corner panels behave over the game (read every frame by HudCornerFader).</summary>
    public void SetHudCorners(HudCornerMode mode)
    {
        HudCorners = mode;
        _config.SetValue("Video", "HudCorners", (int)mode);
    }

    // ── Comfort: camera shake, flashes, damage numbers ──

    /// <summary>Camera shake, 0 (off) to 1 (full).</summary>
    public float ScreenShake { get; private set; } = 1f;
    public ScreenFlashMode ScreenFlashes { get; private set; } = ScreenFlashMode.Full;
    public HitEffectsMode HitEffects { get; private set; } = HitEffectsMode.Full;
    public bool BossDamageNumbers { get; private set; } = true;
    /// <summary>The quiet heartbeat while the hero is nearly dead.</summary>
    public bool LowHealthBeat { get; private set; } = true;

    /// <summary>
    /// How strong flashes made for impact are, 0 to 1. Cues the player needs (the gold flash before a
    /// parryable strike, floor warnings) never use it.
    /// </summary>
    public static float FlashStrength => Instance?.ScreenFlashes switch
    {
        ScreenFlashMode.Off => 0f,
        ScreenFlashMode.Reduced => 0.4f,
        _ => 1f
    };

    public void SetScreenShake(float amount)
    {
        ScreenShake = Mathf.Clamp(amount, 0f, 1f);
        _config.SetValue("Comfort", "ScreenShake", ScreenShake);
    }

    public void SetScreenFlashes(ScreenFlashMode mode)
    {
        ScreenFlashes = mode;
        _config.SetValue("Comfort", "ScreenFlashes", (int)mode);
    }

    public void SetHitEffects(HitEffectsMode mode)
    {
        HitEffects = mode;
        _config.SetValue("Comfort", "HitEffects", (int)mode);
    }

    /// <summary>One press for a calm picture: little shake, weak flashes, fewer pieces. Each can be changed again alone.</summary>
    public void SetCalmPicture()
    {
        SetScreenShake(0.3f);
        SetScreenFlashes(ScreenFlashMode.Reduced);
        SetHitEffects(HitEffectsMode.Fewer);
    }

    public void SetBossDamageNumbers(bool show)
    {
        BossDamageNumbers = show;
        _config.SetValue("Comfort", "BossDamageNumbers", show);
    }

    public void SetLowHealthBeat(bool on)
    {
        LowHealthBeat = on;
        _config.SetValue("Comfort", "LowHealthBeat", on);
    }

    // ── Hints ──
    public const int MaxParryHints = 3;
    /// <summary>In how many more fights a blade hero is told how to parry (0 after the first parry).</summary>
    public int ParryHintsLeft { get; private set; } = MaxParryHints;

    public void SetParryHintsLeft(int left)
    {
        ParryHintsLeft = left;
        _config.SetValue("Hints", "ParryHintsLeft", left);
        SaveSettings();
    }

    public const int MaxHints = 3;
    private static readonly string[] Hints = { "move", "attack", "dash", "rally", "bomb", "recharge", "guard" };

    /// <summary>How often a hint (<see cref="UI.GuideHints"/>) or key mark (<see cref="UI.FloorKeys"/>) may still be shown; 0 once it was followed.</summary>
    public int HintsLeft(string id) => Mathf.Clamp((int)_config.GetValue("Hints", id, MaxHints), 0, MaxHints);

    public void SetHintsLeft(string id, int left)
    {
        _config.SetValue("Hints", id, left);
        SaveSettings();
    }

    /// <summary>Everything is explained once more, for example to a friend at the same PC.</summary>
    public void ShowHintsAgain()
    {
        foreach (var id in Hints) _config.SetValue("Hints", id, MaxHints);
        SetParryHintsLeft(MaxParryHints);
    }

    /// <summary>The names of four direction keys in short: "ARROWS", "W A S D", or whatever is bound.</summary>
    public string KeyNames(string up, string left, string down, string right)
    {
        if (GetActionKeycode(up) == Key.Up && GetActionKeycode(left) == Key.Left && GetActionKeycode(down) == Key.Down && GetActionKeycode(right) == Key.Right) return "ARROWS";
        return $"{GetActionKeyName(up)} {GetActionKeyName(left)} {GetActionKeyName(down)} {GetActionKeyName(right)}".ToUpper();
    }

    /// <summary>The keys that attack in the chosen mode.</summary>
    public string AttackKeys()
    {
        string one = GetActionKeyName("shoot_facing").ToUpper(), four = KeyNames("shoot_up", "shoot_left", "shoot_down", "shoot_right");
        return ShootingMode switch { ShootingControlMode.SingleButton => one, ShootingControlMode.FourWay => four, _ => AimKeysFree ? $"CLICK, {four} or {one}" : $"CLICK or {one}" };
    }

    /// <summary>What dashes: the bound key, and the right mouse button when the mouse is a weapon.</summary>
    public string DashKeys()
    {
        string key = GetActionKeyName("dash").ToUpper();
        return ShootingMode == ShootingControlMode.Hybrid ? $"{key} or RIGHT CLICK" : key;
    }

    // ── Keybindings ──
    public Key GetActionKeycode(string action)
    {
        if (!InputMap.HasAction(action)) return Key.None;

        foreach (var ev in InputMap.ActionGetEvents(action))
        {
            if (ev is InputEventKey keyEvent)
            {
                return keyEvent.PhysicalKeycode != Key.None ? keyEvent.PhysicalKeycode : keyEvent.Keycode;
            }
        }
        return Key.None;
    }

    public string GetActionKeyName(string action)
    {
        Key key = GetActionKeycode(action);
        return key == Key.None ? "Unassigned" : OS.GetKeycodeString(key);
    }

    /// <summary>Takes these keys from every action, until the next <see cref="Restore"/>: a showcase needs them itself.</summary>
    public void FreeKeys(params Key[] keys)
    {
        foreach (var action in ConfigurableActions)
            if (InputMap.HasAction(action))
                foreach (var ev in InputMap.ActionGetEvents(action))
                    if (ev is InputEventKey k && (System.Array.IndexOf(keys, k.PhysicalKeycode) >= 0 || System.Array.IndexOf(keys, k.Keycode) >= 0)) InputMap.ActionEraseEvent(action, ev);
    }

    public void ApplyKeybind(string action, Key newKey, bool persist = true)
    {
        if (!InputMap.HasAction(action))
        {
            InputMap.AddAction(action);
        }

        // Erase old keyboard events
        var existing = InputMap.ActionGetEvents(action);
        foreach (var ev in existing)
        {
            if (ev is InputEventKey)
            {
                InputMap.ActionEraseEvent(action, ev);
            }
        }

        // Add new key event
        var newEvent = new InputEventKey
        {
            PhysicalKeycode = newKey,
            Keycode = newKey
        };
        InputMap.ActionAddEvent(action, newEvent);

        if (persist)
        {
            _config.SetValue("Keybindings", action, (long)newKey);
            SaveSettings();
        }
        if (Showcase.Active != null) FreeKeys(Key.F3, Key.F5);   // a visitor can't take the showcase's own keys
        SeeAimKeys();
    }

    private void SeeAimKeys() =>
        AimKeysFree = !System.Array.Exists(AimKeys, a => System.Array.Exists(WalkKeys, w => GetActionKeycode(w) == GetActionKeycode(a)));

    private static readonly string[] AimKeys = { "shoot_up", "shoot_down", "shoot_left", "shoot_right" }, WalkKeys = { "move_up", "move_down", "move_left", "move_right" };
    /// <summary>False when somebody walks with the keys that also aim (the arrows): with mouse, arrows and F together
    /// they then only walk, or every step would attack.</summary>
    public bool AimKeysFree { get; private set; } = true;
}
