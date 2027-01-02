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
    private AchievementsModal _achievementsModal;
    private ReliquaryModal _reliquaryModal;
    private Button _reliquaryButton;
    private readonly ChronicleModal _chronicleModal = new();
    private readonly BurdensModal _burdensModal = new();
    private Button _burdensButton;
    private readonly BossesModal _bossesModal = new();
    private Button _achievementsButton;
    private RichTextLabel _marksLabel;
    private Label _demoBadge;
    private Button _dailyButton;
    private ConfirmationDialog _guestMergeDialog;
    private bool _progressionHooked;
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
    private Label _statPowerLabel;
    private Control _heroStage;

    private float _titleTimer = 0.0f;
    private float _heroFloatTimer = 0.0f;
    private Vector2 _titleBasePos;
    private Vector2 _heroBasePos;

    private static readonly Color DefaultButtonTextColor = new(0.90f, 0.85f, 0.95f);
    private static readonly Color HoverButtonTextColor = new(1.0f, 0.92f, 0.55f);

    /// <summary>Before the settings window below reads the settings.</summary>
    public override void _EnterTree()
    {
        Systems.Showcase.Instance?.BackInMenu();
        Systems.BossDuels.Instance?.BackInMenu();
    }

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
        _statPowerLabel = GetNodeOrNull<Label>("%StatPowerLabel");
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

        // Achievements: window built in code, button above Credits
        _achievementsModal = new AchievementsModal();
        AddChild(_achievementsModal);
        _achievementsButton = new Button { Name = "AchievementsButton", Text = "▸ ACHIEVEMENTS", CustomMinimumSize = new Vector2(167, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _achievementsButton.AddThemeFontSizeOverride("font_size", 15);
        // Achievements and the Reliquary share one row (the column is full)
        _reliquaryModal = new ReliquaryModal();
        AddChild(_reliquaryModal);
        _reliquaryModal.VisibilityChanged += () => { if (!_reliquaryModal.Visible) { RefreshProgression(); UpdateCharacterDisplay(false); } };
        _creditsButton.GetParent().AddChild(_achievementsButton);
        _creditsButton.GetParent().MoveChild(_achievementsButton, _creditsButton.GetIndex());
        _reliquaryButton = Beside(_achievementsButton, "ReliquaryButton", "▸ RELIQUARY");
        var metaRow = _achievementsButton.GetParent();
        AddChild(_bossesModal);
        var bossesButton = Beside(_creditsButton, "BossesButton", "▸ BOSSES");
        bossesButton.Pressed += _bossesModal.Open;
        _bossesModal.Closed += bossesButton.GrabFocus;
        _bossesModal.Changed += () => { UpdateCharacterDisplay(animate: false); UpdateDifficultyDisplay(animate: false); };
        StyleGothicButton(bossesButton);
        AddChild(_chronicleModal);
        AddChild(_burdensModal);
        _burdensButton = Beside(_playButton, "BurdensButton", "BURDENS");
        _burdensButton.Pressed += _burdensModal.Open;
        _burdensModal.Closed += () => { UpdateDifficultyDisplay(animate: false); _burdensButton.GrabFocus(); };
        StyleGothicButton(_burdensButton);
        var chronicleButton = Beside(_leaderboardButton, "ChronicleButton", "▸ CHRONICLE");
        chronicleButton.Pressed += _chronicleModal.Open;
        StyleGothicButton(chronicleButton, isGoldAccent: true);
        _achievementsButton.Pressed += () => _achievementsModal.Open();
        _reliquaryButton.Pressed += () => _reliquaryModal.Open();
        StyleGothicButton(_achievementsButton);
        StyleGothicButton(_reliquaryButton, isGoldAccent: true);

        // Daily Rite: today's seed and hero for everyone, on its own leaderboard
        _dailyButton = new Button { Name = "DailyButton", CustomMinimumSize = new Vector2(340, 40) };
        _dailyButton.AddThemeFontSizeOverride("font_size", 15);
        if (metaRow.GetParent() is Container dailyBox)
        {
            dailyBox.AddChild(_dailyButton);
            dailyBox.MoveChild(_dailyButton, metaRow.GetIndex());
        }
        _dailyButton.Pressed += () => AskFirst.BeforeNewRun(this, () => Systems.GameManager.Instance?.StartDailyRun());
        StyleGothicButton(_dailyButton, isGoldAccent: true);

        // Asked once per account: merge the guest progress made on this device into it?
        _guestMergeDialog = new ConfirmationDialog { Title = "Guest progress", OkButtonText = "Merge into account", Exclusive = true };
        _guestMergeDialog.GetCancelButton().Text = "Keep separate";
        AddChild(_guestMergeDialog);
        _guestMergeDialog.Confirmed += () => { Systems.ProgressionManager.Instance?.ResolveGuestMerge(true); RefreshProgression(); };
        _guestMergeDialog.Canceled += () => Systems.ProgressionManager.Instance?.ResolveGuestMerge(false);

        // Completion marks above the altar: Normal / Hard / Nightmare wins with this hero
        _marksLabel = new RichTextLabel
        {
            Name = "MarksLabel", BbcodeEnabled = true, FitContent = true, ScrollActive = false,
            MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(220, 24)
        };
        _marksLabel.AddThemeFontSizeOverride("normal_font_size", 12);
        if (_heroSprite?.GetParent() is Control markStage)
        {
            markStage.AddChild(_marksLabel);
            _marksLabel.Position = new Vector2(Mathf.Round(markStage.Size.X / 2f - 110f), 6f);
        }

        // Showcase demo badge (Ctrl+Shift+D): a separate profile with everything unlocked
        _demoBadge = new Label
        {
            Name = "DemoBadge", Visible = false, HorizontalAlignment = HorizontalAlignment.Center,
            Text = "✦ SHOWCASE DEMO ✦  everything unlocked · nothing recorded · Ctrl+Shift+D to leave"
        };
        _demoBadge.AddThemeFontSizeOverride("font_size", 13);
        _demoBadge.AddThemeColorOverride("font_color", new Color(1.0f, 0.82f, 0.35f));
        _demoBadge.AddThemeConstantOverride("outline_size", 4);
        _demoBadge.AddThemeColorOverride("font_outline_color", new Color(0.03f, 0.02f, 0.05f, 0.95f));
        AddChild(_demoBadge);
        _demoBadge.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        _demoBadge.OffsetTop = -36; _demoBadge.OffsetBottom = -14;
        _demoBadge.OffsetLeft = -360; _demoBadge.OffsetRight = 360;

        BuildStations();
        AddChild(new PlayLogSign());

        // Unlock states come from the profile (ready a moment after start), and change on sign-in
        Callable.From(RefreshProgression).CallDeferred();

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

        // 4. Smooth Fade-in
        Modulate = new Color(1, 1, 1, 0);
        var fadeIn = CreateTween();
        fadeIn.TweenProperty(this, "modulate:a", 1.0f, 0.55f);
    }

    /// <summary>A new button that shares the row of one that had it alone: the column is full.</summary>
    private static Button Beside(Button first, string name, string text)
    {
        var row = new HBoxContainer { Name = name.Replace("Button", "Row"), CustomMinimumSize = new Vector2(340, 40) };
        row.AddThemeConstantOverride("separation", 6);
        first.AddSibling(row);
        first.Reparent(row, false);
        var second = new Button { Name = name, Text = text };
        row.AddChild(second);
        foreach (var b in new[] { first, second })
        {
            b.CustomMinimumSize = new Vector2(167, 40);
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.AddThemeFontSizeOverride("font_size", 15);
        }
        return second;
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
    /// sprite sheets put the feet at different heights, so each hero defines its own.</summary>
    private float HeroFeetAboveStageBottom => _heroFeetOffset;
    private const float HeroScale = 1.4f;
    private Sprite2D _heroHost;
    private string _heroActorId;
    private float _heroFeetOffset = 98f;

    /// <summary>
    /// Shows the hero with its animated pack art (the same ActorVisual the run uses) on the
    /// altar, idling in its altar facing. Falls back to the old placeholder image when the art
    /// isn't installed. Returns true when pack art is shown.
    /// </summary>
    private bool ShowPackHero(Systems.CharacterDef hero)
    {
        // The chosen palette (Reliquary skin) or the hero's own tint
        var skin = Systems.ProgressionManager.Instance?.SelectedSkin(hero.Id);
        Color tint = skin != null && skin.Id != "default" ? skin.Tint : hero.Tint;
        string id = hero.ActorId + (tint != Colors.White ? "#" + tint.ToHtml() : ""); // a tinted figure is its own altar figure
        _heroFeetOffset = hero.AltarFeetOffset;
        if (_heroHost != null && _heroActorId == id) return true;

        _heroHost?.QueueFree();
        _heroHost = null;
        _heroActorId = null;
        if (_heroSprite?.GetParent() is not Control stage) return false;

        var host = new Sprite2D { Name = "AltarHero", Scale = Vector2.One * HeroScale, TextureFilter = TextureFilterEnum.Nearest };
        stage.AddChild(host);
        var visual = Systems.ActorVisual.TryAttach(host, hero.ActorId, hero.OutlineColor);
        if (visual == null)
        {
            host.QueueFree();
            _heroSprite.Visible = true;
            return false;
        }
        visual.SetMotion(Vector2.Zero, hero.AltarFacing);
        if (tint != Colors.White) visual.SelfModulate = tint;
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

        gm.SelectedClass = Systems.CharacterCatalog.Next(gm.SelectedClass).Class;

        UpdateCharacterDisplay(animate: true);
        UpdateDifficultyDisplay(animate: false);   // Hard costs some heroes something else than hearts
    }

    private void UpdateCharacterDisplay(bool animate)
    {
        var gm = Systems.GameManager.Instance;
        var hero = Systems.CharacterCatalog.Get(gm?.SelectedClass ?? Systems.PlayerClass.Wanderer);
        var next = Systems.CharacterCatalog.Next(hero.Class);
        var path = Systems.ProgressionManager.Instance?.SelectedPath(hero.Id);

        if (_characterSelectBtn != null)
            _characterSelectBtn.Text = $"⟲ SWITCH TO {next.ShortTitle}";

        // Everything below comes from the hero's definition, so the numbers always match the game
        if (_heroSprite != null) _heroSprite.Texture = hero.PlaceholderTexture?.Invoke();
        if (_heroTitleLabel != null)
        {
            _heroTitleLabel.Text = path == null ? hero.Title : $"{hero.Title} · {path.Name.ToUpperInvariant()}";
            _heroTitleLabel.AddThemeColorOverride("font_color", hero.TitleColor);
        }
        if (_heroSubtitleLabel != null) _heroSubtitleLabel.Text = hero.MenuSubtitle;
        int hearts = hero.MaxHealth / 2;
        string wards = hero.RegenWards > 0 ? $" + {hero.RegenWards} Wards" : "";
        if (_statHpLabel != null) _statHpLabel.Text = hero.RandomKit ? "❤️ Vitality:   ??? (rolled each run)"
            : hero.CoinsAsHealth ? $"❤️ Vitality:   ½ Heart + {hero.StartingCoins} coins (3 per half heart)"
            : $"❤️ Vitality:   {hero.MaxHealth / 2f:0.#} Heart{(hero.MaxHealth == 2 ? "" : "s")} ({hero.MaxHealth} HP){wards}";
        if (_statDmgLabel != null) _statDmgLabel.Text = hero.RandomKit ? "🗡️ Damage:     ???"
            : $"🗡️ Damage:     {hero.Damage:0.0} Base ({hero.AttackSummary})";
        if (_statSpeedLabel != null) _statSpeedLabel.Text = hero.RandomKit ? "⚡ Agility:    ???"
            : $"⚡ Agility:    {hero.MoveSpeed:0} Movement Speed";
        if (_statWeaponLabel != null) _statWeaponLabel.Text = $"{hero.WeaponIcon} Weapon:     {path?.Weapon ?? hero.WeaponSummary}";
        if (_statSpecialLabel != null) _statSpecialLabel.Text = $"⭐ Special:    {path?.Special ?? hero.SpecialText}";
        if (_statPowerLabel != null)
        {
            _statPowerLabel.Text = $"✦ {hero.Element.PowerName}:  {hero.Element.PowerText}";
            _statPowerLabel.AddThemeColorOverride("font_color", hero.TitleColor.Lerp(Colors.White, 0.35f));
        }

        ApplyHeroLock(hero);
        bool packHero = ShowPackHero(hero);
        // A locked hero stands on the altar as a dark silhouette
        bool heroLocked = Systems.ProgressionManager.Instance?.IsHeroUnlocked(hero) == false;
        var silhouette = heroLocked ? new Color(0.02f, 0.02f, 0.04f, 0.92f) : Colors.White;
        if (_heroHost != null) _heroHost.Modulate = silhouette;
        if (_heroSprite != null) _heroSprite.Modulate = silhouette;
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
            var pm = Systems.ProgressionManager.Instance;
            if (pm != null && !pm.IsModeUnlocked(mode))
            {
                ShakeControl(btn);
                if (_difficultyTitleLabel != null) _difficultyTitleLabel.Text = $"🔒 {mode.ToString().ToUpper()} IS LOCKED";
                if (_difficultyDescLabel != null) _difficultyDescLabel.Text = "Unlock: " + pm.ModeUnlockHint(mode);
                return;
            }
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
        if (_burdensButton != null) _burdensButton.Text = BurdensModal.ButtonText();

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
            // Locked rungs of the ladder show a lock (their text is restored once unlocked)
            var pmLock = Systems.ProgressionManager.Instance;
            if (!btn.HasMeta("label")) btn.SetMeta("label", btn.Text);
            bool modeLocked = pmLock != null && !pmLock.IsModeUnlocked(mode);
            btn.Text = modeLocked ? "🔒 " + mode.ToString().ToUpper() : (string)btn.GetMeta("label");
            if (modeLocked) btn.AddThemeColorOverride("font_color", new Color(0.42f, 0.40f, 0.50f));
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
            var hero = Systems.CharacterCatalog.Get(Systems.GameManager.Instance?.SelectedClass ?? Systems.PlayerClass.Wanderer);
            string cost = hero.CoinsAsHealth ? "6 coins" : "a heart";
            _difficultyDescLabel.Text = profile.StatSummary.Replace("cost a heart", "cost " + cost);
        }
    }

    private void OnPlayPressed()
    {
        var gm = Systems.GameManager.Instance;
        var pm = Systems.ProgressionManager.Instance;
        if (gm == null) return;
        // Locked heroes and difficulties can't be played yet (the menu shows how to unlock them)
        if (pm != null && (!pm.IsHeroUnlocked(Systems.CharacterCatalog.Get(gm.SelectedClass)) || !pm.IsModeUnlocked(gm.SelectedDifficulty)))
        {
            ShakeControl(_playButton);
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.NotPossible, 0.0f, 0.0f, 0.3);
            return;
        }
        AskFirst.BeforeNewRun(this, gm.StartNewRun);
    }

    // ── Progression (locks, marks) ──

    private void RefreshProgression()
    {
        var gm = Systems.GameManager.Instance;
        var pm = Systems.ProgressionManager.Instance;
        if (pm != null && !_progressionHooked)
        {
            _progressionHooked = true;
            pm.GuestMergeOffered += OnGuestMergeOffered;
            pm.DemoModeChanged += OnDemoModeChanged;
            if (Systems.Showcase.Requested) pm.SetDemoMode(true);
            Systems.GameEvents.ProgressSynced += OnProgressSynced;
        }
        if (_dailyButton != null)
        {
            var dailyHero = Systems.DailyRite.Hero(Systems.DailyRite.Today);
            _dailyButton.Text = $"▸ DAILY RITE · {dailyHero.ShortTitle}";
            _dailyButton.TooltipText = $"Today's run ({Systems.DailyRite.Today}, UTC): the same seed and hero for everyone, Normal, every item. Its own leaderboard.";
        }
        if (gm != null && pm != null && !pm.IsModeUnlocked(gm.SelectedDifficulty)) gm.SelectedDifficulty = Systems.DifficultyMode.Normal;
        UpdateCharacterDisplay(animate: false);
        UpdateDifficultyDisplay(animate: false);
        if (_demoBadge != null) _demoBadge.Visible = pm?.DemoMode == true && !Systems.Showcase.Requested;
        if (_stations != null) _stations.Visible = pm?.DemoMode == true;
        if (_bossesModal.Visible) _bossesModal.Refresh();
        if (Systems.BossDuels.Instance is { WindowWaits: true } duels)
        {
            duels.WindowWaits = false;
            _bossesModal.Open();
        }
    }

    /// <summary>The most burdens this hero has won with, "" for none.</summary>
    private static string Burdens(Systems.ProgressionManager pm, string heroId)
    {
        long normal = pm.Profile.Counter(Systems.ProgressionManager.BurdenCounter(heroId, Systems.DifficultyMode.Normal));
        long hard = pm.Profile.Counter(Systems.ProgressionManager.BurdenCounter(heroId, Systems.DifficultyMode.Hard));
        if (normal + hard == 0) return "";
        return "   [color=#8a809c]BURDENS[/color]  " + (normal > 0 ? $"[color=#b8b4c0]{normal}[/color] " : "") + (hard > 0 ? $"[color=#e0404a]{hard}[/color]" : "");
    }

    /// <summary>Locked hero: dark silhouette, "???" stats and the unlock hint. Unlocked: completion marks.</summary>
    private void ApplyHeroLock(Systems.CharacterDef hero)
    {
        var pm = Systems.ProgressionManager.Instance;
        bool locked = pm != null && !pm.IsHeroUnlocked(hero);
        if (_playButton != null) _playButton.Text = locked ? "🔒 HERO LOCKED" : "▸ PLAY";

        if (_marksLabel != null)
        {
            if (locked || pm == null) _marksLabel.Text = "";
            else
            {
                string Mark(Systems.DifficultyMode m, string color) =>
                    pm.HasMark(hero.Id, m) ? $"[color={color}]◆[/color]" : "[color=#3a3448]◇[/color]";
                _marksLabel.Text = $"[center][color=#8a809c]MARKS[/color]  {Mark(Systems.DifficultyMode.Normal, "#b8b4c0")} " +
                                   $"{Mark(Systems.DifficultyMode.Hard, "#e0404a")} {Mark(Systems.DifficultyMode.Nightmare, "#a060ff")}{Burdens(pm, hero.Id)}[/center]";
            }
        }
        if (!locked) return;

        if (_heroTitleLabel != null) _heroTitleLabel.Text = $"🔒 {hero.Title}";
        if (_heroSubtitleLabel != null) _heroSubtitleLabel.Text = "Locked · " + hero.MenuSubtitle;
        string hint = pm.HeroUnlockHint(hero);
        if (_statHpLabel != null) _statHpLabel.Text = "🔒 To unlock:";
        if (_statDmgLabel != null) _statDmgLabel.Text = "   " + hint;
        if (_statSpeedLabel != null) _statSpeedLabel.Text = "";
        if (_statWeaponLabel != null) _statWeaponLabel.Text = $"{hero.WeaponIcon} Weapon:     ???";
        if (_statSpecialLabel != null) _statSpecialLabel.Text = "⭐ Special:    ???";
        if (_statPowerLabel != null) _statPowerLabel.Text = "✦ Power:      ???";
    }

    private void ShakeControl(Control c)
    {
        if (c == null) return;
        var start = c.Position;
        var tw = CreateTween();
        for (int i = 0; i < 4; i++) tw.TweenProperty(c, "position:x", start.X + (i % 2 == 0 ? 6 : -6), 0.04);
        tw.TweenProperty(c, "position:x", start.X, 0.04);
    }

    private void OnGuestMergeOffered(int achievements, long runs)
    {
        if (_guestMergeDialog == null || !IsInsideTree()) return;
        _guestMergeDialog.DialogText = $"This device has guest progress ({achievements} achievements, {runs} runs).\nMerge it into your account? Unlocks are combined; nothing is lost.";
        _guestMergeDialog.PopupCentered(new Vector2I(460, 160));
    }

    private void OnDemoModeChanged()
    {
        RefreshProgression();
        CheckSavedRunStatus();
    }

    private void OnProgressSynced() => Callable.From(RefreshProgression).CallDeferred();

    public override void _UnhandledInput(InputEvent e)
    {
        if (Systems.Showcase.Requested) return;   // visitors stay in the showcase
        // Showcase demo profile on/off: Ctrl+Shift+D (separate profile, planned seed, not recorded)
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.D, CtrlPressed: true, ShiftPressed: true })
        {
            var pmDemo = Systems.ProgressionManager.Instance;
            pmDemo?.SetDemoMode(!pmDemo.DemoMode);
            if (pmDemo?.DemoMode == false) ScreenFader.ChangeScene(GetTree(), "res://scenes/ui/MainMenu.tscn");   // the settings window shows the own settings again
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ItemFanfare);
            GetViewport().SetInputAsHandled();
            return;
        }
        // Demo / jury profile: Ctrl+Shift+U unlocks every hero, item and difficulty on this profile
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.U, CtrlPressed: true, ShiftPressed: true })
        {
            Systems.ProgressionManager.Instance?.UnlockEverything();
            RefreshProgression();
            if (_difficultyTitleLabel != null) _difficultyTitleLabel.Text = "✦ ALL CONTENT UNLOCKED (DEMO) ✦";
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ItemFanfare);
            GetViewport().SetInputAsHandled();
        }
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
        Callable.From(RefreshProgression).CallDeferred(); // the profile reloads on sign-in/out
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

        // An earned title (Nightmare's End, Daily Devotion, Veilbound) is worn beside the name
        string title = Systems.ProgressionManager.Instance?.BestTitle();
        string titled = title != null ? $" ✦ {title}" : "";
        if (user != null)
        {
            _accountStatusBtn.Text = $"{syncBadge} {user.Username}{titled} · Best: {user.BestScore:N0} · Profile";
        }
        else
        {
            _accountStatusBtn.Text = $"{syncBadge} Guest{titled} · Sign In / Register";
        }
    }

    private string _continueText;

    private void CheckSavedRunStatus()
    {
        if (_continueButton == null) return;

        bool hasSave = Systems.SaveManager.HasSavedRun();
        _continueButton.Visible = hasSave;
        // Said, not hidden: a run that is simply gone looks like a bug
        bool damaged = hasSave && Systems.SaveManager.LoadRun() == null;
        _continueButton.Disabled = damaged;
        _continueText ??= _continueButton.Text;
        _continueButton.Text = damaged ? "SAVED RUN IS DAMAGED" : _continueText;
        if (damaged) hasSave = false;

        // An open window or question keeps the keys: the answer about the account can come seconds after the start
        if (hasSave && GetNodeOrNull("AskFirst") == null && (GetViewport().GuiGetFocusOwner() is not { } holder || GetNode("ParallaxRoot").IsAncestorOf(holder)) && _accountModal?.Visible != true)
        {
            _continueButton.GrabFocus();
        }
    }

    public override void _ExitTree()
    {
        foreach (var c in _notShown) c.QueueFree();
        _notShown.Clear();
        if (Systems.DatabaseManager.Instance != null)
        {
            Systems.DatabaseManager.Instance.AuthStateChanged -= OnAuthStateChanged;
        }
        if (_progressionHooked)
        {
            if (Systems.ProgressionManager.Instance is { } pm)
            {
                pm.GuestMergeOffered -= OnGuestMergeOffered;
                pm.DemoModeChanged -= OnDemoModeChanged;
            }
            Systems.GameEvents.ProgressSynced -= OnProgressSynced;
        }
    }

    private void OnSettingsPressed()
    {
        _settingsMenu?.Open();
    }

    private void OnExitPressed()
    {
        if (Systems.Showcase.Requested) AskFirst.Show(this, "This closes the showcase.", "CLOSE", () => GetTree().Quit());
        else GetTree().Quit();
    }

    // ── Showcase stations ──
    private BoxContainer _stations;

    /// <summary>The three stations: a small row over the badge on the demo profile, or the whole menu when the game was started for a showcase.</summary>
    private void BuildStations()
    {
        bool only = Systems.Showcase.Requested;
        _stations = only ? new VBoxContainer() : new HBoxContainer();
        _stations.Name = "Stations";
        _stations.Visible = false;
        _stations.AddThemeConstantOverride("separation", 10);
        foreach (var station in Systems.Showcase.Stations)
        {
            var button = new Button
            {
                Name = $"Station{station.Number}Button",
                Text = only ? $"{station.Number} · {station.Name.ToUpper()}\n{station.Line}" : $"{station.Number} · {station.Name.ToUpper()}",
                TooltipText = station.Line,
                CustomMinimumSize = only ? new Vector2(420, 66) : new Vector2(205, 34)
            };
            button.AddThemeFontSizeOverride("font_size", only ? 17 : 14);
            StyleGothicButton(button, isGoldAccent: true);
            int number = station.Number;
            button.Pressed += () => Systems.Showcase.Instance?.Start(number);
            _stations.AddChild(button);
        }
        if (!only)
        {
            AddChild(_stations);
            _stations.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);   // beside the column with Quit
            _stations.OffsetTop = -92; _stations.OffsetBottom = -58;
            _stations.OffsetLeft = 62; _stations.OffsetRight = 697;
            return;
        }
        // Only stations, settings and exit are left
        var column = (Container)_exitButton.GetParent();
        foreach (Node n in column.GetChildren())
            if (n is Control c && c != _settingsButton && c != _exitButton) { column.RemoveChild(c); _notShown.Add(c); }
        column.AddChild(_stations);
        column.MoveChild(_stations, 0);
        foreach (string name in new[] { "ParallaxRoot/MainLayout/HeroAltarSection", "ParallaxRoot/MainLayout/MenuActionsSection/DifficultySection" })
            if (GetNodeOrNull<Control>(name) is { } part) part.Visible = false;
        if (_accountStatusBtn != null) _accountStatusBtn.Visible = false;
        _stations.VisibilityChanged += () => { if (_stations.IsVisibleInTree()) _stations.GetChild<Button>(0).GrabFocus(); };
    }

    private readonly System.Collections.Generic.List<Control> _notShown = new();   // buttons a showcase doesn't offer; freed with the menu
}
