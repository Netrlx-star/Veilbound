using Godot;
using System.Collections.Generic;

namespace Veilbound.UI;

/// <summary>
/// Advanced in-game HUD inspired by The Binding of Isaac, Enter the Gungeon, and Cult of the Lamb.
/// Features an occult gothic status crest, compact horizontal currency matrix with punch-scale pop,
/// active item spacebar slot with primed gold pulse, celebratory item discovery banner,
/// passive relics tray (Extra HUD), and a gothic dual-layer "Ghost Bar" boss health meter.
/// </summary>
public partial class HUD : CanvasLayer
{
    public static HUD Instance { get; private set; }

    // ── Status Crest & Health ──
    private PanelContainer _topLeftPanel;
    private HBoxContainer _heartsContainer;
    private Tween _heartbeatTween;
    private int _lastCurrentHealth = 6;
    private int _lastMaxHealth = 6;
    private int _currentRallyHealth = 0;
    private float _currentRallyTimer = 0.0f;

    // ── Consumables ──
    private Label _coinLabel;
    private Label _bombLabel;
    private Label _keyLabel;
    private TextureRect _coinIcon;
    private TextureRect _bombIcon;
    private TextureRect _keyIcon;
    private int _prevCoins = -1;
    private int _prevBombs = -1;
    private int _prevKeys = -1;
    private int _displayCoins = 0;
    private Tween _coinTween;

    // ── Active Item Slot UI ──
    private PanelContainer _activeItemContainer;
    private TextureRect _activeItemIcon;
    private Label _activeItemNameLabel;
    private HBoxContainer _chargePipsContainer;
    private Tween _activeItemPulseTween;

    // ── Grand Item Discovery Splash Banner ──
    private PanelContainer _itemBanner;
    private TextureRect _bannerIcon;
    private Label _bannerTitle;
    private Label _bannerSubtitle;
    private Label _bannerDismissHint;
    private Button _bannerCloseBtn;
    private Button _bannerTransparentBtn;
    private Tween _bannerTween;

    // ── Boss Intro Splash & Chamber Purged Banners ──
    private PanelContainer _bossIntroModal;
    private Label _bossIntroTitle;
    private Label _bossIntroSubtitle;
    private Tween _bossIntroTween;

    private PanelContainer _roomClearedBanner;
    private Label _roomClearedLabel;
    private Tween _roomClearedTween;

    private PanelContainer _escalationBanner;
    private Label _escalationTitle;
    private Label _escalationSubtitle;
    private Tween _escalationTween;

    // ── Passive Relics Tray (Extra HUD) ──
    private HFlowContainer _relicsTray;
    private readonly Dictionary<string, PanelContainer> _collectedRelics = new();   // name → its badge
    private PanelContainer _relicTooltipCard;
    private Label _relicTooltipTitle;
    private Label _relicTooltipDesc;
    private Label _relicTooltipStats;
    private string _currentActiveItemName = "None";
    private string _currentActiveItemDesc = "";
    private int _currentActiveCharges = 0;
    private int _currentActiveMaxCharges = 0;

    // ── Retractable Stats & Guide Drawer ──
    private Control _statsDrawer;
    private Button _drawerTabButton;
    private bool _isDrawerOpen = false;
    private Tween _drawerTween;

    // ── Stat Tracker Labels ──
    private Label _damageLabel;
    private Label _tearsLabel;
    private Label _speedLabel;
    private Label _rangeLabel;

    // ── Key Guide Labels ──
    private Label _moveGuideLabel;
    private Label _shootGuideLabel;
    private Label _bombGuideLabel;
    private Button _openSettingsBtn;

    // ── Floor & Rooms ──
    private Label _floorLabel;
    private Label _roomsLabel;

    // ── Minimap ──
    private Minimap _minimap;

    // ── Boss "Ghost Bar" ──
    private Control _bossBarContainer;
    private Label _bossNameLabel;
    private Label _bossHPLabel;
    private ProgressBar _bossProgressBar;
    private ProgressBar _bossGhostBar;
    private Tween _ghostBarTween;
    private float _lastBossHealth = -1.0f;

    // ── Overlays ──
    private PauseMenu _pauseMenu;
    private GameOverScreen _gameOverScreen;
    private SettingsMenu _settingsMenu;
    private TacticalMapOverlay _tacticalMapOverlay;

