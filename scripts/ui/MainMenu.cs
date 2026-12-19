using Godot;

namespace Veilbound.UI;

/// <summary>
/// Atmospheric gothic Main Menu screen.
/// Features a dedicated Heroic Altar preview with animated character sprite,
/// detailed class stats breakdown, drifting ember particles,
/// gothic styled buttons, the animated hero on its altar, and diploma project watermark.
/// Inspired by Hollow Knight, Darkest Dungeon, and Blasphemous.
/// </summary>
public partial class MainMenu : Control
{
    private Button _continueButton;
    private Button _playButton;
    private Button _leaderboardButton;
    private Button _creditsButton;
    private CreditsModal _creditsModal;
    private Button _characterSelectBtn;
    private Button _settingsButton;
    private Button _exitButton;
    private Button _accountStatusBtn;

    private Button _normalDiffBtn;
    private Button _hardDiffBtn;
    private Button _nightmareDiffBtn;
    private PanelContainer _difficultyInfoPanel;
    private Label _difficultyTitleLabel;
    private Label _difficultyDescLabel;

    private Label _titleLabel;
    private SettingsMenu _settingsMenu;
    private AccountModal _accountModal;
    private LeaderboardModal _leaderboardModal;

    private Control _parallaxRoot;
    private TextureRect _vignetteOverlay;
    private TextureRect _pedestalSprite;
    private TextureRect _heroSprite;
    private Label _heroTitleLabel;
    private Label _heroSubtitleLabel;
    private PanelContainer _heroStatsPanel;
    private Label _statHpLabel;
    private Label _statDmgLabel;
    private Label _statSpeedLabel;
    private Label _statWeaponLabel;
    private Label _statSpecialLabel;
    private Control _heroStage;

    private float _titleTimer = 0.0f;
    private float _heroFloatTimer = 0.0f;
    private Vector2 _titleBasePos;
    private Vector2 _heroBasePos;

    private static readonly Color DefaultButtonTextColor = new(0.90f, 0.85f, 0.95f);
    private static readonly Color HoverButtonTextColor = new(1.0f, 0.92f, 0.55f);

