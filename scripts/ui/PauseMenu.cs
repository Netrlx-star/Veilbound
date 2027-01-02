using Godot;
using System.Collections.Generic;

namespace Veilbound.UI;

/// <summary>
/// Tactical 3-Column Gothic Codex & Pause Menu overlay.
/// Left Pane: Real-time Hero Telemetry & Attributes breakdown.
/// Center Pane: Active Rosary Relic Grid & interactive Inspection Card.
/// Right Pane: Descent Record summary & Sanctuary navigation buttons.
/// </summary>
public partial class PauseMenu : Control
{
    private PanelContainer _leftPanel;
    private PanelContainer _centerPanel;
    private PanelContainer _rightPanel;
    private PanelContainer _inspectionCard;

    private VBoxContainer _telemetryBox;
    private Label _rosaryCountLabel;
    private HFlowContainer _rosaryGrid;
    private Label _rosaryEmptyLabel;

    private Label _inspectionTitle;
    private Label _inspectionType;
    private Label _inspectionDesc;
    private Label _inspectionStats;

    private Label _summaryFloorLabel, _burdensLabel;
    private Label _summaryRoomsLabel;
    private Label _summaryKillsLabel;
    private Label _summaryTreasuryLabel;
    private Label _summaryBossLabel;
    private Label _summarySecretLabel;

    private Button _resumeButton;
    private Button _settingsButton;
    private Button _restartButton;
    private Button _menuButton;
    private SettingsMenu _settingsMenu;

    private TextureRect _vignetteOverlay;
    private VBoxContainer _pausePanel;
    private Label _titleLabel;

    private float _titleTimer = 0.0f;
    private Vector2 _titleBasePos;
    private bool _isOpen = false;

    private static readonly Color DefaultTextColor = new(0.90f, 0.84f, 0.95f);
    private static readonly Color HoverTextColor = new(1.0f, 0.92f, 0.55f);
    private static readonly Color DangerTextColor = new(0.90f, 0.52f, 0.35f);
    private static readonly Color WarningTextColor = new(0.80f, 0.38f, 0.38f);
    private static readonly Color GoldAccentColor = new(0.95f, 0.85f, 0.40f);
    private static readonly Color CyanAccentColor = new(0.35f, 0.85f, 0.95f);
    private static readonly Color DimTextColor = new(0.68f, 0.62f, 0.78f);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.WhenPaused;

        _vignetteOverlay = GetNodeOrNull<TextureRect>("%VignetteOverlay");
        _pausePanel = GetNodeOrNull<VBoxContainer>("%PausePanel");
        if (_pausePanel != null) _pausePanel.Resized += FitHeight;
        _titleLabel = GetNodeOrNull<Label>("%TitleLabel");
        UiFonts.ApplyTitle(_titleLabel);
        // A little room in the header so the bobbing title never brushes the rune line above it
        (_titleLabel?.GetParent() as VBoxContainer)?.AddThemeConstantOverride("separation", 8);

        _leftPanel = GetNodeOrNull<PanelContainer>("%LeftTelemetryPanel");
        _centerPanel = GetNodeOrNull<PanelContainer>("%CenterRosaryPanel");
        _rightPanel = GetNodeOrNull<PanelContainer>("%RightActionsPanel");
        _inspectionCard = GetNodeOrNull<PanelContainer>("%InspectionCard");

        _telemetryBox = GetNodeOrNull<VBoxContainer>("%TelemetryBox");
        _rosaryCountLabel = GetNodeOrNull<Label>("%RosaryCountLabel");
        _rosaryGrid = GetNodeOrNull<HFlowContainer>("%RosaryGrid");
        _rosaryEmptyLabel = GetNodeOrNull<Label>("%RosaryEmptyLabel");

        _inspectionTitle = GetNodeOrNull<Label>("%InspectionTitle");
        _inspectionType = GetNodeOrNull<Label>("%InspectionType");
        _inspectionDesc = GetNodeOrNull<Label>("%InspectionDesc");
        _inspectionStats = GetNodeOrNull<Label>("%InspectionStats");

        _summaryFloorLabel = GetNodeOrNull<Label>("%SummaryFloorLabel");
        _summaryRoomsLabel = GetNodeOrNull<Label>("%SummaryRoomsLabel");
        _summaryKillsLabel = GetNodeOrNull<Label>("%SummaryKillsLabel");
        _summaryTreasuryLabel = GetNodeOrNull<Label>("%SummaryTreasuryLabel");