    public override void _Ready()
    {
        Instance = this;

        // Instantiate Full-Screen Tactical Cartography Overlay ([TAB])
        _tacticalMapOverlay = new TacticalMapOverlay();
        AddChild(_tacticalMapOverlay);

        // 1. Style TopLeft Occult Crest
        _topLeftPanel = GetNodeOrNull<PanelContainer>("TopLeftPanel");
        if (_topLeftPanel != null)
        {
            var crestStyle = new GothicStyleBox
            {
                BgColor = new Color(0.06f, 0.05f, 0.09f, 0.88f),
                BorderColor = new Color(0.40f, 0.34f, 0.52f, 0.90f),
                ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
            };
            _topLeftPanel.AddThemeStyleboxOverride("panel", crestStyle);
        }

        _heartsContainer = GetNode<HBoxContainer>("%HeartsContainer");

        // 2. Consumables Ribbon
        _coinLabel = GetNodeOrNull<Label>("%CoinLabel");
        _bombLabel = GetNodeOrNull<Label>("%BombLabel");
        _keyLabel = GetNodeOrNull<Label>("%KeyLabel");
        _coinIcon = GetNodeOrNull<TextureRect>("%CoinIcon");
        _bombIcon = GetNodeOrNull<TextureRect>("%BombIcon");
        _keyIcon = GetNodeOrNull<TextureRect>("%KeyIcon");

        SetCurrencyIcon(_coinIcon, "ui_coin", Systems.PlaceholderSprite.CreateCoinTexture);
        SetCurrencyIcon(_bombIcon, "ui_bomb", Systems.PlaceholderSprite.CreateBombTexture);
        SetCurrencyIcon(_keyIcon, "ui_key", Systems.PlaceholderSprite.CreateKeyTexture);

        // 3. Active Item Slot
        _activeItemContainer = GetNodeOrNull<PanelContainer>("%ActiveItemContainer");
        _activeItemIcon = GetNodeOrNull<TextureRect>("%ActiveItemIcon");
        _activeItemNameLabel = GetNodeOrNull<Label>("%ActiveItemNameLabel");
        _chargePipsContainer = GetNodeOrNull<HBoxContainer>("%ChargePipsContainer");
        StyleActiveItemSlot(false);

        // 4. Grand Item Splash Banner
        _itemBanner = GetNodeOrNull<PanelContainer>("%ItemBanner");
        _bannerIcon = GetNodeOrNull<TextureRect>("%BannerIcon");
        _bannerTitle = GetNodeOrNull<Label>("%BannerTitle");
        UiFonts.ApplyTitle(_bannerTitle);
        _bannerSubtitle = GetNodeOrNull<Label>("%BannerSubtitle");
        _bannerDismissHint = GetNodeOrNull<Label>("%BannerDismissHint");
        _bannerCloseBtn = GetNodeOrNull<Button>("%BannerCloseBtn");
        _bannerTransparentBtn = GetNodeOrNull<Button>("%BannerTransparentButton");

        if (_bannerCloseBtn != null)
            _bannerCloseBtn.Pressed += DismissItemBanner;

        if (_bannerTransparentBtn != null)
        {
            _bannerTransparentBtn.Pressed += DismissItemBanner;
            _bannerTransparentBtn.MouseEntered += OnBannerHovered;
            _bannerTransparentBtn.MouseExited += OnBannerUnhovered;
        }

        if (_itemBanner != null)
        {
            ApplyItemBannerStyle(false);
            _itemBanner.Visible = false;
        }

        // 5. Relics Tray (Extra HUD)
        _relicsTray = GetNodeOrNull<HFlowContainer>("%RelicsTray");
        SetupRelicTooltipCard();

        if (_activeItemContainer != null)
        {
            _activeItemContainer.MouseEntered += () =>
            {
                if (_currentActiveItemName != "None")
                {
                    string useKey = Systems.SettingsManager.Instance?.GetActionKeyName("use_item") ?? "SPACE";
                    ShowRelicTooltip(_currentActiveItemName, _currentActiveItemDesc, $"[{useKey}] Active Item", new Color(0.35f, 0.85f, 1.0f), _activeItemContainer);
                }
            };
            _activeItemContainer.MouseExited += HideRelicTooltip;
        }

        // 6. Stats & Controls Drawer
        _statsDrawer = GetNodeOrNull<Control>("%StatsDrawer");
        _drawerTabButton = GetNodeOrNull<Button>("%DrawerTabButton");
        _damageLabel = GetNodeOrNull<Label>("%DamageLabel");
        _tearsLabel = GetNodeOrNull<Label>("%TearsLabel");
        _speedLabel = GetNodeOrNull<Label>("%SpeedLabel");
        _rangeLabel = GetNodeOrNull<Label>("%RangeLabel");
        _moveGuideLabel = GetNodeOrNull<Label>("%MoveGuideLabel");
        _shootGuideLabel = GetNodeOrNull<Label>("%ShootGuideLabel");
        _bombGuideLabel = GetNodeOrNull<Label>("%BombGuideLabel");
        _openSettingsBtn = GetNodeOrNull<Button>("%OpenSettingsBtn");

        if (_drawerTabButton != null) _drawerTabButton.Pressed += ToggleStatsDrawer;
        if (_openSettingsBtn != null) _openSettingsBtn.Pressed += () => _settingsMenu?.Open();

        // 7. Floor info
        _floorLabel = GetNode<Label>("%FloorLabel");
        _roomsLabel = GetNode<Label>("%RoomsLabel");

        // 8. Minimap & Boss Ghost Bar
        _minimap = GetNodeOrNull<Minimap>("%Minimap");
        _bossBarContainer = GetNodeOrNull<Control>("%BossBarContainer");
        _bossNameLabel = GetNodeOrNull<Label>("%BossNameLabel");
        UiFonts.ApplyTitle(_bossNameLabel);
        _bossHPLabel = GetNodeOrNull<Label>("%BossHPLabel");
        _bossProgressBar = GetNodeOrNull<ProgressBar>("%BossProgressBar");
        _bossGhostBar = GetNodeOrNull<ProgressBar>("%BossGhostBar");

        SetupBossBars();

        // Overlays
        _pauseMenu = GetNodeOrNull<PauseMenu>("%PauseMenu");
        _gameOverScreen = GetNodeOrNull<GameOverScreen>("%GameOverScreen");
        _settingsMenu = GetNodeOrNull<SettingsMenu>("%SettingsMenu");
        if (_settingsMenu != null)
        {
            _settingsMenu.Closed += OnSettingsMenuClosed;
        }

        UpdateFloorDisplay(1);
        UpdateRoomsDisplay(0);
        UpdateConsumables(0, 1, 1);
        UpdateControlsGuide();
        UpdateActiveItem("None", 0, 0);

        SetupBossIntroModal();
        SetupRoomClearedBanner();
        SetupEscalationBanner();
    }

