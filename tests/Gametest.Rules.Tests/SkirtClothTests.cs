using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class SkirtClothTests
{
    private const float Frame = 1f / 60;
    private const float Thigh = 0.43f;
    private const float Shin = 0.42f;

    // Which strips are the front over each leg, and which are at the slit behind.
    private const int LeftFront = 0;
    private const int RightFront = 7;

    private static readonly Vector3 Body = new(0, 0.95f, -0.06f);

    // The hunter's coat on the man, as it hangs.
    private static readonly SkirtStrip[] Strips =
    [
        Strip(0.047f, 0.138f, 0.077f, 0.131f, 0.120f, 0.122f), Strip(0.180f, 0.041f, 0.215f, 0.056f, 0.233f, 0.030f), Strip(0.123f, -0.100f, 0.178f, -0.101f, 0.170f, -0.100f), Strip(0.037f, -0.141f, 0.041f, -0.144f, 0.040f, -0.150f),
        Strip(-0.037f, -0.141f, -0.041f, -0.144f, -0.040f, -0.150f), Strip(-0.123f, -0.100f, -0.178f, -0.101f, -0.170f, -0.100f), Strip(-0.180f, 0.041f, -0.215f, 0.056f, -0.233f, 0.030f), Strip(-0.047f, 0.138f, -0.077f, 0.131f, -0.120f, 0.122f),
    ];

    // The man and the woman as they stand in the game with the weapon carried: the feet apart, the right one some 25 centimetres behind the left, and the hips turned 13 degrees after it. The coat as it is made, where it is held, and the legs.
    private static readonly Stood Man = new(
        [
            new(new(0.046f, 1.064f, 0.138f), new(0.077f, 0.851f, 0.131f), new(0.143f, 0.646f, 0.122f)),
            new(new(0.180f, 1.064f, 0.041f), new(0.215f, 0.853f, 0.056f), new(0.233f, 0.641f, 0.030f)),
            new(new(0.123f, 1.062f, -0.100f), new(0.178f, 0.826f, -0.101f), new(0.162f, 0.585f, -0.086f)),
            new(new(0.037f, 1.061f, -0.141f), new(0.041f, 0.818f, -0.140f), new(0.038f, 0.576f, -0.143f)),
            new(new(-0.036f, 1.061f, -0.139f), new(-0.057f, 0.822f, -0.147f), new(-0.076f, 0.582f, -0.158f)),
            new(new(-0.122f, 1.062f, -0.099f), new(-0.174f, 0.842f, -0.118f), new(-0.176f, 0.617f, -0.152f)),
            new(new(-0.178f, 1.064f, 0.041f), new(-0.217f, 0.852f, 0.035f), new(-0.233f, 0.647f, -0.029f)),
            new(new(-0.047f, 1.063f, 0.144f), new(-0.054f, 0.841f, 0.115f), new(-0.114f, 0.630f, 0.069f)),
        ],
        new(0.000f, 0.953f, -0.061f),
        [new(0.001f, 1.062f, 0.104f), new(0.153f, 1.054f, 0.042f), new(0.131f, 1.040f, -0.108f), new(0.056f, 1.035f, -0.168f), new(-0.015f, 1.035f, -0.182f), new(-0.109f, 1.040f, -0.164f), new(-0.195f, 1.053f, -0.042f), new(-0.092f, 1.061f, 0.089f)],
        new(new(0.112f, 0.957f, -0.059f), new(0.126f, 0.538f, 0.051f), new(0.143f, 0.078f, 0.030f)),
        new(new(-0.115f, 0.957f, -0.113f), new(-0.106f, 0.526f, -0.072f), new(-0.095f, 0.089f, -0.218f)));

    private static readonly Stood Woman = new(
        [
            new(new(0.043f, 1.015f, 0.130f), new(0.067f, 0.799f, 0.128f), new(0.124f, 0.590f, 0.123f)),
            new(new(0.175f, 1.014f, 0.050f), new(0.206f, 0.799f, 0.072f), new(0.226f, 0.583f, 0.045f)),
            new(new(0.124f, 1.013f, -0.089f), new(0.181f, 0.770f, -0.092f), new(0.146f, 0.524f, -0.080f)),
            new(new(0.037f, 1.012f, -0.132f), new(0.040f, 0.765f, -0.134f), new(0.036f, 0.519f, -0.147f)),
            new(new(-0.036f, 1.012f, -0.129f), new(-0.055f, 0.769f, -0.135f), new(-0.082f, 0.527f, -0.145f)),
            new(new(-0.121f, 1.013f, -0.088f), new(-0.172f, 0.781f, -0.105f), new(-0.163f, 0.548f, -0.148f)),
            new(new(-0.174f, 1.014f, 0.049f), new(-0.199f, 0.794f, 0.049f), new(-0.210f, 0.584f, -0.023f)),
            new(new(-0.043f, 1.014f, 0.136f), new(-0.037f, 0.792f, 0.110f), new(-0.084f, 0.577f, 0.065f)),
        ],
        new(0.000f, 0.904f, -0.038f),
        [new(-0.029f, 1.010f, 0.078f), new(0.119f, 1.004f, 0.030f), new(0.101f, 0.990f, -0.116f), new(0.027f, 0.985f, -0.177f), new(-0.045f, 0.986f, -0.191f), new(-0.138f, 0.990f, -0.172f), new(-0.221f, 1.004f, -0.051f), new(-0.113f, 1.010f, 0.064f)],
        new(new(0.065f, 0.908f, -0.057f), new(0.099f, 0.492f, 0.050f), new(0.131f, 0.085f, 0.036f)),
        new(new(-0.135f, 0.908f, -0.104f), new(-0.111f, 0.478f, -0.083f), new(-0.090f, 0.087f, -0.199f)));

    /// <summary>How fast the legs go, and how far ahead, how far back and how much bent: a walk and a jog.</summary>
    public static TheoryData<float, float, float, float> Gaits => new() { { 0.95f, 25, -20, 45 }, { 1.4f, 50, -25, 90 } };

    [Fact]
    public void AtRestItHangsAsItWasMade()
    {
        var cloth = Hung(Standing);

        for (var i = 0; i < cloth.Count; i++)
        {
            Assert.InRange(Vector3.Distance(cloth.At(i).Middle, Strips[i].Middle), 0, 0.03);
            Assert.InRange(Vector3.Distance(cloth.At(i).Hem, Strips[i].Hem), 0, 0.045);
        }
    }

    [Theory]
    [MemberData(nameof(Gaits))]
    public void NoLegComesThroughIt(float pace, float ahead, float back, float bend)
    {
        Go(pace, ahead, back, bend, Frame, (cloth, left, right) => Assert.InRange(Least(cloth, left, right), 0.055, 9));
    }

    [Theory]
    [MemberData(nameof(Gaits))]
    public void ItDoesNotStandOutLikeABell(float pace, float ahead, float back, float bend)
    {
        var still = Width(Hung(Standing));

        Go(pace, ahead, back, bend, Frame, (cloth, _, _) => Assert.InRange(Width(cloth), 0, still + 0.06));
    }

    [Theory]
    [MemberData(nameof(Gaits))]
    public void NothingOfItIsTurnedInsideOutOrLonger(float pace, float ahead, float back, float bend)
    {
        Go(pace, ahead, back, bend, Frame, (cloth, _, _) =>
        {
            for (var i = 0; i < cloth.Count; i++)
            {
                var (at, was) = (cloth.At(i), Strips[i]);
                Assert.Equal(Vector3.Distance(was.Held, was.Middle), Vector3.Distance(at.Held, at.Middle), 3);
                Assert.Equal(Vector3.Distance(was.Middle, was.Hem), Vector3.Distance(at.Middle, at.Hem), 3);
                Assert.InRange(at.Middle.Y - at.Held.Y, -1, 0.05);
                Assert.InRange(at.Hem.Y - at.Middle.Y, -1, 0.05);
            }

            // What is behind the hip hangs, though what is before it is drawn far out: no thigh lifts it.
            foreach (var behind in (int[])[2, 5])
            {
                Assert.InRange(cloth.At(behind).Hem.Y - cloth.At(behind).Middle.Y, -1, -0.07);
            }
        });
    }

    [Theory]
    [InlineData(1, LeftFront, RightFront)]
    [InlineData(-1, RightFront, LeftFront)]
    public void TheFrontOverALiftedThighLiesOnItAndTheOtherHangs(int side, int over, int other)
    {
        var lifted = Leg(side, 70, 80);
        var cloth = Hung(side > 0 ? (lifted, Leg(-1, 0, 0)) : (Leg(1, 0, 0), lifted));

        // It lies on the thigh: near it, and well ahead of where it hung.
        Assert.InRange(Away(cloth.At(over).Middle, lifted.Hip, lifted.Knee), 0.07, 0.16);
        Assert.InRange(cloth.At(over).Middle.Z - Strips[over].Middle.Z, 0.06, 0.4);
        // The other is latched to it at the top and is drawn somewhat along, and no more.
        Assert.InRange(Vector3.Distance(cloth.At(other).Hem, Strips[other].Hem), 0, 0.6 * Vector3.Distance(cloth.At(over).Hem, Strips[over].Hem));
    }

    [Fact]
    public void TheSlitOpensForALegThatGoesBackAndIsNotDrawnTogether()
    {
        var still = Hung(Standing);
        var cloth = Hung((Leg(1, 0, 0), Leg(-1, -30, 30)));

        Assert.InRange(Vector3.Distance(cloth.At(3).Hem, cloth.At(4).Hem), Vector3.Distance(still.At(3).Hem, still.At(4).Hem) + 0.03, 1);
    }

    // With one foot behind the other the slit gaped 23 centimetres on the man, up to the seat, for as long as he stood there.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnWhoStandsWithTheWeaponCarriedTheSlitIsShut(bool isWoman)
    {
        var who = isWoman ? Woman : Man;
        var cloth = new SkirtCloth(who.Strips, who.Body);
        cloth.Move(who.Held, Now(1), 0, true);
        for (var i = 0; i < 120; i++)
        {
            cloth.Move(who.Held, Now(1), Frame, false);
            AssertShut();
        }

        // Who has walked has it open when he stops, and it comes together as he stands.
        for (var i = 0; i < 60; i++)
        {
            cloth.Move(who.Held, Now(0), Frame, false);
        }

        Assert.InRange(Opened(strip => strip.Hem), 0.05, 1);
        for (var i = 0; i < 60; i++)
        {
            cloth.Move(who.Held, Now(Math.Min(i / 18f, 1)), Frame, false);
        }

        AssertShut();

        void AssertShut()
        {
            Assert.InRange(Opened(strip => strip.Hem), -1, 0.035);
            Assert.InRange(Opened(strip => strip.Middle), -1, 0.035);
            Assert.InRange(Least(cloth, who.Left, who.Right), 0.08, 9);
        }

        // How much farther from each other the two strips at the slit are than as it is made.
        float Opened(Func<SkirtStrip, Vector3> place) => Vector3.Distance(place(cloth.At(3)), place(cloth.At(4))) - Vector3.Distance(place(who.Strips[3]), place(who.Strips[4]));

        SkirtMoment Now(float stands) => new(who.Left, who.Right, Quaternion.Normalize(new(-0.006f, -0.116f, -0.001f, 0.993f)), Vector3.Zero, 0.02f, 0, stands);
    }

    /// <summary>The same gaits of one who goes sideways: his legs are turned farther than his hips, to the left and to the right.</summary>
    public static TheoryData<float, float, float, float, float> Sideways => new() { { 0.95f, 25, -20, 45, 30 }, { 0.95f, 25, -20, 45, -30 }, { 1.4f, 50, -25, 90, 30 }, { 1.4f, 50, -25, 90, -30 } };

    [Theory]
    [MemberData(nameof(Sideways))]
    public void ItsSlitDoesNotGapeForLegsThatGoSlantwise(float pace, float ahead, float back, float bend, float slant)
    {
        var still = Vector3.Distance(Strips[3].Hem, Strips[4].Hem);

        Go(pace, ahead, back, bend, Frame, (cloth, _, _) => Assert.InRange(Vector3.Distance(cloth.At(3).Hem, cloth.At(4).Hem), 0, still + 0.09), slant);
    }

    [Theory]
    [MemberData(nameof(Sideways))]
    public void ItStandsOutBeforeLegsThatGoSlantwiseHardlyFartherThanBeforeThoseThatGoStraight(float pace, float ahead, float back, float bend, float slant)
    {
        var (straight, slantwise) = (0f, 0f);
        Go(pace, ahead, back, bend, Frame, (cloth, _, _) => straight = Math.Max(straight, Reach(cloth, 0)));
        Go(pace, ahead, back, bend, Frame, (cloth, _, _) => slantwise = Math.Max(slantwise, Reach(cloth, slant)), slant);

        // The corner of the front is so much farther out that way even at rest.
        Assert.InRange(slantwise, 0, straight + Reach(Hung(Standing), slant) - Reach(Hung(Standing), 0) + 0.045);

        static float Reach(SkirtCloth cloth, float slant)
        {
            var way = new Vector3(MathF.Sin(float.DegreesToRadians(slant)), 0, MathF.Cos(float.DegreesToRadians(slant)));
            return Enumerable.Range(0, cloth.Count).Max(i => Vector3.Dot(cloth.At(i).Hem, way));
        }
    }

    [Theory]
    [MemberData(nameof(Sideways))]
    public void NoLegThatGoesSlantwiseComesThroughIt(float pace, float ahead, float back, float bend, float slant)
    {
        Go(pace, ahead, back, bend, Frame, (cloth, left, right) => Assert.InRange(Least(cloth, left, right), 0.055, 9), slant);
    }

    [Fact]
    public void ItHangsTheSameWhicheverWayTheHipsAreTurned()
    {
        List<Vector3> ahead = [], turned = [];
        Go(1.4f, 50, -25, 90, Frame, (cloth, _, _) => ahead.AddRange(Enumerable.Range(0, cloth.Count).Select(i => cloth.At(i).Hem)));
        var hips = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(100));
        Go(1.4f, 50, -25, 90, Frame, (cloth, _, _) => turned.AddRange(Enumerable.Range(0, cloth.Count).Select(i => cloth.At(i).Hem)), 0, hips);

        foreach (var (one, other) in ahead.Zip(turned))
        {
            Assert.InRange(Vector3.Distance(Vector3.Transform(one, hips), other), 0, 0.005);
        }
    }

    [Fact]
    public void ItSwingsBackALittleLateAndComesToRest()
    {
        var cloth = Hung((Leg(1, 60, 70), Leg(-1, 0, 0)));
        var rest = Hung(Standing);
        cloth.Move(Held, Now(Standing), Frame, false);
        Assert.InRange(Vector3.Distance(cloth.At(LeftFront).Middle, rest.At(LeftFront).Middle), 0.05, 1);

        for (var i = 0; i < 180; i++)
        {
            cloth.Move(Held, Now(Standing), Frame, false);
        }

        for (var i = 0; i < cloth.Count; i++)
        {
            Assert.InRange(Vector3.Distance(cloth.At(i).Hem, rest.At(i).Hem), 0, 0.03);
        }
    }

    [Theory]
    [MemberData(nameof(Gaits))]
    public void ItsHemIsHeavyAndSwingsLittle(float pace, float ahead, float back, float bend)
    {
        var (hems, knees) = (new List<Vector3>(), new List<Vector3>());
        Go(pace, ahead, back, bend, Frame, (cloth, left, _) =>
        {
            hems.Add(cloth.At(LeftFront).Hem);
            knees.Add(left.Knee);
        });

        // Heavy cloth goes little: not much more than a third as far to and fro as the knee under it.
        Assert.InRange(Swings(hems), 0, 0.36 * Swings(knees));

        static float Swings(List<Vector3> way) => way.Max(p => p.Z) - way.Min(p => p.Z);
    }

    [Fact]
    public void ItGoesTheSameWayHoweverFastTheFramesAre()
    {
        List<Vector3[]> slow = [], fast = [];
        Go(1.4f, 50, -25, 90, 1f / 30, (cloth, _, _) => slow.Add([.. Enumerable.Range(0, cloth.Count).Select(i => cloth.At(i).Hem)]));
        Go(1.4f, 50, -25, 90, 1f / 120, (cloth, _, _) => fast.Add([.. Enumerable.Range(0, cloth.Count).Select(i => cloth.At(i).Hem)]));

        for (var k = 0; k < slow.Count; k++)
        {
            for (var i = 0; i < Strips.Length; i++)
            {
                Assert.InRange(Vector3.Distance(slow[k][i], fast[(4 * k) + 3][i]), 0, 0.08);
            }
        }
    }

    [Fact]
    public void WhoIsFirstSeenKneelingHasItOverTheThighAtOnce()
    {
        var kneels = (Leg(1, 75, 85), Leg(-1, -5, 95));
        var cloth = Hung(kneels);
        var first = cloth.At(LeftFront).Middle;

        for (var i = 0; i < 120; i++)
        {
            cloth.Move(Held, Now(kneels), Frame, false);
        }

        Assert.InRange(Vector3.Distance(first, cloth.At(LeftFront).Middle), 0, 0.03);
        Assert.InRange(first.Y - Amid(kneels.Item1).Y, 0.05, 0.3);

        static Vector3 Amid(SkirtLeg leg) => (leg.Hip + leg.Knee) / 2;
    }

    [Fact]
    public void WhoGoesDownOnAKneeKeepsItOverTheThighThatGoesOutToTheSide()
    {
        // The thigh goes out from under it: what hung behind it must not slip over it and in between the legs with the front.
        const int frames = 40;
        var cloth = Hung(Standing);
        SkirtLeg leg = default;
        for (var i = 1; i <= frames + 60; i++)
        {
            var t = Math.Min((float)i / frames, 1);
            leg = Leg(1, 92 * t, 95 * t, 48 * t);
            cloth.Move(Held, Now((leg, Leg(-1, 5 * t, 100 * t))), Frame, false);
        }

        var thigh = leg.Knee - leg.Hip;
        var outside = Vector3.Normalize(new Vector3(thigh.Z, 0, -thigh.X));
        Assert.InRange(Vector3.Dot(cloth.At(LeftFront).Hem - leg.Hip, outside), -1, -0.05);
        Assert.InRange(Vector3.Dot(cloth.At(2).Hem - leg.Hip, outside), 0.05, 1);
    }

    [Fact]
    public void WhoKneelsAtWorkHasItOverTheKnee()
    {
        // The man as he kneels in the game: the left thigh is level and points well out to the side. The strip over it lies along it, and does not slip off it and leave the knee bare.
        var left = new SkirtLeg(new(0.119f, 0.445f, -0.005f), new(0.402f, 0.476f, 0.322f), new(0.224f, 0.123f, 0.086f));
        var right = new SkirtLeg(new(-0.115f, 0.450f, -0.004f), new(-0.181f, 0.024f, 0.042f), new(-0.193f, 0.053f, -0.418f));
        var (lean, hips) = (Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.186f), new Vector3(0, 0.428f, -0.015f));
        Vector3[] held = [.. Strips.Select(s => hips + Vector3.Transform(s.Held - Body, lean))];
        var cloth = new SkirtCloth(Strips, Body);
        cloth.Move(held, new SkirtMoment(left, right, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.028f), Vector3.Zero, 0.02f), 0, true);
        var way = Vector3.Normalize(left.Knee - left.Hip);
        var outside = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way));

        foreach (var place in (Vector3[])[cloth.At(1).Middle, cloth.At(1).Hem])
        {
            Assert.InRange(place.Y - left.Hip.Y, 0, 0.2);
        }

        // It reaches past the knee, and what is beside it hangs lower on either side: it is not rolled up.
        Assert.InRange(cloth.At(LeftFront).Hem.Y - cloth.At(1).Hem.Y, -1, 0);
        Assert.InRange(cloth.At(2).Hem.Y - cloth.At(1).Hem.Y, -1, 0);
        Assert.InRange(Vector3.Dot(cloth.At(1).Hem - left.Hip, way), Vector3.Distance(left.Hip, left.Knee), 1);
        Assert.InRange(Vector3.Dot(cloth.At(LeftFront).Hem - left.Hip, outside), -0.4, -0.05);
        Assert.InRange(Vector3.Dot(cloth.At(2).Hem - left.Hip, outside), 0.05, 0.4);
    }

    [Fact]
    public void AtRestNoStripIsTurnedAndNothingGoesUnderTheGround()
    {
        var cloth = Hung(Standing);
        for (var i = 0; i < cloth.Count; i++)
        {
            Assert.InRange(MathF.Abs(cloth.Turns(i).Upper.W), 0.97, 1);
            Assert.InRange(MathF.Abs(cloth.Turns(i).Lower.W), 0.95, 1);
        }

        var low = new SkirtCloth(Strips, Body);
        low.Move(Held, Now(Standing) with { Floor = 0.75f }, 0, true);
        Assert.All(Enumerable.Range(0, low.Count), i => Assert.InRange(low.At(i).Hem.Y, 0.70, 1));
    }

    private static Vector3[] Held => [.. Strips.Select(s => s.Held)];

    private static (SkirtLeg Left, SkirtLeg Right) Standing => (Leg(1, 0, 0), Leg(-1, 0, 0));

    private static SkirtStrip Strip(float x, float z, float middleX, float middleZ, float hemX, float hemZ) => new(new(x, 1.063f, z), new(middleX, 0.845f, middleZ), new(hemX, 0.63f, hemZ));

    private static SkirtMoment Now((SkirtLeg Left, SkirtLeg Right) legs) => new(legs.Left, legs.Right, Quaternion.Identity, Vector3.Zero, 0.02f);

    private static SkirtCloth Hung((SkirtLeg, SkirtLeg) legs)
    {
        var cloth = new SkirtCloth(Strips, Body);
        cloth.Move(Held, Now(legs), 0, true);
        return cloth;
    }

    /// <summary>A leg on the left (1) or the right (-1) whose thigh is so many degrees ahead, with the knee so much bent, and turned so many degrees out.</summary>
    private static SkirtLeg Leg(int side, float ahead, float bend, float outward = 0)
    {
        var hip = new Vector3(side * 0.095f, 0.93f, -0.03f);
        var knee = hip + (Thigh * Way(ahead));
        return new SkirtLeg(hip, knee, knee + (Shin * Way(ahead - bend)));

        Vector3 Way(float degrees)
        {
            var (flat, turn) = (MathF.Sin(float.DegreesToRadians(degrees)), float.DegreesToRadians(outward));
            return new(side * flat * MathF.Sin(turn), -MathF.Cos(float.DegreesToRadians(degrees)), flat * MathF.Cos(turn));
        }
    }

    /// <summary>Goes for three seconds, with the legs so many degrees to the left of the hips, and all of it turned as the hips are.</summary>
    private static void Go(float pace, float ahead, float back, float bend, float frame, Action<SkirtCloth, SkirtLeg, SkirtLeg> see, float slant = 0, Quaternion? hips = null)
    {
        var hang = hips ?? Quaternion.Identity;
        Vector3[] held = [.. Held.Select(p => Vector3.Transform(p, hang))];
        var air = Vector3.Transform(new Vector3(0, 0, -2 * pace), Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(slant)) * hang);
        var cloth = new SkirtCloth(Strips, Body);
        cloth.Move(held, At(0) with { Air = Vector3.Zero }, 0, true);
        for (var i = 1; i <= (int)MathF.Round(3 / frame); i++)
        {
            var now = At(i * frame);
            cloth.Move(held, now, frame, false);
            see(cloth, now.Left, now.Right);
        }

        SkirtMoment At(float time) => new(Of(1, time), Of(-1, time), hang, air, 0.02f, float.DegreesToRadians(slant));

        SkirtLeg Of(int side, float time)
        {
            var turn = MathF.Tau * ((pace * time) + (side > 0 ? 0 : 0.5f));
            var leg = Leg(side, float.Lerp(back, ahead, (MathF.Sin(turn) + 1) / 2), 8 + ((bend - 8) * Math.Max(MathF.Cos(turn), 0)), side * slant);
            return new SkirtLeg(Vector3.Transform(leg.Hip, hang), Vector3.Transform(leg.Knee, hang), Vector3.Transform(leg.Ankle, hang));
        }
    }

    /// <summary>How near a leg comes to the middle of a strip, its hem, or what is between them.</summary>
    private static float Least(SkirtCloth cloth, SkirtLeg left, SkirtLeg right)
    {
        return Enumerable.Range(0, cloth.Count).Select(cloth.At).SelectMany(at => (Vector3[])[at.Middle, (at.Middle + at.Hem) / 2, at.Hem])
            .Min(place => ((SkirtLeg[])[left, right]).Min(leg => Math.Min(Away(place, leg.Hip, leg.Knee), Away(place, leg.Knee, leg.Ankle))));
    }

    /// <summary>How far to the side it reaches at its hem.</summary>
    private static float Width(SkirtCloth cloth) => Enumerable.Range(0, cloth.Count).Max(i => MathF.Abs(cloth.At(i).Hem.X));

    private static float Away(Vector3 place, Vector3 from, Vector3 to)
    {
        var along = to - from;
        return Vector3.Distance(place, from + (along * Math.Clamp(Vector3.Dot(place - from, along) / along.LengthSquared(), 0, 1)));
    }

    /// <summary>Somebody who stands: the coat as it is made, the body's middle then, where the coat is held now, and the legs.</summary>
    private sealed record Stood(SkirtStrip[] Strips, Vector3 Body, Vector3[] Held, SkirtLeg Left, SkirtLeg Right);
}
