using System.Numerics;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Gametest.Rules.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Gametest.Generators.Tests;

/// <summary>The match's camera among the walls and roofs that are drawn: with the back to every one of them the player has room, and never sees through one.</summary>
public class CameraInTownTests(ITestOutputHelper says)
{
    // So near what is solid a body can come (SolidGuard.BodyRadiusCm), and a little.
    private const double BodyMetres = 0.31;

    // The nearest that the camera draws, and half of how high the picture is there and how wide in the widest window, in shares of it.
    private const float Nearest = 0.05f;
    private const float High = 0.767f;
    private const float Wide = 21 / 9f;

    private static readonly OutpostSight Town = OutpostSight.Of(OutpostForm.Build(OutpostSlope.Height, OutpostForm.Levels - 1));
    // All that is drawn there, the posts too, and by itself: what the plan says is not in it.
    private static readonly OutpostSight Drawn = OutpostSight.Of(OutpostForm.Build(OutpostSlope.Height, OutpostForm.Levels - 1).Pieces.Where(p => p.Key is not ("lines" or "mast" or "yard")).Select(p => p.Mesh.Mesh));
    private static readonly OutpostSight Closed = OutpostSight.Of(SiloForm.Build(SiloState.Closed).Select(p => p.Mesh));

    /// <summary>The places that a player stands at with the back to something: from the town's middle, and which way the back is.</summary>
    [Theory]
    [InlineData("the shed's back", -26.81, 5, 90, 1.5)]
    [InlineData("the depot's wall", -17.29, -21.5, -90, 1.4)]
    [InlineData("a bunk house's wall", 9, -23.19, 180, 1.5)]
    [InlineData("a bunk house's door, under what hangs over it", 10.5, -23.19, 180, 1.1)]
    [InlineData("the depot's door", -17.29, -12.6, -90, 1.4)]
    [InlineData("the corner of the depot and its post", -17.29, -10.8, -45, 1.4)]
    [InlineData("the counter", -5, 15.59, 0, 1.5)]
    [InlineData("under the counter's roof, at the wall", -10, 16.29, 0, 1.5)]
    [InlineData("the gate's post", 54, -26.09, 180, 1.5)]
    [InlineData("in the gate", 54, -24, -90, 1.5)]
    public void WithTheBackToItThereIsRoom(string what, double x, double z, double back, double least)
    {
        foreach (var kind in Enumerable.Range(0, 3))
        {
            var (metres, _, wrong) = Seen(Town, x, z, OutpostSlope.Height(x, z), back + 180, kind);
            Assert.Equal("", wrong);
            says.WriteLine($"{what}, {kind}: {metres:0.00} m");
            Assert.InRange(metres, least, 6);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(-90)]
    public void WithTheBackToTheSiloThereIsRoom(double back)
    {
        var out_ = (Silo.WidthCm / 200.0) + BodyMetres;
        var (x, z) = (out_ * Math.Sin(back * Math.PI / 180), out_ * Math.Cos(back * Math.PI / 180));
        foreach (var kind in Enumerable.Range(0, 3))
        {
            var (metres, _, wrong) = Seen(Closed, -x, -z, 0, back + 180, kind);
            Assert.Equal("", wrong);
            says.WriteLine($"the silo to {back}, {kind}: {metres:0.00} m");
            Assert.InRange(metres, 1.5, 6);
        }
    }

    [Fact]
    public void NowhereInTownIsAWallSeenThrough()
    {
        var (few, all, wrongs) = (new List<string>(), 0, new List<string>());
        for (var x = -30.0; x <= 56; x += 0.6)
        {
            for (var z = -32.0; z <= 27; z += 0.6)
            {
                var near = OutpostPlan.Solids.Min(s => s.On.From(100 * x, 100 * z)) / 100;
                if (near is < BodyMetres or > 1)
                {
                    continue;
                }

                for (var heading = 0; heading < 360; heading += 45)
                {
                    var (metres, at, wrong) = Seen(Town, x, z, OutpostSlope.Height(x, z), heading, all % 3);
                    if (wrong.Length > 0)
                    {
                        wrongs.Add(wrong);
                    }

                    all++;
                    if (metres < 1.2)
                    {
                        few.Add($"{metres:0.00} m at {x:0.0},{z:0.0} to {heading}, {all % 3}: up {at.Y - OutpostSlope.Height(x, z):0.00}");
                    }
                }
            }
        }

        says.WriteLine($"{few.Count} of {all} have less than 1.2 m");
        few.Order().Take(60).ToList().ForEach(says.WriteLine);
        wrongs.Take(40).ToList().ForEach(says.WriteLine);
        Assert.Empty(wrongs);
        Assert.InRange(few.Count, 0, all / 50);
    }

    /// <summary>Who is shot beside a house or the silo lies there for minutes: the whole body is in the picture then and the land round it, and the camera does not look down from over it.</summary>
    [Fact]
    public void WhoIsDownBesideAWallIsSeenFromBesideTheBody()
    {
        var (all, gone, steep, out_) = (0, 0.0, new List<string>(), new List<string>());
        for (var x = -34.0; x <= 56; x += 0.9)
        {
            for (var z = -33.0; z <= 27; z += 0.9)
            {
                if (OutpostPlan.Solids.Min(s => s.On.From(100 * x, 100 * z)) / 100 is >= BodyMetres and <= 1)
                {
                    Down(Town, x, z, OutpostSlope.Height(x, z), new((int)Outpost.XCm, (int)Outpost.ZCm));
                }
            }
        }

        for (var along = -1.8; along <= 1.8; along += 0.3)
        {
            foreach (var (x, z) in new[] { (along, 1.81), (along, -1.81), (1.81, along), (-1.81, along) })
            {
                Down(Closed, x, z, 0, new((int)Silo.XCm, (int)Silo.ZCm));
            }
        }

        void Down(OutpostSight sight, double x, double z, double ground, (int X, int Z) middle)
        {
            for (var turn = 0; turn < 4; turn++)
            {
                var heading = (turn * 90) + (all++ % 5 * 18);
                var at = new State(middle.X + (int)Math.Round(100 * x), middle.Z + (int)Math.Round(100 * z), (short)(Math.IEEERemainder(heading, 360) * 100));
                var lies = FallenBody.Of(at, 1 + (all % 2), SolidWorld.Of(silo: true, outpost: true).Obstacles);
                var (fallen, walls, head, pose) = (new CameraOverFallen(), new CameraAtWalls(), new Vector3((float)x, (float)ground + 1.5f, (float)z), default(CameraPose));
                for (var i = 0; i < 20; i++)
                {
                    var wanted = CameraRig.Pose(x, ground, z, heading, fallen.RoundDegreesNow, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, (_, _) => double.NegativeInfinity, 0.3);
                    (wanted, var over) = fallen.Of(wanted, head, lies, (from, to) => sight.Free(from, to), 0.1);
                    pose = walls.Of(wanted, over, (from, to) => sight.Free(from, to), sight.IsIn, false, 0.1, CameraRig.DefaultPitchDegrees);
                }

                var down = Math.Atan2(pose.Y - pose.LookY, Math.Sqrt(Math.Pow(pose.X - pose.LookX, 2) + Math.Pow(pose.Z - pose.LookZ, 2))) * 180 / Math.PI;
                var what = $"{down:0} degrees down at {x:0.0},{z:0.0} to {heading}, gone {fallen.RoundDegreesNow:0} round";
                gone += Math.Abs(fallen.RoundDegreesNow);
                if (down > 50)
                {
                    steep.Add(what);
                }

                var isIn = new[] { 0, 0.9, 1.7 }.Select(b => lies.Middle(b)).All(m => CameraPicture.Of(pose, new Vector3((float)(x + m.X), (float)ground + 0.15f, (float)(z + m.Z)), 75) is { Up: > -0.5 and < 0.5, Right: > -0.8 and < 0.8 });
                // Nor does anything stand between.
                var seen = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
                isIn &= new[] { 0, 0.9, 1.5 }.Select(b => lies.Middle(b)).All(m => sight.Free(new Vector3((float)(x + m.X), (float)ground + 0.3f, (float)(z + m.Z)), seen) >= 1);
                if (!isIn)
                {
                    out_.Add(what);
                }
            }
        }

        says.WriteLine($"{all} places, the camera gone {gone / all:0} degrees round: {steep.Count} looked at from over it, {out_.Count} not wholly seen");
        steep.Take(30).Concat(out_.Take(30)).ToList().ForEach(says.WriteLine);
        Assert.InRange(all, 1_000, 100_000);
        Assert.InRange(steep.Count, 0, all / 50);
        Assert.InRange(out_.Count, 0, all / 50);
    }

    /// <summary>With the back to every wall of the plan, near it and farther from it, aslant and straight, and looking up, level and down: where the camera rests nothing broad is between, by the plan's own rectangles and by how broad the shadow is of what is drawn.</summary>
    [Fact]
    public void ItRestsBehindNoWallHoweverOneLooks()
    {
        var (all, wrongs) = (0, new List<string>());
        void Rest(double x, double z, double turned, double pitch, double metres)
        {
            var ground = OutpostSlope.Height(x, z);
            var wanted = CameraRig.Pose(x, ground, z, turned, 0, pitch, metres, OutpostSlope.Height, 0.3);
            var (head, at) = Rests(Town, wanted, x, ground, z, pitch);
            all++;
            if (Between(head, at) is { Length: > 0 } what)
            {
                wrongs.Add($"behind {what}: feet {x:0.00},{z:0.00} turned {turned:0} pitch {pitch:0.0} from {metres} m: {at - head}");
            }
        }

        // Two places where it once rested behind a wall against the wind.
        Rest(-35.0187, 11.6976, 245.647, 6.854, CameraRig.DefaultDistanceMetres);
        Rest(-31.2650, -32.7332, 334.479, 9.776, CameraRig.DefaultDistanceMetres);
        foreach (var on in OutpostPlan.Solids.Where(s => s.Of != "mast").Select(s => s.On))
        {
            var (west, east, south, north) = (on.WestCm / 100.0, on.EastCm / 100.0, on.SouthCm / 100.0, on.NorthCm / 100.0);
            foreach (var away in new[] { 0.32, 1.3, 2.9 })
            {
                // The way the camera is wanted, from the player: on the plan's four sides.
                for (var along = 0.45; along < east - west + 0.44; along += 0.9)
                {
                    TurnedAt(Math.Min(west + along, (west + east) / 2 + (along / 2)), south - away, 180);
                    TurnedAt(Math.Min(west + along, (west + east) / 2 + (along / 2)), north + away, 0);
                }

                for (var along = 0.45; along < north - south + 0.44; along += 0.9)
                {
                    TurnedAt(west - away, Math.Min(south + along, (south + north) / 2 + (along / 2)), -90);
                    TurnedAt(east + away, Math.Min(south + along, (south + north) / 2 + (along / 2)), 90);
                }
            }
        }

        void TurnedAt(double x, double z, double turned)
        {
            if (OutpostPlan.Solids.Min(s => s.On.From(100 * x, 100 * z)) < 100 * BodyMetres)
            {
                return;
            }

            foreach (var pitch in new[] { -5, 0, 5, 10, 15, CameraRig.DefaultPitchDegrees })
            {
                Rest(x, z, turned + (all % 5 * 17) - 34, pitch, all % 4 == 0 ? 12 : CameraRig.DefaultDistanceMetres);
            }
        }

        says.WriteLine($"{wrongs.Count} of {all} rest behind something");
        wrongs.Take(40).ToList().ForEach(says.WriteLine);
        Assert.InRange(all, 5000, 100000);
        Assert.Empty(wrongs);
    }

    /// <summary>The same round the silo, where the casing is what is broad: a square with its corners cut, from the lower beams up.</summary>
    [Fact]
    public void ItRestsNotBehindTheSiloEither()
    {
        var wrongs = new List<string>();
        for (var i = 0; i < 6000; i++)
        {
            var (round, away) = (i * 2.39996, new[] { 0.32, 1.3, 2.9 }[i % 3]);
            var (x, z) = (Math.Sin(round), Math.Cos(round));
            var far = ((Silo.WidthCm / 200.0) + away) / Math.Max(Math.Abs(x), Math.Abs(z));
            (x, z) = (x * far, z * far);
            var pitch = new[] { -5, 0, 5, 10, 15, CameraRig.DefaultPitchDegrees }[i % 7 % 6];
            var wanted = CameraRig.Pose(x, 0, z, (Math.Atan2(x, -z) * 180 / Math.PI) + (i % 5 * 17) - 34, 0, pitch, i % 4 == 0 ? 12 : CameraRig.DefaultDistanceMetres, (_, _) => 0, 0.3);
            var (head, at) = Rests(Closed, wanted, x, 0, z, pitch);
            if (Enumerable.Range(1, 200).Select(n => Vector3.Lerp(head, at, n / 200f)).Any(p => Math.Max(Math.Abs(p.X), Math.Abs(p.Z)) < 1.1f && Math.Abs(p.X) + Math.Abs(p.Z) < 1.85f && p.Y is > 0.95f and < 3.1f))
            {
                wrongs.Add($"feet {x:0.00},{z:0.00} pitch {pitch:0}: {at - head}");
            }
        }

        wrongs.Take(20).ToList().ForEach(says.WriteLine);
        Assert.Empty(wrongs);
    }

    [Fact]
    public void ThroughAHouseItComesInWithoutBeingInIt()
    {
        var (walls, longest, was) = (new CameraAtWalls(), 0f, 0f);
        // With the back to the depot, which the camera was wanted on the other side of: at first there is nothing.
        const double X = -17.29;
        const double Z = -20;
        var head = new Vector3((float)X, (float)OutpostSlope.Height(X, Z) + 1.5f, (float)Z);
        var wanted = CameraRig.Pose(X, head.Y - 1.5, Z, 90, 0, 10, 20, (_, _) => double.NegativeInfinity, 0.3);
        for (var i = 0; i < 30; i++)
        {
            var pose = walls.Of(wanted, head, (from, to) => i == 0 ? 1 : Town.Free(from, to), i == 0 ? _ => false : Town.IsIn, false, 1 / 60.0, 10);
            var at = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
            Assert.False(i > 0 && InPlan(at, "depot"), $"picture {i}: {at - head}");
            (longest, was) = (Math.Max(longest, was), (at - head).Length());
        }

        Assert.InRange(longest, 15, 21);
        Assert.InRange(was, 1, 3);
    }

    [Theory]
    [InlineData("a post of the weigh house's roof", -13.3, 11.9, 1, 0)]
    [InlineData("the other", 2.3, 11.9, 1, 0)]
    [InlineData("a post at the lockers", -13.75, -24.7, 0, 1)]
    public void OneSeesPastThePlansPostsAndStandsInNone(string what, double x, double z, float east, float north)
    {
        var at = new Vector3((float)x, (float)OutpostSlope.Height(x, z) + 1.5f, (float)z);
        var by = new Vector3(east, 0, north);

        says.WriteLine($"{what}: {Drawn.Free(at - by, at + by):0.00}");
        Assert.InRange(Drawn.Free(at - by, at + by), 0, 0.9f);
        Assert.Equal(1f, Town.Free(at - by, at + by));
        // It is drawn a little thicker than the plan has it.
        Assert.True(Town.IsIn(at) && Town.IsIn(at + (0.26f * by)));
        Assert.False(Town.IsIn(at + (0.5f * by)));
    }

    // The head, and where the camera is when it has come to rest.
    private static (Vector3 Head, Vector3 At) Rests(OutpostSight sight, CameraPose wanted, double x, double ground, double z, double pitch)
    {
        var (head, walls, pose) = (new Vector3((float)x, (float)ground + 1.5f, (float)z), new CameraAtWalls(), wanted);
        for (var i = 0; i < 3; i++)
        {
            pose = walls.Of(wanted, head, (from, to) => sight.Free(from, to), sight.IsIn, false, 2, pitch);
        }

        return (head, new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z));
    }