    public override void _Ready()
    {
        Systems.AssetGenerator.InitializeAssets();

        _parallaxRoot = GetNodeOrNull<Control>("%ParallaxRoot");
        _vignetteOverlay = GetNodeOrNull<TextureRect>("%VignetteOverlay");
        _pedestalSprite = GetNodeOrNull<TextureRect>("%PedestalSprite");
        _heroSprite = GetNodeOrNull<TextureRect>("%HeroSprite");
        _heroTitleLabel = GetNodeOrNull<Label>("%HeroTitleLabel");
        _heroSubtitleLabel = GetNodeOrNull<Label>("%HeroSubtitleLabel");
        _heroStatsPanel = GetNodeOrNull<PanelContainer>("%HeroStatsPanel");
        _statHpLabel = GetNodeOrNull<Label>("%StatHpLabel");
        _statDmgLabel = GetNodeOrNull<Label>("%StatDmgLabel");
        _statSpeedLabel = GetNodeOrNull<Label>("%StatSpeedLabel");
        _statWeaponLabel = GetNodeOrNull<Label>("%StatWeaponLabel");
        _statSpecialLabel = GetNodeOrNull<Label>("%StatSpecialLabel");
        _heroStage = GetNodeOrNull<Control>("%HeroStage");

        _continueButton = GetNodeOrNull<Button>("%ContinueButton");
        _playButton = GetNode<Button>("%PlayButton");
        _leaderboardButton = GetNodeOrNull<Button>("%LeaderboardButton");
        _characterSelectBtn = GetNodeOrNull<Button>("%CharacterSelectBtn");
        _settingsButton = GetNode<Button>("%SettingsButton");
        _exitButton = GetNode<Button>("%ExitButton");
        _accountStatusBtn = GetNodeOrNull<Button>("%AccountStatusBtn");
        _normalDiffBtn = GetNodeOrNull<Button>("%NormalDiffBtn");
        _hardDiffBtn = GetNodeOrNull<Button>("%HardDiffBtn");
        _nightmareDiffBtn = GetNodeOrNull<Button>("%NightmareDiffBtn");
        _difficultyInfoPanel = GetNodeOrNull<PanelContainer>("%DifficultyInfoPanel");
        _difficultyTitleLabel = GetNodeOrNull<Label>("%DifficultyTitleLabel");
        _difficultyDescLabel = GetNodeOrNull<Label>("%DifficultyDescLabel");
        _titleLabel = GetNodeOrNull<Label>("%TitleLabel");
        UiFonts.ApplyTitle(_titleLabel);
        _settingsMenu = GetNodeOrNull<SettingsMenu>("%SettingsMenu");
        _accountModal = GetNodeOrNull<AccountModal>("%AccountModal");
        _leaderboardModal = GetNodeOrNull<LeaderboardModal>("%LeaderboardModal");

        // 1. Setup Procedural Atmospheric Visuals
        if (_vignetteOverlay != null)
        {
            _vignetteOverlay.Texture = Systems.AtmosphereGenerator.GetMenuVignetteTexture();
        }

        if (_pedestalSprite != null)
        {
            _pedestalSprite.Texture = Systems.AtmosphereGenerator.GetAltarPedestalTexture();
        }

        if (_heroStatsPanel != null)
        {
            var panelBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(
                new Color(0.08f, 0.07f, 0.12f, 0.92f),
                new Color(0.35f, 0.30f, 0.48f, 0.85f),
                1.5f,
                6.0f
            );
            _heroStatsPanel.AddThemeStyleboxOverride("panel", panelBox);
        }

        // Add Altar embers
        if (_heroStage != null)
        {
            var altarEmbers = Systems.AtmosphereGenerator.CreateEmberParticles(
                new Vector2(220, 175),
                new Color(0.95f, 0.70f, 0.25f, 0.55f),
                16
            );
            _heroStage.AddChild(altarEmbers);
            _heroStage.MoveChild(altarEmbers, 1);
        }

        // Crypt backdrop (windows, pillars, torches, fog) right above the plain background colour
        if (_parallaxRoot?.GetNodeOrNull<Control>("Background") is Control flatBg)
        {
            var backdrop = new MenuBackdrop { Name = "CryptBackdrop", Mode = MenuBackdrop.BackdropMode.Crypt };
            _parallaxRoot.AddChild(backdrop);
            _parallaxRoot.MoveChild(backdrop, flatBg.GetIndex() + 1);
        }

        // Add Menu background floating dust
        if (_parallaxRoot != null)
        {
            var menuDust = Systems.AtmosphereGenerator.CreateAmbientDustParticles(
                new Vector2(1280, 720),
                new Color(0.65f, 0.70f, 0.90f, 0.18f),
                24
            );
            _parallaxRoot.AddChild(menuDust);
            _parallaxRoot.MoveChild(menuDust, 2);
        }

        if (_titleLabel != null)
        {
            _titleBasePos = _titleLabel.Position;
        }

        if (_heroSprite != null)
        {
            _heroBasePos = _heroSprite.Position;
        }

        // Credits: window built in code, button added above "Surrender to Void"
        _creditsModal = new CreditsModal();
        AddChild(_creditsModal);
        _creditsButton = new Button
        {
            Name = "CreditsButton",
            Text = "▸ CREDITS",
            CustomMinimumSize = new Vector2(340, 40)
        };
        _creditsButton.AddThemeFontSizeOverride("font_size", 16);
        if (_exitButton.GetParent() is Container menuButtons)
        {
            menuButtons.AddChild(_creditsButton);
            menuButtons.MoveChild(_creditsButton, _exitButton.GetIndex());
        }
        _creditsButton.Pressed += () => _creditsModal.Open();

        // 2. Style Gothic Buttons
        StyleGothicButton(_creditsButton);
        StyleGothicButton(_playButton);
        if (_leaderboardButton != null) StyleGothicButton(_leaderboardButton, isGoldAccent: true);
        StyleGothicButton(_settingsButton);
        StyleGothicButton(_exitButton);
        if (_characterSelectBtn != null) StyleGothicButton(_characterSelectBtn);
        if (_continueButton != null) StyleGothicButton(_continueButton, isGoldAccent: true);
        if (_accountStatusBtn != null) StyleGothicButton(_accountStatusBtn, isGoldAccent: true);

        // 3. Connect signals
        _playButton.Pressed += OnPlayPressed;
        if (_leaderboardButton != null) _leaderboardButton.Pressed += () => _leaderboardModal?.Open();
        _settingsButton.Pressed += OnSettingsPressed;
        _exitButton.Pressed += OnExitPressed;
        if (_continueButton != null) _continueButton.Pressed += OnContinuePressed;
        if (_accountStatusBtn != null) _accountStatusBtn.Pressed += () => _accountModal?.Open();

        if (_characterSelectBtn != null)
        {
            _characterSelectBtn.Pressed += OnCharacterSelectPressed;
        }

        // 3b. Wire difficulty selector buttons uniformly
        BindDifficultyButton(_normalDiffBtn, Systems.DifficultyMode.Normal);
        BindDifficultyButton(_hardDiffBtn, Systems.DifficultyMode.Hard);
        BindDifficultyButton(_nightmareDiffBtn, Systems.DifficultyMode.Nightmare);

        if (Systems.DatabaseManager.Instance != null)
        {
            Systems.DatabaseManager.Instance.AuthStateChanged += OnAuthStateChanged;
        }
        if (_accountModal != null)
        {
            _accountModal.Closed += OnAccountModalClosed;
        }

        CheckSavedRunStatus();
        UpdateAccountStatus();
        UpdateCharacterDisplay(animate: false);
        UpdateDifficultyDisplay(animate: false);

        // Prompt sign-in/registration cleanly on initial game launch
        var db = Systems.DatabaseManager.Instance;
        if (db != null && !db.IsAuthenticated && !db.HasDismissedAuthPrompt)
        {
            _accountModal?.Open();
        }

        // 4. Smooth Fade-in
        Modulate = new Color(1, 1, 1, 0);
        var fadeIn = CreateTween();
        fadeIn.TweenProperty(this, "modulate:a", 1.0f, 0.55f);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        // Gentle floating animation for Title
        if (_titleLabel != null)
        {
            _titleTimer += dt * 2.2f;
            _titleLabel.Position = new Vector2(_titleBasePos.X, _titleBasePos.Y + Mathf.Sin(_titleTimer) * 3.5f);
        }

        // Idle breathing float for Altar Hero
        _heroFloatTimer += dt * 2.8f;
        float bob = Mathf.Round(Mathf.Sin(_heroFloatTimer) * 3.0f);
        if (_heroHost != null && _heroSprite?.GetParent() is Control stage)
        {
            // The animated hero stands where the placeholder image was: centred, above the pedestal
            _heroHost.Position = new Vector2(Mathf.Round(stage.Size.X / 2f), stage.Size.Y - HeroFeetAboveStageBottom + bob);
        }
        else if (_heroSprite != null)
        {
            _heroSprite.Position = new Vector2(_heroBasePos.X, _heroBasePos.Y + bob);
        }
        // (The old mouse parallax moved the whole menu and uncovered the window edge; removed.)
    }

