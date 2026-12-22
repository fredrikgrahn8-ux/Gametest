namespace Gametest.Logic.Things;

/// <summary>
/// The lamp, which draws charge from a carried cell while it is lit. These are the AI's first figures of 20 December
/// 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value</description></listheader>
/// <item><term>Draw</term><description>3600 W</description></item>
/// <item><term>Watt-hours per second lit</term><description>1 Wh (3600 W / 3600 s)</description></item>
/// <item><term>Drawn from</term><description>the first carried cell pack or cassette with at least 1 Wh, in carried order</description></item>
/// </list>
/// </summary>
public static class Lamp
{
    /// <summary>The power the lit lamp draws, in watts.</summary>
    public const int DrawW = 3600;

    /// <summary>The watt-hours the lit lamp draws each second.</summary>
    public const int WhPerSecond = 1;

    /// <summary>
    /// The id of the first carried entry that is a pack or a cassette holding at least 1 Wh, or 0 when none does.
    /// </summary>
    public static int DrawFrom(IReadOnlyList<(int Id, ThingKind Kind, int ChargeWh)> carried)
    {
        ArgumentNullException.ThrowIfNull(carried);
        foreach (var (id, kind, chargeWh) in carried)
        {
            if (kind != ThingKind.Crate && chargeWh >= 1)
            {
                return id;
            }
        }

        return 0;
    }
}
