using System.Numerics;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Camera;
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
    private static readonly OutpostSight Closed = OutpostSight.Of(SiloForm.Build(SiloState.Closed).Select(p => p.Mesh));

    /// <summary>The places that a player stands at with the back to something: from the town's middle, and which way the back is.</summary>
    [Theory]
    [InlineData("the shed's back", -26.81, 5, 90, 1.5)]
    [InlineData("the depot's wall", -17.29, -20, -90, 1.4)]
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

    // A post or a rail hides nobody: there is free sight on both sides of it, or over it and under it, no more than 0.6 m from each other.
    private static bool IsThin(OutpostSight sight, Vector3 from, Vector3 to)
    {
        var side = Vector3.Normalize(Vector3.Cross(to - from, Vector3.UnitY)) * 0.15f;
        var over = Vector3.Normalize(Vector3.Cross(side, to - from)) * 0.15f;
        return new[] { side, over }.Any(by => Enumerable.Range(1, 3).Any(i => sight.Free(from + (by * i), to + (by * i)) >= 1 && sight.Free(from + (by * (i - 4)), to + (by * (i - 4))) >= 1));
    }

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
        for (var i = 0; i < 8; i++)
        {
            pose = walls.Of(wanted, head, (from, to) => sight.Free(from, to), sight.IsIn, false, 0.5, CameraRig.DefaultPitchDegrees);
        }

        var at = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
        var where = $"at {x:0.0},{z:0.0} to {heading}, {kind}: {at - head}";
        var wrong = sight.Free(head, at) < 1 && !IsThin(sight, head, at) ? $"something is between {where}" : sight.IsIn(at) ? $"it stands in something {where}" : "";
        var ahead = Vector3.Normalize(new Vector3((float)pose.LookX, (float)pose.LookY, (float)pose.LookZ) - at);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var up = Vector3.Cross(right, ahead);
        foreach (var (toRight, toUp) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1), (0, 0) })
        {
            var corner = at + (Nearest * (ahead + (High * ((toRight * Wide * right) + (toUp * up)))));
            // In a post, that hides nobody, it may be: what is before the camera is then as well seen as from beside it.
            wrong = sight.Free(at, corner) < 1 && sight.Free(head, corner) < 1 ? $"the picture begins behind something {where}" : wrong;
        }

        // Whoever may stand there: the ground 15 m ahead of the player is in the picture everywhere, in the doors too.
        var land = head + new Vector3((float)(15 * Math.Sin(turned * Math.PI / 180)), -1.5f, (float)(-15 * Math.Cos(turned * Math.PI / 180)));
        wrong = CameraPicture.Of(pose, land, 75) is { Up: <= 0.5 } ? wrong : $"the land ahead is over the picture {where}";
        return ((at - head).Length(), at, wrong);
    }
}