    // ── Altar hero: the real in-run character art ──

    /// <summary>Hero's origin height above the bottom of the hero stage (the pedestal top is at 42);
    /// the Bladesmith's sheet puts its feet lower in the frame, so it stands a little higher.</summary>
    private float HeroFeetAboveStageBottom => _heroActorId == "hero_bladesmith" ? 108f : 98f;
    private const float HeroScale = 1.4f;
    private Sprite2D _heroHost;
    private string _heroActorId;

    /// <summary>
    /// Shows the selected class with its animated pack art (the same ActorVisual the run uses) on the
    /// altar, idling: the Bladesmith facing forward, the Wanderer side-on. Falls back to the old
    /// placeholder image when the art isn't installed. Returns true when pack art is shown.
    /// </summary>
    private bool ShowPackHero(bool isBladesmith)
    {
        string id = isBladesmith ? "hero_bladesmith" : "hero_wanderer";
        if (_heroHost != null && _heroActorId == id) return true;

        _heroHost?.QueueFree();
        _heroHost = null;
        _heroActorId = null;
        if (_heroSprite?.GetParent() is not Control stage) return false;

        var host = new Sprite2D { Name = "AltarHero", Scale = Vector2.One * HeroScale, TextureFilter = TextureFilterEnum.Nearest };
        stage.AddChild(host);
        var visual = Systems.ActorVisual.TryAttach(host, id);
        if (visual == null)
        {
            host.QueueFree();
            _heroSprite.Visible = true;
            return false;
        }
        visual.SetMotion(Vector2.Zero, isBladesmith ? Vector2.Down : Vector2.Right);
        host.Position = new Vector2(Mathf.Round(stage.Size.X / 2f), stage.Size.Y - HeroFeetAboveStageBottom);
        _heroHost = host;
        _heroActorId = id;
        _heroSprite.Visible = false;
        return true;
    }

