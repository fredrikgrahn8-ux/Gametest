using System.Numerics;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Gui;

/// <summary>What the pointer can be on in the world.</summary>
public enum PointedKind
{
    /// <summary>Nothing that has a name.</summary>
    Nothing,

    /// <summary>Another player.</summary>
    Player,

    /// <summary>A thing on the ground, a backpack too.</summary>
    Thing,

    /// <summary>The silo.</summary>
    Silo,

    /// <summary>One of the outpost's places (<see cref="OutpostPlace"/>).</summary>
    Place,

    /// <summary>A buoy.</summary>
    Buoy,
}

/// <summary>What the pointer is on.</summary>
/// <param name="Kind">What sort.</param>
/// <param name="Id">Which one: the player's, the thing's or the buoy's id, or the <see cref="OutpostPlace"/>.</param>
public readonly record struct Pointed(PointedKind Kind, int Id = 0);

/// <summary>A box round what can be pointed at. Something that is not one box can have several with the same <paramref name="What"/>.</summary>
/// <param name="What">What it is.</param>
/// <param name="Foot">The middle of its lowest side, in metres where all else is asked: x east, y up, z south.</param>
/// <param name="WideMetres">How wide it is, along x before it is turned.</param>
/// <param name="HighMetres">How high.</param>
/// <param name="DeepMetres">How deep, along z.</param>
/// <param name="TurnDegrees">How far it is turned, clockwise seen from above, as a heading is.</param>
public sealed record PointedBox(Pointed What, Vector3 Foot, float WideMetres, float HighMetres, float DeepMetres, float TurnDegrees = 0)
{
    /// <summary>Its middle.</summary>
    public Vector3 Middle => Foot + (HighMetres / 2 * Vector3.UnitY);

    /// <summary>Whether it is solid itself, so that a line to it ends at it. What it is dressed in stands out a little from its box.</summary>
    public bool IsSolid => What.Kind is PointedKind.Silo or PointedKind.Place;
}

/// <summary>
/// What the pointer is on: the nearest box on the line from the camera through it, and where the line meets none the nearest that is so small and so close to it that the pointer has help to it
/// (<see cref="LeastPixels"/>). It is asked about nothing else: when that one is behind a hill or a wall, or where the
/// character does not see it, the pointer is on nothing, and what stands farther off is not said either. So it never tells more than is seen.
/// </summary>
public static class Pointing
{
    /// <summary>It is asked at most as often as this, in milliseconds: as often as the screen is looked at.</summary>
    public const long EveryMs = 50;

    /// <summary>Nothing farther off than this is pointed at, in metres from the camera.</summary>
    public const float FarthestMetres = 100;

    /// <summary>What looks smaller is as wide as this to the pointer, in pixels: a cell on the ground far off is a dot, and no hand stops on a dot.</summary>
    public const float LeastPixels = 14;

    // The walls are asked a piece of the way at a time, for they are kept by squares of the ground, and a long line aslant goes by many.
    private const float PieceMetres = 8;

    // So far before it is met a line to something that is not solid ends, and before something solid, whose dress stands out from it.
    private const float ShortMetres = 0.02f;
    private const float ShortOfSolidMetres = 0.4f;

    // So high up on something its upper part is, a head over a wall, and its lower: legs under the silo's casing.
    private const float UpperPart = 0.9f;
    private const float LowerPart = 0.15f;

    /// <summary>What the pointer is on.</summary>
    /// <param name="from">The camera.</param>
    /// <param name="way">The way from it through the pointer; of any length.</param>
    /// <param name="pixelMetresAtOne">How much of the world one pixel is there, a metre along the way.</param>
    /// <param name="boxes">All that can be pointed at and is drawn.</param>
    /// <param name="groundAt">The height of the ground, by x and z; not a number where there is none.</param>
    /// <param name="free">How much of the way between two places is free of walls, from 0 to 1.</param>
    /// <param name="characterSees">Whether the own character sees it from where it stands: the camera looks round corners and over walls.</param>
    /// <returns>It, or nothing.</returns>
    public static Pointed At(
        Vector3 from,
        Vector3 way,
        float pixelMetresAtOne,
        IReadOnlyList<PointedBox> boxes,
        Func<float, float, float> groundAt,
        Func<Vector3, Vector3, float> free,
        Func<PointedBox, bool> characterSees)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        ArgumentNullException.ThrowIfNull(groundAt);
        ArgumentNullException.ThrowIfNull(free);
        ArgumentNullException.ThrowIfNull(characterSees);
        way = Vector3.Normalize(way);
        (PointedBox Box, float Metres, Vector3 Aim, bool ByHelp)? nearest = null;
        foreach (var box in boxes)
        {
            if (Meets(from, way, pixelMetresAtOne, box) is { } met && (nearest is not { } before || (met.ByHelp, met.Metres).CompareTo((before.ByHelp, before.Metres)) < 0))
            {
                nearest = (box, met.Metres, met.Aim, met.ByHelp);
            }
        }

