using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// The red edge of the highland place. Each stretch of it is one mass of rock that is cracked again and again, upright, along its beds and in slabs from its face, by
/// chance's own measure: so its pieces are of all sizes and fit each other, and a crack goes on from one bed to the next. Some have slid out a little and some
/// have fallen, and lie below: from the size of a hut near the foot to that of a fist far out in the grass. At its ends it goes down into the ground.
/// </summary>
internal sealed class HighlandCliff(HighlandGround ground, HighlandMesh drawn, HighlandRockCells cells, int seed)
{
    // A stretch's own ways: along the edge, up, and out of it.
    private static readonly Vec Along = new(1, 0, 0);
    private static readonly Vec Up = new(0, 1, 0);
    private static readonly Vec Out = new(0, 0, 1);

    // How deep under the foot the rock goes, how far into the hill, and how far its face leans back for each metre up.
    private const double Under = 1.3;
    private const double Deep = 6.2;
    private const double Leans = 0.2;

    // What is so far behind the face is seen by nobody.
    private const double HiddenMetres = 1.9;

    private int number;

    /// <summary>What has fallen, for the ground to be dark under it.</summary>
    public List<HighlandRock> Fallen { get; } = [];

    /// <summary>Builds it and lays out what has fallen from it, where that may lie.</summary>
    public void Build(Func<double, double, double, bool> isFree)
    {
        var along = -HighlandGround.EdgeHalfLength - 3;
        for (var stretch = 0; along < HighlandGround.EdgeHalfLength; stretch++)
        {
            var length = 7 + (7.5 * Chance());
            BuildStretch(along + (length / 2), length);
            along += length;
        }

        SinkEnds();
        LayFallen(isFree);
    }

    private double Chance() => HighlandStone.Chance(number++, seed + 9001);

    private static double HighAt(double along) => HighlandGround.EdgeHigh * HighlandGround.EdgeShare(along);

    private void BuildStretch(double middle, double length)
    {
        var half = (length / 2) + 0.6;
        // A stretch's own way along is against the edge's, so that out of it is out of the edge.
        var (left, right) = (HighAt(middle + half), HighAt(middle - half));
        var high = Math.Max(left, right);
        if (high < 0.5)
        {
            return;
        }

        var foot = ground.OnEdge(middle, 0);
        var ((ax, az), (bx, bz)) = (ground.OnEdge(middle - (length / 2), 0), ground.OnEdge(middle + (length / 2), 0));
        var turn = (float)Math.Atan2(bz - az, -(bx - ax));
        var before = ground.OnEdge(middle, -0.8);
        var at = new Vector3((float)foot.X, drawn.Drawn(before.X, before.Z).Height, (float)foot.Z);
        var share = high / HighlandGround.EdgeHigh;
        // One buttress stands well out and the next is a bay; and above a ledge at some bed or other the rock begins again, farther in.
        var stands = ((Chance() < 0.4 ? 1.5 : -0.35) + (1.1 * (Chance() - 0.5))) * share;
        var ledge = 0.34 + (0.4 * Chance());
        var back = (0.35 + (1.5 * Chance())) * share;
        BuildMass(half, left * ledge, right * ledge, stands, share, turn, at, false);
        BuildMass(half, left, right, stands - back, share, turn, at, true);
    }

    /// <summary>One mass between the ground and this height at its two ends, cracked until chance lets its pieces be.</summary>
    private void BuildMass(double half, double left, double right, double stands, double share, float turn, Vector3 at, bool isUpper)
    {
        var high = Math.Max(left, right);
        var mass = HighlandFracture.Box(new Vec(-half, -Under, -Deep), new Vec(half, high + 1.6, 3.6));
        // Its face leans back, and looks a little to one side; its top follows the edge as that runs out.
        var face = (Out + (Up * (Leans + (0.12 * (Chance() - 0.5)))) + (Along * (0.62 * (Chance() - 0.5)))).Unit();
        var top = (Up + (Along * ((left - right) / (2 * half))) + (Out * (0.1 * (Chance() - 0.5)))).Unit();
        mass = mass.Behind(face, 0.35 + stands) ?? mass;
        mass = mass.Behind(top, ((left + right) / 2) + (isUpper ? 0.3 : 0)) ?? mass;
        var bedding = (Up + (Along * (0.14 * (Chance() - 0.3))) + (Out * (0.08 * (Chance() - 0.5)))).Unit();
        var pieces = new Stack<HighlandFracture>([mass]);
        while (pieces.Count > 0)
        {
            var piece = pieces.Pop();
            if (Crack(piece, bedding) is { } two)
            {
                pieces.Push(two.One);
                pieces.Push(two.Other);
            }
            else
            {
                Settle(piece, face, 0.35 + stands, high, share, turn, at);
            }
        }
    }

