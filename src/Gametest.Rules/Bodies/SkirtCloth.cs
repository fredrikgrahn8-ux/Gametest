using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>A strip of a skirt as it hangs: where it is held, where its two halves meet, and its hem.</summary>
public readonly record struct SkirtStrip(Vector3 Held, Vector3 Middle, Vector3 Hem);

/// <summary>A leg: its hip, its knee and its ankle.</summary>
public readonly record struct SkirtLeg(Vector3 Hip, Vector3 Knee, Vector3 Ankle);

/// <summary>What a skirt meets at one moment, all in the wearer's own space, with y upward and z ahead.</summary>
/// <param name="Left">The one leg.</param>
/// <param name="Right">The other.</param>
/// <param name="Hang">How it is turned from where it hangs at rest: with the hips, but upright on who stands.</param>
/// <param name="Air">The air it meets, in metres a second.</param>
/// <param name="Floor">How high the ground is.</param>
/// <param name="Slant">How far the legs are turned from the hips, in radians: as on who walks sideways, whose hips do not go all the way with them.</param>
/// <param name="Stands">How much one stands still, from 0 on who walks or kneels to 1: no leg swings back then, though the one may be behind the other.</param>
public readonly record struct SkirtMoment(SkirtLeg Left, SkirtLeg Right, Quaternion Hang, Vector3 Air, float Floor, float Slant = 0, float Stands = 0);

/// <summary>
/// The skirt of a coat: strips round the body from the left of the front on round to the right of it, each of two stiff halves. A half goes whichever way it is pushed and not only straight out: so the cloth over a thigh that is lifted
/// goes ahead with it and lies on it, and the other front hangs where it hung. What is beside it is drawn along as far as cloth does not stretch, but not over the opening in front, nor over the slit behind.
/// It swings back as heavy cloth does. The legs have the last word in every step, so that they do not come through it, whatever the frames do.
/// </summary>
public sealed class SkirtCloth
{
    // It is reckoned so many times a second, however long the frames are; and each time the cloth's own ways and the legs' are weighed against each other so often.
    private const float StepsASecond = 120;
    private const int MostSteps = 4;
    private const int Rounds = 2;

    // Who has just come to be seen has it at rest: in the first of these steps his legs come to where they are, and in the rest it swings until it is still.
    private const int Comes = 20;
    private const int Settles = 60;
    private const float SettleStep = 1f / 60;

    // How stiffly it seeks where it hangs, and how soon its swing dies; and how much of the speed that a leg gives it, it keeps: it is heavy, and is not thrown.
    private const float Pull = 70;
    private const float Damping = 13;
    private const float Thrown = 0.10f;
    private const float Fastest = 4;

    // How much the lower half goes on in the upper one's way, and does not hang from it: waxed cloth breaks softly.
    private const float Stiff = 0.45f;

    // So much longer than at rest what is between two strips becomes at the most, and so much of what is over is taken back each time.
    private const float Stretch = 1.10f;
    private const float Draws = 0.5f;

    // The two fronts are shut to somewhat over the middle: so far from each other they come there.
    private const float Latched = 0.02f;

    // Legs that go slantwise to the hips would throw the front out before them like a wing, and the slit open so that there is light through it. So wholly slantwise they are when they are turned so far from the hips:
    // they then take the cloth no farther ahead than they push it, and the slit is drawn together to where it is at rest. It gives way so much more when they are not turned at all, and is then free: it opens for a leg that swings back.
    // On who stands it is drawn together too, for his feet are apart and one of them is behind, and it would gape up to the seat.
    private const float Slants = 0.25f;
    private const float SlitFree = 1;

    // It does not fall in toward the legs farther than this, in radians, the upper and the lower half; nor does it go farther to the side than so much of its length, or than so much beside its own thigh.
    private const float InUpper = 0.10f;
    private const float InLower = 0.16f;
    private const float Aside = 0.32f;

    // No half goes higher over where it hangs from than so much of its length. Where its own thigh goes out toward it, it lies along the thigh or so much higher, and does not stand up from it like a tent;
    // where the thigh goes another way, what is before it does not draw it up either. The one is so when the thigh goes that far out its way, and the other when it goes none of it.
    private const float OnThigh = 0.12f;
    private const float OffThigh = -0.45f;
    private const float Toward = 0.4f;

