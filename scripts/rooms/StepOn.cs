namespace Veilbound.Rooms;

/// <summary>
/// Decides when a trapdoor or portal takes the hero: armed after a moment, and never a hero who was already standing there
/// when it appeared. That hero steps off once and on again. Ask it once per physics tick.
/// </summary>
public sealed class StepOn
{
    private const double ArmTime = 0.65;
    private const int BlindTicks = 3;   // an area sees a hero who was moved in the same frame a little late
    private double _age;
    private int _ticks;
    private bool _mustLeave = true;

    public bool Takes(bool heroOn, double delta)
    {
        _age += delta;
        if (++_ticks <= BlindTicks) return false;
        if (!heroOn) _mustLeave = false;
        return heroOn && !_mustLeave && _age >= ArmTime;
    }
}
