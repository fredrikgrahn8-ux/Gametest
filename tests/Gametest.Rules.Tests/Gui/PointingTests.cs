using System.Numerics;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Gui;

// What the pointer is on: the nearest thing on the line through it, when nothing hides it from the camera or from the character.
public class PointingTests
{
    // A window 648 pixels high that sees 75 degrees from its top to its bottom.
    private const float Pixel = 2 * 0.76733f / 648;

    private static readonly Pointed Somebody = new(PointedKind.Player, 7);
    private static readonly Pointed Another = new(PointedKind.Player, 8);
    private static readonly Vector3 Camera = new(0, 1.5f, 0);

    [Fact]
    public void ARayMeetsAnUprightBox()
    {
        var box = Person(Somebody, 0, -10);
        Assert.Equal(Somebody, At(Camera, new(0, 1.5f, -10), [box]));
        Assert.Equal(Somebody, At(Camera, new(0.34f, 0.05f, -9.65f), [box]));
        Assert.Equal(Somebody, At(Camera, new(-0.34f, 1.85f, -9.65f), [box]));
        Assert.Equal(Somebody, At(new(0, 12, -10), new(0, 0, -10), [box]));

        // The way can be of any length, and the box is not met behind the camera.
        Assert.Equal(Somebody, Pointing.At(Camera, new(0, 0, -0.01f), Pixel, [box], Level, NoWalls, Sees));
        Assert.Equal(default, Pointing.At(Camera, new(0, 0, 1), Pixel, [box], Level, NoWalls, Sees));
    }

    // A crate a metre wide and a hand deep: turned by 45 degrees its ends are where they are seen, and not where they would be unturned.
    [Fact]
    public void ATurnedBoxIsMetWhereItStands()
    {
        var turned = new PointedBox(Somebody, new(0, 0, -10), 2, 1, 0.1f, 45);
        var level = Camera with { Y = 0.5f };

        // Turned clockwise as a heading is, its right end is nearer to the camera and its left one farther off: seen from above both are 0.7 to the side.
        Assert.Equal(Somebody, At(level with { X = 0.6f, Z = 5 }, new(0.6f, 0.5f, -20), [turned]));
        Assert.Equal(default, At(level with { X = 0.9f, Z = 5 }, new(0.9f, 0.5f, -20), [turned]));
        Assert.Equal(Somebody, At(level with { X = 0.9f, Z = 5 }, new(0.9f, 0.5f, -20), [turned with { TurnDegrees = 0 }]));

        // From its side, and from the other: it goes from north-west to south-east.
        Assert.Equal(Somebody, At(new(-20, 0.5f, -9.4f), new(20, 0.5f, -9.4f), [turned]));
        Assert.Equal(Somebody, At(new(0.6f, 20, -9.4f), new(0.6f, 0, -9.4f), [turned]));
        Assert.Equal(default, At(new(-0.6f, 20, -9.4f), new(-0.6f, 0, -9.4f), [turned]));
    }

    [Fact]
    public void TheNearestOneIsIt()
    {
        PointedBox[] both = [Person(Another, 0, -20), Person(Somebody, 0, -10)];
        Assert.Equal(Somebody, At(Camera, new(0, 1.5f, -10), both));
        Assert.Equal(Somebody, At(Camera, new(0, 1.5f, -10), [both[1], both[0]]));
        Assert.Equal(Another, At(new(0, 1.5f, -30), new(0, 1.5f, -20), both));
    }

    [Fact]
    public void BesideItIsNothing()
    {
        var box = Person(Somebody, 0, -10);
        Assert.Equal(default, At(Camera, new(0.4f, 1.5f, -9.65f), [box]));
        Assert.Equal(default, At(Camera, new(0, 2, -9.65f), [box]));
        Assert.Equal(default, At(Camera, new(0, 1.5f, -10), []));
        Assert.Equal(PointedKind.Nothing, default(Pointed).Kind);
    }

