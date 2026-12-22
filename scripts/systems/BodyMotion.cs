using Godot;

namespace Veilbound.Systems;

/// <summary>
/// The small moves of a figure's picture: recoil, the jump of a victim, hover, lean and squash. It is the only one that sets the
/// picture's own transform, so two moves never fight over one value. The body that collides never moves with it.
/// Without pack art only the offsets are shown: the drawn sprite's scale and tilt belong to its own animations.
/// </summary>
public sealed class BodyMotion
{
    private static int _made;

    private readonly ActorVisual _visual;
    private readonly Sprite2D _sprite;
    private readonly Vector2 _restScale;
    private readonly float _rhythm;
    private Vector2 _recoil, _jump, _squash = Vector2.One;
    private float _hover, _lean, _clock;
    private Tween _recoilTween, _squashTween;

    public BodyMotion(Sprite2D sprite, ActorVisual visual)
    {
        _sprite = sprite;
        _visual = visual;
        _restScale = visual?.Scale ?? Vector2.One;
        _rhythm = _made++ * 2.4f % Mathf.Tau;   // each its own, without a random draw
    }

    private Node Owner => _visual != null ? _visual : _sprite;

    /// <summary>Jumps at once and comes back.</summary>
    public void Recoil(Vector2 offset, float time = 0.1f)
    {
        _recoilTween?.Kill();
        _recoilTween = Owner.CreateTween();
        SetRecoil(offset);
        _recoilTween.TweenMethod(Callable.From<Vector2>(SetRecoil), offset, Vector2.Zero, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Takes a shape at once and springs back to rest.</summary>
    public void Spring(Vector2 from, float time)
    {
        SetSquash(from);
        SquashTo(Vector2.One, time);
    }

    /// <summary>Goes to a shape and keeps it.</summary>
    public void SquashTo(Vector2 shape, float time)
    {
        _squashTween?.Kill();
        _squashTween = Owner.CreateTween();
        _squashTween.TweenMethod(Callable.From<Vector2>(SetSquash), _squash, shape, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>The offset of a victim's hold, on top of everything else.</summary>
    public void Jump(Vector2 offset) { _jump = offset; Apply(); }
    public Vector2 Jumped => _jump;

    /// <summary>Every physics step: lean towards an angle, and hover up to a height.</summary>
    public void Move(float delta, float lean, float hover)
    {
        _lean = Mathf.Lerp(_lean, lean, Mathf.Min(1f, delta * 10f));
        if (hover > 0f) _clock += delta;
        _hover = hover * Mathf.Sin(_clock * 5f + _rhythm);
        Apply();
    }

    /// <summary>Back to rest at once: a body that dies falls from where it stood.</summary>
    public void Rest()
    {
        _recoilTween?.Kill();
        _squashTween?.Kill();
        _recoil = _jump = Vector2.Zero;
        _squash = Vector2.One;
        _hover = _lean = 0f;
        Apply();
    }

    private void SetRecoil(Vector2 v) { _recoil = v; Apply(); }
    private void SetSquash(Vector2 v) { _squash = v; Apply(); }

    private void Apply()
    {
        Vector2 offset = _recoil + _jump + new Vector2(0f, _hover);
        if (_visual == null)
        {
            if (_sprite != null) _sprite.Offset = offset;
            return;
        }
        _visual.Position = offset;
        _visual.Rotation = _lean;
        _visual.Scale = _restScale * _squash;
    }
}