    /// <summary>Two pieces of one, or null when it holds: the larger, the surer it is to be cracked, but now and then a very large one is whole.</summary>
    private (HighlandFracture One, HighlandFracture Other)? Crack(HighlandFracture piece, Vec bedding)
    {
        var ((a, b), (c, d), (e, f)) = (piece.Along(Along), piece.Along(Up), piece.Along(Out));
        var (wide, high, deep) = (b - a, d - c, f - e);
        var size = wide * high * deep;
        var holds = size > 90 ? 0 : size > 25 ? 0.1 : size > 7 ? 0.24 : size > 1.6 ? 0.42 : size > 0.35 ? 0.72 : 1;
        if (Chance() < holds)
        {
            return null;
        }

        // Upright through all its beds, along a bed, off its face, or askew where it has only been crushed.
        var (upright, bed, slab) = (Math.Pow(wide, 1.7), 1.25 * Math.Pow(high, 1.7), 0.6 * Math.Pow(deep, 1.7));
        var pick = Chance() * (upright + bed + slab) * 1.12;
        double Off(double most) => most * (Chance() - 0.5);
        var way = pick < upright ? (Along + (Up * Off(0.36)) + (Out * Off(0.7))).Unit()
            : pick < upright + bed ? (bedding + (Along * Off(0.1)) + (Out * Off(0.12))).Unit()
            : pick < upright + bed + slab ? (Out + (Up * (0.12 + Off(0.3))) + (Along * Off(0.5))).Unit()
            : (Along + (Up * (0.7 + Off(0.5))) + (Out * Off(0.8))).Unit();
        var (from, to) = piece.Along(way);
        var at = from + ((to - from) * (0.22 + (0.56 * Chance())));
        return piece.Behind(way, at) is { } one && piece.Behind(way * -1, -at) is { } other ? (one, other) : null;
    }