    // 0.3 m at 60 m is two pixels wide.
    [Theory]
    [InlineData(6, true)]
    [InlineData(-6, true)]
    [InlineData(8, false)]
    [InlineData(-8, false)]
    public void WhatIsSmallIsAsWideAsFourteenPixels(float pixels, bool isIt)
    {
        var thing = new Pointed(PointedKind.Thing, 5);
        var box = new PointedBox(thing, new(0, 0, -60), 0.3f, 0.3f, 0.3f);
        var beside = pixels * Pixel * 60;
        Assert.Equal(isIt ? thing : default, At(Camera, new(beside, 0.15f, -60), [box]));
        Assert.Equal(isIt ? thing : default, At(Camera, new(0, 0.15f + beside, -60), [box]));

        // What is high and thin, as a buoy's post, is so sideways alone.
        var post = new PointedBox(thing, new(0, 0, -60), 0.2f, 2.3f, 0.2f);
        Assert.Equal(isIt ? thing : default, At(Camera, new(beside, 1, -60), [post]));
        Assert.Equal(default, At(Camera, new(0, 2.3f + (8 * Pixel * 60), -60), [post]));

        // And what looks larger is as large as it looks.
        Assert.Equal(Math.Abs(pixels) == 6 ? thing : default, At(Camera with { Z = -57 }, new(pixels * 0.02f, 0.15f, -60), [box]));
    }

    [Fact]
    public void AHillIsInTheWay()
    {
        PointedBox[] both = [Person(Somebody, 0, -30), Person(Another, 0, -5)];
        static float Hill(float x, float z) => z is < -10 and > -14 ? 2 : 0;
        Vector3 to = new(0, 1.5f, -30);
        Assert.Equal(default, At(Camera with { Z = -6 }, to, both, Hill));
        Assert.Equal(Somebody, At(Camera with { Z = -6 }, to, both));

        // From high up one sees over it.
        Assert.Equal(Somebody, At(new(0, 6, -6), to, both, Hill));

        // Where no ground is drawn there is none in the way.
        Assert.Equal(Somebody, At(Camera with { Z = -6 }, to, both, (_, _) => float.NaN));
    }

    // What the ray goes on to behind the one that is hidden is not said: it would tell that there is somebody.
    [Fact]
    public void AWallIsInTheWayAndWhatIsBehindIsNotSaid()
    {
        PointedBox[] both = [Person(Somebody, 0, -10), Person(Another, 0, -40)];
        foreach (var at in new[] { -3f, -9f })
        {
            var wall = Walls((new(-1, 0, at), new(1, 3, at + 0.2f)));
            Assert.Equal(default, At(Camera, new(0, 1.5f, -10), both, free: wall));
            Assert.Equal(Somebody, At(Camera with { X = 3 }, new(0.3f, 1.5f, -9.65f), both, free: Walls((new(-1, 0, at), new(-0.5f, 3, at + 0.2f)))));
        }

        // Far off too, where it is asked piece by piece, and right before somebody.
        Assert.Equal(default, At(Camera, new(0, 1.5f, -40), [both[1]], free: Walls((new(-1, 0, -39.5f), new(1, 3, -39.4f)))));
        Assert.Equal(Another, At(Camera, new(0, 1.5f, -40), [both[1]], free: Walls((new(-1, 0, -41), new(1, 3, -40.5f)))));
        Assert.Equal(Another, At(Camera, new(0, 1.5f, -40), [both[1]]));
    }

    // The character stands close to the silo's one side with somebody on the other. The camera behind the character sees them past the corner.
    [Fact]
    public void TheCameraSeesRoundTheCornerButTheCharacterDoesNot()
    {
        var solids = SolidWorld.Of(true, false, false);
        var (half, deep) = (Silo.WidthCm / 200f, Silo.DepthCm / 200f);
        var silo = Walls((new(-half, 0, -deep), new(half, 6, deep)));
        var (own, other, camera) = (new Vector3(0, 0, deep + 0.6f), new Vector3(half + 1, 0, -deep - 1), new Vector3(half + 1.5f, 2.5f, deep + 4));
        var box = Person(Somebody, other.X, other.Z);
        bool Character(Vector3 stands) => Pointing.IsInSight(solids, null, InWorld(stands), InWorld(other));

        Assert.Equal(1, silo(camera, other + Vector3.UnitY));
        Assert.Equal(default, At(camera, other + Vector3.UnitY, [box], free: silo, sees: _ => Character(own)));
        Assert.Equal(Somebody, At(camera, other + Vector3.UnitY, [box], free: silo, sees: _ => Character(own with { X = half + 2 })));
        Assert.False(Sees(own + (1.7f * Vector3.UnitY), box, Level, silo));
        Assert.True(Sees(new(half + 2, 1.7f, own.Z), box, Level, silo));

        static (int, int) InWorld(Vector3 at) => (Silo.XCm + (int)(at.X * 100), Silo.ZCm + (int)(at.Z * 100));
    }

