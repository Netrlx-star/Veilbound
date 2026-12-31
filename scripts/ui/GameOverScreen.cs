using Godot;

namespace Veilbound.UI;

/// <summary>
/// Post-run Victory &amp; Defeat summary screen.
/// Displays run score, personal best / global rank status from SQLite,
/// detailed combat autopsy metrics, and quick access to the Hall of Souls Leaderboard.
/// </summary>
public partial class GameOverScreen : Control
{
    private ColorRect _vignette;
    private PanelContainer _panel;
    private ColorRect _divider;
    private Label _titleLabel;
    private Label _subtitleLabel;
    private Label _scoreBannerLabel;
    private Label _dbStatusLabel;

    private Label _floorStatLabel;
    private Label _roomsStatLabel;
    private Label _enemiesStatLabel;
    private Label _itemsStatLabel;
    private Label _durationStatLabel;

    private Button _restartButton;
    private Button _harderButton;
    private Button _leaderboardButton;
    private Button _menuButton;
    private LeaderboardModal _leaderboardModal;
    private readonly ChronicleModal _chronicle = new();
    private Button _chronicleButton;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        _vignette = GetNodeOrNull<ColorRect>("%VignetteOverlay");
        _panel = GetNodeOrNull<PanelContainer>("%PanelContainer");
        _divider = GetNodeOrNull<ColorRect>("%Divider");
        _titleLabel = GetNodeOrNull<Label>("%TitleLabel");
        UiFonts.ApplyTitle(_titleLabel);
        _subtitleLabel = GetNodeOrNull<Label>("%SubtitleLabel");
        _scoreBannerLabel = GetNodeOrNull<Label>("%ScoreBannerLabel");
        _dbStatusLabel = GetNodeOrNull<Label>("%DbStatusLabel");

        _floorStatLabel = GetNode<Label>("%FloorStatLabel");
        _roomsStatLabel = GetNode<Label>("%RoomsStatLabel");
        _enemiesStatLabel = GetNode<Label>("%EnemiesStatLabel");
        _itemsStatLabel = GetNode<Label>("%ItemsStatLabel");
        _durationStatLabel = GetNodeOrNull<Label>("%DurationStatLabel");

        _restartButton = GetNode<Button>("%RestartButton");
        _leaderboardButton = GetNodeOrNull<Button>("%LeaderboardButton");
        _menuButton = GetNode<Button>("%MenuButton");
        _leaderboardModal = GetNodeOrNull<LeaderboardModal>("%LeaderboardModal");
        if (_leaderboardButton != null) _leaderboardButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _menuButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        _restartButton.Pressed += OnRestartPressed;
        _harderButton = GetNode<Button>("%HarderButton");
        _harderButton.Pressed += OnHarderPressed;
        _menuButton.Pressed += OnMenuPressed;
        if (_leaderboardButton != null)
        {
            _leaderboardButton.Pressed += () => _leaderboardModal?.Open();
        }
        if (_leaderboardModal != null)
        {
            _leaderboardModal.Closed += () => _leaderboardButton?.GrabFocus();
        }

        // Drifting mist over the darkened game, tinted per outcome in StyleModal
        if (_vignette != null)
        {
            _mist = new MenuBackdrop { Name = "GameOverMist", Mode = MenuBackdrop.BackdropMode.Mist, FogDensity = 0.36f };
            AddChild(_mist);
            MoveChild(_mist, _vignette.GetIndex() + 1);
        }