    private void StyleActiveItemSlot(bool isPrimed)
    {
        if (_activeItemContainer == null) return;

        var style = new GothicStyleBox
        {
            BgColor = new Color(0.12f, 0.09f, 0.16f, 0.88f),
            BorderColor = isPrimed ? new Color(1.0f, 0.85f, 0.2f, 0.95f) : new Color(0.35f, 0.30f, 0.45f, 0.80f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };
        _activeItemContainer.AddThemeStyleboxOverride("panel", style);
    }

    private void SetupBossBars()
    {
        if (_bossBarContainer != null) _bossBarContainer.Visible = false;

        // A chunkier track: 24 px tall, so the pixel fill has room for its lit/shaded edges
        if (_bossProgressBar?.GetParent() is Control barStack)
            barStack.CustomMinimumSize = new Vector2(barStack.CustomMinimumSize.X, 24);
        if (_bossBarContainer != null)
        {
            // ...and lifted a little off the screen edge to make room for it
            _bossBarContainer.OffsetTop -= 10;
            _bossBarContainer.OffsetBottom -= 10;
        }
        float tickSpacing = (_bossProgressBar?.GetParent() as Control)?.CustomMinimumSize.X / 10f ?? 44f;

        // Front bar: deep crimson blood, pixel fill with a tick every 10%
        if (_bossProgressBar != null)
        {
            _bossFrontFill = new GothicBarFill { FillColor = BossHealthyColor, TickSpacing = tickSpacing };
            _bossProgressBar.AddThemeStyleboxOverride("fill", _bossFrontFill);
            _bossProgressBar.AddThemeStyleboxOverride("background", new StyleBoxEmpty());
        }

        // Ghost bar: trailing amber damage chip, drawn on the framed track
        if (_bossGhostBar != null)
        {
            var ghostFill = new GothicBarFill { FillColor = new Color(0.95f, 0.75f, 0.35f, 0.95f) };
            var track = new GothicStyleBox
            {
                BgColor = new Color(0.05f, 0.03f, 0.06f, 0.94f),
                BorderColor = new Color(0.55f, 0.20f, 0.26f, 0.95f),
                Ornate = false
            };
            _bossGhostBar.AddThemeStyleboxOverride("fill", ghostFill);
            _bossGhostBar.AddThemeStyleboxOverride("background", track);
        }
    }

    private static readonly Color BossHealthyColor = new(0.85f, 0.15f, 0.22f);
    private static readonly Color BossEnragedColor = new(1.0f, 0.32f, 0.18f);
    private GothicBarFill _bossFrontFill;
    private float _bossBarBaseX = float.NaN;
    private Tween _bossShakeTween;

    // ══════════════════════════════════════════════
    //  ACTIVE ITEM & PRIMED CHARGE PULSE
    // ══════════════════════════════════════════════

    /// <summary>Pack icon (art manifest) for a HUD currency, or the procedural one if not installed.</summary>
    private static void SetCurrencyIcon(TextureRect rect, string textureId, System.Func<Texture2D> fallback)
    {
        if (rect == null) return;
        var tex = Systems.ArtLibrary.GetTexture(textureId, out _);
        if (tex != null) Items.ItemIcons.Show(rect, tex, 16);
        else rect.Texture = fallback();
    }

    public void UpdateActiveItem(string name, int currentCharges, int maxCharges)
    {
        if (_activeItemNameLabel == null || _chargePipsContainer == null) return;

        _currentActiveItemName = name;
        _currentActiveCharges = currentCharges;
        _currentActiveMaxCharges = maxCharges;
        var activeData = Items.ActiveItemData.ActiveItemCatalog.Find(a => a.Name == name);
        _currentActiveItemDesc = activeData != null ? activeData.Description : "";

        // Native TooltipText intentionally NOT set — custom hover card (ShowRelicTooltip)
        // handles all active-item popups to prevent the double-popup overlap bug.

        bool isPrimed = maxCharges > 0 && currentCharges >= maxCharges;
        string useKey = Systems.SettingsManager.Instance?.GetActionKeyName("use_item") ?? "SPACE";
        _activeItemNameLabel.Text = isPrimed ? $"[{useKey}] {name} (PRIMED!)" : $"[{useKey}] {name}";
        if (_activeItemIcon != null) Items.ItemIcons.Show(_activeItemIcon, Items.ItemIcons.Get(name), 16);

        StyleActiveItemSlot(isPrimed);

        _activeItemPulseTween?.Kill();
        if (isPrimed)
        {
            // Radiant golden pulsation when spacebar is primed!
            _activeItemPulseTween = CreateTween().SetLoops();
            _activeItemPulseTween.TweenProperty(_activeItemContainer, "scale", new Vector2(1.05f, 1.05f), 0.35)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            _activeItemPulseTween.TweenProperty(_activeItemContainer, "scale", Vector2.One, 0.35)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }
        else if (_activeItemContainer != null)
        {
            _activeItemContainer.Scale = Vector2.One;
        }

        foreach (Node child in _chargePipsContainer.GetChildren())
        {
            child.QueueFree();
        }

        if (maxCharges <= 0) return;

        for (int i = 0; i < maxCharges; i++)
        {
            var pip = new ColorRect
            {
                CustomMinimumSize = new Vector2(16, 8),
                Color = i < currentCharges ? new Color(0.20f, 0.95f, 0.40f) : new Color(0.22f, 0.20f, 0.28f, 0.8f)
            };
            _chargePipsContainer.AddChild(pip);
        }
    }

    // ══════════════════════════════════════════════
    //  GRAND ITEM DISCOVERY BANNER (ISAAC/GUNGEON SPLASH)
    // ══════════════════════════════════════════════

    public void ShowItemBanner(string title, string subtitle, Color color, Texture2D icon = null)
    {
        if (_itemBanner == null) return;

        _bannerTitle.Text = title.ToUpper();
        _bannerSubtitle.Text = subtitle;

        if (_bannerIcon != null)
        {
            if (icon != null) Items.ItemIcons.Show(_bannerIcon, icon, 32);
            else _bannerIcon.Texture = Systems.PlaceholderSprite.CreateCircleTexture(16, color);
        }

        _bannerTween?.Kill();
        _itemBanner.Visible = true;
        _itemBanner.Modulate = new Color(1, 1, 1, 0);
        _itemBanner.Position = new Vector2(_itemBanner.Position.X, 35);

        _bannerTween = CreateTween();
        // 1. Slide down with smooth bounce
        _bannerTween.Parallel().TweenProperty(_itemBanner, "position:y", 85.0f, 0.28)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _bannerTween.Parallel().TweenProperty(_itemBanner, "modulate:a", 1.0f, 0.22);

        // Infinite stay: remains visible indefinitely until the player clicks anywhere on the banner to dismiss it!

        Systems.CameraShaker.Shake(0.12f);
    }

    public void DismissItemBanner()
    {
        if (_itemBanner == null || !_itemBanner.Visible) return;

        _bannerTween?.Kill();
        _bannerTween = CreateTween();
        _bannerTween.Parallel().TweenProperty(_itemBanner, "position:y", 40.0f, 0.22)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        _bannerTween.Parallel().TweenProperty(_itemBanner, "modulate:a", 0.0f, 0.20);
        _bannerTween.Chain().TweenCallback(Callable.From(() => _itemBanner.Visible = false));
    }

    private void ApplyItemBannerStyle(bool isHovered)
    {
        if (_itemBanner == null) return;

        var bannerStyle = new GothicStyleBox
        {
            BgColor = isHovered 
                ? new Color(0.12f, 0.08f, 0.20f, 0.98f) 
                : new Color(0.07f, 0.04f, 0.12f, 0.94f),
            BorderColor = isHovered
                ? new Color(1.0f, 0.92f, 0.45f, 1.0f)
                : new Color(0.95f, 0.78f, 0.25f, 0.95f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };
        _itemBanner.AddThemeStyleboxOverride("panel", bannerStyle);
    }

    private void OnBannerHovered()
    {
        ApplyItemBannerStyle(true);
        if (_bannerDismissHint != null)
            _bannerDismissHint.AddThemeColorOverride("font_color", new Color(1.0f, 0.92f, 0.50f, 1.0f));
    }

    private void OnBannerUnhovered()
    {
        ApplyItemBannerStyle(false);
        if (_bannerDismissHint != null)
            _bannerDismissHint.AddThemeColorOverride("font_color", new Color(0.70f, 0.65f, 0.80f, 0.8f));
    }

    // ══════════════════════════════════════════════
    //  PASSIVE RELICS TRAY (EXTRA HUD) & HOVER TOOLTIPS
    // ══════════════════════════════════════════════

    private void SetupRelicTooltipCard()
    {
        _relicTooltipCard = new PanelContainer
        {
            Name = "RelicTooltipCard",
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 50
        };

        var cardStyle = new GothicStyleBox
        {
            BgColor = new Color(0.08f, 0.06f, 0.12f, 0.96f),
            BorderColor = new Color(0.85f, 0.70f, 0.25f, 0.90f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };
        _relicTooltipCard.AddThemeStyleboxOverride("panel", cardStyle);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_right", 10);
        margin.AddThemeConstantOverride("margin_top", 8);
        margin.AddThemeConstantOverride("margin_bottom", 8);
        _relicTooltipCard.AddChild(margin);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 3);
        margin.AddChild(vbox);

        _relicTooltipTitle = new Label
        {
            Name = "Title",
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _relicTooltipTitle.AddThemeFontSizeOverride("font_size", 13);
        _relicTooltipTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.35f));
        vbox.AddChild(_relicTooltipTitle);

        _relicTooltipDesc = new Label
        {
            Name = "Desc",
            HorizontalAlignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(180, 0)
        };
        _relicTooltipDesc.AddThemeFontSizeOverride("font_size", 11);
        _relicTooltipDesc.AddThemeColorOverride("font_color", new Color(0.85f, 0.82f, 0.92f));
        vbox.AddChild(_relicTooltipDesc);

        _relicTooltipStats = new Label
        {
            Name = "Stats",
            HorizontalAlignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(180, 0)
        };
        _relicTooltipStats.AddThemeFontSizeOverride("font_size", 10);
        _relicTooltipStats.AddThemeColorOverride("font_color", new Color(0.45f, 0.85f, 0.55f));
        vbox.AddChild(_relicTooltipStats);

        AddChild(_relicTooltipCard);
    }

    public void ShowRelicTooltip(string title, string desc, string stats, Color accentColor, Control sourceNode)
    {
        if (_relicTooltipCard == null) return;

        _relicTooltipTitle.Text = title.ToUpper();
        _relicTooltipTitle.AddThemeColorOverride("font_color", accentColor);

        _relicTooltipDesc.Text = desc;
        _relicTooltipStats.Text = stats;
        _relicTooltipStats.Visible = !string.IsNullOrEmpty(stats);

        var style = _relicTooltipCard.GetThemeStylebox("panel") as GothicStyleBox;
        if (style != null)
        {
            style.BorderColor = accentColor;
        }

        _relicTooltipCard.ResetSize();

        // Position card: right under the badge below the minimap
        Vector2 sourcePos = sourceNode.GlobalPosition;
        float cardWidth = 210.0f;
        float posX = sourcePos.X - cardWidth + sourceNode.Size.X;
        float posY = sourcePos.Y + sourceNode.Size.Y + 6.0f;

        // Clamp to screen bounds
        posX = Mathf.Clamp(posX, 10.0f, 1280.0f - cardWidth - 10.0f);
        posY = Mathf.Clamp(posY, 10.0f, 720.0f - 110.0f);

        _relicTooltipCard.GlobalPosition = new Vector2(posX, posY);
        _relicTooltipCard.Visible = true;
        _relicTooltipCard.Modulate = new Color(1, 1, 1, 0);

        var tween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        tween.TweenProperty(_relicTooltipCard, "modulate:a", 1.0f, 0.10);
    }

    public void HideRelicTooltip()
    {
        if (_relicTooltipCard == null || !_relicTooltipCard.Visible) return;
        _relicTooltipCard.Visible = false;
    }

    public void RemovePassiveRelic(Items.ItemData item)
    {
        if (!_collectedRelics.Remove(item.Name, out var badge)) return;
        HideRelicTooltip();
        badge.QueueFree();
    }
    public bool DebugShowsRelic(string id) => Items.ItemData.FindById(id) is { } r && _collectedRelics.ContainsKey(r.Name);

    public void AddPassiveRelic(Items.ItemData item)
    {
        if (item == null) return;
        AddPassiveRelic(item.Name, item.ItemColor, item.Description, item.GetStatSummary());
    }

    public void AddPassiveRelic(string name, Color color, string description = "", string statsText = "")
    {
        if (_relicsTray == null || _collectedRelics.ContainsKey(name)) return;

        var badge = new PanelContainer
        {
            CustomMinimumSize = new Vector2(26, 26),
            PivotOffset = new Vector2(13, 13)
        };

        var badgeStyle = new GothicStyleBox
        {
            BgColor = new Color(0.12f, 0.09f, 0.16f, 0.92f),
            BorderColor = color,
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4,
            Ornate = false
        };
        badge.AddThemeStyleboxOverride("panel", badgeStyle);
        _collectedRelics[name] = badge;

        var iconRect = new TextureRect
        {
            Texture = Systems.PlaceholderSprite.CreateCircleTexture(7, color),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        var relicIcon = Items.ItemIcons.Get(name);
        if (relicIcon != null) Items.ItemIcons.Show(iconRect, relicIcon, 16);
        badge.AddChild(iconRect);

        // Custom rich hover card on mouse hover (no native TooltipText — that caused double-popup overlap)
        badge.MouseEntered += () =>
        {
            ShowRelicTooltip(name, description, statsText, color, badge);
            var hoverTween = badge.CreateTween();
            hoverTween.TweenProperty(badge, "scale", new Vector2(1.2f, 1.2f), 0.1)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        };
        badge.MouseExited += () =>
        {
            HideRelicTooltip();
            var hoverTween = badge.CreateTween();
            hoverTween.TweenProperty(badge, "scale", Vector2.One, 0.1);
        };

        _relicsTray.AddChild(badge);

        // Bouncy pop-in animation
        badge.Scale = Vector2.Zero;
        var tween = badge.CreateTween();
        tween.TweenProperty(badge, "scale", Vector2.One, 0.25)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    // ══════════════════════════════════════════════
    //  HEALTH SYSTEM
    // ══════════════════════════════════════════════

    public void UpdateRally(int rallyHealth, float timer)
    {
        _currentRallyHealth = rallyHealth;
        _currentRallyTimer = timer;
        UpdateHearts(_lastCurrentHealth, _lastMaxHealth);
    }

    public void UpdateHearts(int currentHealth, int maxHealth)
    {
        _lastCurrentHealth = currentHealth;
        _lastMaxHealth = maxHealth;

        foreach (var child in _heartsContainer.GetChildren())
        {
            child.QueueFree();
        }

        int totalContainers = Mathf.CeilToInt(maxHealth / 2.0f);

        for (int i = 0; i < totalContainers; i++)
        {
            int baseHp = i * 2;
            bool leftRed = currentHealth >= baseHp + 1;
            bool leftRally = !leftRed && (currentHealth + _currentRallyHealth >= baseHp + 1);

            bool rightRed = currentHealth >= baseHp + 2;
            bool rightRally = !rightRed && (currentHealth + _currentRallyHealth >= baseHp + 2);

            int state = 0;
            if (leftRed && rightRed) state = 2;
            else if (leftRed && rightRally) state = 3;
            else if (leftRed) state = 1;
            else if (leftRally && rightRally) state = 4;
            else if (leftRally) state = 5;
            else state = 0;

            var heartRect = new TextureRect
            {
                Texture = HudArt.Heart(state, currentHealth / 2 == i ? Player.PlayerController.Instance?.Rally.Sixths ?? 0 : 0),   // crisp 2x pixel hearts (26x24)
                CustomMinimumSize = new Vector2(26, 24),
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };

            _heartsContainer.AddChild(heartRect);
        }

        HandleLowHealthPulsation(currentHealth);
    }

    private void HandleLowHealthPulsation(int currentHealth)
    {
        _heartbeatTween?.Kill();

        if (HudSkin.IsLowHealth(currentHealth, Player.PlayerController.Instance?.Stats?.MaxHealth ?? 0))
        {
            _heartbeatTween = CreateTween().SetLoops();
            _heartbeatTween.TweenProperty(_heartsContainer, "scale", new Vector2(1.15f, 1.15f), 0.1)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            _heartbeatTween.TweenProperty(_heartsContainer, "scale", Vector2.One, 0.1)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
            _heartbeatTween.TweenProperty(_heartsContainer, "scale", new Vector2(1.08f, 1.08f), 0.08)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            _heartbeatTween.TweenProperty(_heartsContainer, "scale", Vector2.One, 0.12)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
            _heartbeatTween.TweenInterval(0.6);
        }
        else
        {
            _heartsContainer.Scale = Vector2.One;
        }
    }

    // ══════════════════════════════════════════════
    //  CONSUMABLES & PUNCH-SCALE TWEENS
    // ══════════════════════════════════════════════

    public void UpdateConsumables(int coins, int bombs, int keys)
    {
        if (_coinLabel != null)
        {
            if (_prevCoins != -1 && coins != _prevCoins)
            {
                int startVal = _displayCoins;
                int targetVal = coins;
                _coinTween?.Kill();
                _coinTween = CreateTween();
                _coinTween.TweenMethod(Callable.From<int>((val) =>
                {
                    _displayCoins = val;
                    if (_coinLabel != null) _coinLabel.Text = val.ToString("D2");
                }), startVal, targetVal, 0.35)
                .SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);

                if (coins > _prevCoins) AnimatePickupPop(_coinIcon, _coinLabel);
            }
            else
            {
                _displayCoins = coins;
                _coinLabel.Text = coins.ToString("D2");
            }
            _prevCoins = coins;
        }

        if (_bombLabel != null)
        {
            _bombLabel.Text = bombs.ToString("D2");
            if (_prevBombs != -1 && bombs > _prevBombs) AnimatePickupPop(_bombIcon, _bombLabel);
            _prevBombs = bombs;
        }

        if (_keyLabel != null)
        {
            _keyLabel.Text = keys.ToString("D2");
            if (_prevKeys != -1 && keys > _prevKeys) AnimatePickupPop(_keyIcon, _keyLabel);
            _prevKeys = keys;
        }
    }

    private void AnimatePickupPop(Control icon, Control label)
    {
        if (icon != null)
        {
            var tween = icon.CreateTween();
            tween.TweenProperty(icon, "scale", new Vector2(1.4f, 1.4f), 0.08);
            tween.TweenProperty(icon, "scale", Vector2.One, 0.12)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
        if (label != null)
        {
            var tween = label.CreateTween();
            tween.TweenProperty(label, "scale", new Vector2(1.3f, 1.3f), 0.08);
            tween.TweenProperty(label, "scale", Vector2.One, 0.12)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
    }

    public void UpdateStats(float damage, float fireRate, float speed, float range)
    {
        if (_damageLabel != null) _damageLabel.Text = $"DMG: {damage:F1}";
        if (_tearsLabel != null) _tearsLabel.Text = $"RATE: {(1.0f / fireRate):F1}/s";
        if (_speedLabel != null) _speedLabel.Text = $"SPD: {(speed / 200.0f):F2}";
        if (_rangeLabel != null) _rangeLabel.Text = $"RNG: {range:F0}";
    }

    public void UpdateFloorDisplay(int floor)
    {
        if (_floorLabel == null) return;
        var mode = Systems.DifficultyScaler.CurrentMode;
        var profile = Systems.DifficultyScaler.GetProfile(mode);
        var chapter = Systems.DifficultyScaler.GetFloorChapter(floor);

        _floorLabel.Text = mode == Systems.DifficultyMode.Normal
            ? $"Floor {floor} · {chapter.ShortName}"
            : $"Floor {floor} · {chapter.ShortName} [{profile.ShortName}]";
        if (Systems.GameManager.Instance?.DarkFloor == true) _floorLabel.Text = _floorLabel.Text.Replace(" ·", " ☾ ·");
        _floorLabel.AddThemeColorOverride("font_color", mode == Systems.DifficultyMode.Normal ? chapter.Accent : profile.AccentColor);
    }

    public void UpdateRoomsDisplay(int rooms)
    {
        if (_roomsLabel != null) _roomsLabel.Text = $"{Systems.HeroPaths.Find(Systems.GameManager.Instance?.RunPath)?.Icon}{Systems.BurdenCatalog.Icons(Systems.GameManager.Instance?.RunBurdens)} Rooms: {rooms}".TrimStart();
    }

    public void UpdateMinimap(int[,] grid, HashSet<Vector2I> visited, Vector2I currentPos)
    {
        _minimap?.Refresh(grid, visited, currentPos);
        int floor = Systems.GameManager.Instance?.CurrentFloor ?? 1;
        var cleared = Systems.RoomManager.Instance?.ClearedRooms;
        _tacticalMapOverlay?.UpdateData(grid, visited, currentPos, floor, cleared);
    }

    // ══════════════════════════════════════════════
    //  GOTHIC DUAL-LAYER GHOST BAR BOSS METER
    // ══════════════════════════════════════════════

    public void ShowBossBar(string name, float current, float max)
    {
        if (_bossBarContainer == null) return;
        _bossBarContainer.Visible = true;

        if (_bossNameLabel != null) _bossNameLabel.Text = $"💀  {name.ToUpper()}  💀";
        if (_bossHPLabel != null) _bossHPLabel.Text = $"{Mathf.Max(0, (int)current)} / {(int)max} HP";

        if (_bossProgressBar != null && _bossGhostBar != null)
        {
            _bossProgressBar.MaxValue = max;
            _bossGhostBar.MaxValue = max;

            bool isDamage = _lastBossHealth > 0 && current < _lastBossHealth;
            _bossProgressBar.Value = current;

            // Below 30% the blood runs hotter
            if (_bossFrontFill != null)
            {
                var target = max > 0 && current / max < 0.3f ? BossEnragedColor : BossHealthyColor;
                if (_bossFrontFill.FillColor != target) _bossFrontFill.FillColor = target;
            }

            if (isDamage)
            {
                // Instant red drop, delayed amber ghost bar catchup!
                _ghostBarTween?.Kill();
                _ghostBarTween = CreateTween();
                _ghostBarTween.TweenInterval(0.25);
                _ghostBarTween.TweenProperty(_bossGhostBar, "value", current, 0.35)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);

                // Micro horizontal jitter shake on boss bar, always around its resting position
                // (reading Position.X mid-shake made rapid hits creep the bar sideways)
                if (float.IsNaN(_bossBarBaseX)) _bossBarBaseX = _bossBarContainer.Position.X;
                _bossShakeTween?.Kill();
                _bossShakeTween = _bossBarContainer.CreateTween();
                _bossShakeTween.TweenProperty(_bossBarContainer, "position:x", _bossBarBaseX - 3.0f, 0.04);
                _bossShakeTween.TweenProperty(_bossBarContainer, "position:x", _bossBarBaseX + 3.0f, 0.04);
                _bossShakeTween.TweenProperty(_bossBarContainer, "position:x", _bossBarBaseX, 0.04);
            }
            else
            {
                _bossGhostBar.Value = current;
            }

            _lastBossHealth = current;
        }
    }

    public void HideBossBar()
    {
        if (_bossBarContainer != null) _bossBarContainer.Visible = false;
        _lastBossHealth = -1.0f;
    }

    public override void _Input(InputEvent @event)
    {
        if (GetTree().Paused || (_gameOverScreen != null && _gameOverScreen.Visible)) return;

        if (@event.IsActionPressed("toggle_stats"))
        {
            ToggleStatsDrawer();
            GetViewport().SetInputAsHandled();
        }
    }

    public void ToggleStatsDrawer()
    {
        if (_statsDrawer == null) return;
        _isDrawerOpen = !_isDrawerOpen;

        _drawerTween?.Kill();
        _drawerTween = CreateTween().SetParallel(true);

        float targetX = _isDrawerOpen ? 0.0f : -205.0f;
        _drawerTween.TweenProperty(_statsDrawer, "position:x", targetX, 0.25)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

        if (_drawerTabButton != null)
        {
            _drawerTabButton.Text = _isDrawerOpen ? "◀" : "▶ STATS";
        }

        if (_isDrawerOpen)
        {
            UpdateControlsGuide();
        }
    }

    private void UpdateControlsGuide()
    {
        var sm = Systems.SettingsManager.Instance;
        if (sm == null) return;

        if (_moveGuideLabel != null)
            _moveGuideLabel.Text = $"Move: {sm.GetActionKeyName("move_up")}/{sm.GetActionKeyName("move_left")}/{sm.GetActionKeyName("move_down")}/{sm.GetActionKeyName("move_right")}";

        if (_shootGuideLabel != null)
        {
            var mode = sm.ShootingMode;
            if (mode == Systems.ShootingControlMode.SingleButton)
            {
                _shootGuideLabel.Text = $"Shoot: {sm.GetActionKeyName("shoot_facing")} (Walk Dir)";
            }
            else if (mode == Systems.ShootingControlMode.FourWay)
            {
                _shootGuideLabel.Text = $"Shoot: {sm.GetActionKeyName("shoot_up")}/{sm.GetActionKeyName("shoot_left")}/{sm.GetActionKeyName("shoot_down")}/{sm.GetActionKeyName("shoot_right")}";
            }
            else
            {
                _shootGuideLabel.Text = $"Shoot: {sm.GetActionKeyName("shoot_facing")} (Walk) or Arrows";
            }
        }

        if (_bombGuideLabel != null)
            _bombGuideLabel.Text = $"Item: {sm.GetActionKeyName("use_item")} · Dash: {sm.GetActionKeyName("dash")} · Bomb: {sm.GetActionKeyName("place_bomb")} · Map: [TAB]";
    }

    private void OnSettingsMenuClosed()
    {
        UpdateControlsGuide();
        UpdateActiveItem(_currentActiveItemName, _currentActiveCharges, _currentActiveMaxCharges);
    }

    public bool IsTacticalMapOpen => _tacticalMapOverlay != null && _tacticalMapOverlay.Visible;

    public void ToggleTacticalMap()
    {
        if (_tacticalMapOverlay == null) return;
        if (_tacticalMapOverlay.Visible)
        {
            _tacticalMapOverlay.Close();
        }
        else
        {
            if (HeroFell || _pauseMenu != null && _pauseMenu.Visible) return;
            _tacticalMapOverlay.Open();
        }
    }

    public void CloseTacticalMap()
    {
        _tacticalMapOverlay?.Close();
    }

    public void TogglePauseMenu()
    {
        if (_pauseMenu == null) return;
        if (_pauseMenu.Visible)
        {
            _pauseMenu.Close();
            OnSettingsMenuClosed();
        }
        else if (!HeroFell) _pauseMenu.Open();
    }

    /// <summary>The end page is on its way: what opened now would lie over it, and closing it would wake the room behind it.</summary>
    private static bool HeroFell => Player.PlayerController.Instance is { Stats.CurrentHealth: <= 0 };

    public void ShowGameOver(int floor, int rooms, int enemiesKilled, int itemsCollected)
    {
        int fallbackScore = Systems.DatabaseManager.CalculateRunScore(
            floor, rooms, enemiesKilled, itemsCollected, Systems.DifficultyScaler.CurrentMode, false);
        ShowRunSummary(floor, rooms, enemiesKilled, itemsCollected, false, 0.0,
            new Systems.RunRecordOutcome(fallbackScore, false, false, 0, ""));
    }

    public void ShowRunSummary(
        int floor,
        int rooms,
        int enemiesKilled,
        int itemsCollected,
        bool victory,
        double durationSeconds,
        Systems.RunRecordOutcome outcome)
    {
        GetTree().Paused = true;
        if (victory && Systems.GameManager.Instance?.Ending != Systems.RunEnding.Fell)
        {
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Victory, 0.0f);
        }
        _gameOverScreen?.ShowSummaryScreen(floor, rooms, enemiesKilled, itemsCollected, victory, durationSeconds, outcome);
    }

    public void UpdateRunRecordOutcome(Systems.RunRecordOutcome outcome)
    {
        _gameOverScreen?.UpdateRecordOutcome(outcome);
    }

    // ══════════════════════════════════════════════
    //  CINEMATIC BOSS INTRO & CHAMBER PURGED BANNERS
    // ══════════════════════════════════════════════

    private void SetupBossIntroModal()
    {
        _bossIntroModal = new PanelContainer
        {
            Name = "BossIntroModal",
            Position = new Vector2(0, 240),
            Size = new Vector2(1280, 150),
            Visible = false,
            Modulate = new Color(1, 1, 1, 0),
            ZIndex = 40
        };

        var box = new GothicStyleBox
        {
            BgColor = new Color(0.06f, 0.04f, 0.08f, 0.94f),
            BorderColor = new Color(0.85f, 0.25f, 0.30f, 0.95f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };
        _bossIntroModal.AddThemeStyleboxOverride("panel", box);

        var vbox = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            Size = new Vector2(1280, 150)
        };
        vbox.AddThemeConstantOverride("separation", 8);

        _bossIntroTitle = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _bossIntroTitle.AddThemeFontSizeOverride("font_size", 28);
        _bossIntroTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.35f));
        _bossIntroTitle.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
        _bossIntroTitle.AddThemeConstantOverride("shadow_offset_x", 2);
        _bossIntroTitle.AddThemeConstantOverride("shadow_offset_y", 2);
        UiFonts.ApplyTitle(_bossIntroTitle);
        vbox.AddChild(_bossIntroTitle);

        _bossIntroSubtitle = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _bossIntroSubtitle.AddThemeFontSizeOverride("font_size", 14);
        _bossIntroSubtitle.AddThemeColorOverride("font_color", new Color(0.85f, 0.78f, 0.92f));
        _bossIntroSubtitle.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        _bossIntroSubtitle.AddThemeConstantOverride("shadow_offset_x", 1);
        _bossIntroSubtitle.AddThemeConstantOverride("shadow_offset_y", 1);
        vbox.AddChild(_bossIntroSubtitle);

        _bossIntroModal.AddChild(vbox);
        AddChild(_bossIntroModal);
    }