    // Two in one line, the nearer one hidden from the character alone: that the pointer goes on to the other would tell that there is nobody before it.
    [Fact]
    public void BehindOneWhoIsNotSeenNobodyIsSaid()
    {
        PointedBox[] both = [Person(Somebody, 0, -10), Person(Another, 0, -20)];
        Assert.Equal(default, At(Camera, new(0, 1.5f, -10), both, sees: b => b.What == Another));
        Assert.Equal(Somebody, At(Camera, new(0, 1.5f, -10), both, sees: b => b.What == Somebody));

        // Nor when it is a thing far off that the line itself meets.
        var small = Small(-60);
        var low = Walls((new(-1, 0, -59), new(1, 0.35f, -58.9f)));
        Vector3 on = new(0, 0.15f, -60);
        Assert.Equal(small.What, At(Camera, on, [small, Person(Another, 0, -62)]));
        Assert.Equal(default, At(Camera, on, [small, Person(Another, 0, -62)], free: low));
        Assert.Equal(Another, At(Camera, on, [Person(Another, 0, -62)]));
    }

    // Beside what is small there is help to hit it, and none where the pointer is on somebody: a crate behind a wall would silence whoever stands in full sight behind it.
    [Fact]
    public void WhatTheLineMeetsGoesBeforeWhatOnlyTheHelpMeets()
    {
        var small = Small(-60);
        var low = Walls((new(-1, 0, -59), new(1, 0.35f, -58.9f)));
        Vector3 over = new(0, 0.5f, -60);
        PointedBox[] both = [small, Person(Another, 0, -70)];
        Assert.Equal(Another, At(Camera, over, both));
        Assert.Equal(Another, At(Camera, over, [both[1], both[0]]));
        Assert.Equal(Another, At(Camera, over, both, free: low));

        // With nobody there the help finds it, and of two such the nearer one; hidden it is nothing.
        Assert.Equal(small.What, At(Camera, over, [small]));
        Assert.Equal(small.What, At(Camera, over, [Small(-62) with { What = Another }, small]));
        Assert.Equal(default, At(Camera, over, [small, Small(-62) with { What = Another }], free: low));
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(100.1f, false)]
    public void BeyondAHundredMetresIsNothing(float metres, bool isIt)
    {
        var box = new PointedBox(Somebody, new(0, 0, -metres - 0.5f), 1, 2, 1);
        Assert.Equal(isIt ? Somebody : default, Pointing.At(new(0, 1, 0), -Vector3.UnitZ, Pixel, [box], Level, NoWalls, Sees));
    }

    // Its own walls are in the way of what is behind it and not of itself: what the walls are dressed in stands out a little from its box.
    [Fact]
    public void TheSiloItselfIsPointedAt()
    {
        var silo = new Pointed(PointedKind.Silo);
        var box = new PointedBox(silo, new(0, 0, -10), 3, 6, 3);
        var dressed = Walls((new(-1.8f, 0, -11.8f), new(1.8f, 6, -8.2f)));
        Assert.Equal(silo, At(Camera, new(0, 1.5f, -10), [box, Person(Somebody, 0, -14)], free: dressed));
        Assert.Equal(default, At(Camera, new(0, 1.5f, -10), [box], free: Walls((new(-3, 0, -5), new(3, 6, -4.8f)))));
        Assert.True(Sees(new(0, 1.7f, 0), box, Level, dressed));
    }

    // Under the roof of a house, or right behind something, one points at what is before one and not at what one stands in.
    [Fact]
    public void WhatTheCameraIsInsideIsNotPointedAt()
    {
        var around = new PointedBox(new(PointedKind.Place, (int)OutpostPlace.Counter), new(0, 0, 0), 4, 4, 4);
        Assert.Equal(Somebody, At(Camera, new(0, 1.5f, -10), [around, Person(Somebody, 0, -10)]));
        Assert.Equal(default, At(Camera, new(0, 1.5f, -10), [around]));
    }

    // A camera is high behind the character, and sees what lies close behind a low wall or a ridge: the character does not.
    [Fact]
    public void WhatTheEyesDoNotReachIsNotSeen()
    {
        var eyes = new Vector3(0, 1.7f, 0);
        var low = Walls((new(-5, 0, -9), new(5, 1.4f, -8.8f)));
        Assert.False(Sees(eyes, new(Somebody, new(0, 0, -10), 0.7f, 0.5f, 1.9f), Level, low));
        Assert.True(Sees(eyes, Person(Somebody, 0, -10), Level, low));
        Assert.False(Sees(eyes, new(Somebody, new(0, 0, -10), 0.7f, 0.5f, 1.9f), (_, z) => z is < -7 and > -9 ? 1 : 0, NoWalls));
        Assert.True(Sees(eyes, Person(Somebody, 0, 0), Level, NoWalls));

        // Under something that hides all but the legs one is seen, and behind what goes down to the ground not.
        Assert.True(Sees(eyes, Person(Somebody, 0, -20), Level, Walls((new(-5, 0.76f, -19), new(5, 6, -16)))));
        Assert.False(Sees(eyes, Person(Somebody, 0, -20), Level, Walls((new(-5, 0, -19), new(5, 6, -16)))));
    }