    // A leg swings ahead and back, and takes the cloth before it and behind it that way, rather than to slip out beside it: so much, when it has swung so far out.
    private const float Along = 1.4f;
    private const float Swung = 0.35f;

    // A thigh that goes out to the side, as on who kneels, comes up under the cloth between two strips: what hung behind it stays behind it, and what hung inside it stays there. So much, when it has gone so far to the side.
    private const float Parts = 2f;
    private const float Splayed = 0.5f;

    // What is over a thigh that is lifted is on the upper side of it, and neither slips off it nor hangs down through it: so when it goes that much of the thigh's own way, from none of it to wholly, and when the thigh is so far up toward level.
    // It is lifted there the more softly the nearer it is to the thigh's edge or its end.
    private const float Over = 0.7f;
    private const float Wholly = 0.92f;
    private const float Level = 0.6f;
    private const float Fades = 2f;

    // Over one that is lifted straight ahead it does not slip out to the side of it either, but is pushed up more than aside: so much.
    private const float Raised = 4f;

    // And what is on the other leg's side goes aside for it: the skirt opens behind and in front, and lets it through.
    private const float Opens = 1.2f;

    // Its folds go in from where the strips are, which is felt when it is moved from where it hangs at rest: so far, and wholly when it is so far away from rest.
    private const float Folds = 0.018f;
    private const float FoldsTo = 0.07f;

    // Where along its upper half a strip is felt beside its ends.
    private const float High = 0.6f;

    private readonly int count;
    private readonly Half[] uppers;
    private readonly Half[] lowers;
    private readonly float[] outward;
    private readonly float[] beat;
    private readonly float[] highest;
    private readonly Vector3[] parted;
    // How much each strip is over its own thigh.
    private readonly float[] upon;
    // How far to the side its own thigh goes, of its length, where that goes out toward it.
    private readonly float[] reach;
    private readonly Vector3[] held;
    private readonly Vector3[] heldBefore;
    private readonly Vector3[] middle;
    private readonly Vector3[] hem;
    private readonly Limb[] limbs = new Limb[4];
    private SkirtLeg leftWas;
    private SkirtLeg rightWas;
    private Vector3 ahead;
    private Vector3 left;
    private Vector3 up;
    private float slant;
    private float shut;

    /// <summary>A skirt of these strips, in their order round the body, about a body whose middle is there.</summary>
    public SkirtCloth(IReadOnlyList<SkirtStrip> strips, Vector3 body)
    {
        ArgumentNullException.ThrowIfNull(strips);
        ArgumentOutOfRangeException.ThrowIfLessThan(strips.Count, 4);
        count = strips.Count;
        (uppers, lowers, outward, beat, highest) = (new Half[count], new Half[count], new float[count], new float[count], new float[count]);
        parted = new Vector3[count];
        upon = new float[count];
        reach = new float[count];
        (held, heldBefore, middle, hem) = (new Vector3[count], new Vector3[count], new Vector3[count], new Vector3[count]);
        for (var i = 0; i < count; i++)
        {
            var (at, next, half) = (strips[i], strips[(i + 1) % count], count / 2);
            // The cloth's own width, from the strip on the one side to the strip on the other: within its own front.
            var (before, after) = (strips[i % half == 0 ? i : i - 1], strips[i % half == half - 1 ? i : i + 1]);
            var o = Vector3.Normalize((at.Held - body) with { Y = 0 });
            uppers[i] = new Half(at.Held, at.Middle, o, InUpper, after.Middle - before.Middle, Vector3.Distance(at.Middle, next.Middle));
            lowers[i] = new Half(at.Middle, at.Hem, o, InLower, after.Hem - before.Hem, Vector3.Distance(at.Hem, next.Hem));
            outward[i] = Math.Clamp(o.Z * 1.6f, -1, 1);
            beat[i] = (at.Held.X * 9) + (at.Held.Z * 13);
        }
    }

    /// <summary>How many strips it has.</summary>
    public int Count => count;

    /// <summary>Where a strip is now.</summary>
    public SkirtStrip At(int strip) => new(held[strip], middle[strip], hem[strip]);

