using Godot;
using System;
using System.Globalization;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// Hall of Souls Leaderboard screen displaying ranked run records from Cloud D1
/// (with automatic local SQLite fallback), live search, difficulty/hero filters, and sorting.
/// </summary>
public partial class LeaderboardModal : Control
{
    private PanelContainer _panel;
    private Label _personalBestLabel;
    private Label _countLabel;

    private LineEdit _searchInput;
    private OptionButton _difficultyFilter;
    private OptionButton _modeFilter;
    private OptionButton _classFilter;
    private OptionButton _sortOption;
    private CheckBox _myRunsCheck;
    private Button _resetBtn;
    private Button _closeBtn;

    private VBoxContainer _rowsContainer;
    private int _fetchGeneration = 0;

    [Signal] public delegate void ClosedEventHandler();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        _panel = GetNodeOrNull<PanelContainer>("%LeaderboardPanel");
        _personalBestLabel = GetNode<Label>("%PersonalBestLabel");
        _countLabel = GetNode<Label>("%CountLabel");

        _searchInput = GetNode<LineEdit>("%SearchInput");
        _difficultyFilter = GetNode<OptionButton>("%DifficultyFilter");
        _classFilter = GetNode<OptionButton>("%ClassFilter");
        _sortOption = GetNode<OptionButton>("%SortOption");
        _myRunsCheck = GetNode<CheckBox>("%MyRunsCheck");
        _resetBtn = GetNode<Button>("%ResetFiltersBtn");
        _closeBtn = GetNode<Button>("%CloseLeaderboardBtn");
        _rowsContainer = GetNode<VBoxContainer>("%RowsContainer");

        PopulateFilterControls();
        StyleModal();

        _searchInput.TextChanged += _ => RefreshTableAsync();
        _difficultyFilter.ItemSelected += _ => RefreshTableAsync();

        // Board selector: standard runs, or today's Daily Rite (same seed and hero for everyone)
        _modeFilter = new OptionButton { Name = "ModeFilter", CustomMinimumSize = new Vector2(170, 0) };
        _modeFilter.AddItem("Standard Runs", 0);
        _modeFilter.AddItem($"Daily Rite · {DailyRite.Today}", 1);
        if (_difficultyFilter.GetParent() is Container filterRow)
        {
            filterRow.AddChild(_modeFilter);
            filterRow.MoveChild(_modeFilter, 0);
        }
        _modeFilter.ItemSelected += _ => RefreshTableAsync();
        _classFilter.ItemSelected += _ => RefreshTableAsync();
        _sortOption.ItemSelected += _ => RefreshTableAsync();
        _myRunsCheck.Toggled += _ => RefreshTableAsync();
        _resetBtn.Pressed += OnResetFiltersPressed;
        _closeBtn.Pressed += Close;

        if (DatabaseManager.Instance != null)
        {
            DatabaseManager.Instance.LeaderboardUpdated += OnDatabaseUpdated;
            DatabaseManager.Instance.AuthStateChanged += OnDatabaseUpdated;
        }