    // What is broad and between two places, or nothing.
    private static string Between(Vector3 head, Vector3 at)
    {
        var many = 1 + (int)((at - head).Length() / 0.07f);
        var steps = Enumerable.Range(1, many).Select(i => Vector3.Lerp(head, at, i / (float)many));
        if (steps.Any(p => InPlan(p, null)))
        {
            return "the plan's";
        }

        if (Drawn.Free(head, at) >= 1)
        {
            return "";
        }

        var side = Vector3.Normalize(Vector3.Cross(at - head, Vector3.UnitY));
        var over = Vector3.Normalize(Vector3.Cross(side, at - head));
        return Broad(side) > 0.65f && Broad(over) > 0.65f ? $"what is drawn, {Broad(side):0.00} m broad and {Broad(over):0.00} m high" : "";

        // How far one must go to one side and the other for the first free way, in steps of 0.05 m.
        float Broad(Vector3 by) => 0.05f * new[] { 1, -1 }.Sum(sign => Enumerable.Range(1, 40).TakeWhile(i => Drawn.Free(head + (by * (sign * i * 0.05f)), at + (by * (sign * i * 0.05f))) < 1).Count());
    }

    // Whether a place is in something of the plan that is no post, 2 cm within its edges.
    private static bool InPlan(Vector3 at, string? of) => OutpostPlan.Solids.Any(s => s.Of != "mast" && (of is null || s.Of == of) && (s.Of == "wall" || Math.Max(s.On.WideCm, s.On.DeepCm) > 60)
        && 100 * at.X > s.On.WestCm + 2 && 100 * at.X < s.On.EastCm - 2 && 100 * at.Z > s.On.SouthCm + 2 && 100 * at.Z < s.On.NorthCm - 2 && at.Y < OutpostSlope.Height(at.X, at.Z) + (s.HighCm / 100.0) - 0.06);