    /// <summary>How the two halves of a strip are turned from where they are at rest: each the way that it goes, and as wide a way as the cloth from the strip before it to the one after it.</summary>
    public (Quaternion Upper, Quaternion Lower) Turns(int strip)
    {
        var half = count / 2;
        var (before, after) = (strip % half == 0 ? strip : strip - 1, strip % half == half - 1 ? strip : strip + 1);
        return (Turn(uppers[strip], middle[strip] - held[strip], middle[after] - middle[before]), Turn(lowers[strip], hem[strip] - middle[strip], hem[after] - hem[before]));

        static Quaternion Turn(in Half half, Vector3 way, Vector3 wide)
        {
            way = Way(way, half.Rest);
            wide -= way * Vector3.Dot(wide, way);
            return Quaternion.Normalize(Between(half.Rest, half.Wide, way, wide.LengthSquared() > 1e-6f ? Vector3.Normalize(wide) : half.Wide));
        }
    }

    /// <summary>One frame more, or, for one who has just come to be seen, as it hangs when it has come to rest.</summary>
    /// <param name="from">Where each strip is held now.</param>
    /// <param name="now">What it meets.</param>
    /// <param name="seconds">How long the frame was.</param>
    /// <param name="isNew">Whether nothing of before counts.</param>
    public void Move(ReadOnlySpan<Vector3> from, in SkirtMoment now, float seconds, bool isNew)
    {
        (ahead, left, up) = (Vector3.Transform(Vector3.UnitZ, now.Hang), Vector3.Transform(Vector3.UnitX, now.Hang), Vector3.Transform(Vector3.UnitY, now.Hang));
        slant = Smooth(Math.Abs(now.Slant) / Slants);
        shut = Math.Max(slant, Smooth(now.Stands));
        for (var i = 0; i < count; i++)
        {
            uppers[i].Hang(now.Hang);
            lowers[i].Hang(now.Hang);
        }

        if (isNew)
        {
            from.CopyTo(held);
            for (var i = 0; i < count; i++)
            {
                middle[i] = held[i] + (uppers[i].Long * uppers[i].Down);
                hem[i] = middle[i] + (lowers[i].Long * lowers[i].Down);
            }

            // The legs come to where they are from straight under the hips, so that the cloth is outside them and not where they have gone past it.
            var (one, other) = (Under(now.Left), Under(now.Right));
            for (var k = 1; k <= Settles; k++)
            {
                var t = Math.Min((float)k / Comes, 1);
                Feel(Amid(one, now.Left, t), Amid(other, now.Right, t));
                Step(now, SettleStep);
                if (t < 1)
                {
                    Still();
                }
            }

            Still();
        }
        else if (seconds > 0)
        {
            var steps = Math.Clamp((int)MathF.Round(seconds * StepsASecond), 1, MostSteps);
            held.CopyTo(heldBefore, 0);
            for (var k = 1; k <= steps; k++)
            {
                var t = (float)k / steps;
                for (var i = 0; i < count; i++)
                {
                    held[i] = Vector3.Lerp(heldBefore[i], from[i], t);
                }

                Feel(Amid(leftWas, now.Left, t), Amid(rightWas, now.Right, t));
                Step(now, seconds / steps);
            }
        }

        (leftWas, rightWas) = (now.Left, now.Right);

        static SkirtLeg Amid(in SkirtLeg a, in SkirtLeg b, float t) => new(Vector3.Lerp(a.Hip, b.Hip, t), Vector3.Lerp(a.Knee, b.Knee, t), Vector3.Lerp(a.Ankle, b.Ankle, t));

        SkirtLeg Under(in SkirtLeg leg)
        {
            var knee = leg.Hip - (up * Vector3.Distance(leg.Hip, leg.Knee));
            return new SkirtLeg(leg.Hip, knee, knee - (up * Vector3.Distance(leg.Knee, leg.Ankle)));
        }

        void Still()
        {
            for (var i = 0; i < count; i++)
            {
                (uppers[i].Rate, lowers[i].Rate) = (Vector3.Zero, Vector3.Zero);
            }
        }
    }

