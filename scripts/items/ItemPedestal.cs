using Godot;
using System.Linq;

namespace Veilbound.Items;

/// <summary>
/// An item pedestal typically placed in Treasure Rooms or Boss Rooms.
/// Displays an item floating above it that the player can pick up.
/// </summary>
public partial class ItemPedestal : Node2D
{
    public ItemData Item { get; set; }
    public ActiveItemData ActiveItem { get; set; }
    public TrinketData Trinket { get; set; }
    public OmenData Omen { get; set; }
    [Export] public int Price { get; set; } = 0; // 0 = free, > 0 = shop item

    /// <summary>The price without the sale.</summary>
    public int FullPrice { get; set; }
    private TabRing _ring;

    /// <summary>Raised once when the player takes the item (rooms use it to not respawn it).</summary>
    public event System.Action Collected;
    private float _armTimer = 0.25f;   // seconds before touching the pedestal can collect it
    /// <summary>0 or 1 for the item a room was dealt, -1 for one that was dropped here or came with an Omen.</summary>
    public int Slot { get; set; } = -1;
    /// <summary>It is one of two, and the other crumbles when it is taken.</summary>
    public bool HasOther { get; set; }
    public ItemRole Role => ActiveItem?.Role ?? Item?.Role ?? ItemRole.None;
    /// <summary>For an active item the player dropped: its remaining charges (-1 = full).</summary>
    public int DroppedCharges { get; set; } = -1;
    /// <summary>True while the player still stands on a just-dropped item, so it isn't picked straight back up.</summary>
    public bool RequiresPlayerExit { get; set; }

    /// <summary>Id of the item on display (readable from GDScript tests).</summary>
    public string ItemId => ActiveItem?.Id ?? Item?.Id ?? Trinket?.Id ?? Omen?.Id ?? "";

    /// <summary>Rarity of the item on display.</summary>
    public ItemQuality Quality => ActiveItem?.Quality ?? Item?.Quality ?? Trinket?.Quality ?? Omen?.Quality ?? ItemQuality.Common;

    public string ItemName => DisplayName;
    public bool Taken => _collected && !_crumbled;
    /// <summary>How long its card has been shown to the hero.</summary>
    public float SeenSeconds { get; private set; }
    private string DisplayName => ActiveItem?.Name ?? Item?.Name ?? Trinket?.Name ?? Omen?.Name ?? "Item";
    private string DisplayDesc => ActiveItem?.Description ?? Item?.Description ?? Trinket?.Description ?? Omen?.Description ?? "";
    private Color DisplayColor => ActiveItem?.ItemColor ?? Item?.ItemColor ?? Trinket?.ItemColor ?? Omen?.ItemColor ?? Colors.White;
    private string CardKind => Item != null && (Item.Tags & ItemTags.Curse) != 0 ? "DARK BARGAIN"
        : Trinket != null ? "TRINKET" : Omen != null ? "OMEN" : $"{ItemPool.QualityName(Quality)} {(ActiveItem != null ? "ACTIVE ITEM" : "RELIC")}".ToUpper();
    private string KindLabel => Trinket != null ? "TRINKET" : Omen != null ? "OMEN" : ItemPool.QualityName(Quality);

    private Area2D _pickupArea;
    private Sprite2D _itemSprite;
    private Label _nameLabel;
    private Label _priceLabel;
    private ShopTab.Offer? _shownOffer;   // what its colour says
    private PanelContainer _appraisalCard;
    private Label _appraisalLabel;
    private float _floatTimer = 0.0f;
    private float _flashCooldown = 0.0f;
    private bool _refused;   // the hero stands here without the money and has heard so
    private bool _collected = false;   // nothing here any more
    private bool _crumbled;
    private Label _synergyBadge;

    /// <summary>
    /// The synergy this relic would complete right now (the player owns its partner and the
    /// synergy isn't active yet), or null.
    /// </summary>
    public SynergyData GetCompletingSynergy(Player.PlayerController player)
    {
        string id = ItemId;
        if (string.IsNullOrEmpty(id) || player == null) return null;
        foreach (var syn in SynergyData.ForRelic(id))
            if (syn.WouldComplete(id, player.Stats)) return syn;
        return null;
    }

    /// <summary>Chooses the passive relic by name before the pedestal enters the tree (debug/test helper).</summary>
    public bool SetRelic(string relicName)
    {
        var item = ItemData.Find(relicName);
        if (item == null) return false;
        Item = item;
        ActiveItem = null;
        return true;
    }

