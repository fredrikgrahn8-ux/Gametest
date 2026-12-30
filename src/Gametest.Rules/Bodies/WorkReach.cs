namespace Gametest.Rules.Bodies;

/// <summary>What the hands are to have for a deed, and what they do with it.</summary>
/// <param name="Takes">What they take: the weapon, or a tool instead of it.</param>
/// <param name="Bare">Whether they are laid on the thing itself, with nothing in them.</param>
/// <param name="PutsWeaponAway">Whether the weapon is let go of.</param>
/// <param name="Works">Whether both hold the tool up to the work.</param>
public readonly record struct HandsFor(InHand Takes, bool Bare, bool PutsWeaponAway, bool Works);

/// <summary>
/// How a body gets at what it works on. The rules let one work from farther off than an arm is long; the body is drawn where the rules have it all the same, so what is out of the arm's reach is reached with something long, or the
/// tool is held and nothing is touched.
/// </summary>
public static class WorkReach
{
    /// <summary>So far from the body the hands and the torch reach, in metres on the ground; and so near a wall is worked at the nearest.</summary>
    public const double ArmMetres = 1;
    public const double NearestMetres = 0.36;

    // The torch is held like this at the arm's reach, in radians up from level.
    private const double TorchUp = 0.6;

    // Whoever comes at a corner works on the one side of it, so far in.
    private const double FromCorner = 0.42;

    /// <summary>What the hands do for what somebody is seen doing.</summary>
    /// <param name="seen">What he does.</param>
    /// <param name="wallMetres">How far off the work is.</param>
    public static HandsFor Hands(in PersonSeen seen, double wallMetres)
    {
        var isFar = wallMetres > ArmMetres;
        return seen.Deed switch
        {
            Deed.Cuts => new HandsFor(InHand.Torch, false, true, true),
            Deed.Unlocks => new HandsFor(InHand.Tool, false, true, true),
            Deed.Kneels or Deed.Lifts => isFar ? new HandsFor(InHand.Tool, false, true, true) : new HandsFor(InHand.Weapon, true, true, false),
            Deed.Lies => new HandsFor(InHand.Weapon, false, true, false),
            _ when seen.HandsBusy => new HandsFor(InHand.Weapon, false, true, false),
            _ when seen.Aims || seen.Ready => default,
            _ => new HandsFor(seen.Hand, false, seen.Hand != InHand.Weapon, false),
        };
    }

    /// <summary>The place on a square thing's wall that one who stands here works at; both from its middle, in metres.</summary>
    /// <param name="x">Where one stands.</param>
    /// <param name="z">Where one stands, the other way.</param>
    /// <param name="half">Half the thing's width.</param>
    public static (double X, double Z) Place(double x, double z, double half)
    {
        var (outX, outZ) = (Math.Abs(x) - half, Math.Abs(z) - half);
        var isAtX = outX >= outZ;
        var inner = half - FromCorner;
        // At a corner, and only there, it is a step in from it.
        double Along(double at, double out_) => out_ > -FromCorner ? Math.CopySign(inner, at) : at;
        return isAtX ? (Math.CopySign(half, x), Along(z, outZ)) : (Along(x, outX), Math.CopySign(half, z));
    }

    /// <summary>How far it is to a square thing's wall from here and this way, in metres; null when it is passed by.</summary>
    /// <param name="from">From where, from the thing's middle.</param>
    /// <param name="way">Which way, one metre long.</param>
    /// <param name="half">Half the thing's width.</param>
    public static double? Ahead((double X, double Z) from, (double X, double Z) way, double half)
    {
        var (enters, leaves) = (double.NegativeInfinity, double.PositiveInfinity);
        foreach (var (at, goes) in new[] { (from.X, way.X), (from.Z, way.Z) })
        {
            if (Math.Abs(goes) < 1e-9)
            {
                if (Math.Abs(at) > half)
                {
                    return null;
                }

                continue;
            }

            var (one, other) = ((-half - at) / goes, (half - at) / goes);
            (enters, leaves) = (Math.Max(enters, Math.Min(one, other)), Math.Min(leaves, Math.Max(one, other)));
        }

        return enters <= leaves && leaves >= 0 ? Math.Max(enters, 0) : null;
    }

    /// <summary>
    /// How the torch is held to burn at a place before one: where its grip's origin is from the place, how far it points up, and how long the tube is that goes on from its nozzle. Within the arm's reach there is no tube; beyond it
    /// the hands stay where they are at the arm's reach, and the tube goes the rest of the way, as a thermal lance does.
    /// </summary>
    /// <param name="wallMetres">How far off the place is.</param>
    /// <param name="nozzle">Where the torch burns, ahead of its origin and above it.</param>
    /// <param name="gap">How far from the wall it is held.</param>
    /// <returns>The origin, back from the place and down from it, and the rest; metres and radians.</returns>
    public static (double Back, double Down, double Up, double Tube) Torch(double wallMetres, (double Ahead, double Above) nozzle, double gap)
    {
        var (sin, cos) = Math.SinCos(TorchUp);
        var (back, down) = ((nozzle.Ahead * cos) - (nozzle.Above * sin) + gap, (nozzle.Ahead * sin) + (nozzle.Above * cos));
        if (wallMetres <= ArmMetres)
        {
            return (back, down, TorchUp, 0);
        }

        back += wallMetres - ArmMetres;
        var toWall = back - gap;
        var ahead = Math.Sqrt((toWall * toWall) + (down * down) - (nozzle.Above * nozzle.Above));
        return (back, down, Math.Atan2(down, toWall) - Math.Atan2(nozzle.Above, ahead), ahead - nozzle.Ahead);
    }
}