    private void Feel(in SkirtLeg one, in SkirtLeg other)
    {
        (limbs[0], limbs[1]) = (Limb.Thigh(one, other.Hip, ahead, up), Limb.Shin(one, ahead));
        (limbs[2], limbs[3]) = (Limb.Thigh(other, one.Hip, ahead, up), Limb.Shin(other, ahead));
        var (goes, otherGoes) = (Way(one.Knee - one.Hip, Vector3.Zero), Way(other.Knee - other.Hip, Vector3.Zero));
        for (var i = 0; i < count; i++)
        {
            var (thigh, from) = (i < count / 2 ? goes : otherGoes, uppers[i].Out);
            highest[i] = float.Lerp(OffThigh, Math.Clamp(Vector3.Dot(thigh, up) + OnThigh, OffThigh, OnThigh), Smooth(Vector3.Dot(thigh, from) / Toward));
            var flat = Way(thigh - (up * Vector3.Dot(thigh, up)), ahead);
            var splays = Smooth(Math.Abs(Vector3.Dot(thigh, left)) / Splayed);
            var level = Smooth((1 + Vector3.Dot(thigh, up)) / Level);
            upon[i] = Smooth((Vector3.Dot(from, flat) - Over) / (Wholly - Over)) * level;
            parted[i] = ((from - (flat * Vector3.Dot(from, flat))) * (Parts * splays * (1 - upon[i]))) + (up * (Raised * upon[i] * (1 - splays)));
            reach[i] = Vector3.Dot(thigh, left) * Smooth(Vector3.Dot(thigh, from) / Toward);
        }
    }

    private void Step(in SkirtMoment now, float step)
    {
        Swing(now.Air, step);
        for (var k = 0; k < Rounds; k++)
        {
            Hold();
            Beside();
            Keep();
            Push();
            for (var i = 0; i < count; i++)
            {
                middle[i].Y = Math.Max(middle[i].Y, now.Floor);
                hem[i].Y = Math.Max(hem[i].Y, now.Floor);
            }
        }

        Keep();
        for (var i = 0; i < count; i++)
        {
            uppers[i].Pace(middle[i], step);
            lowers[i].Pace(hem[i], step);
        }
    }

    /// <summary>Toward where it would hang, with the air in it.</summary>
    private void Swing(Vector3 air, float step)
    {
        var strong = air.Length();
        for (var i = 0; i < count; i++)
        {
            ref var upper = ref uppers[i];
            ref var lower = ref lowers[i];
            // Added up a step at a time: the pace changes with the air, and must not change what has been.
            beat[i] = (beat[i] + (step * (2.3f + (0.25f * strong)))) % MathF.Tau;
            var lift = (float)LooseCloth.Lift(Vector3.Dot(air, upper.Out), strong, MathF.Sin(beat[i]));
            var goes = Turned(upper.Down, Way(middle[i] - held[i], upper.Down), lower.Down);
            var rests = held[i] + (upper.Long * upper.Down);
            upper.Goal = held[i] + (upper.Long * Vector3.Normalize(upper.Down + (lift * upper.Out)));
            lower.Goal = middle[i] + (lower.Long * Vector3.Normalize(Vector3.Lerp(lower.Down, goes, Stiff) + (1.5f * lift * upper.Out)));
            upper.Swing(ref middle[i], rests, step);
            lower.Swing(ref hem[i], rests + (lower.Long * lower.Down), step);
        }
    }

    /// <summary>Its own stiffness: it does not fall in toward the body, and does not go askew.</summary>
    private void Hold()
    {
        for (var i = 0; i < count; i++)
        {
            Within(ref middle[i], held[i], uppers[i], reach[i]);
            Within(ref hem[i], middle[i], lowers[i], reach[i]);
        }

        void Within(ref Vector3 end, Vector3 start, in Half half, float reach)
        {
            var way = end - start;
            end += half.Out * Math.Max(half.Least - Vector3.Dot(way, half.Out), 0);
            var aside = Vector3.Dot(way - (half.Long * half.Down), left);
            end -= left * ((aside - Math.Clamp(aside, (Math.Min(reach, 0) - Aside) * half.Long, (Math.Max(reach, 0) + Aside) * half.Long)) * 0.5f);
        }
    }