    /// <summary>Chooses the active item by name before the pedestal enters the tree (debug/test helper).</summary>
    public bool SetActive(string activeName)
    {
        var active = ActiveItemData.Find(activeName);
        if (active == null) return false;
        ActiveItem = active;
        Item = null;
        return true;
    }

    /// <summary>For tests: every item that can stand here, and showing one of them by id.</summary>
    public string[] DebugCatalog() => ItemData.ItemCatalog.Select(i => i.Id)
        .Concat(ActiveItemData.ActiveItemCatalog.Select(i => i.Id)).Concat(TrinketData.Catalog.Select(i => i.Id)).Concat(OmenData.Catalog.Select(i => i.Id)).ToArray();

    public void DebugShow(string id)
    {
        Item = ItemData.FindById(id);
        ActiveItem = ActiveItemData.FindById(id);
        Trinket = TrinketData.Catalog.Find(t => t.Id == id);
        Omen = OmenData.Catalog.Find(o => o.Id == id);
    }

    public Rect2 DebugCardRect() => _appraisalCard.GetGlobalRect();

    /// <summary>Text currently shown on the synergy badge, or "" when hidden (for tests).</summary>
    public string SynergyBadgeText => _synergyBadge != null && _synergyBadge.Visible ? _synergyBadge.Text : "";

