namespace Gametest.Logic;

/// <summary>Which helmet a player wears.</summary>
public enum HelmetKind
{
    /// <summary>The simple helmet: warns at a lock of 50 %.</summary>
    Simple,

    /// <summary>The sensor helmet: warns at a lock of 30 %, but is locked 1.5 times as fast.</summary>
    Sensor,
}

/// <summary>The helmet rules: when it warns, how fast the lock on it builds, and where the locker is.</summary>
public static class Helmet
{
    // tan(22.5 degrees) = 0.41421356..., as the integer ratio TanNumerator / TanDenominator. It is irrational, so no
    // integer offset sits exactly on a boundary; the comparisons below are strict on one side only for completeness.
    private const long TanNumerator = 41421356;
    private const long TanDenominator = 100000000;

    /// <summary>The lock quality in tenths of a percent at which the helmet warns: 500 for simple, 300 for sensor.</summary>
    public static int WarnsAt(HelmetKind helmet) => helmet switch
    {
        HelmetKind.Simple => 500,
        HelmetKind.Sensor => 300,
        _ => throw new ArgumentOutOfRangeException(nameof(helmet)),
    };

    /// <summary>Whether the helmet warns at this lock quality: at or above <see cref="WarnsAt"/>.</summary>
    public static bool Warns(HelmetKind helmet, int quality) => quality >= WarnsAt(helmet);

    /// <summary>
    /// How many tenths the lock on a wearer moves in one server turn: the base rate for a simple helmet, and the base
    /// rate times 3 / 2 (integer division) for a sensor one.
    /// </summary>
    public static int RatePerTurn(HelmetKind helmet, Movement movement)
    {
        var rate = SensorLock.RatePerTurn(movement);
        return helmet switch
        {
            HelmetKind.Simple => rate,
            HelmetKind.Sensor => rate * 3 / 2,
            _ => throw new ArgumentOutOfRangeException(nameof(helmet)),
        };
    }

    /// <summary>
    /// The compass direction of the locker as seen from the target: the offset is the locker minus the target, +X is
    /// east and -Z is north. Eight sectors of 45 degrees centred on the compass points, so the boundaries lie at
    /// 22.5 degrees plus k times 45; an offset exactly on one cannot occur with whole centimetres (tan 22.5 degrees is
    /// irrational) and would go to the diagonal. The offset (0, 0) has no direction and gives "north".
    /// </summary>
    public static string Compass(int dxCm, int dzCm)
    {
        var ax = Math.Abs((long)dxCm);
        var az = Math.Abs((long)dzCm);
        if (ax == 0 && az == 0)
        {
            return "north";
        }

        var northSouth = dzCm < 0 ? "north" : "south";
        var eastWest = dxCm < 0 ? "west" : "east";

        // Mostly along Z: the sideways part is under tan(22.5) of the along part.
        if (ax * TanDenominator < az * TanNumerator)
        {
            return northSouth;
        }

        // Mostly along X.
        if (az * TanDenominator < ax * TanNumerator)
        {
            return eastWest;
        }

        return northSouth + "-" + eastWest;
    }
}