    // What is made of several boxes is seen when one of them is, and no other's box counts for it.
    [Fact]
    public void OneOfItsBoxesIsEnough()
    {
        var eyes = new Vector3(0, 1.7f, 0);
        PointedBox[] both = [Person(Somebody, 0, -10), Person(Somebody, 3, -10), Person(Another, 6, -10)];
        Assert.True(Pointing.IsSeenFrom(eyes, Somebody, both, Level, Walls((new(-1, 0, -5), new(0.5f, 4, -4.8f)))));
        Assert.False(Pointing.IsSeenFrom(eyes, Somebody, both, Level, Walls((new(-1, 0, -5), new(2, 4, -4.8f)))));
        Assert.False(Pointing.IsSeenFrom(eyes, new(PointedKind.Silo), both, Level, NoWalls));
    }

    // It is solid itself, and does not hide itself: the line of one who stands at any side of it is free to its middle.
    [Fact]
    public void TheSiloIsNotInItsOwnWay()
    {
        var solids = SolidWorld.Of(true, true, true);
        foreach (var (x, z) in new[] { (0, 1_000), (0, -1_000), (1_000, 0), (-1_000, 0), (700, 700), (0, (Silo.DepthCm / 2) + 30) })
        {
            var own = (Silo.XCm + x, Silo.ZCm + z);
            Assert.True(Pointing.IsInSight(solids, null, own, Pointing.SeenAt(new(PointedKind.Silo), (Silo.XCm, Silo.ZCm))));
        }
    }

    // The server has no ground outside the small world, and asks nothing there.
    [Fact]
    public void OutsideTheSmallWorldNothingIsSeen()
    {
        var solids = SolidWorld.Of(false, false);
        Assert.False(Pointing.IsInSight(solids, Ground.SmallWorld, (CoarseMap.HalfSizeCm, 0), (CoarseMap.HalfSizeCm + 1, 0)));
        Assert.True(Pointing.IsInSight(solids, Ground.SmallWorld, (CoarseMap.HalfSizeCm, 0), (CoarseMap.HalfSizeCm - 300, 0)));
    }

    private static PointedBox Small(float z) => new(new(PointedKind.Thing, 5), new(0, 0, z), 0.3f, 0.3f, 0.3f);

    private static PointedBox Person(Pointed who, float x, float z) => GuiPointed.Standing(who.Id, new(x, 0, z));

    private static float Level(float x, float z) => 0;

    private static float NoWalls(Vector3 from, Vector3 to) => 1;

    private static bool Sees(PointedBox box) => true;

    private static bool Sees(Vector3 eyes, PointedBox box, Func<float, float, float> ground, Func<Vector3, Vector3, float> free) => Pointing.IsSeenFrom(eyes, box.What, [box], ground, free);

    private static Pointed At(Vector3 from, Vector3 to, PointedBox[] boxes, Func<float, float, float>? ground = null, Func<Vector3, Vector3, float>? free = null, Func<PointedBox, bool>? sees = null) =>
        Pointing.At(from, to - from, Pixel, boxes, ground ?? Level, free ?? NoWalls, sees ?? Sees);

    // How far one comes from one place toward another before the first of some boxes.
    internal static Func<Vector3, Vector3, float> Walls(params (Vector3 Least, Vector3 Most)[] boxes) => (from, to) => boxes.Min(box =>
    {
        var (enters, leaves) = (0f, 1f);
        for (var i = 0; i < 3; i++)
        {
            var way = to[i] - from[i];
            if (way == 0)
            {
                leaves = from[i] < box.Least[i] || from[i] > box.Most[i] ? -1 : leaves;
                continue;
            }

            var (one, other) = ((box.Least[i] - from[i]) / way, (box.Most[i] - from[i]) / way);
            (enters, leaves) = (Math.Max(enters, Math.Min(one, other)), Math.Min(leaves, Math.Max(one, other)));
        }

        return enters <= leaves ? enters : 1;
    });
}