        AddChild(_chronicle);
        _chronicle.Closed += () => { if (IsInstanceValid(_chronicleButton)) _chronicleButton.GrabFocus(); };
        StyleModal(victory: false);
        Visible = false;
    }

    private void OnHarderPressed()
    {
        Systems.GameManager.Instance.SelectedDifficulty = Systems.DifficultyMode.Hard;
        OnRestartPressed();
    }

    /// <summary>The same hero on the next difficulty: only after a won Normal run that was a plain one.</summary>
    private static bool OffersHarder(bool victory) =>
        victory && Systems.GameManager.Instance is { SelectedDifficulty: Systems.DifficultyMode.Normal, IsDailyRun: false, ActiveTrial: null, ActiveStation: null, DemoMode: false }
        && Systems.ProgressionManager.Instance?.IsModeUnlocked(Systems.DifficultyMode.Hard) == true;

    private MenuBackdrop _mist;

    private void StyleModal(bool victory)
    {
        if (_vignette != null)
        {
            _vignette.Color = victory
                ? new Color(0.05f, 0.04f, 0.12f, 0.88f)
                : new Color(0.12f, 0.02f, 0.04f, 0.88f);
        }
        _mist?.SetFogColor(victory ? new Color(0.72f, 0.62f, 0.92f) : new Color(0.72f, 0.22f, 0.28f));

        if (_panel != null)
        {
            Color borderColor = BorderOf(victory);
            var style = new UI.GothicStyleBox
            {
                BgColor = new Color(0.08f, 0.06f, 0.12f, 0.96f),
                BorderColor = borderColor,
                ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
            };
            _panel.AddThemeStyleboxOverride("panel", style);
        }

        if (_divider != null)
        {
            _divider.Color = victory
                ? new Color(0.75f, 0.62f, 0.22f, 0.85f)
                : new Color(0.35f, 0.15f, 0.20f, 1.0f);
        }

        if (victory)
        {
            StyleButton(_restartButton, new Color(0.55f, 0.42f, 0.12f, 0.95f), new Color(0.78f, 0.60f, 0.18f, 1.0f));
        }
        else
        {
            StyleButton(_restartButton, new Color(0.65f, 0.15f, 0.25f, 0.9f), new Color(0.90f, 0.25f, 0.35f, 1.0f));
        }
        StyleButton(_harderButton, new Color(0.52f, 0.26f, 0.08f, 0.95f), new Color(0.80f, 0.42f, 0.12f, 1.0f));
        StyleButton(_leaderboardButton, new Color(0.14f, 0.12f, 0.24f, 0.95f), new Color(0.26f, 0.22f, 0.40f, 1.0f));
        StyleButton(_menuButton, new Color(0.18f, 0.15f, 0.25f, 0.9f), new Color(0.35f, 0.30f, 0.45f, 1.0f));
    }

    private static Color BorderOf(bool victory) => victory ? new Color(1.0f, 0.86f, 0.30f, 0.96f) : new Color(0.70f, 0.18f, 0.28f, 0.95f);

    private static void StyleButton(Button btn, Color normalBg, Color hoverBg)
    {
        if (btn == null) return;

        var normalStyle = new UI.GothicStyleBox
        {
            BgColor = normalBg,
            BorderColor = new Color(0.85f, 0.70f, 0.25f, 0.8f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };

        var hoverStyle = new UI.GothicStyleBox
        {
            BgColor = hoverBg,
            BorderColor = new Color(1.0f, 0.88f, 0.40f, 1.0f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };

        btn.AddThemeStyleboxOverride("normal", normalStyle);
        btn.AddThemeStyleboxOverride("hover", hoverStyle);
        btn.AddThemeStyleboxOverride("pressed", normalStyle);
        btn.AddThemeColorOverride("font_color", new Color(1.0f, 0.95f, 0.85f));
        btn.AddThemeColorOverride("font_hover_color", Colors.White);
    }

    public void ShowSummaryScreen(
        int floor,
        int rooms,
        int enemiesKilled,
        int itemsCollected,
        bool victory,
        double durationSeconds,
        Systems.RunRecordOutcome outcome)
    {
        // A won run in which the hero fell later looks and sounds like a death, and says that it was won
        bool fell = !victory || Systems.GameManager.Instance?.Ending == Systems.RunEnding.Fell;
        bool left = Systems.GameManager.Instance?.Ending == Systems.RunEnding.Left;
        StyleModal(!fell);
        Visible = true;

        var mode = Systems.DifficultyScaler.CurrentMode;
        var profile = Systems.DifficultyScaler.GetProfile(mode);

        if (_titleLabel != null)
        {
            _titleLabel.Text = !fell ? "✦ THE VEIL CONQUERED ✦" : "SUCCUMBED TO THE VEIL";
            _titleLabel.AddThemeColorOverride("font_color", !fell
                ? new Color(1.0f, 0.88f, 0.35f)
                : new Color(0.95f, 0.25f, 0.30f));
        }

        if (_subtitleLabel != null)
        {
            _subtitleLabel.Text = (victory && fell ? $"★ Won, fell on floor {floor} ★\n" : "") + (!fell
                ? left ? $"— Won, left on floor {floor} —" : "— You ascended victorious from the abyss —"
                : Player.PlayerController.Instance?.LastHurtBy is { } cause ? $"Felled by {cause.Name}\n{cause.Tip}" : "— Your journey ends in darkness —");
            _subtitleLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _subtitleLabel.AddThemeColorOverride("font_color", new Color(0.88f, 0.84f, 0.94f));
        }

        _harderButton.Visible = OffersHarder(victory);
        UpdateRecordOutcome(outcome);

        var chapter = Systems.DifficultyScaler.GetFloorChapter(floor);
        if (_floorStatLabel != null)
        {
            _floorStatLabel.Text = $"🏛️  Depth: Floor {floor} · {chapter.ShortName} [{profile.ShortName}]";
            _floorStatLabel.AddThemeColorOverride("font_color", profile.AccentColor);
        }
        if (_roomsStatLabel != null) _roomsStatLabel.Text = $"🗝️  Chambers Purged: {rooms}";
        if (_enemiesStatLabel != null) _enemiesStatLabel.Text = $"⚔️  Foes Vanquished: {enemiesKilled}";
        if (_itemsStatLabel != null) _itemsStatLabel.Text = $"🔮  Occult Relics Harvested: {itemsCollected}";

        if (_durationStatLabel != null)
        {
            int totalSecs = Mathf.Max(0, (int)durationSeconds);
            int mins = totalSecs / 60;
            int secs = totalSecs % 60;
            _durationStatLabel.Text = $"⏱️  Descent Time: {mins:D2}:{secs:D2}";
        }

        _panel?.GetParent().GetNodeOrNull("RunFrame")?.Free();
        if (Systems.RunHistory.Last is { } run)
        {
            var mine = RunPanel.Of(run);
            if (run.Id > 0)   // a showcase stores nothing
            {
                _chronicleButton = new Button { Name = "ChronicleButton", Text = "▸ ALL MY RUNS", CustomMinimumSize = new Vector2(0, 36) };
                _chronicleButton.AddThemeFontSizeOverride("font_size", 14);
                StyleButton(_chronicleButton, new Color(0.14f, 0.12f, 0.24f, 0.95f), new Color(0.26f, 0.22f, 0.40f, 1.0f));
                _chronicleButton.Pressed += _chronicle.Open;
                mine.AddChild(_chronicleButton);
            }
            _panel?.AddSibling(RunPanel.Framed(mine, BorderOf(!fell)));
        }
        ShowProgress();
        // A banner still fading from the run (synergy, achievement…) shouldn't sit over the title;
        // what it announced is on the cards above
        if (HUD.Instance != null && IsInstanceValid(HUD.Instance) && HUD.Instance.FindChild("EscalationBanner", true, false) is CanvasItem banner) banner.Visible = false;
        _restartButton.GrabFocus();

        // Smooth fade-in
        Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        tween.TweenProperty(this, "modulate:a", 1.0f, 0.55);
    }

    /// <summary>
    /// Under the run stats: a card for each achievement earned this run (and what it unlocked),
    /// then the closest unfinished goals with progress bars — a loss still shows progress.
    /// </summary>
    private void ShowProgress()
    {
        if (_durationStatLabel?.GetParent() is not Container box) return;
        box.GetNodeOrNull("ProgressPanel")?.Free();
        var pm = Systems.ProgressionManager.Instance;
        if (pm == null) return;

        var panel = new VBoxContainer { Name = "ProgressPanel" };
        panel.AddThemeConstantOverride("separation", 3);
        box.AddChild(panel);
        box.MoveChild(panel, _durationStatLabel.GetIndex() + 1);

        if (pm.BestTitle() is { } worn)
        {
            var title = new Label { Name = "WornTitle", Text = $"✦ {worn} ✦", HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 13);
            title.AddThemeColorOverride("font_color", new Color(1.0f, 0.85f, 0.38f));
            panel.AddChild(title);
        }

        if (pm.RunAshEarned > 0)
        {
            var ash = new Label { Name = "AshLabel", Text = $"✦ +{pm.RunAshEarned} Soul Ash   ·   {pm.AshBalance} {(pm.AnythingLeftToBuy() ? "to spend in the Reliquary" : "saved, everything is bought")}", HorizontalAlignment = HorizontalAlignment.Center };
            ash.AddThemeFontSizeOverride("font_size", 13);
            ash.AddThemeColorOverride("font_color", new Color(0.85f, 0.80f, 1.0f));
            panel.AddChild(ash);
        }

        bool large = Systems.SettingsManager.Instance?.TextSize == UiFonts.TextSize.Large;
        foreach (var side in new[] { "margin_top", "margin_bottom" })
            _panel?.GetNodeOrNull<MarginContainer>("MarginContainer")?.AddThemeConstantOverride(side, large ? 14 : 24);
        int maxCards = large ? 1 : 2;   // more don't fit the window beside the cause of death and the next goal
        if (pm.PathOpened is { } path)
        {
            panel.AddChild(PathCard(path));
            maxCards--;
        }
        for (int i = 0; i < pm.RunEarned.Count && i < maxCards; i++)
            panel.AddChild(AchievementsModal.BuildRow(pm.RunEarned[i], pm, compact: true));
        if (pm.RunEarned.Count > maxCards)
        {
            var more = new Label { Text = maxCards == 0 ? $"+ {pm.RunEarned.Count} achievements earned" : $"+ {pm.RunEarned.Count - maxCards} more achievements earned", HorizontalAlignment = HorizontalAlignment.Center };
            more.AddThemeFontSizeOverride("font_size", 12);
            more.AddThemeColorOverride("font_color", new Color(1.0f, 0.85f, 0.38f));
            panel.AddChild(more);
        }

        var goals = pm.NearestGoals(pm.RunEarned.Count > 0 ? 1 : 2);
        if (goals.Count > 0)
        {
            var head = new Label { Text = "— NEXT GOALS —", HorizontalAlignment = HorizontalAlignment.Center };
            head.AddThemeFontSizeOverride("font_size", 11);
            head.AddThemeColorOverride("font_color", new Color(0.62f, 0.58f, 0.72f));
            panel.AddChild(head);
            foreach (var g in goals) panel.AddChild(AchievementsModal.BuildRow(g, pm, compact: true));
        }
        if (panel.GetChildCount() == 0) panel.QueueFree();
    }

    /// <summary>The first win with a hero opened another way to play them.</summary>
    private static Control PathCard(Systems.HeroPath path)
    {
        var card = new PanelContainer { Name = "PathCard" };
        card.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.12f, 0.15f, 0.9f), BorderColor = Systems.HeroPaths.Color,
            BorderWidthLeft = 2, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 5, ContentMarginBottom = 5
        });
        var text = new Label { Name = "PathNews", Text = "A Path is open · " + Systems.ProgressionManager.PathNews(path), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        text.AddThemeFontSizeOverride("font_size", 13);
        text.AddThemeColorOverride("font_color", Systems.HeroPaths.Color);
        card.AddChild(text);
        return card;
    }

    public void UpdateRecordOutcome(Systems.RunRecordOutcome outcome)
    {
        if (_scoreBannerLabel != null)
        {
            _scoreBannerLabel.Text = outcome.IsNewPersonalBest
                ? $"★ NEW HIGH SCORE: {outcome.Score:N0} PTS ★"
                : $"⚔️ FINAL SCORE: {outcome.Score:N0} PTS";
            _scoreBannerLabel.AddThemeColorOverride("font_color", outcome.IsNewPersonalBest
                ? new Color(1.0f, 0.92f, 0.35f)
                : new Color(0.92f, 0.86f, 0.98f));
        }

        if (_dbStatusLabel != null)
        {
            _dbStatusLabel.Text = outcome.StatusMessage;
            _dbStatusLabel.Visible = !string.IsNullOrEmpty(outcome.StatusMessage);
            _dbStatusLabel.AddThemeColorOverride("font_color", outcome.SavedToDatabase
                ? (outcome.IsNewPersonalBest ? new Color(1.0f, 0.90f, 0.40f) : new Color(0.45f, 0.92f, 0.62f))
                : new Color(0.75f, 0.72f, 0.85f));
        }
    }

    private void OnRestartPressed()
    {
        GetTree().Paused = false;
        Visible = false;
        Systems.GameManager.Instance?.RestartRun();
    }

    private void OnMenuPressed()
    {
        GetTree().Paused = false;
        Visible = false;
        Systems.GameManager.Instance?.ReturnToMenu();
    }
}
