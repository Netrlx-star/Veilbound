using Godot;

namespace Veilbound.Items;

public enum ConsumableType
{
    Heart,
    Coin,
    Bomb,
    Key
}

/// <summary>
/// Universal pickup entity for dropped consumables (Heart, Coin, Bomb, Key).
/// Features bouncy spawn animation, floating idle bob, and collision collection.
/// Can be configured as a shop item with a coin price tag.
/// </summary>
public partial class ConsumablePickup : Area2D
{
    [Export] public ConsumableType Type { get; set; } = ConsumableType.Coin;
    [Export] public int Value { get; set; } = 1;
    [Export] public int Price { get; set; } = 0; // 0 = free pickup, > 0 = shop purchase

    /// <summary>The price without the sale.</summary>
    public int FullPrice { get; set; }
    /// <summary>Raised once when it is bought in the shop.</summary>
    public event System.Action Bought;
    private TabRing _ring;

    private Sprite2D _sprite;
    private CollisionShape2D _colShape;
    private Label _priceLabel;
    private PanelContainer _appraisalCard;
    private Label _appraisalLabel;
    private float _bobTimer = 0.0f;
    private float _flashCooldown = 0.0f;
    private bool _refused;   // the hero stands here without the money and has heard so
    private Vector2 _basePosition;

    /// <summary>Moves the pickup (and the point it bobs around) — used by pickup magnets.</summary>
    public void Nudge(Vector2 offset)
    {
        _basePosition += offset;
        GlobalPosition += offset;
    }
    private const float FlightSeconds = 0.12f;
    private Tween _pop;
    private Vector2 _restScale;
    private bool _initialized = false;
    private bool _collected = false;

    public override void _Ready()
    {
        AddToGroup("pickups"); // e.g. the HUD fades its corners when a pickup lies under them
        CollisionLayer = 32; // items / pickups layer (bit 6)
        CollisionMask = 2;   // player layer (bit 2)
        Monitoring = true;
        Monitorable = true;

        _sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (_sprite == null)
        {
            _sprite = new Sprite2D { Name = "Sprite2D" };
            AddChild(_sprite);
        }

        _colShape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
        if (_colShape == null)
        {
            _colShape = new CollisionShape2D
            {
                Name = "CollisionShape2D",
                Shape = new CircleShape2D { Radius = 18.0f }
            };
            AddChild(_colShape);
        }

        AssignTexture();
        UpdatePriceLabel();

        BodyEntered += OnBodyEntered;

        if (!_initialized)
        {
            _basePosition = GlobalPosition;
            _initialized = true;
        }
    }

    private void AssignTexture()
    {
        Systems.AssetGenerator.InitializeAssets();

        if (_sprite == null) return;

        switch (Type)
        {
            case ConsumableType.Heart:
                _sprite.Texture = Systems.PlaceholderSprite.CreateHeartTexture(2);
                _sprite.Scale = new Vector2(1.5f, 1.5f);
                break;
            case ConsumableType.Coin:
                _sprite.Texture = Systems.PlaceholderSprite.CreateCoinTexture();
                _sprite.Scale = new Vector2(1.6f, 1.6f);
                break;
            case ConsumableType.Bomb:
                _sprite.Texture = Systems.PlaceholderSprite.CreateBombTexture();
                _sprite.Scale = new Vector2(1.6f, 1.6f);
                break;
            case ConsumableType.Key:
                _sprite.Texture = Systems.PlaceholderSprite.CreateKeyTexture();
                _sprite.Scale = new Vector2(1.5f, 1.5f);
                break;
        }
    }

