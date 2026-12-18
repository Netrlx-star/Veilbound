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
    private Button _leaderboardButton;
    private Button _menuButton;
    private LeaderboardModal _leaderboardModal;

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

        _restartButton.Pressed += OnRestartPressed;
        _menuButton.Pressed += OnMenuPressed;
        if (_leaderboardButton != null)
        {
            _leaderboardButton.Pressed += () => _leaderboardModal?.Open();
        }
        if (_leaderboardModal != null)
        {
            _leaderboardModal.Closed += () => _leaderboardButton?.GrabFocus();
        }

        StyleModal(victory: false);
        Visible = false;
    }

    private void StyleModal(bool victory)
    {
        if (_vignette != null)
        {
            _vignette.Color = victory
                ? new Color(0.05f, 0.04f, 0.12f, 0.88f)
                : new Color(0.12f, 0.02f, 0.04f, 0.88f);
        }

        if (_panel != null)
        {
            Color borderColor = victory
                ? new Color(1.0f, 0.86f, 0.30f, 0.96f)
                : new Color(0.70f, 0.18f, 0.28f, 0.95f);

            var style = new StyleBoxFlat
            {
                BgColor = new Color(0.08f, 0.06f, 0.12f, 0.96f),
                BorderColor = borderColor,
                BorderWidthBottom = 2,
                BorderWidthTop = 2,
                BorderWidthLeft = 2,
                BorderWidthRight = 2,
                CornerRadiusTopLeft = 6,
                CornerRadiusTopRight = 6,
                CornerRadiusBottomLeft = 6,
                CornerRadiusBottomRight = 6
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
        StyleButton(_leaderboardButton, new Color(0.14f, 0.12f, 0.24f, 0.95f), new Color(0.26f, 0.22f, 0.40f, 1.0f));
        StyleButton(_menuButton, new Color(0.18f, 0.15f, 0.25f, 0.9f), new Color(0.35f, 0.30f, 0.45f, 1.0f));
    }

    private static void StyleButton(Button btn, Color normalBg, Color hoverBg)
    {
        if (btn == null) return;

        var normalStyle = new StyleBoxFlat
        {
            BgColor = normalBg,
            BorderColor = new Color(0.85f, 0.70f, 0.25f, 0.8f),
            BorderWidthBottom = 1,
            BorderWidthTop = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4
        };

        var hoverStyle = new StyleBoxFlat
        {
            BgColor = hoverBg,
            BorderColor = new Color(1.0f, 0.88f, 0.40f, 1.0f),
            BorderWidthBottom = 1,
            BorderWidthTop = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4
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
        StyleModal(victory);
        Visible = true;

        var mode = Systems.DifficultyScaler.CurrentMode;
        var profile = Systems.DifficultyScaler.GetProfile(mode);

        if (_titleLabel != null)
        {
            _titleLabel.Text = victory ? "✦ THE VEIL CONQUERED ✦" : "SUCCUMBED TO THE VEIL";
            _titleLabel.AddThemeColorOverride("font_color", victory
                ? new Color(1.0f, 0.88f, 0.35f)
                : new Color(0.95f, 0.25f, 0.30f));
        }

        if (_subtitleLabel != null)
        {
            _subtitleLabel.Text = victory
                ? "— You ascended victorious from the abyss —"
                : "— Your journey ends in darkness —";
        }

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

        _restartButton.GrabFocus();

        // Smooth fade-in
        Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        tween.TweenProperty(this, "modulate:a", 1.0f, 0.55);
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
        Systems.GameManager.Instance?.StartNewRun();
    }

    private void OnMenuPressed()
    {
        GetTree().Paused = false;
        Visible = false;
        Systems.GameManager.Instance?.ReturnToMenu();
    }
}