    /// <summary>Lets a piece slide, fall or lose its corners, and puts it where it stands.</summary>
    private void Settle(HighlandFracture piece, Vec face, double front, double high, double share, float turn, Vector3 at)
    {
        var ((left, right), (low, top), (back, near)) = (piece.Along(Along), piece.Along(Up), piece.Along(Out));
        var size = Math.Pow((right - left) * (top - low) * (near - back), 1 / 3.0);
        var toFace = front - piece.Along(face).To;
        var isTop = top > high - 0.7;
        if (toFace > HiddenMetres && !isTop)
        {
            return;
        }

        // The upper edge is broken, and here and there a hollow is left where something has come out of the face.
        var fallen = isTop && toFace < 1.6 ? (size < 1.9 ? 0.5 : 0.16) : toFace < 0.5 ? (size < 0.8 ? 0.4 : size < 1.7 ? 0.2 : 0.05) : 0;
        if (Chance() < fallen)
        {
            return;
        }

        var slid = toFace < 1.2 ? (Chance() - 0.45) * Math.Min(1.2, 0.2 + (0.36 * size)) * Math.Min(1, 0.3 + share) : 0;
        // Years of rain and frost have taken the outermost corners, more of some than of others.
        for (var i = 0; i < 3 && size > 0.35 && toFace < 1.4; i++)
        {
            var way = (Out * (0.5 + Chance())) + (Up * (1.3 * (Chance() - 0.3))) + (Along * (2 * (Chance() - 0.5)));
            var unit = way.Unit();
            var (from, to) = piece.Along(unit);
            piece = piece.Behind(unit, to - Math.Min(0.09 + (0.3 * Math.Pow(Chance(), 2)), 0.14 * (to - from))) ?? piece;
        }

        var middle = piece.Middle;
        var bed = HighlandStone.Chance((int)Math.Floor((middle.Y + (0.05 * at.X)) / 0.85) + 100, seed + 77);
        // Granite comes up from under it at the foot, and in single veins.
        var red = middle.Y < (0.35 * share) + (1.3 * (HighlandStone.Chance((int)Math.Floor(at.X / 9), seed + 78) - 0.75)) ? 0.12 : 0.75 + (0.25 * Chance());
        var open = 0.55 + (0.45 * Math.Clamp((middle.Y / HighlandGround.EdgeHigh) + 0.15 + (0.3 * slid) - (0.35 * Math.Max(toFace, 0)), 0, 1));
        // A little out of true, each its own way.
        var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * Quaternion.CreateFromYawPitchRoll(
            (float)(0.05 * (Chance() - 0.5)), (float)(0.04 * (Chance() - 0.5)), (float)(0.03 * (Chance() - 0.5)));
        var there = at + Vector3.Transform((middle + (Out * slid)).ToVector3(), Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn));
        cells.Put(piece.Moved(middle * -1).ToMesh(), Vector3.One, turned, there, (0.6 * bed) + (0.4 * Chance()), red, open, true);
    }

    /// <summary>Beyond both ends the same rock comes up here and there, lower and lower, until only grass is left.</summary>
    private void SinkEnds()
    {
        foreach (var end in new[] { -1, 1 })
        {
            var along = (end * (HighlandGround.EdgeHalfLength * 0.9)) - 4;
            for (var i = 0; i < 6; i++)
            {
                along += end * (1.6 + (2.6 * Chance()));
                var size = (2.3 - (0.3 * i)) * (0.6 + (0.6 * Chance()));
                var (x, z) = ground.OnEdge(along, 1.6 - (4 * Chance()));
                PutBroken(x, z, new Vector3((float)size, (float)(0.62 * size), (float)(0.8 * size)), 0.52, 0.22);
            }
        }
    }

    /// <summary>What has come down: most of it close under the face and where that is most broken, and the farther out, the less and the smaller.</summary>
    private void LayFallen(Func<double, double, double, bool> isFree)
    {
        for (var i = 0; i < 1300; i++)
        {
            var along = (2 * HighlandGround.EdgeHalfLength * Chance()) - HighlandGround.EdgeHalfLength - 4;
            var share = HighlandGround.EdgeShare(along);
            // In fans, some large and some small.
            var fan = HighlandStone.Chance((int)Math.Floor(along / 6.5) + 50, seed + 79);
            if (share < 0.08 || Chance() > 0.25 + (0.75 * fan))
            {
                Skip(6);
                continue;
            }

            var size = Math.Min(0.1 * Math.Pow(1 - (0.985 * Chance()), -0.8), 2.1) * (0.4 + (0.6 * share));
            var line = 0.2 - (size * 0.4) + (Math.Log(1 - (0.98 * Chance())) * (1.15 + (2.6 * fan)));
            var (x, z) = ground.OnEdge(along, line);
            if (!isFree(x, z, size))
            {
                Skip(4);
                continue;
            }

            PutBroken(x, z, new Vector3((float)size, (float)(size * (0.6 + (0.3 * Chance()))), (float)(size * (0.7 + (0.3 * Chance())))), 0.54, 0.8);
        }
    }

    private void Skip(int count) => number += count;

    private void PutBroken(double x, double z, Vector3 size, double sunk, double lean)
    {
        var turned = Quaternion.CreateFromYawPitchRoll(2 * MathF.PI * (float)Chance(), (float)(lean * (Chance() - 0.5)), (float)(lean * (Chance() - 0.5)));
        var height = drawn.Drawn(x, z).Height + (size.Y * 0.75f * (float)(1 - (2 * sunk)));
        cells.Put(HighlandStone.Broken(number), size, turned, new Vector3((float)x, height, (float)z), Chance(), Chance() < 0.12 ? 0.1 : 0.8, 0.95, size.X > 0.3f);
        if (size.X > 0.12f)
        {
            Fallen.Add(new HighlandRock(x, z, 0.8 * size.X, 1.4 * size.Y * (1 - sunk), true));
        }
    }
}