    /// <summary>What is pushed away draws what is beside it along. In front it is latched to over the middle and open below; behind it is slit.</summary>
    private void Beside()
    {
        var free = SlitFree * (1 - shut);
        for (var i = 0; i < count - 1; i++)
        {
            var (most, mostHem) = IsSlit(i) ? (uppers[i].Next + free, lowers[i].Next + free) : (uppers[i].Next * Stretch, lowers[i].Next * Stretch);
            Draw(ref middle[i], ref middle[i + 1], most);
            Draw(ref hem[i], ref hem[i + 1], mostHem);
        }

        Draw(ref middle[count - 1], ref middle[0], uppers[count - 1].Next + Latched);

        static void Draw(ref Vector3 a, ref Vector3 b, float most)
        {
            var way = b - a;
            var far = way.LengthSquared();
            if (far > most * most)
            {
                far = MathF.Sqrt(far);
                way *= (far - most) / far * 0.5f * Draws;
                (a, b) = (a + way, b - way);
            }
        }
    }

    private bool IsSlit(int strip) => strip == (count / 2) - 1;

    /// <summary>Its halves are as long as they are.</summary>
    private void Keep()
    {
        for (var i = 0; i < count; i++)
        {
            var was = middle[i];
            middle[i] = held[i] + Goes(middle[i] - held[i], uppers[i], highest[i]);
            // What moves the one half takes the other along.
            var along = hem[i] + ((middle[i] - was) * 0.5f);
            hem[i] = middle[i] + Goes(along - middle[i], lowers[i], highest[i]);
        }

        Vector3 Goes(Vector3 way, in Half half, float most)
        {
            way = Way(way, half.Down);
            var high = Vector3.Dot(way, up);
            return half.Long * (high <= most ? way : (most * up) + (MathF.Sqrt(1 - (most * most)) * Way(way - (high * up), half.Out)));
        }
    }

    /// <summary>Out of the legs: each strip at four places down it, the cloth halfway to the next one, and its edges in front and behind.</summary>
    private void Push()
    {
        for (var i = 0; i < count; i++)
        {
            Upon(i);
            Out(i, i, 0);
            if (i < count - 1 && !IsSlit(i))
            {
                Out(i, i + 1, 0.5f);
            }

            // An edge is half a strip's width farther out than the last strip.
            if (i % (count / 2) == 0)
            {
                Out(i, i + 1, -0.5f);
            }
            else if (i % (count / 2) == (count / 2) - 1)
            {
                Out(i, i - 1, -0.5f);
            }
        }
    }

    /// <summary>What is over a thigh that is lifted stays on the upper side of it, and does not hang down through it.</summary>
    private void Upon(int i)
    {
        if (upon[i] <= 0)
        {
            return;
        }

        ref readonly var thigh = ref limbs[i < count / 2 ? 0 : 2];
        middle[i] += thigh.Onto(middle[i], up, upon[i]);
        var by = thigh.Onto((middle[i] + hem[i]) / 2, up, upon[i]);
        middle[i] += by;
        hem[i] += by;
        hem[i] += thigh.Onto(hem[i], up, upon[i]);
    }

    private void Out(int one, int other, float share)
    {
        var (above, amid, low) = (Vector3.Lerp(held[one], held[other], share), Vector3.Lerp(middle[one], middle[other], share), Vector3.Lerp(hem[one], hem[other], share));
        var (folds, hemFolds) = (Math.Max(uppers[one].Folds, uppers[other].Folds), Math.Max(lowers[one].Folds, lowers[other].Folds));
        var twice = share > 0;
        var apart = (parted[one] + parted[other]) / 2;
        var side = one < count / 2 ? 0 : 1;
        var fore = (outward[one] + outward[other]) / 2 * Along * (1 - slant);
        for (var i = 0; i < limbs.Length; i++)
        {
            ref readonly var limb = ref limbs[i];
            var way = i / 2 == side ? (ahead * (fore * (fore > 0 ? limb.Ahead : limb.Behind))) + apart : left * (side == 0 ? Opens : -Opens);
            // A place between two of the points moves both.
            if (limb.Away(Vector3.Lerp(above, amid, High), way, folds, out var by))
            {
                Give(middle, ref amid, by / High);
            }

            if (limb.Away(amid, way, folds, out by))
            {
                Give(middle, ref amid, by);
            }

            if (limb.Away((amid + low) / 2, way, hemFolds, out by))
            {
                Give(middle, ref amid, by);
                Give(hem, ref low, by);
            }

            if (limb.Away(low, way, hemFolds, out by))
            {
                Give(hem, ref low, by);
            }
        }

        void Give(Vector3[] what, ref Vector3 place, Vector3 by)
        {
            place += by;
            what[one] += by;
            if (twice)
            {
                what[other] += by;
            }
        }
    }