        // Floor guardian + secret chamber lines, added under the treasury line
        if (_summaryTreasuryLabel?.GetParent() is Container summaryBox)
        {
            _summaryBossLabel = new Label { Name = "SummaryBossLabel" };
            _summaryBossLabel.AddThemeFontSizeOverride("font_size", 13);
            _summaryBossLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.45f, 0.45f));
            summaryBox.AddChild(_summaryBossLabel);

            _summarySecretLabel = new Label { Name = "SummarySecretLabel" };
            _summarySecretLabel.AddThemeFontSizeOverride("font_size", 13);
            summaryBox.AddChild(_summarySecretLabel);
        }

        _resumeButton = GetNode<Button>("%ResumeButton");
        _settingsButton = GetNode<Button>("%SettingsButton");
        _restartButton = GetNode<Button>("%RestartButton");
        _menuButton = GetNode<Button>("%MenuButton");
        _settingsMenu = GetNodeOrNull<SettingsMenu>("%SettingsMenu");

        // 1. Procedural menu vignette
        if (_vignetteOverlay != null)
            _vignetteOverlay.Texture = Systems.AtmosphereGenerator.GetMenuVignetteTexture();

        // Drifting mist over the dimmed game (above the dim layer, under the vignette and panels)
        if (GetNodeOrNull<Control>("DimOverlay") is Control dim)
        {
            var mist = new MenuBackdrop { Name = "PauseMist", Mode = MenuBackdrop.BackdropMode.Mist, FogDensity = 0.30f };
            AddChild(mist);
            MoveChild(mist, dim.GetIndex() + 1);
        }

        // 2. Style the 3 column tome panels with gothic beveled borders
        Color panelBg = new(0.08f, 0.06f, 0.12f, 0.94f);
        Color panelBorder = new(0.36f, 0.28f, 0.48f, 0.80f);
        var panelBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(panelBg, panelBorder, 2.0f, 6.0f);

        _leftPanel?.AddThemeStyleboxOverride("panel", panelBox);
        _centerPanel?.AddThemeStyleboxOverride("panel", panelBox);
        _rightPanel?.AddThemeStyleboxOverride("panel", panelBox);

        // Style the inspection card with an occult amber tint
        Color inspectBg = new(0.12f, 0.09f, 0.17f, 0.96f);
        Color inspectBorder = new(0.65f, 0.52f, 0.28f, 0.85f);
        var inspectBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(inspectBg, inspectBorder, 1.5f, 4.0f);
        _inspectionCard?.AddThemeStyleboxOverride("panel", inspectBox);

        // 3. Style all buttons with gothic stone language
        StyleGothicButton(_resumeButton, isAccent: true);
        StyleGothicButton(_settingsButton);
        StyleGothicButton(_restartButton, dangerLevel: 1);
        StyleGothicButton(_menuButton, dangerLevel: 2);

        _resumeButton.Pressed += OnResumePressed;
        _settingsButton.Pressed += OnSettingsPressed;
        _restartButton.Pressed += OnRestartPressed;
        _menuButton.Pressed += OnMenuPressed;
        AddChild(new PlayLogSign());

        Visible = false;
    }

    public override void _Process(double delta)
    {
        if (!_isOpen || _titleLabel == null) return;

        // The title lives in a VBoxContainer that decides its resting position (and re-decides it
        // when the layout changes, e.g. a new text size). Bob around that position: whenever the
        // label isn't where we last put it, the container has re-laid it out, so take that as base.
        // (Capturing the base in _Ready read (0, 0) before layout and drew the title over the
        // rune line above it.)
        var current = _titleLabel.Position;
        if (!_hasTitleBase || current != _titleLastWritten) { _titleBasePos = current; _hasTitleBase = true; }

        _titleTimer += (float)delta * 2.0f;
        _titleLastWritten = new Vector2(_titleBasePos.X, _titleBasePos.Y + Mathf.Sin(_titleTimer) * 2.5f);
        _titleLabel.Position = _titleLastWritten;
    }

    /// <summary>With large text the hero's column is taller than the window: then the whole menu is drawn a little smaller.</summary>
    private void FitHeight()
    {
        if (_pausePanel.GetParent() is not Control frame) return;
        frame.PivotOffset = frame.Size / 2f;
        frame.Scale = Vector2.One * Mathf.Min(1f, (GetViewportRect().Size.Y - 8f) / Mathf.Max(1f, _pausePanel.Size.Y));
    }

    private bool _hasTitleBase;
    private Vector2 _titleLastWritten;

    private Tween _fade;

    public void Open()
    {
        // The HUD adds banners/toasts as later children with raised z-index (up to 50);
        // draw the pause menu above all of them.
        GetParent()?.MoveChild(this, -1);
        ZIndex = 100;
        Visible = true;
        _isOpen = true;
        GetTree().Paused = true;

        // Query player stats and descent state
        var player = Player.PlayerController.Instance 
            ?? GetTree().GetFirstNodeInGroup("player") as Player.PlayerController;
        var stats = player?.Stats;

        PopulateHeroTelemetry(stats);
        PopulateRosaryGrid(stats);
        PopulateDescentRecord(stats);
        if (Systems.Showcase.Active != null)
        {
            _restartButton.Text = "START AGAIN  [F5]";
            _menuButton.Text = "BACK TO THE STATIONS";
        }
        if (Systems.GameManager.Instance?.DemoMode == true) AddGlassButton();

        // Slide in from center with scale pop
        if (_pausePanel != null)
        {
            _pausePanel.PivotOffset = _pausePanel.Size / 2.0f;
            _pausePanel.Scale = new Vector2(0.92f, 0.92f);
        }

        Modulate = new Color(1, 1, 1, 0);
        _fade?.Kill();   // a fade-out still running would hide it again and leave the game paused
        // In real time: a boss's kill may be running in slow motion behind it
        var tween = _fade = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetIgnoreTimeScale().SetParallel(true);
        tween.TweenProperty(this, "modulate:a", 1.0f, 0.20);

        if (_pausePanel != null)
        {
            tween.TweenProperty(_pausePanel, "scale", Vector2.One, 0.22)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }

        _resumeButton.GrabFocus();
    }

    public void Close()
    {
        _isOpen = false;
        GetTree().Paused = false;

        _fade?.Kill();
        var tween = _fade = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetIgnoreTimeScale();
        tween.TweenProperty(this, "modulate:a", 0.0f, 0.15);
        tween.TweenCallback(Callable.From(() => Visible = false));
    }

    private void PopulateHeroTelemetry(Player.PlayerStats stats)
    {
        if (_telemetryBox == null) return;

        foreach (Node child in _telemetryBox.GetChildren())
            child.QueueFree();

        var header = new Label
        {
            Text = "✦ HERO TELEMETRY ✦",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        header.AddThemeColorOverride("font_color", GoldAccentColor);
        header.AddThemeFontSizeOverride("font_size", 15);
        _telemetryBox.AddChild(header);

        var hero = Systems.CharacterCatalog.Selected;
        string className = hero.Title;
        string classSubtitle = hero.PauseSubtitle;

        var classLabel = new Label
        {
            Text = $"[ {className} ]",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        classLabel.AddThemeColorOverride("font_color", hero.TitleColor);
        classLabel.AddThemeFontSizeOverride("font_size", 14);
        _telemetryBox.AddChild(classLabel);

        var classSubLabel = new Label
        {
            Text = classSubtitle,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        classSubLabel.AddThemeColorOverride("font_color", DimTextColor);
        classSubLabel.AddThemeFontSizeOverride("font_size", 11);
        _telemetryBox.AddChild(classSubLabel);

        _telemetryBox.AddChild(new HSeparator());

        if (stats == null)
        {
            var noData = new Label { Text = "No Telemetry Signal..." };
            noData.AddThemeColorOverride("font_color", DimTextColor);
            _telemetryBox.AddChild(noData);
            return;
        }

        // Vitals
        int fullHearts = stats.CurrentHealth / 2;
        int halfHearts = stats.CurrentHealth % 2;
        int emptyHearts = (stats.MaxHealth - stats.CurrentHealth) / 2;
        string heartGlyphs = new string('♥', fullHearts) + (halfHearts > 0 ? "½" : "") + new string('♡', emptyHearts);

        AddTelemetryRow("Soul Vessels", $"{stats.CurrentHealth}/{stats.MaxHealth} HP  {heartGlyphs}", new Color(1.0f, 0.35f, 0.45f));
        AddTelemetryRow("Blood Rally", RallyText(stats), new Color(1.0f, 0.75f, 0.20f));

        _telemetryBox.AddChild(new HSeparator());

        // Combat Attributes
        AddTelemetryRow("Damage", $"{stats.Damage:F1} ⚔", GoldAccentColor);
        AddTelemetryRow("Attack Rate", $"{1.0f / stats.FireRate:F1}/s 🏹", CyanAccentColor);
        AddTelemetryRow("Move Speed", $"{stats.MoveSpeed:F0} 👟", DefaultTextColor);
        AddTelemetryRow("Shot Range", $"{stats.ProjectileRange:F0} 🎯", DefaultTextColor);
        AddTelemetryRow("Fortune", $"{(stats.Luck >= 0 ? "+" : "")}{stats.Luck:F1} 🎲", GoldAccentColor);
        AddTelemetryRow("Multishot", $"{stats.Multishot}x Spread 💥", stats.Multishot > 1 ? CyanAccentColor : DefaultTextColor);

        // Every projectile behaviour the hero has (they stack); melee heroes carry them on the Blade Echo
        var mods = new List<string>();
        foreach (var b in stats.Behaviours)
            mods.Add(b switch { "pierce" => "Piercing", "bounce" => "Bouncing", "split" => "Splitting", "homing" => "Homing", _ => b });
        var played = Player.PlayerController.Instance?.Hero ?? hero;   // the Mummer's roll, the Sundered's form
        bool blade = played.Attack == Systems.AttackStyle.Blade;
        string modText = mods.Count == 0 ? (blade ? "Standard Blade" : "Standard Tear")
            : (blade ? "Echo: " : "") + string.Join(" + ", mods);
        AddTelemetryRow("Weapon Mod", modText, mods.Count > 0 ? CyanAccentColor : DimTextColor);

        // Statuses stack too (Caustic Flame = poison + burn from its two relics)
        var statusNames = new List<string>();
        foreach (var s in stats.InflictedStatuses) statusNames.Add(s == Enemies.StatusEffectType.Slow ? "Frost" : s.ToString());
        if (played.Element.Power == Systems.HeroPower.Rupture && !statusNames.Contains("Bleed")) statusNames.Add("Bleed");
        string statusText = statusNames.Count > 0 ? string.Join(" + ", statusNames) : "None";
        Color statusColor = stats.InflictedStatus switch
        {
            Enemies.StatusEffectType.Poison => new Color(0.4f, 0.95f, 0.4f),
            Enemies.StatusEffectType.Burn => new Color(1.0f, 0.55f, 0.2f),
            Enemies.StatusEffectType.Bleed => new Color(0.95f, 0.2f, 0.3f),
            _ => DimTextColor
        };
        AddTelemetryRow("Curse Afflicted", statusText, stats.HasCausticFlame ? new Color(0.75f, 0.95f, 0.25f) : statusColor);
        void Explained(string kind, string name, Color color, string rule)
        {
            AddTelemetryRow(kind, name, color);
            var text = new Label { Text = rule, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Right };
            text.AddThemeColorOverride("font_color", DimTextColor);
            text.AddThemeFontSizeOverride("font_size", 11);
            _telemetryBox.AddChild(text);
        }
        Explained("Power", played.Element.PowerName, played.TitleColor, played.Element.PowerText);
        if (Systems.HeroPaths.Find(Systems.GameManager.Instance?.RunPath) is { } path) Explained("Path", path.Name, Systems.HeroPaths.Color, path.Special);   // the whole rule is in the Reliquary: here it would be too tall

        string dashKey = Systems.SettingsManager.Instance?.GetActionKeyName("dash") ?? "Shift";
        float dashCd = (float)(Player.PlayerController.Instance?.DashSeconds ?? Player.PlayerController.DashCooldown);
        AddTelemetryRow($"Dodge Dash [{dashKey}]", $"{dashCd:F1}s cooldown", stats.DashCooldownMultiplier < 1.0f ? CyanAccentColor : DefaultTextColor);

        _telemetryBox.AddChild(new HSeparator());

        // Active Relic Slot
        string useKey = Systems.SettingsManager.Instance?.GetActionKeyName("use_item") ?? "SPACE";
        string activeName = stats.HeldActiveItem != null ? stats.HeldActiveItem.Name : "None";
        string activeStatus = stats.HeldActiveItem != null
            ? $"{stats.ActiveItemCharges}/{stats.HeldActiveItem.MaxCharges} Charges {(stats.ActiveItemCharges >= stats.HeldActiveItem.MaxCharges ? "(READY!)" : "")}"
            : "No Relic Attuned";
        AddTelemetryRow($"Active [{useKey}]", $"{activeName}", stats.HeldActiveItem != null ? GoldAccentColor : DimTextColor);
        AddTelemetryRow("Charges", activeStatus, stats.HeldActiveItem != null && stats.ActiveItemCharges >= stats.HeldActiveItem.MaxCharges ? CyanAccentColor : DimTextColor);
    }

    /// <summary>What can be won back now, and what it takes.</summary>
    private static string RallyText(Player.PlayerStats stats)
    {
        var hero = Player.PlayerController.Instance;
        bool blade = hero?.Hero?.Attack == Systems.AttackStyle.Blade;
        string price = $"{hero?.Rally.Needed(blade) ?? 3} {(blade ? "swings" : "shots")} for half a heart, {stats.RallyWindow:0.#}s";
        return stats.RallyHealth > 0 ? $"{stats.RallyHealth / 2.0f:0.#} ♥ · {price}" : price;
    }

    private void AddTelemetryRow(string labelText, string valText, Color valColor)
    {
        var row = new HBoxContainer();
        row.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        var lbl = new Label
        {
            Text = labelText,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        lbl.AddThemeColorOverride("font_color", DimTextColor);
        lbl.AddThemeFontSizeOverride("font_size", 12);

        var val = new Label
        {
            Text = valText,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        val.AddThemeColorOverride("font_color", valColor);
        val.AddThemeFontSizeOverride("font_size", 12);

        row.AddChild(lbl);
        row.AddChild(val);
        _telemetryBox.AddChild(row);
    }

    private void PopulateRosaryGrid(Player.PlayerStats stats)
    {
        if (_rosaryGrid == null) return;

        foreach (Node child in _rosaryGrid.GetChildren())
            child.QueueFree();

        var items = stats?.CollectedItems ?? new List<Items.ItemData>();
        int synergyCount = stats?.ActiveSynergies.Count ?? 0;
        if (_rosaryCountLabel != null)
            _rosaryCountLabel.Text = synergyCount > 0
                ? $"Claimed Relics & Arcana ({items.Count}) · ✦ {synergyCount} Synerg{(synergyCount == 1 ? "y" : "ies")}"
                : $"Claimed Relics & Arcana ({items.Count})";

        var scroll = _rosaryGrid.GetParent<ScrollContainer>();

        if (items.Count == 0)
        {
            if (_rosaryEmptyLabel != null) _rosaryEmptyLabel.Visible = true;
            if (scroll != null) scroll.Visible = false;

            if (_inspectionTitle != null) _inspectionTitle.Text = "No Relics Attuned";
            if (_inspectionType != null) _inspectionType.Text = "✦ SEEK THE DARK VAULTS ✦";
            if (_inspectionDesc != null) _inspectionDesc.Text = "Hover or select any relic in the rosary grid once discovered to inspect its lore and dark boons.";
            if (_inspectionStats != null) _inspectionStats.Text = "";
            return;
        }

        if (_rosaryEmptyLabel != null) _rosaryEmptyLabel.Visible = false;
        if (scroll != null) scroll.Visible = true;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var btn = new Button
            {
                CustomMinimumSize = new Vector2(44, 44),
                TooltipText = item.Name
            };

            Color itemColor = item.ItemColor;
            Color border = new(0.50f, 0.40f, 0.65f, 0.85f);
            var normalBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(new Color(itemColor.R * 0.35f, itemColor.G * 0.35f, itemColor.B * 0.35f, 0.95f), border, 1.5f, 4.0f);
            var hoverBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(new Color(itemColor.R * 0.6f, itemColor.G * 0.6f, itemColor.B * 0.6f, 1.0f), GoldAccentColor, 2.0f, 4.0f);

            btn.AddThemeStyleboxOverride("normal", normalBox);
            btn.AddThemeStyleboxOverride("hover", hoverBox);
            btn.AddThemeStyleboxOverride("pressed", hoverBox);
            btn.AddThemeStyleboxOverride("focus", hoverBox);

            // Icon representation: the relic's pixel icon at 2x, or its initial if it has none
            var relicIcon = Items.ItemIcons.Get(item.Name);
            if (relicIcon != null)
            {
                var iconRect = new TextureRect { MouseFilter = Control.MouseFilterEnum.Ignore };
                Items.ItemIcons.Show(iconRect, relicIcon, 32);
                iconRect.SetAnchorsPreset(Control.LayoutPreset.Center);
                iconRect.OffsetLeft = -16; iconRect.OffsetTop = -16;
                iconRect.OffsetRight = 16; iconRect.OffsetBottom = 16;
                btn.AddChild(iconRect);
            }
            else
            {
                string initial = item.Name.Length > 0 ? item.Name.Substring(0, 1) : "✦";
                btn.Text = initial;
                btn.AddThemeColorOverride("font_color", GoldAccentColor);
                btn.AddThemeFontSizeOverride("font_size", 16);
            }

            btn.MouseEntered += () => DisplayRelicInspection(item);
            btn.Pressed += () => DisplayRelicInspection(item);

            _rosaryGrid.AddChild(btn);
        }

        // Active synergies get their own glowing ✦ tiles after the relics
        foreach (var synergyId in stats.ActiveSynergies)
        {
            var syn = Items.SynergyData.FindById(synergyId);
            if (syn == null) continue;

            var btn = new Button
            {
                CustomMinimumSize = new Vector2(44, 44),
                TooltipText = $"Synergy: {syn.Name}",
                Text = "✦"
            };
            var normalBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(
                new Color(syn.Color.R * 0.30f, syn.Color.G * 0.30f, syn.Color.B * 0.30f, 0.95f), syn.Color, 2.0f, 4.0f);
            var hoverBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(
                new Color(syn.Color.R * 0.55f, syn.Color.G * 0.55f, syn.Color.B * 0.55f, 1.0f), GoldAccentColor, 2.0f, 4.0f);
            btn.AddThemeStyleboxOverride("normal", normalBox);
            btn.AddThemeStyleboxOverride("hover", hoverBox);
            btn.AddThemeStyleboxOverride("pressed", hoverBox);
            btn.AddThemeStyleboxOverride("focus", hoverBox);
            btn.AddThemeColorOverride("font_color", syn.Color);
            btn.AddThemeFontSizeOverride("font_size", 18);

            btn.MouseEntered += () => DisplaySynergyInspection(syn);
            btn.Pressed += () => DisplaySynergyInspection(syn);
            _rosaryGrid.AddChild(btn);
        }

        // Default display the first relic
        DisplayRelicInspection(items[0]);
    }

    private void DisplaySynergyInspection(Items.SynergyData syn)
    {
        if (syn == null) return;

        if (_inspectionTitle != null)
        {
            _inspectionTitle.Text = syn.Name;
            _inspectionTitle.AddThemeColorOverride("font_color", syn.Color);
        }
        if (_inspectionType != null) _inspectionType.Text = "✦ RELIC SYNERGY ✦";
        if (_inspectionDesc != null) _inspectionDesc.Text = syn.Description;
        if (_inspectionStats != null) _inspectionStats.Text = syn.IsTransformation
            ? $"Set: any {syn.Required} of " + string.Join(", ", System.Array.ConvertAll(syn.Members, Items.SynergyData.NameOf))
            : $"Forged from: {syn.ItemAName} + {syn.ItemBName}";
    }

    private void DisplayRelicInspection(Items.ItemData item)
    {
        if (item == null) return;

        if (_inspectionTitle != null)
        {
            _inspectionTitle.Text = item.Name;
            _inspectionTitle.AddThemeColorOverride("font_color", item.ItemColor);
        }

        if (_inspectionType != null)
            _inspectionType.Text = "✦ PASSIVE RELIC ✦";

        if (_inspectionDesc != null)
            _inspectionDesc.Text = item.Description;

        if (_inspectionStats != null)
        {
            string summary = item.GetStatSummary();
            string text = !string.IsNullOrEmpty(summary) ? $"Stat Boons: {summary}" : "";

            // Synergy hints: which relic completes a pairing, and whether it is already active
            var stats = Player.PlayerController.Instance?.Stats;
            foreach (var syn in Items.SynergyData.ForRelic(item.Id))
            {
                bool active = stats != null && stats.ActiveSynergies.Contains(syn.Id);
                string line = active
                    ? (syn.IsTransformation ? $"✦ {syn.Name} transformation ACTIVE" : $"✦ {syn.Name} ACTIVE (with {syn.PartnerNameOf(item.Id)})")
                    : syn.IsTransformation
                        ? $"✧ Part of the {syn.Name} set ({syn.OwnedCount(Items.SynergyData.OwnedIds(stats ?? new Player.PlayerStats()))}/{syn.Required})"
                        : $"✧ Pairs with {syn.PartnerNameOf(item.Id)} → {syn.Name}";
                text = string.IsNullOrEmpty(text) ? line : $"{text}\n{line}";
            }

            _inspectionStats.Text = text;
        }
    }

    private void PopulateDescentRecord(Player.PlayerStats stats)
    {
        int floor = Systems.GameManager.Instance?.CurrentFloor ?? 1;
        int rooms = Systems.GameManager.Instance?.RoomsCleared ?? 0;
        int kills = stats?.EnemiesKilled ?? 0;
        var mode = Systems.DifficultyScaler.CurrentMode;
        var profile = Systems.DifficultyScaler.GetProfile(mode);
        float hpMult = Systems.DifficultyScaler.GetEnemyHpMultiplier(floor, mode);

        var chapter = Systems.DifficultyScaler.GetFloorChapter(floor);
        if (_summaryFloorLabel != null)
        {
            _summaryFloorLabel.Text = $"Floor {floor} · {chapter.ShortName} · {profile.ShortName} ({hpMult:F2}× HP)";
            _summaryFloorLabel.AddThemeColorOverride("font_color", profile.AccentColor);
            if (_burdensLabel == null)
            {
                _summaryFloorLabel.AddSibling(_burdensLabel = new Label { Name = "Burdens" });
                _burdensLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.45f, 0.40f));
                _burdensLabel.AddThemeFontSizeOverride("font_size", 13);
            }
            _burdensLabel.Text = Systems.BurdenCatalog.Names(Systems.GameManager.Instance?.RunBurdens, "\n");
            _burdensLabel.Visible = _burdensLabel.Text != "";
        }

        if (_summaryRoomsLabel != null)
            _summaryRoomsLabel.Text = $"Chambers Purged: {rooms}";

        if (_summaryKillsLabel != null)
            _summaryKillsLabel.Text = $"Foes Banished: {kills}";

        if (_summaryTreasuryLabel != null)
            _summaryTreasuryLabel.Text = $"🪙 {stats?.Coins ?? 0}   💣 {stats?.Bombs ?? 0}   🗝 {stats?.Keys ?? 0}";

        if (_summaryBossLabel != null)
            _summaryBossLabel.Text = $"💀 Guardian: {Systems.RoomManager.GetBossNameForFloor(floor)}";

        if (_summarySecretLabel != null)
        {
            var rm = Systems.RoomManager.Instance;
            bool hasSecret = rm?.SecretRoomPos != null;
            bool found = rm?.IsSecretRevealed ?? false;
            _summarySecretLabel.Visible = hasSecret;
            _summarySecretLabel.Text = found
                ? "◆ Secret Chamber: Found"
                : "◆ Secret Chamber: Hidden · seek a cracked wall";
            _summarySecretLabel.AddThemeColorOverride("font_color", found ? new Color(0.80f, 0.60f, 1.0f) : DimTextColor);
        }
    }

    private void StyleGothicButton(Button button, bool isAccent = false, int dangerLevel = 0)
    {
        if (button == null) return;

        Color normalBg = new(0.10f, 0.08f, 0.14f, 0.92f);
        Color normalBorder = isAccent
            ? new Color(0.80f, 0.65f, 0.28f, 0.85f)
            : dangerLevel == 2 ? new Color(0.52f, 0.22f, 0.22f, 0.75f)
            : dangerLevel == 1 ? new Color(0.52f, 0.35f, 0.20f, 0.75f)
            : new Color(0.36f, 0.30f, 0.46f, 0.72f);

        Color hoverBg = new(0.18f, 0.13f, 0.26f, 0.96f);
        Color hoverBorder = isAccent
            ? new Color(1.0f, 0.88f, 0.42f, 1.0f)
            : dangerLevel == 2 ? new Color(0.90f, 0.38f, 0.38f, 1.0f)
            : dangerLevel == 1 ? new Color(0.90f, 0.60f, 0.28f, 1.0f)
            : new Color(0.90f, 0.76f, 0.34f, 1.0f);

        Color pressedBg = new(0.14f, 0.10f, 0.20f, 0.98f);

        var normalBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(normalBg, normalBorder, 1.5f, 4.0f);
        var hoverBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(hoverBg, hoverBorder, 2.0f, 4.0f);
        var pressedBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(pressedBg, hoverBorder, 2.0f, 4.0f);

        button.AddThemeStyleboxOverride("normal", normalBox);
        button.AddThemeStyleboxOverride("hover", hoverBox);
        button.AddThemeStyleboxOverride("pressed", pressedBox);
        button.AddThemeStyleboxOverride("focus", hoverBox);

        Color baseColor = isAccent ? DefaultTextColor
            : dangerLevel == 2 ? WarningTextColor
            : dangerLevel == 1 ? DangerTextColor
            : DefaultTextColor;
        button.AddThemeColorOverride("font_color", baseColor);

        button.PivotOffset = button.Size / 2.0f;
        button.MouseEntered += () => AnimateButtonHover(button, true, hoverBorder);
        button.FocusEntered += () => AnimateButtonHover(button, true, hoverBorder);
        button.MouseExited += () => AnimateButtonHover(button, false, baseColor);
        button.FocusExited += () => AnimateButtonHover(button, false, baseColor);
    }

    private void AnimateButtonHover(Button button, bool hovered, Color targetColor)
    {
        button.PivotOffset = button.Size / 2.0f;
        var tween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetIgnoreTimeScale().SetParallel(true);

        if (hovered)
        {
            tween.TweenProperty(button, "scale", new Vector2(1.04f, 1.04f), 0.12)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(button, "theme_override_colors/font_color", HoverTextColor, 0.12);
        }
        else
        {
            tween.TweenProperty(button, "scale", Vector2.One, 0.14)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(button, "theme_override_colors/font_color", targetColor, 0.14);
        }
    }

    private void OnResumePressed() => Close();

    /// <summary>Escape resumes (Game opened this menu, but is paused now and gets no input).</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!_isOpen || _settingsMenu?.Visible == true || !@event.IsActionPressed("ui_cancel")) return;
        Close();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Only on the demo profile: the Glass View, for whoever doesn't know its key.</summary>
    private void AddGlassButton()
    {
        if (_menuButton.GetParent().HasNode("GlassButton")) return;
        var glass = new Button { Name = "GlassButton", Text = "GLASS VIEW  [F3]", CustomMinimumSize = _menuButton.CustomMinimumSize };
        glass.AddThemeFontSizeOverride("font_size", _menuButton.GetThemeFontSize("font_size"));
        StyleGothicButton(glass);
        glass.Pressed += () => { OnResumePressed(); Systems.Showcase.Instance?.Glass.Toggle(); };
        _menuButton.GetParent().AddChild(glass);
        _menuButton.GetParent().MoveChild(glass, _menuButton.GetIndex());
    }

    private void OnSettingsPressed() => _settingsMenu?.Open();

    private void OnRestartPressed()
    {
        if (Systems.Showcase.Active != null) { Systems.Showcase.Instance.StartAgain(); return; }
        if (Systems.BossDuels.Active != null) { Systems.BossDuels.Instance.Again(); return; }   // nothing is lost: no question
        bool won = Systems.GameManager.Instance?.RunWon == true;
        AskFirst.Show(this, $"This ends your run on floor {Systems.GameManager.Instance?.CurrentFloor ?? 1}.{(won ? " Your win stays." : "")}", "RESTART", () =>
        {
            if (won) Close();   // the end page comes first
            _isOpen = false;
            GetTree().Paused = false;
            Systems.GameManager.Instance?.RestartRun();
        });
    }

    private void OnMenuPressed()
    {
        if (Systems.Showcase.Active != null) { Systems.Showcase.Instance.Leave(); return; }
        if (Systems.BossDuels.Active != null) { Systems.BossDuels.Instance.Leave(toWindow: true); return; }
        _isOpen = false;
        GetTree().Paused = false;
        Systems.GameManager.Instance?.ReturnToMenu();
    }
}