    private void StyleGothicButton(Button button, bool isGoldAccent = false)
    {
        Color normalBg = new(0.11f, 0.09f, 0.15f, 0.92f);
        Color normalBorder = isGoldAccent ? new Color(0.85f, 0.70f, 0.30f, 0.85f) : new Color(0.38f, 0.33f, 0.48f, 0.75f);
        Color hoverBg = new(0.20f, 0.15f, 0.28f, 0.96f);
        Color hoverBorder = isGoldAccent ? new Color(1.0f, 0.88f, 0.40f, 1.0f) : new Color(0.92f, 0.78f, 0.35f, 1.0f);
        Color pressedBg = new(0.16f, 0.11f, 0.22f, 0.98f);

        var normalBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(normalBg, normalBorder, 1.5f, 4.0f);
        var hoverBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(hoverBg, hoverBorder, 2.0f, 4.0f);
        var pressedBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(pressedBg, hoverBorder, 2.0f, 4.0f);

        button.AddThemeStyleboxOverride("normal", normalBox);
        button.AddThemeStyleboxOverride("hover", hoverBox);
        button.AddThemeStyleboxOverride("pressed", pressedBox);
        button.AddThemeStyleboxOverride("focus", hoverBox);

        // Give the hover colour tween a starting value (without it the first hover/focus tween errors out)
        if (!button.HasThemeColorOverride("font_color"))
            button.AddThemeColorOverride("font_color", DefaultButtonTextColor);

        button.PivotOffset = button.Size / 2.0f;
        button.MouseEntered += () => AnimateButtonHover(button, true);
        button.FocusEntered += () => AnimateButtonHover(button, true);
        button.MouseExited += () => AnimateButtonHover(button, false);
        button.FocusExited += () => AnimateButtonHover(button, false);
    }

    private void AnimateButtonHover(Button button, bool hovered)
    {
        button.PivotOffset = button.Size / 2.0f;
        var tween = CreateTween().SetParallel(true);

        if (hovered)
        {
            tween.TweenProperty(button, "scale", new Vector2(1.04f, 1.04f), 0.14)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(button, "theme_override_colors/font_color", HoverButtonTextColor, 0.14);
        }
        else
        {
            tween.TweenProperty(button, "scale", Vector2.One, 0.14)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(button, "theme_override_colors/font_color", DefaultButtonTextColor, 0.14);
        }
    }

    private void OnCharacterSelectPressed()
    {
        var gm = Systems.GameManager.Instance;
        if (gm == null) return;

        gm.SelectedClass = (gm.SelectedClass == Systems.PlayerClass.Wanderer)
            ? Systems.PlayerClass.Bladesmith
            : Systems.PlayerClass.Wanderer;

        UpdateCharacterDisplay(animate: true);
    }