    public override void _Ready()
    {
        AddToGroup("pickups"); // e.g. the HUD fades its corners when a pedestal stands under them

        // A pedestal placed without an item draws one from the run's Treasure pool
        if (Item == null && ActiveItem == null && Trinket == null && Omen == null)
        {
            var pool = Systems.GameManager.Instance?.ItemPool ?? new ItemPool();
            pool.Draw(ItemPools.Treasure, Systems.DifficultyScaler.CurrentFloor,
                      Player.PlayerController.Instance?.Stats.Luck ?? 0f, Systems.RunRng.Stream("items"),
                      out var relic, out var active);
            Item = relic; ActiveItem = active;
        }

        _pickupArea = GetNode<Area2D>("PickupArea");
        _itemSprite = GetNode<Sprite2D>("ItemSprite");
        _nameLabel = GetNode<Label>("NameLabel");

        Color itemColor = DisplayColor;
        string itemName = DisplayName;
        string itemDesc = DisplayDesc;

        var icon = ItemIcons.Get(itemName, out float iconScale);
        if (icon != null)
        {
            _itemSprite.Texture = icon;
            _itemSprite.Scale = new Vector2(iconScale, iconScale);
            _itemSprite.TextureFilter = TextureFilterEnum.Nearest;
        }
        else
        {
            _itemSprite.Texture = Systems.PlaceholderSprite.CreateCircleTexture(12, itemColor);
        }
        bool isCurse = Item != null && (Item.Tags & ItemTags.Curse) != 0;
        _nameLabel.Text = $"{itemName}  ·  {(isCurse ? "DARK BARGAIN" : KindLabel)}\n{itemDesc}";
        _nameLabel.Visible = false;

        if (Price > 0)
        {
            _priceLabel = new Label
            {
                Name = "PriceLabel",
                Text = ShopTab.Tag(Price, FullPrice),
                HorizontalAlignment = HorizontalAlignment.Center,
                Position = new Vector2(-30, 16),
                Size = new Vector2(60, 20)
            };
            _priceLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.85f, 0.2f));
            _priceLabel.AddThemeFontSizeOverride("font_size", 13);
            AddChild(_priceLabel);
            AddChild(_ring = new TabRing { Position = new Vector2(0, -4) });
        }
        SetupAppraisalCard();

        _synergyBadge = new Label
        {
            Name = "SynergyBadge",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-90, -82),
            Size = new Vector2(180, 30),
            Visible = false,
            ZIndex = 25
        };
        _synergyBadge.AddThemeFontSizeOverride("font_size", 11);
        _synergyBadge.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
        _synergyBadge.AddThemeConstantOverride("shadow_offset_x", 1);
        _synergyBadge.AddThemeConstantOverride("shadow_offset_y", 1);
        AddChild(_synergyBadge);

        _pickupArea.BodyEntered += OnBodyEntered;
    }

    private void UpdateSynergyBadge(Player.PlayerController player)
    {
        if (_synergyBadge == null) return;

        var syn = GetCompletingSynergy(player);
        if (syn == null)
        {
            _synergyBadge.Visible = false;
            return;
        }

        _synergyBadge.Text = $"✦ SYNERGY ✦\n{syn.Name}";
        _synergyBadge.AddThemeColorOverride(Systems.Names.FontColor, syn.Color);
        _synergyBadge.Modulate = new Color(1, 1, 1, 0.75f + 0.25f * Mathf.Sin(_floatTimer * 1.6f));
        _synergyBadge.Visible = _appraisalCard?.Visible != true;   // the card says it as well
    }

    private void SetupAppraisalCard()
    {
        if (_appraisalCard != null) return;

        _appraisalCard = new PanelContainer
        {
            Name = "AppraisalCard",
            CustomMinimumSize = new Vector2(CardWidth, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            ZIndex = 30
        };

        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.10f, 0.08f, 0.15f, 0.95f),
            BorderColor = new Color(0.85f, 0.70f, 0.25f, 0.90f),
            BorderWidthBottom = 1,
            BorderWidthTop = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 4, ContentMarginBottom = 5
        };
        _appraisalCard.AddThemeStyleboxOverride("panel", style);

        _appraisalLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _appraisalLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.95f, 0.85f));
        _appraisalLabel.AddThemeFontSizeOverride("font_size", 12);
        _appraisalCard.AddChild(_appraisalLabel);

        AddChild(_appraisalCard);
    }

    private const float CardWidth = 230f, FreeCardReach = 170f, ShopCardReach = 52f;

    /// <summary>The text of the shown card, or "" (for tests).</summary>
    public string CardText => _appraisalCard?.Visible == true ? _appraisalLabel.Text : "";

    /// <summary>A free item shows its card when the hero is near, the room is won and no other item is nearer.</summary>
    private bool ShowsFreeCard(Player.PlayerController hero)
    {
        float mine = GlobalPosition.DistanceTo(hero.GlobalPosition);
        if (mine > FreeCardReach || Systems.RoomManager.Instance?.CurrentRoom is { IsCleared: false }) return false;
        foreach (Node n in GetTree().GetNodesInGroup("pickups"))
            if (n is ItemPedestal other && other != this && !other._collected && !other.IsQueuedForDeletion())
            {
                float theirs = other.GlobalPosition.DistanceTo(hero.GlobalPosition);
                if (theirs < mine || theirs == mine && other.GetInstanceId() < GetInstanceId()) return false;
            }
        return true;
    }

    /// <summary>What the hero should know before taking it: name, kind, effect, sets and pairs, what it replaces, a curse's warning.</summary>
    private string CardFor(Player.PlayerController hero)
    {
        string text = $"{DisplayName}\n{CardKind}\n{DisplayDesc}";
        if (Item?.ShareText is { Length: > 0 } share) text += "\n" + share;
        if (HasOther) text += "\nTake one: the other crumbles";
        var s = hero.Stats;
        var owned = SynergyData.OwnedBeside(ItemId, s);
        if (!owned.Contains(ItemId))
            foreach (var syn in SynergyData.ForRelic(ItemId))
            {
                if (s.ActiveSynergies.Contains(syn.Id)) continue;
                if (syn.WouldComplete(ItemId, s))
                    text += syn.IsTransformation ? $"\n✦ Completes {syn.Name}!" : $"\n✦ {syn.Name}: pairs with your {syn.PartnerNameOf(ItemId)}!";
                else if (syn.IsTransformation) text += $"\n{syn.Name} {syn.OwnedCount(owned) + 1} of {syn.Required}";
            }
        string replaced = ActiveItem != null && s.HeldActiveItem != ActiveItem ? s.HeldActiveItem?.Name
            : Trinket != null && s.HeldTrinket != Trinket ? s.HeldTrinket?.Name
            : Omen != null && s.HeldOmen != Omen ? s.HeldOmen?.Name : null;
        if (replaced != null) text += $"\nReplaces your {replaced}";
        if (Item != null && (Item.Tags & ItemTags.Curse) != 0) text += "\n☠ A curse: it takes as well as gives";
        return text;
    }

    private void UpdateAppraisalCard(bool show, ShopTab.Offer offer)
    {
        if (_appraisalCard == null || _appraisalLabel == null) return;

        if (!show)
        {
            _appraisalCard.Visible = false;
            return;
        }

        string text = CardFor(Player.PlayerController.Instance);
        if (Price > 0) text += "\n" + ShopTab.Prompt(offer, Price, FullPrice);
        _appraisalLabel.Text = text;
        _appraisalCard.Visible = true;

        // Above the floating item; below the pedestal where the screen ends
        _appraisalCard.ResetSize();
        Vector2 size = _appraisalCard.Size;
        float x = Mathf.Clamp(GlobalPosition.X - size.X / 2f, 8f, 1272f - size.X) - GlobalPosition.X;
        bool above = GlobalPosition.Y - 58f - size.Y >= 8f;
        _appraisalCard.Position = new Vector2(x, above ? -58f - size.Y : 38f);
    }

    public override void _Process(double delta)
    {
        if (_collected) return;

        // Floating animation for the item
        _floatTimer += (float)delta * 3.0f;
        _itemSprite.Position = new Vector2(0, -28.0f + Mathf.Sin(_floatTimer) * 4.0f);
        QueueRedraw(); // the rarity frame follows the bob

        UpdateSynergyBadge(Player.PlayerController.Instance);
        if (_appraisalCard?.Visible == true) SeenSeconds += (float)delta;

        // Live shop affordability & appraisal proximity check
        if (Price > 0)
        {
            var player = GetTree().GetFirstNodeInGroup(Systems.Names.Player) as Player.PlayerController;
            if (player != null)
            {
                var offer = ShopTab.For(player, Price);
                if (_priceLabel != null && offer != _shownOffer)
                {
                    _shownOffer = offer;
                    _priceLabel.AddThemeColorOverride("font_color", ShopTab.ColorOf(offer));
                }
                if (_itemSprite != null)
                {
                    _itemSprite.Modulate = offer != ShopTab.Offer.No ? Colors.White : new Color(0.68f, 0.68f, 0.74f, 0.85f);
                }

                float dist = GlobalPosition.DistanceTo(player.GlobalPosition);
                UpdateAppraisalCard(dist < ShopCardReach, offer);
            }
        }
        else if (Player.PlayerController.Instance is { } hero && IsInstanceValid(hero))
            UpdateAppraisalCard(ShowsFreeCard(hero), ShopTab.Offer.Pay);
    }

    /// <summary>
    /// Rarity frame behind the floating item: a pixel diamond in bronze (Common), silver (Uncommon)
    /// or violet (Rare), with a soft glow. Rare items get a second, pulsing ring.
    /// </summary>
    /// <summary>True for a free, untaken relic/active pedestal (Rite Candle may reroll it).</summary>
    public bool CanReroll => !_collected && Price == 0 && DroppedCharges < 0 && (Item != null || ActiveItem != null)
                             && (Item == null || (Item.Tags & ItemTags.Curse) == 0);

    /// <summary>Puts a different item on this pedestal (Rite Candle) and refreshes its look.</summary>
    public void ReplaceItem(ItemData relic, ActiveItemData active)
    {
        SeenSeconds = 0f;
        Item = relic; ActiveItem = active;
        var icon = ItemIcons.Get(DisplayName, out float iconScale);
        if (icon != null)
        {
            _itemSprite.Texture = icon;
            _itemSprite.Scale = new Vector2(iconScale, iconScale);
            _itemSprite.TextureFilter = TextureFilterEnum.Nearest;
        }
        else
        {
            _itemSprite.Texture = Systems.PlaceholderSprite.CreateCircleTexture(12, DisplayColor);
            _itemSprite.Scale = Vector2.One;
        }
        _nameLabel.Text = $"{DisplayName}  ·  {KindLabel}\n{DisplayDesc}";
        var puff = new EffectRing { MaxRadius = 26f, RingColor = new Color(1f, 0.92f, 0.7f) };
        AddChild(puff);
        puff.Position = _itemSprite.Position;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_collected || _itemSprite == null || !_itemSprite.Visible) return;
        Vector2 c = _itemSprite.Position;
        bool cursed = Item != null && (Item.Tags & ItemTags.Curse) != 0;
        Color col = cursed ? ItemPool.CurseColor : ItemPool.FrameColor(Quality);
        const float r = 21f;
        var diamond = new[] { c + new Vector2(0, -r), c + new Vector2(r, 0), c + new Vector2(0, r), c + new Vector2(-r, 0), c + new Vector2(0, -r) };
        DrawCircle(c, r * 0.9f, new Color(col.R, col.G, col.B, 0.14f));
        DrawPolyline(diamond, new Color(col.R * 0.45f, col.G * 0.45f, col.B * 0.45f, 0.95f), 4f);
        DrawPolyline(diamond, col, 2f);
        if (Quality == ItemQuality.Rare)
        {
            float pulse = 0.35f + 0.25f * Mathf.Sin(_floatTimer * 1.3f);
            DrawArc(c, r + 5f, 0, Mathf.Tau, 24, new Color(col.R, col.G, col.B, pulse), 1.5f);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_flashCooldown > 0.0f)
        {
            _flashCooldown -= (float)delta;
        }

        if (_collected || _pickupArea == null) return;

        var player = Player.PlayerController.Instance;
        bool heroHere = player != null && _pickupArea.OverlapsBody(player);

        // A new pedestal arms after a moment. Right after a room change the physics step can still see
        // the player where they stood in the previous room, so a pedestal appearing there (the room's
        // centre, e.g. after Omen of the Gate) would be taken without the player choosing it. If the
        // player really is standing on it when it arms, they step off and back on, as with swapped items.
        if (_armTimer > 0f)
        {
            _armTimer -= (float)delta;
            if (_armTimer <= 0f && heroHere) RequiresPlayerExit = true;
            return;
        }

        if (RequiresPlayerExit)
        {
            if (!heroHere) RequiresPlayerExit = false;
            return;
        }
        if (heroHere)
        {
            _ring?.Tick(Price > 0 && ShopTab.For(player, Price) == ShopTab.Offer.Tab, delta);
            TryCollect(player);
        }
        else
        {
            _refused = false;
            _ring?.Tick(false, delta);
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is Player.PlayerController player && !RequiresPlayerExit && _armTimer <= 0f)
        {
            TryCollect(player);
        }
    }

    public bool TryCollect(Player.PlayerController player)
    {
        if (_collected) return false;
        // Only items in the room the player is in: while rooms swap, the old room lingers for a frame,
        // and a player placed at the new room's centre (Omen of the Gate) would grab the old room's item
        var current = Systems.RoomManager.Instance?.CurrentRoom;
        if (IsQueuedForDeletion() || (current != null && !current.IsAncestorOf(this))) return false;

        if (Price > 0)
        {
            var offer = ShopTab.For(player, Price);
            if (offer == ShopTab.Offer.Tab && _ring?.Full != true) return false;
            if (offer == ShopTab.Offer.No)
            {
                if (_priceLabel != null && _flashCooldown <= 0.0f)
                {
                    _flashCooldown = 0.35f;
                    if (!_refused) Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.NotPossible, 0.0f, 0.0f, 0.3);
                    _refused = true;
                    var flashTween = CreateTween();
                    flashTween.TweenProperty(_priceLabel, "modulate", new Color(1, 0.2f, 0.2f), 0.1);
                    flashTween.TweenProperty(_priceLabel, "modulate", Colors.White, 0.15);
                }
                return false;
            }

            _ring?.Tick(false, 0);
            ShopTab.Pay(player, Price);
            if (_priceLabel != null)
            {
                _priceLabel.Visible = false;
            }
            if (_appraisalCard != null)
            {
                _appraisalCard.Visible = false;
            }
            SpawnPurchaseParticles(GlobalPosition);
            Rooms.VeilBrokerNPC.NotifyItemPurchased();
            Systems.GameEvents.RaiseShopPurchase(ItemId, Price);
        }

        _collected = true;
        Systems.GameEvents.RaiseItemTaken(DisplayName, Price, SeenSeconds);
        if (_appraisalCard != null) _appraisalCard.Visible = false;
        QueueRedraw();
        if (_synergyBadge != null) _synergyBadge.Visible = false;

        if (ActiveItem != null)
        {
            // Equip active item; the one the player held stays here on a pedestal (swap)
            var previous = player.Stats.HeldActiveItem;
            int previousCharges = player.Stats.ActiveItemCharges;
            player.SetActiveItem(ActiveItem, DroppedCharges);
            if (previous != null && previous != ActiveItem)
                Systems.RoomManager.Instance?.RegisterDroppedActive(previous.Id, previousCharges, Position);
            string useKey = Systems.SettingsManager.Instance?.GetActionKeyName("use_item") ?? "SPACE";
            string activeSubtitle = $"{ActiveItem.Description}\n[{useKey} to Activate · {ActiveItem.MaxCharges} Charges]";
            UI.HUD.Instance?.ShowItemBanner(ActiveItem.Name, activeSubtitle, ActiveItem.ItemColor, ItemIcons.Get(ActiveItem.Name));
        }
        else if (Trinket != null)
        {
            // One trinket slot: the held one stays here
            var previous = player.Stats.HeldTrinket;
            player.SetTrinket(Trinket);
            if (previous != null && previous != Trinket)
                Systems.RoomManager.Instance?.RegisterDropped("trinket", previous.Id, 0, Position);
            UI.HUD.Instance?.ShowItemBanner(Trinket.Name, $"{Trinket.Description}\n[Trinket]", Trinket.ItemColor, ItemIcons.Get(Trinket.Name));
        }
        else if (Omen != null)
        {
            var previous = player.Stats.HeldOmen;
            player.SetOmen(Omen);
            if (previous != null && previous != Omen)
                Systems.RoomManager.Instance?.RegisterDropped("omen", previous.Id, 0, Position);
            string key = Systems.SettingsManager.Instance?.GetActionKeyName("use_omen") ?? "Q";
            UI.HUD.Instance?.ShowItemBanner(Omen.Name, $"{Omen.Description}\n[{key} to use · once]", Omen.ItemColor, ItemIcons.Get(Omen.Name));
        }
        else if (Item != null)
        {
            string statSummary = Item.GetStatSummary();
            string bannerDesc = !string.IsNullOrEmpty(statSummary) ? $"{Item.Description}\n{statSummary}" : Item.Description;
            UI.HUD.Instance?.ShowItemBanner(Item.Name, bannerDesc, Item.ItemColor, ItemIcons.Get(Item.Name));

            // Stats, relic tray, collection and synergies
            Item.ApplyTo(player);
        }

            if (DroppedCharges < 0 && Trinket == null && Omen == null) player.Stats.ItemsCollected++; // swaps and consumables aren't new items
            Collected?.Invoke();
            player.NotifyStatsChanged();
            Systems.AudioManager.Instance?.PlayFanfare(Quality);

        // Show floating label
        _nameLabel.Visible = true;
        _nameLabel.Position = new Vector2(-75, -70);

        // Item pickup animation (float up and fade out)
        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(_itemSprite, "position:y", _itemSprite.Position.Y - 30.0f, 0.8);
        tween.TweenProperty(_itemSprite, "modulate:a", 0.0f, 0.8);
        tween.TweenProperty(_nameLabel, "position:y", _nameLabel.Position.Y - 20.0f, 1.2);
        tween.TweenProperty(_nameLabel, "modulate:a", 0.0f, 1.2);
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            _itemSprite.Visible = false;
            _nameLabel.Visible = false;
        }));

        return true;
    }

    /// <summary>The hero took the other one: this item falls to dust, and its empty pedestal stays.</summary>
    public void Crumble()
    {
        if (_collected) return;
        _collected = _crumbled = true;
        if (_appraisalCard != null) _appraisalCard.Visible = false;
        if (_synergyBadge != null) _synergyBadge.Visible = false;
        QueueRedraw();
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.PotBreak, 0.05f, -5f);
        var dust = new CpuParticles2D
        {
            Position = _itemSprite.Position, Emitting = true, OneShot = true, Explosiveness = 0.85f, Amount = 14, Lifetime = 0.6,
            Direction = Vector2.Down, Spread = 60f, Gravity = new Vector2(0, 160), InitialVelocityMin = 8f, InitialVelocityMax = 34f,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 9f, ScaleAmountMin = 1.5f, ScaleAmountMax = 3f,
            Color = new Color(0.62f, 0.58f, 0.60f)
        };
        AddChild(dust);
        var fade = CreateTween().SetParallel();
        fade.TweenProperty(_itemSprite, "modulate", new Color(0.4f, 0.4f, 0.4f, 0f), 0.35);
        fade.TweenProperty(_itemSprite, "position:y", _itemSprite.Position.Y + 10f, 0.35);
        fade.Chain().TweenCallback(Callable.From(() => { _itemSprite.Visible = false; dust.QueueFree(); })).SetDelay(0.4);
    }

    private void SpawnPurchaseParticles(Vector2 pos)
    {
        var particles = new CpuParticles2D
        {
            GlobalPosition = pos,
            Emitting = true,
            OneShot = true,
            Explosiveness = 0.95f,
            Amount = 16,
            Lifetime = 0.45,
            Direction = new Vector2(0, -1),
            Spread = 180.0f,
            Gravity = new Vector2(0, 75),
            InitialVelocityMin = 50.0f,
            InitialVelocityMax = 95.0f,
            ScaleAmountMin = 2.0f,
            ScaleAmountMax = 3.5f,
            Color = new Color(1.0f, 0.88f, 0.35f)
        };
        GetTree().CurrentScene?.AddChild(particles);
        particles.GetTree()?.CreateTimer(0.6).Connect("timeout", Callable.From(particles.QueueFree));
    }
}