        Visible = false;
    }

    public override void _ExitTree()
    {
        if (DatabaseManager.Instance != null)
        {
            DatabaseManager.Instance.LeaderboardUpdated -= OnDatabaseUpdated;
            DatabaseManager.Instance.AuthStateChanged -= OnDatabaseUpdated;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible) return;
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    public void Open()
    {
        RefreshBannerAndMyRunsToggle(totalUsers: 0, totalRuns: 0, fromCloud: null);
        RefreshTableAsync();

        Visible = true;
        UiAnim.PopPanel(this); // panel springs in as the window fades in
        _closeBtn?.GrabFocus();

        Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        tween.TweenProperty(this, "modulate:a", 1.0f, 0.20f);
    }

    public void Close()
    {
        Visible = false;
        EmitSignal(SignalName.Closed);
    }

    private void OnDatabaseUpdated()
    {
        if (!Visible) return;
        RefreshTableAsync();
    }

    private void PopulateFilterControls()
    {
        _difficultyFilter.Clear();
        _difficultyFilter.AddItem("All Difficulties", 0);
        _difficultyFilter.AddItem("Normal", 1);
        _difficultyFilter.AddItem("Hard", 2);
        _difficultyFilter.AddItem("Nightmare", 3);

        _classFilter.Clear();
        _classFilter.AddItem("All Heroes", 0);
        for (int i = 0; i < CharacterCatalog.All.Count; i++)
            _classFilter.AddItem(CharacterCatalog.All[i].SaveKey, i + 1);

        _sortOption.Clear();
        _sortOption.AddItem("Sort: High Score", 0);
        _sortOption.AddItem("Sort: Deepest Floor", 1);
        _sortOption.AddItem("Sort: Foes Vanquished", 2);
        _sortOption.AddItem("Sort: Most Recent", 3);
    }

    private void RefreshBannerAndMyRunsToggle(int totalUsers, int totalRuns, bool? fromCloud)
    {
        var db = DatabaseManager.Instance;
        if (db == null) return;

        string sourceTag = fromCloud.HasValue
            ? (fromCloud.Value ? "☁ Cloud Hall" : (db.IsCloudConfigured ? "💾 Offline SQLite" : "💾 Local SQLite"))
            : (db.IsCloudConfigured ? "🔄 Syncing..." : "💾 Local SQLite");

        if (db.CurrentUser != null)
        {
            var u = db.CurrentUser;
            _personalBestLabel.Text =
                $"✦ {u.Username}   |   Best Score: {u.BestScore:N0}   |   Deepest Floor: {u.BestFloor}   |   Runs: {u.TotalRuns}   ({sourceTag}: {totalUsers} souls · {totalRuns} runs)";
            _personalBestLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.42f));
            _myRunsCheck.Disabled = false;
        }
        else
        {
            _personalBestLabel.Text =
                $"Guest Mode — Sign in on Main Menu to save scores   ({sourceTag}: {totalUsers} souls · {totalRuns} runs)";
            _personalBestLabel.AddThemeColorOverride("font_color", new Color(0.75f, 0.72f, 0.86f));
            _myRunsCheck.ButtonPressed = false;
            _myRunsCheck.Disabled = true;
        }
    }

    private void OnResetFiltersPressed()
    {
        _searchInput.Text = string.Empty;
        _difficultyFilter.Selected = 0;
        _classFilter.Selected = 0;
        _sortOption.Selected = 0;
        _myRunsCheck.ButtonPressed = false;
        RefreshTableAsync();
    }

    private async void RefreshTableAsync()
    {
        if (_rowsContainer == null) return;
        var db = DatabaseManager.Instance;
        if (db == null) return;

        int generation = ++_fetchGeneration;
        _countLabel.Text = db.IsCloudConfigured ? "⏳ Fetching Hall of Souls..." : "Loading...";

        string diffFilter = _difficultyFilter.Selected switch
        {
            1 => "Normal",
            2 => "Hard",
            3 => "Nightmare",
            _ => "All"
        };

        int heroIndex = _classFilter.Selected - 1;
        string classFilter = heroIndex >= 0 && heroIndex < CharacterCatalog.All.Count
            ? CharacterCatalog.All[heroIndex].SaveKey
            : "All";

        string sortKey = _sortOption.Selected switch
        {
            1 => "Floor",
            2 => "Kills",
            3 => "Recent",
            _ => "Score"
        };

        bool dailyBoard = _modeFilter != null && _modeFilter.Selected == 1;
        var result = await db.GetLeaderboardAsync(
            mode: dailyBoard ? "daily" : "standard",
            dailyDate: dailyBoard ? DailyRite.Today : null,
            searchUsername: _searchInput.Text,
            difficultyFilter: diffFilter,
            heroClassFilter: classFilter,
            sortBy: sortKey,
            onlyCurrentUser: _myRunsCheck.ButtonPressed,
            limit: 60
        );

        // Ignore superseded responses from rapid typing or closed scene
        if (!GodotObject.IsInstanceValid(this) || generation != _fetchGeneration) return;

        RefreshBannerAndMyRunsToggle(result.TotalUsers, result.TotalRuns, result.FromCloud);

        foreach (Node child in _rowsContainer.GetChildren())
            child.QueueFree();

        if (result.Entries.Count == 0)
        {
            var empty = new Label
            {
                Text = "No recorded descents match your filter criteria.\nEnter the Veil as a registered explorer to claim your place!",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                CustomMinimumSize = new Vector2(0, 160)
            };
            empty.AddThemeColorOverride("font_color", new Color(0.65f, 0.60f, 0.76f));
            empty.AddThemeFontSizeOverride("font_size", 14);
            _rowsContainer.AddChild(empty);
            _countLabel.Text = result.FromCloud
                ? "☁ Cloud · 0 entries displayed"
                : "💾 Local SQLite · 0 entries displayed";
            return;
        }

        int? ownId = result.FromCloud ? db.CurrentUser?.CloudId : db.CurrentUser?.Id;
        string ownName = db.CurrentUser?.Username;

        for (int i = 0; i < result.Entries.Count; i++)
        {
            var entry = result.Entries[i];
            bool isOwn = (ownId.HasValue && entry.UserId == ownId.Value) ||
                         (!string.IsNullOrEmpty(ownName) && string.Equals(entry.Username, ownName, StringComparison.OrdinalIgnoreCase));
            AddLeaderboardRow(i + 1, entry, isOwn);
        }

        string sourcePrefix = result.FromCloud
            ? "☁ Cloud"
            : (db.IsCloudConfigured ? "💾 Offline Fallback" : "💾 Local SQLite");
        _countLabel.Text = $"{sourcePrefix} · Showing {result.Entries.Count} descent{(result.Entries.Count == 1 ? "" : "s")}";
    }

    private void AddLeaderboardRow(int rank, RunScoreEntry entry, bool isOwn)
    {
        Color bg = isOwn
            ? new Color(0.18f, 0.14f, 0.24f, 0.94f)
            : (rank % 2 == 0 ? new Color(0.08f, 0.07f, 0.12f, 0.85f) : new Color(0.11f, 0.09f, 0.16f, 0.85f));
        Color border = isOwn
            ? new Color(0.92f, 0.78f, 0.34f, 0.85f)
            : new Color(0.24f, 0.20f, 0.34f, 0.50f);

        var rowPanel = new PanelContainer();
        rowPanel.AddThemeStyleboxOverride("panel", AtmosphereGenerator.CreateGothicStyleBox(bg, border, isOwn ? 1.5f : 1.0f, 3.0f));

        var hbox = new HBoxContainer();
        hbox.AddThemeConstantOverride("separation", 8);

        string rankText = rank switch
        {
            1 => "👑 #1",
            2 => "🥈 #2",
            3 => "🥉 #3",
            _ => $"#{rank}"
        };
        Color rankColor = rank switch
        {
            1 => new Color(1.0f, 0.88f, 0.30f),
            2 => new Color(0.84f, 0.88f, 0.95f),
            3 => new Color(0.88f, 0.58f, 0.34f),
            _ => new Color(0.70f, 0.66f, 0.80f)
        };

        var diffMode = Enum.TryParse<DifficultyMode>(entry.Difficulty, out var parsedMode)
            ? parsedMode
            : DifficultyMode.Normal;
        Color diffColor = DifficultyScaler.GetProfile(diffMode).AccentColor;

        string outcomeText = entry.Victory ? "✦ VICTORY" : "💀 FALLEN";
        Color outcomeColor = entry.Victory ? new Color(0.45f, 0.95f, 0.60f) : new Color(0.88f, 0.40f, 0.45f);

        string dateShort = FormatPlayedDate(entry.PlayedAt);

        hbox.AddChild(MakeCell(rankText, 58, rankColor, HorizontalAlignment.Left));
        hbox.AddChild(MakeCell(isOwn ? $"★ {entry.Username}" : entry.Username, 0, isOwn ? new Color(1.0f, 0.90f, 0.45f) : new Color(0.94f, 0.90f, 1.0f), HorizontalAlignment.Left, expand: true));
        hbox.AddChild(MakeCell($"{entry.Score:N0}", 90, new Color(1.0f, 0.85f, 0.35f), HorizontalAlignment.Right));
        hbox.AddChild(MakeCell($"Floor {entry.FloorReached}", 72, new Color(0.75f, 0.88f, 1.0f), HorizontalAlignment.Center));
        hbox.AddChild(MakeCell(entry.HeroClass, 96, new Color(0.84f, 0.80f, 0.92f), HorizontalAlignment.Center));
        hbox.AddChild(MakeCell(entry.Difficulty.ToUpper(), 96, diffColor, HorizontalAlignment.Center));
        hbox.AddChild(MakeCell($"{entry.EnemiesKilled}K · {entry.RoomsCleared}R", 92, new Color(0.78f, 0.75f, 0.88f), HorizontalAlignment.Center));
        hbox.AddChild(MakeCell(outcomeText, 92, outcomeColor, HorizontalAlignment.Center));
        hbox.AddChild(MakeCell(dateShort, 86, new Color(0.62f, 0.58f, 0.72f), HorizontalAlignment.Right));

        rowPanel.AddChild(hbox);
        _rowsContainer.AddChild(rowPanel);
    }

    private static Label MakeCell(string text, float minWidth, Color color, HorizontalAlignment align, bool expand = false)
    {
        var lbl = new Label
        {
            Text = text,
            HorizontalAlignment = align,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true
        };
        if (expand)
            lbl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        else
            lbl.CustomMinimumSize = new Vector2(minWidth, 0);

        lbl.AddThemeFontSizeOverride("font_size", 12);
        lbl.AddThemeColorOverride("font_color", color);
        return lbl;
    }

    private static string FormatPlayedDate(string iso)
    {
        if (DateTime.TryParse(iso, null, DateTimeStyles.RoundtripKind, out var dt))
            return dt.ToLocalTime().ToString("dd MMM HH:mm");
        return "-";
    }

    private void StyleModal()
    {
        if (_panel != null)
        {
            _panel.AddThemeStyleboxOverride(
                "panel",
                AtmosphereGenerator.CreateGothicStyleBox(
                    new Color(0.06f, 0.05f, 0.10f, 0.97f),
                    new Color(0.80f, 0.65f, 0.28f, 0.90f),
                    2.0f,
                    6.0f
                )
            );
        }

        var searchNormal = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.04f, 0.03f, 0.07f, 0.95f), new Color(0.35f, 0.30f, 0.48f, 0.85f), 1.0f, 4.0f);
        var searchFocus = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.06f, 0.05f, 0.10f, 0.98f), new Color(0.92f, 0.78f, 0.35f, 0.95f), 1.5f, 4.0f);
        _searchInput.AddThemeStyleboxOverride("normal", searchNormal);
        _searchInput.AddThemeStyleboxOverride("focus", searchFocus);

        foreach (var btn in new Button[] { _difficultyFilter, _classFilter, _sortOption, _resetBtn, _closeBtn })
        {
            if (btn == null) continue;
            var normal = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.11f, 0.09f, 0.16f, 0.95f), new Color(0.45f, 0.38f, 0.58f, 0.85f), 1.2f, 4.0f);
            var hover = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.19f, 0.15f, 0.28f, 0.98f), new Color(0.92f, 0.78f, 0.35f, 1.0f), 1.8f, 4.0f);
            btn.AddThemeStyleboxOverride("normal", normal);
            btn.AddThemeStyleboxOverride("hover", hover);
            btn.AddThemeStyleboxOverride("pressed", hover);
        }
    }
}