    private void UpdateCharacterDisplay(bool animate)
    {
        var gm = Systems.GameManager.Instance;
        bool isBladesmith = gm?.SelectedClass == Systems.PlayerClass.Bladesmith;

        if (_characterSelectBtn != null)
        {
            _characterSelectBtn.Text = isBladesmith
                ? "⟲ SWITCH TO WANDERER"
                : "⟲ SWITCH TO BLADESMITH";
        }

        if (isBladesmith)
        {
            if (_heroSprite != null) _heroSprite.Texture = Systems.AssetGenerator.KnightTexture;
            if (_heroTitleLabel != null)
            {
                _heroTitleLabel.Text = "THE BLADESMITH";
                _heroTitleLabel.Modulate = new Color(1.0f, 0.42f, 0.42f);
            }
            if (_heroSubtitleLabel != null) _heroSubtitleLabel.Text = "Melee Vanguard · Heavy Greatblade & Deflection";
            if (_statHpLabel != null) _statHpLabel.Text = "❤️ Vitality:   4 Hearts (8 HP)";
            if (_statDmgLabel != null) _statDmgLabel.Text = "🗡️ Damage:     6.0 Base (Slash Arc)";
            if (_statSpeedLabel != null) _statSpeedLabel.Text = "⚡ Agility:    215 Movement Speed";
            if (_statWeaponLabel != null) _statWeaponLabel.Text = "⚔️ Weapon:     Greatblade (360° Slash Arc)";
            if (_statSpecialLabel != null) _statSpecialLabel.Text = "⭐ Special:    Parries & Deflects Projectiles";
        }
        else
        {
            if (_heroSprite != null) _heroSprite.Texture = Systems.AssetGenerator.PlayerTexture;
            if (_heroTitleLabel != null)
            {
                _heroTitleLabel.Text = "THE WANDERER";
                _heroTitleLabel.Modulate = new Color(1.0f, 0.88f, 0.45f);
            }
            if (_heroSubtitleLabel != null) _heroSubtitleLabel.Text = "Ranged Occult Mystic · Tear Sparks & Relics";
            if (_statHpLabel != null) _statHpLabel.Text = "❤️ Vitality:   3 Hearts (6 HP)";
            if (_statDmgLabel != null) _statDmgLabel.Text = "🗡️ Damage:     3.5 Base (Ranged Tears)";
            if (_statSpeedLabel != null) _statSpeedLabel.Text = "⚡ Agility:    200 Movement Speed";
            if (_statWeaponLabel != null) _statWeaponLabel.Text = "🔮 Weapon:     Occult Tears (Range: 420)";
            if (_statSpecialLabel != null) _statSpecialLabel.Text = "⭐ Special:    Piercing & Bouncing tears";
        }

        bool packHero = ShowPackHero(isBladesmith);
        if (animate && packHero)
        {
            var pop = CreateTween();
            pop.TweenProperty(_heroHost, "scale", new Vector2(0.85f, 1.25f) * HeroScale, 0.08);
            pop.TweenProperty(_heroHost, "scale", new Vector2(1.18f, 0.90f) * HeroScale, 0.10);
            pop.TweenProperty(_heroHost, "scale", Vector2.One * HeroScale, 0.12);
        }
        else if (animate && _heroSprite != null)
        {
            _heroSprite.PivotOffset = _heroSprite.Size / 2.0f;
            var pop = CreateTween();
            pop.TweenProperty(_heroSprite, "scale", new Vector2(0.85f, 1.25f), 0.08);
            pop.TweenProperty(_heroSprite, "scale", new Vector2(1.18f, 0.90f), 0.10);
            pop.TweenProperty(_heroSprite, "scale", Vector2.One, 0.12);
        }
    }

    private void BindDifficultyButton(Button btn, Systems.DifficultyMode mode)
    {
        if (btn == null) return;
        btn.Pressed += () =>
        {
            if (Systems.GameManager.Instance != null)
            {
                Systems.GameManager.Instance.SelectedDifficulty = mode;
            }
            UpdateDifficultyDisplay(animate: true);
        };
    }