    private static Vector3 Way(Vector3 to, Vector3 other)
    {
        var far = to.Length();
        return far > 1e-4f ? to / far : other;
    }

    /// <summary>A way turned as much as the one of two others is from the other.</summary>
    private static Vector3 Turned(Vector3 from, Vector3 to, Vector3 way)
    {
        var (axis, cos) = (Vector3.Cross(from, to), Vector3.Dot(from, to));
        return cos < -0.99f ? way : (way * cos) + Vector3.Cross(axis, way) + (axis * (Vector3.Dot(axis, way) / (1 + cos)));
    }

    /// <summary>The turn that takes one way and one width, square to it, to another way and width.</summary>
    private static Quaternion Between(Vector3 way, Vector3 wide, Vector3 newWay, Vector3 newWide)
    {
        return Quaternion.CreateFromRotationMatrix(Matrix4x4.Transpose(From(way, wide)) * From(newWay, newWide));

        static Matrix4x4 From(Vector3 a, Vector3 b)
        {
            var c = Vector3.Cross(a, b);
            return new Matrix4x4(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, c.X, c.Y, c.Z, 0, 0, 0, 0, 1);
        }
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - (2 * t));
    }

    /// <summary>One half of a strip: how it is at rest, and how fast its lower end goes.</summary>
    private struct Half
    {
        public readonly float Long;
        public readonly Vector3 Rest;
        public readonly Vector3 Wide;
        public readonly float Least;
        public readonly float Next;
        public Vector3 Down;
        public Vector3 Out;
        public Vector3 Goal;
        public Vector3 Rate;
        public float Folds;
        private readonly Vector3 outward;
        private Vector3 was;

        public Half(Vector3 start, Vector3 end, Vector3 outward, float within, Vector3 wide, float next)
        {
            Long = Vector3.Distance(start, end);
            Rest = (end - start) / Long;
            Wide = Vector3.Normalize(wide - (Rest * Vector3.Dot(wide, Rest)));
            Least = Long * MathF.Sin(MathF.Atan2(Vector3.Dot(Rest, outward), -Rest.Y) - within);
            Next = next;
            this.outward = outward;
        }

        /// <summary>Which ways are down along it and out there now.</summary>
        public void Hang(Quaternion hang) => (Down, Out) = (Vector3.Transform(Rest, hang), Vector3.Transform(outward, hang));

        public void Swing(ref Vector3 end, Vector3 rests, float step)
        {
            was = end;
            Folds = SkirtCloth.Folds * Smooth(Vector3.Distance(end, rests) / FoldsTo);
            Rate += (((Goal - end) * Pull) - (Rate * Damping)) * step;
            end += Rate * step;
        }

        /// <summary>What went as it would by itself keeps its speed, and what was held back is as slow as it went; what a leg or its neighbours moved is taken along, and not thrown.</summary>
        public void Pace(Vector3 end, float step)
        {
            var went = (end - was) / step;
            Rate += (went - Rate) * (went.LengthSquared() < Rate.LengthSquared() ? 1 : Thrown);
            var fast = Rate.Length();
            Rate *= fast > Fastest ? Fastest / fast : 1;
        }
    }

    /// <summary>A thigh or a shin with what is worn on it, as thick as it is measured on the two people in the hunter's trousers and boots.</summary>
    private readonly struct Limb
    {
        private const float AtHip = 0.105f;
        private const float AtKnee = 0.090f;
        private const float AtShaft = 0.110f;
        private const float AtAnkle = 0.070f;

        // The thigh's flesh lies more before its bone and inside it, by so much at the hip.
        private const float Before = 0.015f;
        private const float Inside = 0.022f;

        private readonly Vector3 from;
        private readonly Vector3 along;
        private readonly float perSquare;
        private readonly float thick;
        private readonly float amid;
        private readonly float end;
        private readonly float most;

        private Limb(Vector3 from, Vector3 to, float thick, float amid, float end, float swings, float back)
        {
            (Ahead, Behind) = (Smooth(swings / Swung), Smooth(-back / Swung));
            (this.from, along, this.thick, this.amid, this.end) = (from, to - from, thick, amid, end);
            perSquare = 1 / Math.Max(along.LengthSquared(), 1e-6f);
            most = Math.Max(Math.Max(thick, amid), end) + SkirtCloth.Folds;
        }

        /// <summary>How much it has swung out ahead, and how much back, from 0 to 1.</summary>
        public float Ahead { get; }

        public float Behind { get; }

        public static Limb Thigh(in SkirtLeg leg, Vector3 other, Vector3 ahead, Vector3 up)
        {
            var (inward, down) = (Way(other - leg.Hip, Vector3.UnitX), Way(leg.Knee - leg.Hip, -Vector3.UnitY));
            // Ahead of the bone is square to it and to the way across: the knee bends so that the shin goes the other way.
            var before = Vector3.Cross(down, inward);
            before = Vector3.Dot(before, ahead + up) < 0 ? -before : before;
            return new Limb(leg.Hip + (Before * before) + (Inside * inward), leg.Knee, AtHip, (AtHip + AtKnee) / 2, AtKnee, Vector3.Dot(down, ahead), Vector3.Dot(down, ahead));
        }

        /// <summary>The boot's shaft stands out a third of the way down.</summary>
        public static Limb Shin(in SkirtLeg leg, Vector3 ahead) =>
            new(leg.Knee, leg.Ankle, AtKnee, AtShaft, AtAnkle, Vector3.Dot(Way(leg.Knee - leg.Hip, -Vector3.UnitY), ahead), Vector3.Dot(Way(leg.Ankle - leg.Knee, -Vector3.UnitY), ahead));

        /// <summary>How far up a place must go to be on the upper side of it; nothing where it is beside it or past its end.</summary>
        public Vector3 Onto(Vector3 at, Vector3 up, float share)
        {
            var way = along * MathF.Sqrt(perSquare);
            var side = Way(Vector3.Cross(up, way), Vector3.UnitX);
            var above = Vector3.Cross(way, side);
            var to = at - from;
            var (far, aside, high) = (Vector3.Dot(to, way), Vector3.Dot(to, side), Vector3.Dot(to, above));
            var past = Math.Max(far - along.Length(), 0);
            var wide = end + SkirtCloth.Folds;
            var top = (wide * wide) - (aside * aside) - (past * past);
            return far < 0 || top <= 0 || (high > 0 && high * high >= top) ? Vector3.Zero : above * ((MathF.Sqrt(top) - high) * share * Math.Min(top / (Fades * wide * wide), 1));
        }

        /// <summary>How far a place of the cloth must go to be outside, and which way: straight out, but rather the way that is said. False where it is outside.</summary>
        public bool Away(Vector3 at, Vector3 rather, float folds, out Vector3 by)
        {
            by = default;
            var way = at - from;
            var t = Math.Clamp(Vector3.Dot(way, along) * perSquare, 0, 1);
            way -= t * along;
            var far = way.LengthSquared();
            if (far >= most * most)
            {
                return false;
            }

            var wide = folds + (t < 0.35f ? thick + ((amid - thick) * (t / 0.35f)) : amid + ((end - amid) * ((t - 0.35f) / 0.65f)));
            if (far >= wide * wide)
            {
                return false;
            }

            var goes = Way(way, Vector3.Zero) + rather;
            goes = Way(goes - (along * (Vector3.Dot(goes, along) * perSquare)), Way(way, Vector3.UnitZ));
            var ahead = Vector3.Dot(way, goes);
            by = goes * (MathF.Sqrt((ahead * ahead) + (wide * wide) - far) - ahead);
            return true;
        }
    }
}