    private void UpdatePriceLabel()
    {
        if (Price > 0)
        {
            if (_priceLabel == null)
            {
                _priceLabel = new Label
                {
                    Name = "PriceLabel",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Position = new Vector2(-30, 16),
                    Size = new Vector2(60, 20)
                };
                _priceLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.85f, 0.2f));
                _priceLabel.AddThemeFontSizeOverride("font_size", 13);
                AddChild(_priceLabel);
            }
            _priceLabel.Text = ShopTab.Tag(Price, FullPrice);
            _priceLabel.Visible = true;
        }
        else if (_priceLabel != null)
        {
            _priceLabel.Visible = false;
        }
    }

    public void Initialize(Vector2 worldPos, ConsumableType type, int price = 0, int value = 1)
    {
        Type = type;
        Price = price;
        Value = value;
        GlobalPosition = worldPos;
        _basePosition = worldPos;
        _initialized = true;

        AssignTexture();
        UpdatePriceLabel();
        SetupAppraisalCard();

        // Never collapse Area2D physics scale to zero - keep Area2D scale at 1.0 always
        Scale = Vector2.One;

        if (price > 0)
        {
            // Shop item: clean stationary placement with gentle fade-in
            Modulate = new Color(1, 1, 1, 0);
            var tween = CreateTween();
            tween.TweenProperty(this, "modulate:a", 1.0f, 0.22);
        }
        else
        {
            // Free drop: visual pop on sprite + slight position scatter
            if (_sprite != null)
            {
                _restScale = _sprite.Scale;
                _sprite.Scale = Vector2.Zero;
                var tween = _pop = CreateTween().SetParallel(true);
                tween.TweenProperty(_sprite, "scale", _restScale, 0.28)
                    .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

                Vector2 bounceOffset = new Vector2((float)GD.RandRange(-16, 16), (float)GD.RandRange(-12, 12));
                Vector2 bounceTarget = worldPos + bounceOffset;
                _basePosition = bounceTarget;
                tween.TweenProperty(this, "global_position", bounceTarget, 0.28)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            }
        }
    }

    private void SetupAppraisalCard()
    {
        if (Price <= 0 || _appraisalCard != null) return;
        AddChild(_ring = new TabRing());

        _appraisalCard = new PanelContainer
        {
            Position = new Vector2(-75, -55),
            Size = new Vector2(150, 42),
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
            CornerRadiusBottomRight = 4
        };
        _appraisalCard.AddThemeStyleboxOverride("panel", style);

        _appraisalLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _appraisalLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.95f, 0.85f));
        _appraisalLabel.AddThemeFontSizeOverride("font_size", 10);
        _appraisalCard.AddChild(_appraisalLabel);

        AddChild(_appraisalCard);
    }

    private void UpdateAppraisalCard(bool show, ShopTab.Offer offer)
    {
        if (_appraisalCard == null || _appraisalLabel == null) return;

        if (!show)
        {
            _appraisalCard.Visible = false;
            return;
        }

        string title = Type switch
        {
            ConsumableType.Heart => "Vitality Heart",
            ConsumableType.Bomb => "Alchemical Bomb",
            ConsumableType.Key => "Skeleton Key",
            _ => "Curiosity"
        };

        string desc = Type switch
        {
            ConsumableType.Heart => "Restores 1 Heart",
            ConsumableType.Bomb => "Destroys Obstacles",
            ConsumableType.Key => "Unlocks Doors",
            _ => "Useful Item"
        };

        string prompt = ShopTab.Prompt(offer, Price, FullPrice);
        _appraisalLabel.Text = $"{title}\n{desc} · {prompt}";
        _appraisalCard.Visible = true;
    }

    public override void _Process(double delta)
    {
        if (_collected) return;

        if (!_initialized)
        {
            _basePosition = GlobalPosition;
            _initialized = true;
        }

        _bobTimer += (float)delta * 4.5f;
        // Float only the visual sprite, keeping Area2D collision position rock steady
        if (_sprite != null)
        {
            _sprite.Position = new Vector2(0, Mathf.Sin(_bobTimer) * 3.0f);
        }

        // Live shop affordability & appraisal proximity check
        if (Price > 0)
        {
            var player = GetTree().GetFirstNodeInGroup("player") as Player.PlayerController;
            if (player != null)
            {
                var offer = ShopTab.For(player, Price);
                if (_priceLabel != null)
                {
                    _priceLabel.AddThemeColorOverride("font_color", ShopTab.ColorOf(offer));
                }
                if (_sprite != null)
                {
                    _sprite.Modulate = offer != ShopTab.Offer.No ? Colors.White : new Color(0.70f, 0.70f, 0.78f, 0.88f);
                }

                float dist = GlobalPosition.DistanceTo(player.GlobalPosition);
                UpdateAppraisalCard(dist < 46.0f, offer);
            }
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_flashCooldown > 0.0f)
        {
            _flashCooldown -= (float)delta;
        }

        if (_collected) return;

        // Continuous overlap check ensures instant collection upon contact
        var bodies = GetOverlappingBodies();
        bool heroHere = false;
        foreach (var body in bodies)
        {
            if (body is Player.PlayerController player)
            {
                heroHere = true;
                _ring?.Tick(ShopTab.For(player, Price) == ShopTab.Offer.Tab, delta);
                if (TryCollect(player))
                {
                    break;
                }
            }
        }
        if (!heroHere)
        {
            _refused = false;
            _ring?.Tick(false, delta);
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is Player.PlayerController player)
        {
            TryCollect(player);
        }
    }

    public bool TryCollect(Player.PlayerController player)
    {
        if (_collected) return false;

        // If it's a shop item, verify player can afford it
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
                    flashTween.TweenProperty(_priceLabel, "modulate", new Color(1.0f, 0.2f, 0.2f), 0.1);
                    flashTween.TweenProperty(_priceLabel, "modulate", Colors.White, 0.15);
                }
                return false;
            }

            _ring?.Tick(false, 0);
            ShopTab.Pay(player, Price);
        }

        // Verify if pickup can be collected
        bool collectedSuccessfully = false;

        switch (Type)
        {
            case ConsumableType.Heart:
                if (player.CanUseHeart() || Price > 0)
                {
                    player.UseHeart(Value * 2); // 1 Heart value = 2 half-hearts (or a Ward for the Vow-Keeper)
                    collectedSuccessfully = true;
                }
                break;

            case ConsumableType.Coin:
                player.AddCoins(Value);
                collectedSuccessfully = true;
                break;

            case ConsumableType.Bomb:
                player.AddBombs(Value);
                collectedSuccessfully = true;
                break;

            case ConsumableType.Key:
                player.AddKeys(Value);
                collectedSuccessfully = true;
                break;
        }

        if (collectedSuccessfully)
        {
            _collected = true;
            Systems.GameEvents.RaisePickupCollected(Type, Value);
            if (Price > 0) Bought?.Invoke();
            if (Price > 0) Systems.GameEvents.RaiseShopPurchase(Type.ToString().ToLowerInvariant(), Price);

            if (Type == ConsumableType.Coin)
                Systems.AudioManager.Instance?.PlayCoin();
            else
                Systems.AudioManager.Instance?.PlaySfx(Type switch
                {
                    ConsumableType.Heart => Systems.SfxType.HeartPickup,
                    ConsumableType.Bomb => Systems.SfxType.BombPickup,
                    _ => Systems.SfxType.KeyPickup
                });

            if (_priceLabel != null)
            {
                _priceLabel.Visible = false;
            }
            if (_appraisalCard != null)
            {
                _appraisalCard.Visible = false;
            }

            if (Price > 0)
            {
                SpawnPurchaseParticles(GlobalPosition);
                Rooms.VeilBrokerNPC.NotifyItemPurchased();
            }

            // The icon flies to the hero. Only the picture: it is collected already
            var tween = CreateTween();
            if (_sprite != null)
            {
                _pop?.Kill();   // taken while it still pops up: it flies at its full size
                Vector2 from = _sprite.GlobalPosition, size = _pop != null ? _restScale : _sprite.Scale;
                tween.TweenMethod(Callable.From<float>(t =>
                {
                    if (IsInstanceValid(player)) _sprite.GlobalPosition = from.Lerp(player.GlobalPosition, t * t);
                    _sprite.Scale = size * (1f - 0.45f * t * t);
                }), 0f, 1f, FlightSeconds);
            }
            tween.TweenCallback(Callable.From(QueueFree));
            return true;
        }

        return false;
    }

    private void SpawnPurchaseParticles(Vector2 pos)
    {
        var particles = new CpuParticles2D
        {
            GlobalPosition = pos,
            Emitting = true,
            OneShot = true,
            Explosiveness = 0.95f,
            Amount = 14,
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