    private void UpdateDifficultyDisplay(bool animate)
    {
        var selected = Systems.DifficultyScaler.CurrentMode;
        var profile = Systems.DifficultyScaler.GetProfile(selected);

        var buttonModes = new (Button Btn, Systems.DifficultyMode Mode)[]
        {
            (_normalDiffBtn, Systems.DifficultyMode.Normal),
            (_hardDiffBtn, Systems.DifficultyMode.Hard),
            (_nightmareDiffBtn, Systems.DifficultyMode.Nightmare)
        };

        foreach (var (btn, mode) in buttonModes)
        {
            if (btn == null) continue;
            bool isSelected = mode == selected;
            var modeProfile = Systems.DifficultyScaler.GetProfile(mode);

            Color normalBg = isSelected
                ? new Color(modeProfile.AccentColor.R * 0.24f, modeProfile.AccentColor.G * 0.20f, modeProfile.AccentColor.B * 0.26f, 0.96f)
                : new Color(0.09f, 0.08f, 0.13f, 0.85f);
            Color normalBorder = isSelected
                ? modeProfile.AccentColor
                : new Color(0.32f, 0.28f, 0.42f, 0.60f);
            Color hoverBg = new Color(modeProfile.AccentColor.R * 0.30f, modeProfile.AccentColor.G * 0.25f, modeProfile.AccentColor.B * 0.32f, 0.98f);

            var normalBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(normalBg, normalBorder, isSelected ? 2.0f : 1.0f, 4.0f);
            var hoverBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(hoverBg, modeProfile.AccentColor, 2.0f, 4.0f);
            btn.AddThemeStyleboxOverride("normal", normalBox);
            btn.AddThemeStyleboxOverride("hover", hoverBox);
            btn.AddThemeStyleboxOverride("pressed", hoverBox);
            btn.AddThemeStyleboxOverride("focus", hoverBox);
            btn.AddThemeColorOverride("font_color", isSelected ? modeProfile.AccentColor : new Color(0.70f, 0.68f, 0.80f));
        }

        if (_difficultyInfoPanel != null)
        {
            var infoBox = Systems.AtmosphereGenerator.CreateGothicStyleBox(
                new Color(0.08f, 0.06f, 0.12f, 0.92f),
                new Color(profile.AccentColor.R, profile.AccentColor.G, profile.AccentColor.B, 0.72f),
                1.5f,
                5.0f
            );
            _difficultyInfoPanel.AddThemeStyleboxOverride("panel", infoBox);

            if (animate)
            {
                _difficultyInfoPanel.PivotOffset = _difficultyInfoPanel.Size / 2.0f;
                var pop = CreateTween();
                pop.TweenProperty(_difficultyInfoPanel, "scale", new Vector2(1.03f, 1.03f), 0.08);
                pop.TweenProperty(_difficultyInfoPanel, "scale", Vector2.One, 0.12)
                    .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            }
        }

        if (_difficultyTitleLabel != null)
        {
            _difficultyTitleLabel.Text = $"{profile.ShortName} · {profile.Title.ToUpper()}";
            _difficultyTitleLabel.AddThemeColorOverride("font_color", profile.AccentColor);
        }

        if (_difficultyDescLabel != null)
        {
            _difficultyDescLabel.Text = profile.StatSummary;
        }
    }

    private void OnPlayPressed()
    {
        Systems.GameManager.Instance?.StartNewRun();
    }

    private void OnContinuePressed()
    {
        Systems.GameManager.Instance?.ContinueSavedRun();
    }

    private void OnAccountModalClosed()
    {
        if (_continueButton != null && _continueButton.Visible)
            _continueButton.GrabFocus();
        else
            _playButton?.GrabFocus();
    }

    private void OnAuthStateChanged()
    {
        UpdateAccountStatus();
        CheckSavedRunStatus();
    }

    private void UpdateAccountStatus()
    {
        if (_accountStatusBtn == null) return;
        var db = Systems.DatabaseManager.Instance;
        var user = db?.CurrentUser;
        string syncBadge = db?.SyncMode switch
        {
            Systems.CloudSyncMode.CloudOnline => "☁",
            Systems.CloudSyncMode.Connecting => "🔄",
            Systems.CloudSyncMode.OfflineFallback => "💾",
            _ => "💾"
        };

        if (user != null)
        {
            _accountStatusBtn.Text = $"{syncBadge} {user.Username} · Best: {user.BestScore:N0} · Profile";
        }
        else
        {
            _accountStatusBtn.Text = $"{syncBadge} Guest · Sign In / Register";
        }
    }

    private void CheckSavedRunStatus()
    {
        if (_continueButton == null) return;

        bool hasSave = Systems.SaveManager.HasSavedRun();
        _continueButton.Visible = hasSave;

        if (hasSave && (_accountModal == null || !_accountModal.Visible))
        {
            _continueButton.GrabFocus();
        }
    }

    public override void _ExitTree()
    {
        if (Systems.DatabaseManager.Instance != null)
        {
            Systems.DatabaseManager.Instance.AuthStateChanged -= OnAuthStateChanged;
        }
    }

    private void OnSettingsPressed()
    {
        _settingsMenu?.Open();
    }

    private void OnExitPressed()
    {
        GetTree().Quit();
    }
}