        return nearest is { } on && on.Metres <= FarthestMetres && IsClear(from, on.Aim, on.Box.IsSolid, groundAt, free) && characterSees(on.Box) ? on.Box.What : default;
    }

    /// <summary>Whether the ground and the walls leave the line between two places clear.</summary>
    /// <param name="from">From where one looks.</param>
    /// <param name="to">The place on what one looks at.</param>
    /// <param name="isSolid">Whether that is solid itself (<see cref="PointedBox.IsSolid"/>).</param>
    /// <param name="groundAt">The height of the ground, by x and z.</param>
    /// <param name="free">How much of the way between two places is free of walls, from 0 to 1.</param>
    public static bool IsClear(Vector3 from, Vector3 to, bool isSolid, Func<float, float, float> groundAt, Func<Vector3, Vector3, float> free)
    {
        ArgumentNullException.ThrowIfNull(groundAt);
        ArgumentNullException.ThrowIfNull(free);
        var metres = (to - from).Length();
        var way = (to - from) / Math.Max(metres, float.Epsilon);
        for (var along = 1; along < metres; along++)
        {
            if (from + (along * way) is var at && groundAt(at.X, at.Z) > at.Y)
            {
                return false;
            }
        }

        var end = metres - (isSolid ? ShortOfSolidMetres : ShortMetres);
        for (var along = 0f; along < end; along += PieceMetres)
        {
            if (free(from + (along * way), from + (Math.Min(end, along + PieceMetres) * way)) < 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The place that the character's own line goes to, in centimetres: the foot of what it is, or for one of the outpost's places where one stands who uses it. What is drawn of a place
    /// stands in a house's wall, which would be in the way of it.
    /// </summary>
    /// <param name="what">What it is.</param>
    /// <param name="foot">Where the foot of it is.</param>
    public static (int XCm, int ZCm) SeenAt(Pointed what, (int XCm, int ZCm) foot)
    {
        if (what.Kind != PointedKind.Place)
        {
            return foot;
        }

        var spot = Outpost.Of((OutpostPlace)what.Id);
        return (spot.XCm, spot.ZCm);
    }

    /// <summary>
    /// Whether the character sees a place by the lines that the server judges its sight by: neither the coarse ground nor anything solid is in the way. Nothing is seen outside the small world, where the server has no ground.
    /// </summary>
    /// <param name="solids">All that is solid in the world.</param>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="own">Where the character stands, in centimetres.</param>
    /// <param name="other">The other place.</param>
    public static bool IsInSight(SolidWorld solids, Ground? ground, (int XCm, int ZCm) own, (int XCm, int ZCm) other)
    {
        ArgumentNullException.ThrowIfNull(solids);
        return (ground is null || (IsKnown(own) && IsKnown(other) && Sightline.Clear(ground, own.XCm, own.ZCm, other.XCm, other.ZCm)))
            && !solids.Between(ground, own.XCm, own.ZCm, other.XCm, other.ZCm);
    }

    /// <summary>
    /// Whether another player is in sight in a world with a fight, by the one rule that the server judges by there (<see cref="SolidWorld.Hides"/>): past a corner that one of the two
    /// stands at, and hidden from both or from neither.
    /// </summary>
    /// <param name="solids">All that is solid in the world, as the server has it.</param>
    /// <param name="ground">The ground, or null for level ground. It is known within the small world, and is not asked about when either stands outside.</param>
    /// <param name="own">Where the character stands, in centimetres.</param>
    /// <param name="other">Where the other does.</param>
    /// <param name="reach">How close one stands to have cover, by the fight's figures.</param>
    public static bool IsInSight(SolidWorld solids, Ground? ground, (int XCm, int ZCm) own, (int XCm, int ZCm) other, CoverReach reach)
    {
        ArgumentNullException.ThrowIfNull(solids);
        return !solids.Hides(IsKnown(own) && IsKnown(other) ? ground : null, own.XCm, own.ZCm, other.XCm, other.ZCm, reach);
    }

    /// <summary>
    /// Whether the own character sees what the pointer is on, and which question that is. In a world with a fight a player is judged by the server's one rule alone: at a corner it shows
    /// somebody whom the walls as they are drawn hide from the eyes. All else, and a player in every other world, is judged as elsewhere. That the camera sees him is asked of all (<see cref="At"/>).
    /// </summary>
    /// <param name="what">What it is.</param>
    /// <param name="reach">How close one stands to have cover, by the fight's figures; null in a world without a fight.</param>
    /// <param name="byTheRule">Whether the server's rule there leaves it in sight.</param>
    /// <param name="asElsewhere">Whether it is seen by the server's lines and past what is drawn.</param>
    public static bool CharacterSees(Pointed what, CoverReach? reach, Func<CoverReach, bool> byTheRule, Func<bool> asElsewhere)
    {
        ArgumentNullException.ThrowIfNull(byTheRule);
        ArgumentNullException.ThrowIfNull(asElsewhere);
        return what.Kind == PointedKind.Player && reach is { } close ? byTheRule(close) : asElsewhere();
    }

    /// <summary>Whether something is seen from a character's eyes, past the ground and the walls as they are drawn: the upper part, the middle or the lower part of a box round it.</summary>
    /// <param name="eyes">Where the eyes are.</param>
    /// <param name="what">What it is.</param>
    /// <param name="boxes">All that can be pointed at.</param>
    /// <param name="groundAt">The height of the ground, by x and z.</param>
    /// <param name="free">How much of the way between two places is free of walls, from 0 to 1.</param>
    public static bool IsSeenFrom(Vector3 eyes, Pointed what, IReadOnlyList<PointedBox> boxes, Func<float, float, float> groundAt, Func<Vector3, Vector3, float> free) =>
        boxes.Where(b => b.What == what).Any(box => new[] { UpperPart, 0.5f, LowerPart }.Any(share => box.Foot + (share * box.HighMetres * Vector3.UnitY) is var to
            && (Meets(eyes, Vector3.Normalize(to - eyes), 0, box) is not { } met || IsClear(eyes, met.Aim, box.IsSolid, groundAt, free))));

    // Whether the ground is known there: within the small world.
    private static bool IsKnown((int XCm, int ZCm) at) => Math.Max(Math.Abs(at.XCm), Math.Abs(at.ZCm)) <= CoarseMap.HalfSizeCm;

    // How far along the way the box is met, and where: on its side, or for one that looks smaller than the pointer's reach, by that help, in the middle of what is so small.
    // A box that the camera is inside is not looked at.
    private static (float Metres, Vector3 Aim, bool ByHelp)? Meets(Vector3 from, Vector3 way, float pixelMetresAtOne, PointedBox box)
    {
        var (sin, cos) = MathF.SinCos(box.TurnDegrees * MathF.PI / 180);
        Vector3[] sides = [new(cos, 0, sin), Vector3.UnitY, new(-sin, 0, cos)];
        float[] halves = [box.WideMetres / 2, box.HighMetres / 2, box.DeepMetres / 2];
        var to = box.Middle - from;
        var (enters, leaves) = (float.NegativeInfinity, float.PositiveInfinity);
        for (var i = 0; i < sides.Length; i++)
        {
            // Along a side that the way does not go along at all both are without end, on the same hand or on either; 0/0 is not a number, and changes nothing here.
            var (speed, middle) = (Vector3.Dot(way, sides[i]), Vector3.Dot(to, sides[i]));
            var (one, other) = ((middle - halves[i]) / speed, (middle + halves[i]) / speed);
            enters = float.MaxNumber(enters, float.MinNumber(one, other));
            leaves = float.MinNumber(leaves, float.MaxNumber(one, other));
        }

        if (enters <= leaves && leaves >= 0)
        {
            return enters < 0 ? null : (enters, from + (enters * way), false);
        }

        var metres = Vector3.Dot(to, way);
        var right = Vector3.Cross(way, Vector3.UnitY) is var level && level.LengthSquared() > 1e-6f ? Vector3.Normalize(level) : Vector3.UnitX;
        var up = Vector3.Cross(right, way);
        float Half(Vector3 along) => sides.Zip(halves, (side, half) => half * Math.Abs(Vector3.Dot(side, along))).Sum();
        var (wide, high, reach) = (Half(right), Half(up), LeastPixels / 2 * pixelMetresAtOne * metres);
        if (metres <= 0 || (wide >= reach && high >= reach))
        {
            return null;
        }

        var (across, over) = (-Vector3.Dot(to, right), -Vector3.Dot(to, up));
        return Math.Abs(across) <= Math.Max(wide, reach) && Math.Abs(over) <= Math.Max(high, reach)
            ? (metres, box.Middle + ((wide < reach ? 0 : across) * right) + ((high < reach ? 0 : over) * up), true)
            : null;
    }
}