    /// <summary>A continued run builds its first room before the new HUD: until then there is none, not the old one.</summary>
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public void ShowBossIntro(string name, string title)
    {
        if (_bossIntroModal == null || _bossIntroTitle == null || _bossIntroSubtitle == null) return;

        _bossIntroTitle.Text = $"💀  — {name.ToUpper()} —  💀";
        _bossIntroSubtitle.Text = $"— {title} —";
        _bossIntroModal.Visible = true;

        Systems.CameraShaker.Shake(0.35f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossIntro, 0.0f);

        _bossIntroTween?.Kill();
        _bossIntroTween = CreateTween();
        _bossIntroTween.TweenProperty(_bossIntroModal, "modulate:a", 1.0f, 0.25)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _bossIntroTween.TweenInterval(1.8);
        _bossIntroTween.TweenProperty(_bossIntroModal, "modulate:a", 0.0f, 0.35)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _bossIntroTween.TweenCallback(Callable.From(() =>
        {
            _bossIntroModal.Visible = false;
        }));
    }

    private void SetupRoomClearedBanner()
    {
        _roomClearedBanner = new PanelContainer
        {
            Name = "RoomClearedBanner",
            Position = new Vector2((1280 - 280) / 2.0f, 82),
            Size = new Vector2(280, 36),
            Visible = false,
            Modulate = new Color(1, 1, 1, 0),
            ZIndex = 35
        };

        var box = new GothicStyleBox
        {
            BgColor = new Color(0.08f, 0.12f, 0.10f, 0.90f),
            BorderColor = new Color(0.25f, 0.85f, 0.50f, 0.90f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };
        _roomClearedBanner.AddThemeStyleboxOverride("panel", box);

        _roomClearedLabel = new Label
        {
            Text = "❖  CHAMBER PURGED  ❖",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _roomClearedLabel.AddThemeFontSizeOverride("font_size", 13);
        _roomClearedLabel.AddThemeColorOverride("font_color", new Color(0.40f, 0.95f, 0.60f));
        _roomClearedLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        _roomClearedLabel.AddThemeConstantOverride("shadow_offset_x", 1);
        _roomClearedLabel.AddThemeConstantOverride("shadow_offset_y", 1);
        _roomClearedBanner.AddChild(_roomClearedLabel);

        AddChild(_roomClearedBanner);
    }

    public void ShowRoomClearedBanner()
    {
        if (_roomClearedBanner == null) return;

        _roomClearedBanner.Visible = true;
        _roomClearedTween?.Kill();
        _roomClearedTween = CreateTween();
        _roomClearedTween.TweenProperty(_roomClearedBanner, "modulate:a", 1.0f, 0.20)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _roomClearedTween.TweenInterval(1.3);
        _roomClearedTween.TweenProperty(_roomClearedBanner, "modulate:a", 0.0f, 0.30)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _roomClearedTween.TweenCallback(Callable.From(() =>
        {
            _roomClearedBanner.Visible = false;
        }));
    }

    private void SetupEscalationBanner()
    {
        _escalationBanner = new PanelContainer
        {
            Name = "EscalationBanner",
            Position = new Vector2((1280 - 460) / 2.0f, 16),
            Size = new Vector2(460, 48),
            Visible = false,
            Modulate = new Color(1, 1, 1, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 38
        };

        var box = new GothicStyleBox
        {
            BgColor = new Color(0.08f, 0.05f, 0.11f, 0.94f),
            BorderColor = new Color(0.95f, 0.65f, 0.25f, 0.92f),
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 4
        };
        _escalationBanner.AddThemeStyleboxOverride("panel", box);

        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddThemeConstantOverride("margin_bottom", 6);

        var vbox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        vbox.AddThemeConstantOverride("separation", 2);

        _escalationTitle = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _escalationTitle.AddThemeFontSizeOverride("font_size", 13);
        _escalationTitle.AddThemeColorOverride("font_color", new Color(1.0f, 0.85f, 0.35f));
        UiFonts.ApplyTitle(_escalationTitle, 1.5f);
        vbox.AddChild(_escalationTitle);

        _escalationSubtitle = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _escalationSubtitle.AddThemeFontSizeOverride("font_size", 11);
        _escalationSubtitle.AddThemeColorOverride("font_color", new Color(0.88f, 0.84f, 0.94f));
        vbox.AddChild(_escalationSubtitle);

        margin.AddChild(vbox);
        _escalationBanner.AddChild(margin);
        AddChild(_escalationBanner);
    }

    /// <summary>Long enough to read during a fight: about 16 letters a second, after a moment to look up.</summary>
    public static float BannerSeconds(string title, string subtitle) => Mathf.Clamp(0.6f + (title.Length + (subtitle?.Length ?? 0)) / 16f, 2.6f, 6f);

    public void ShowEscalationBanner(string title, string subtitle, Color accentColor)
    {
        if (_escalationBanner == null || _escalationTitle == null || _escalationSubtitle == null) return;

        _escalationTitle.Text = title;
        _escalationTitle.AddThemeColorOverride("font_color", accentColor);
        _escalationSubtitle.Text = subtitle;

        if (_escalationBanner.GetThemeStylebox("panel") is GothicStyleBox style)
        {
            style.BorderColor = accentColor;
        }

        _escalationBanner.Visible = true;
        _escalationTween?.Kill();
        _escalationTween = CreateTween();
        _escalationTween.TweenProperty(_escalationBanner, "modulate:a", 1.0f, 0.22)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _escalationTween.TweenInterval(BannerSeconds(title, subtitle));
        _escalationTween.TweenProperty(_escalationBanner, "modulate:a", 0.0f, 0.35)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _escalationTween.TweenCallback(Callable.From(() => _escalationBanner.Visible = false));
    }
}