    // How far the camera is from the head when it has come to rest; and nothing solid is between, nor as near as the nearest that is drawn.
    private static (double Metres, Vector3 At, string Wrong) Seen(OutpostSight sight, double x, double z, double ground, double heading, int kind)
    {
        // The plan's headings go from north towards east, and the match's from the other pole.
        var turned = 180 - heading;
        var wanted = kind == 0
            ? CameraRig.Pose(x, ground, z, turned, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, (_, _) => double.NegativeInfinity, 0.3)
            : Shoulder.Pose(x, ground, z, turned, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, kind == 1 ? 1 : -1, Shoulder.AtFirst, (_, _) => double.NegativeInfinity, 0.3);
        var head = new Vector3((float)x, (float)ground + 1.5f, (float)z);
        var walls = new CameraAtWalls();
        var pose = wanted;
        var drawn = sight == Town ? Drawn : sight;
        for (var i = 0; i < 8; i++)
        {
            pose = walls.Of(wanted, head, (from, to) => sight.Free(from, to), sight.IsIn, false, 0.5, CameraRig.DefaultPitchDegrees);
        }

        var at = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
        var where = $"at {x:0.0},{z:0.0} to {heading}, {kind}: {at - head}";
        var wrong = sight.Free(head, at) < 1 ? $"something is between {where}" : sight.IsIn(at) ? $"it stands in something {where}" : "";
        var ahead = Vector3.Normalize(new Vector3((float)pose.LookX, (float)pose.LookY, (float)pose.LookZ) - at);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var up = Vector3.Cross(right, ahead);
        foreach (var (toRight, toUp) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1), (0, 0) })
        {
            var corner = at + (Nearest * (ahead + (High * ((toRight * Wide * right) + (toUp * up)))));
            // In a post, that hides nobody, it may be: what is before the camera is then as well seen as from beside it. And where the plan has more than is drawn there is nothing to see.
            wrong = sight.Free(at, corner) < 1 && drawn.Free(at, corner) < 1 && drawn.Free(head, corner) < 1 ? $"the picture begins behind something {where}" : wrong;
        }

        // Whoever may stand there: the ground 15 m ahead of the player is in the picture everywhere, in the doors too.
        var land = head + new Vector3((float)(15 * Math.Sin(turned * Math.PI / 180)), -1.5f, (float)(-15 * Math.Cos(turned * Math.PI / 180)));
        wrong = CameraPicture.Of(pose, land, 75) is { Up: <= 0.5 } ? wrong : $"the land ahead is over the picture {where}";
        return ((at - head).Length(), at, wrong);
    }
}
