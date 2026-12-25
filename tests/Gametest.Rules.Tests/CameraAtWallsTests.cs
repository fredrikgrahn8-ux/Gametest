using System.Numerics;
using Gametest.Logic;
using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;
using Gametest.Rules.Protocol;
using Xunit.Abstractions;

namespace Gametest.Rules.Tests;

/// <summary>The camera beside what is solid, among plain blocks. The player looks north, where z falls; what is behind is in the south.</summary>
public class CameraAtWallsTests(ITestOutputHelper says)
{
    private const double Frame = 1 / 60.0;

    // The corners of the nearest that the camera draws are so far from it: 0.05 m ahead, 75 degrees high, in a wide window.
    private const float Nearest = 0.1f;

    private static readonly Vector3 Head = new(0, 1.5f, 0);

    // The blocks say themselves when one is inside them.
    private static readonly Predicate<Vector3> Nowhere = _ => false;

    [Fact]
    public void WithNothingBehindItIsExactlyWhereItIsWanted()
    {
        var walls = new CameraAtWalls();

        foreach (var wanted in new[] { Usual(), Over(1), Over(-1), Usual(pitch: 60), Usual(pitch: -5), Usual(metres: 12) })
        {
            Assert.Equal(wanted, walls.Of(wanted, Head, Among(), Nowhere, false, Frame, CameraRig.DefaultPitchDegrees));
            Assert.Equal(wanted, walls.Of(wanted, Head, Among(Block(-50, 50, 0, 5, 14, 15)), Nowhere, false, Frame, CameraRig.DefaultPitchDegrees));
        }
    }

    [Theory]
    [InlineData(0.31f)]
    [InlineData(0.5f)]
    [InlineData(0.9f)]
    [InlineData(1.6f)]
    public void WithTheBackToAWallItHasRoomAndIsNeitherInTheWallNorBehindIt(float away)
    {
        foreach (var wanted in new[] { Usual(), Over(1), Over(-1), Usual(pitch: -5), Usual(metres: 12) })
        {
            var at = Still(wanted, Among(Block(-50, 50, 0, 6, away, away + 1)));

            Assert.InRange(at.Z, -10, away - Nearest);
            Assert.InRange((Place(at) - Head).Length(), 1.4f, 13);
        }
    }

    [Fact]
    public void ItLooksTheSameWayOverTheGround()
    {
        foreach (var wanted in new[] { Usual(), Over(1), Over(-1), Usual(turned: 30) })
        {
            foreach (var away in new[] { 0.31f, 0.9f, 1.6f })
            {
                var at = Still(wanted, Among(Block(-50, 50, 0, 6, away, 9)));

                Assert.Equal(Math.Atan2(wanted.LookX - wanted.X, wanted.LookZ - wanted.Z), Math.Atan2(at.LookX - at.X, at.LookZ - at.Z), 4);
            }
        }
    }

    [Fact]
    public void WithTheBackToAWallTheLandIsSeenFarAheadAndWhoWorksSeesTheHands()
    {
        var wall = Among(Block(-50, 50, 0, 6, 0.31f, 1));
        foreach (var wanted in new[] { Usual(), Over(1), Over(-1) })
        {
            var stands = Still(wanted, wall);
            var works = Still(wanted, wall, works: true);

            // The ground 15 m ahead is in the picture, and then the hands before the chest are.
            Assert.InRange(CameraPicture.Of(stands, new Vector3(0, 0, -15), 75)!.Value.Up, 0, 0.5);
            Assert.InRange(CameraPicture.Of(works, new Vector3(0, 1.2f, -0.1f), 75)!.Value.Up, -0.5, 0);
        }
    }

    [Fact]
    public void TheOwnHatIsInThePictureHoweverNearTheWallIs()
    {
        foreach (var away in new[] { 0.31f, 0.4f, 0.6f, 0.9f, 1.2f, 1.6f })
        {
            var wall = Block(-50, 50, 0, 6, away, 9);
            foreach (var sight in new[] { Among(wall), Among(wall, Block(-50, 50, 2.8f, 3, -5, 9)) })
            {
                foreach (var wanted in new[] { Usual(), Over(1), Over(-1), Usual(pitch: 60) })
                {
                    Assert.InRange(CameraPicture.Of(Still(wanted, sight), new Vector3(0, 1.8f, -0.05f), 75)!.Value.Up, -0.485, 0.5);
                }
            }
        }
    }

    [Fact]
    public void WhereSomethingSticksOutOverTheHeadTheHatGivesWayToTheLand()
    {
        foreach (var away in new[] { 0.31f, 0.4f, 0.6f, 0.9f, 1.2f, 1.6f })
        {
            foreach (var least in new[] { 1.75f, 1.95f, 2.4f })
            {
                foreach (var wanted in new[] { Usual(), Over(1), Over(-1) })
                {
                    var at = Still(wanted, Among(Block(-50, 50, 0, 6, away, 9), Block(-50, 50, least, least + 0.2f, away - 0.4f, away)));
                    Assert.InRange(CameraPicture.Of(at, new Vector3(0, 0, -15), 75)!.Value.Up, 0, 0.5);
                }
            }
        }
    }

    [Fact]
    public void WhoIsDownAtAWallIsLookedDownAtTheSameWay()
    {
        foreach (var away in new[] { 0.31f, 0.4f, 0.6f, 0.9f, 1.2f, 1.6f })
        {
            // Who has turned the camera back to the wall that the body lies along.
            var lies = FallenBody.Of(new State(0, 0, 0), 1, [new Obstacle(-5000, (int)(100 * away), 5000, 900)]);
            foreach (var shelf in new[] { 1.75f, 1.95f, 5 })
            {
                var sight = Among(Block(-50, 50, 0, 6, away, 9), Block(-50, 50, shelf, shelf + 0.2f, away - 0.4f, away));
                var (walls, fallen, at) = (new CameraAtWalls(), new CameraOverFallen(), default(CameraPose));
                for (var i = 0; i < 120; i++)
                {
                    var (wanted, over) = fallen.Of(Usual(), Head, lies, sight, Frame);
                    at = walls.Of(wanted, over, sight, Nowhere, false, Frame, CameraRig.DefaultPitchDegrees);
                    Assert.InRange(at.LookZ - at.Z, -20, -0.1);
                }

                // The feet, that no wall hides.
                Assert.InRange(CameraPicture.Of(at, new Vector3(0, 0.15f, 0), 75)!.Value.Up, -0.5, 0.5);
            }
        }
    }

    [Fact]
    public void WhoLooksUpSeesTheHorizonOverThePlayerToo()
    {
        foreach (var away in new[] { 0.31f, 0.4f, 0.6f, 0.9f, 1.2f, 1.6f })
        {
            foreach (var works in new[] { false, true })
            {
                var walls = new CameraAtWalls();
                var wall = Among(Block(-50, 50, 0, 6, away, 9), Block(-50, 50, 1.95f, 2.15f, away - 0.25f, away));
                var last = Down(Still(Usual(), wall, walls, works));
                for (var pitch = CameraRig.DefaultPitchDegrees; pitch > -5; pitch--)
                {
                    // A quick hand: a degree in every picture.
                    var at = walls.Of(Usual(pitch: pitch), Head, wall, Nowhere, works, Frame, pitch);
                    Assert.InRange(Down(at) - last, -8, 1);
                    last = Down(at);
                }

                var up = Still(Usual(pitch: 0), wall, walls, works, 0);
                Assert.InRange(CameraPicture.Of(up, Place(up) + new Vector3(0, 0, -1000), 75)!.Value.Up, -0.25, 0.25);
            }
        }
    }

    [Fact]
    public void ThePictureDoesNotJumpUpOrDownWhenAWallComesNear()
    {
        foreach (var pitch in new[] { -5, 10, CameraRig.DefaultPitchDegrees, 60 })
        {
            var walls = new CameraAtWalls();
            var wall = Among(Block(-50, 50, 0, 6, 8, 9));
            double? last = null;
            for (var z = 0f; z < 7.69f; z += 5f / 60)
            {
                var step = new Vector3(0, 0, z);
                var down = Down(walls.Of(Moved(Usual(pitch: pitch), step), Head + step, wall, Nowhere, false, Frame, pitch));
                Assert.InRange(down - (last ?? down), -8, 8);
                last = down;
            }
        }
    }

    [Fact]
    public void ItTurnsToTheWorkAndBackWithNoJump()
    {
        var walls = new CameraAtWalls();
        var wall = Among(Block(-50, 50, 0, 6, 0.31f, 1));
        var last = Still(Usual(), wall, walls);
        foreach (var works in new[] { true, false })
        {
            for (var i = 0; i < 40; i++)
            {
                var at = walls.Of(Usual(), Head, wall, Nowhere, works, Frame, CameraRig.DefaultPitchDegrees);
                Assert.InRange(Math.Abs(at.LookZ - last.LookZ), 0, 0.15);
                last = at;
            }
        }

        Assert.Equal(Still(Usual(), wall).LookZ, last.LookZ, 6);
    }

    [Fact]
    public void WhatSticksOutFromTheWallOverTheHeadIsNoCeiling()
    {
        var shelf = Among(Block(-50, 50, 0, 6, 0.31f, 1), Block(-50, 50, 1.75f, 1.95f, 0.1f, 0.4f));

        foreach (var wanted in new[] { Usual(), Over(1), Over(-1) })
        {
            Assert.InRange((Place(Still(wanted, shelf)) - Head).Length(), 1.4f, 13);
        }
    }

    [Fact]
    public void InACornerItHasRoomToo()
    {
        var corner = Among(Block(-50, 50, 0, 6, 0.31f, 1), Block(0.31f, 1, 0, 6, -50, 50));

        foreach (var wanted in new[] { Usual(), Over(1), Over(-1), Usual(turned: 45), Usual(turned: -45) })
        {
            var at = Place(Still(wanted, corner));

            Assert.InRange(at.X, -10, 0.31f - Nearest);
            Assert.InRange(at.Z, -10, 0.31f - Nearest);
            Assert.InRange((at - Head).Length(), 1.4f, 13);
        }
    }

    [Fact]
    public void UnderALowRoofItTakesTheRoomThereIs()
    {
        var at = Still(Usual(), Among(Block(-50, 50, 0, 6, 0.31f, 1), Block(-50, 50, 2.6f, 3, -5, 1)));

        Assert.InRange(at.Y, 2.1, 2.6 - Nearest);
        Assert.InRange(at.Z, -1, 0.31 - Nearest);
    }

    [Fact]
    public void WhoWalksBackwardsToTheWallSeesNoJump()
    {
        var walls = new CameraAtWalls();
        var wall = Among(Block(-50, 50, 0, 6, 8, 9));
        Vector3? last = null;
        for (var z = 0f; z < 7.69f; z += 5f / 60)
        {
            var step = new Vector3(0, 0, z);
            var at = Place(walls.Of(Moved(Usual(), step), Head + step, wall, Nowhere, false, Frame, CameraRig.DefaultPitchDegrees)) - step;
            Assert.InRange((at - (last ?? at)).Length(), 0, 0.3f);
            last = at;
        }
    }

    [Fact]
    public void WhoTurnsTheBackToTheWallSeesItComeInAndNoOtherJump()
    {
        var walls = new CameraAtWalls();
        var wall = Among(Block(-50, 50, 0, 6, 0.4f, 1));
        var last = Place(walls.Of(Usual(turned: -180), Head, wall, Nowhere, false, Frame, CameraRig.DefaultPitchDegrees));
        for (var turned = -178.0; turned < 180; turned += 2)
        {
            var at = Place(walls.Of(Usual(turned: turned), Head, wall, Nowhere, false, Frame, CameraRig.DefaultPitchDegrees));
            var comesIn = Math.Max(0, (last - Head).Length() - (at - Head).Length());
            Assert.InRange((at - last).Length(), 0, comesIn + 0.35f);
            last = at;
        }
    }

    [Fact]
    public void AwayFromTheWallItComesDownAgainGentlyToWhereItIsWanted()
    {
        var walls = new CameraAtWalls();
        var before = Place(Still(Usual(), Among(Block(-50, 50, 0, 6, 0.31f, 1)), walls));
        for (var i = 0; i < 180; i++)
        {
            var at = Place(walls.Of(Usual(), Head, Among(), Nowhere, false, Frame, CameraRig.DefaultPitchDegrees));
            Assert.InRange((at - before).Length(), 0, 0.2f);
            before = at;
        }

        Assert.Equal(Usual(), walls.Of(Usual(), Head, Among(), Nowhere, false, Frame, CameraRig.DefaultPitchDegrees));
    }

    [Fact]
    public void WhoStandsStillSeesItComeToRest()
    {
        var chance = new Random(7);
        float In(double from, double to) => (float)(from + ((to - from) * chance.NextDouble()));
        for (var place = 0; place < 200; place++)
        {
            var blocks = Enumerable.Range(0, 12).Select(_ => (X: In(-3, 3), Y: In(-1, 3), Z: In(-3, 3))).Select(b => Block(b.X, b.X + In(0.2, 3), b.Y, b.Y + In(0.2, 4), b.Z, b.Z + In(0.2, 3)))
                .Where(b => Away(b, Head) > 0.29f).ToArray();
            var wanted = place % 2 == 0 ? Usual(pitch: In(-5, 60), turned: In(0, 360)) : Over(place % 4 == 1 ? 1 : -1);
            var walls = new CameraAtWalls();
            var rests = Still(wanted, Among(blocks), walls);
            for (var i = 0; i < 30; i++)
            {
                Assert.Equal(rests, walls.Of(wanted, Head, Among(blocks), Nowhere, false, Frame, CameraRig.DefaultPitchDegrees));
            }
        }
    }

    [Fact]
    public void OverAShoulderTheFigureGoesToTheMiddleAndNotToTheOtherSide()
    {
        foreach (var away in new[] { 0.31f, 0.4f, 0.6f, 0.9f, 1.2f, 1.6f })
        {
            foreach (var works in new[] { false, true })
            {
                var walls = new CameraAtWalls();
                for (var i = 0; i < 120; i++)
                {
                    var at = CameraPicture.Of(walls.Of(Over(-1), Head, Among(Block(-50, 50, 0, 6, away, 9)), Nowhere, works, Frame, CameraRig.DefaultPitchDegrees), new Vector3(0, 1.2f, 0), 75);

                    // Whoever writes beside the figure goes over to its other side at 0.07.
                    Assert.InRange(at?.Right ?? 0, -0.069, 0.5);
                }
            }
        }
    }

    [Fact]
    public void WhereverOneTurnsAmongBlocksNothingSolidIsBetweenNorAsNearAsTheNearestThatIsDrawn()
    {
        var chance = new Random(24);
        float In(double from, double to) => (float)(from + ((to - from) * chance.NextDouble()));
        for (var town = 0; town < 60; town++)
        {
            var blocks = Enumerable.Range(0, 12).Select(_ => (X: In(-5, 5), Y: In(-1, 3), Z: In(-5, 5))).Select(b => Block(b.X, b.X + In(0.7, 3), b.Y, b.Y + In(0.7, 4), b.Z, b.Z + In(0.7, 3)))
                // Nothing is as near as the player's own breadth.
                .Where(b => Away(b, Head) > 0.29f).ToArray();
            var walls = new CameraAtWalls();
            var pitch = In(-5, 60);
            for (var turned = 0; turned < 360; turned += 7)
            {
                var at = Place(walls.Of(Usual(pitch: pitch, turned: turned), Head, Among(blocks), Nowhere, false, 0.1, CameraRig.DefaultPitchDegrees));

                Assert.Equal(1, Among(blocks)(Head, at));
                // The tip of a corner may come in between two of the ways that it asks for.
                Assert.All(blocks, b => Assert.InRange(Away(b, at), Nearest / 10, 100));
            }
        }
    }

    [Theory]
    [InlineData(25, 4.472)]
    [InlineData(60, 4.472)]
    [InlineData(144, 4.472)]
    [InlineData(25, 12)]
    [InlineData(60, 12)]
    [InlineData(144, 12)]
    public void AWallThatComesBetweenIsSeenFromItsOtherSideForATenthOfASecondAtTheMost(int pictures, double metres)
    {
        foreach (var away in new[] { 0.31f, 0.4f, 1, 2.5f })
        {
            var wall = Among(Block(-50, 50, 0, 9, away, away + 0.1f));
            // It is there at once; one turns the back to it and away again, slowly and quickly; one walks along the end of it.
            var comes = Behind(pictures, _ => 0, t => t < 0.5 ? Among() : wall);
            Assert.InRange(comes, 1.0 / pictures, 0.101);
            foreach (var each in new[] { 0.1, 0.3, 1 })
            {
                Assert.InRange(Behind(pictures, t => 100 * Math.Abs(Math.IEEERemainder(t / each, 2)), _ => wall), 0, 0.101);
            }
        }

        // For how long, at the longest, it stands so that the wall is between, in three seconds.
        double Behind(int pictures, Func<double, double> turned, Func<double, CameraAtWalls.Sight> there)
        {
            var (walls, longest, now) = (new CameraAtWalls(), 0, 0);
            for (var i = 0; i < 3 * pictures; i++)
            {
                var (at, sight) = (i / (double)pictures, there(i / (double)pictures));
                var stands = Place(walls.Of(Usual(metres: metres, turned: turned(at)), Head, sight, Nowhere, false, 1.0 / pictures, CameraRig.DefaultPitchDegrees));
                now = sight(Head, stands) < 1 ? now + 1 : 0;
                longest = Math.Max(longest, now);
            }

            return longest / (double)pictures;
        }
    }

    [Fact]
    public void WhereItWouldStandInAPostItStandsBeforeIt()
    {
        var post = Block(-0.14f, 0.14f, 0, 5, 3.9f, 4.2f);
        // As a post is seen: one looks past it, and only from inside does one know of it.
        var at = Place(new CameraAtWalls().Of(Usual(), Head, Among(), p => Away(post, p) <= 0, false, Frame, CameraRig.DefaultPitchDegrees));

        Assert.InRange(at.Z, 3.6f, 3.9f);

        // Over the player, with a wall behind, too.
        var over = Block(-0.14f, 0.14f, 2.4f, 5, -0.3f, 0.3f);
        at = Place(Still(Usual(), Among(Block(-50, 50, 0, 6, 0.4f, 1)), new CameraAtWalls(), isIn: p => Away(over, p) <= 0));
        Assert.InRange(at.Y, 2, 2.4f);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(60)]
    [InlineData(144)]
    public void PastTheGapsOfAWallItGoesWithNoJumpButWhereItWouldStandInTheWall(int pictures)
    {
        foreach (var gap in new[] { 0.7f, 1, 2, 4 })
        {
            foreach (var behind in new[] { 0.4f, 1, 2, 3 })
            {
                foreach (var thick in new[] { 0.1f, 0.3f, 3 })
                {
                    var jump = Walk(pictures, isAll: false, Block(-9, -gap / 2, 0, 6, behind, behind + thick), Block(gap / 2, 9, 0, 6, behind, behind + thick));

                    // A tenth of a second for all of the way.
                    Assert.InRange(jump, 0, Math.Max(0.34f, 45f / pictures));
                }
            }
        }
    }

    // What the test before lets through, in metres: a free wall is as thin as it is, and the camera goes from one side of it to the other in one picture.
    [Theory]
    [InlineData(0.1f)]
    [InlineData(0.4f)]
    public void PastTheEndOfAFreeWallItGoesAsFarInOnePictureAsItMustToStandNowhereInIt(float thick)
    {
        foreach (var behind in new[] { 0.4f, 1.5f, 3f })
        {
            var most = Walk(144, isAll: true, Block(0, 9, 0, 6, behind, behind + thick));

            says.WriteLine($"{thick} m thick, {behind} m behind: {most:0.00} m in one picture");
            Assert.InRange(most, 0, thick + 1.2f);
        }
    }

    [Fact]
    public void WhoStandsStillAtAWallAsksForLittle()
    {
        var asked = 0;
        var wall = Among(Block(-50, 50, 0, 6, 0.31f, 1));
        CameraAtWalls.Sight sight = (from, to) =>
        {
            asked++;
            return wall(from, to);
        };
        var walls = new CameraAtWalls();
        Still(Usual(), sight, walls);
        asked = 0;

        walls.Of(Usual(), Head, sight, Nowhere, false, Frame, CameraRig.DefaultPitchDegrees);

        Assert.InRange(asked, 1, 70);
    }

    // Walks 5 m a second to the side past what is behind, and says how far the camera went in one picture at the most, but for the walking: all told, or without the pictures in which it goes past a place where it may not stand.
    private static float Walk(int pictures, bool isAll, params (Vector3 Least, Vector3 Most)[] blocks)
    {
        var sight = Among(blocks);
        var walls = new CameraAtWalls();
        var (most, last) = (0f, default(Vector3?));
        for (var x = -4f; x < 4; x += 5f / pictures)
        {
            var step = new Vector3(x, 0, 0);
            var off = Place(walls.Of(Moved(Usual(), step), Head + step, sight, Nowhere, false, 1.0 / pictures, CameraRig.DefaultPitchDegrees)) - Head - step;
            if (last is { } was && (off - was).Length() > most && (isAll || !GoesPastWhereItMayNotStand(blocks, Head + step, off, was.Length(), 4.5f * 10 / pictures)))
            {
                most = (off - was).Length();
            }

            last = off;
        }

        return most;
    }

    // This lets jumps of any length through: every picture in which the camera, from as far out as it was to a picture's way nearer or farther, meets a place within 0.16 m of a block. At the end of a free wall that is each picture in which it changes sides.
    private static bool GoesPastWhereItMayNotStand((Vector3 Least, Vector3 Most)[] blocks, Vector3 head, Vector3 goes, float was, float step) => Enumerable.Range(0, 1 + (int)Math.Ceiling(Math.Max(0.3f, step) / 0.05f))
        .Select(i => head + (Vector3.Normalize(goes) * (was + (Math.Sign(goes.Length() - was) * i * 0.05f)))).Any(at => blocks.Any(b => Away(b, at) < 0.16f));

    private static CameraPose Usual(double pitch = 26.565, double metres = 4.472, double turned = 0) => CameraRig.Pose(0, 0, 0, turned, 0, pitch, metres, (_, _) => 0, 0.3);

    private static CameraPose Over(double side) => Shoulder.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, side, Shoulder.AtFirst, (_, _) => 0, 0.3);

    private static CameraPose Moved(CameraPose pose, Vector3 by) => new(pose.X + by.X, pose.Y + by.Y, pose.Z + by.Z, pose.LookX + by.X, pose.LookY + by.Y, pose.LookZ + by.Z);

    private static Vector3 Place(CameraPose pose) => new((float)pose.X, (float)pose.Y, (float)pose.Z);

    // How steeply down it looks, in degrees.
    private static double Down(CameraPose at) => Math.Atan2(at.Y - at.LookY, Math.Sqrt(((at.LookX - at.X) * (at.LookX - at.X)) + ((at.LookZ - at.Z) * (at.LookZ - at.Z)))) * 180 / Math.PI;

    // As it is when nobody has moved for two seconds.
    private static CameraPose Still(CameraPose wanted, CameraAtWalls.Sight sight, CameraAtWalls? walls = null, bool works = false, double? pitch = null, Predicate<Vector3>? isIn = null)
    {
        walls ??= new CameraAtWalls();
        for (var i = 0; i < 120; i++)
        {
            walls.Of(wanted, Head, sight, isIn ?? Nowhere, works, Frame, pitch ?? CameraRig.DefaultPitchDegrees);
        }

        return walls.Of(wanted, Head, sight, isIn ?? Nowhere, works, Frame, pitch ?? CameraRig.DefaultPitchDegrees);
    }

    private static (Vector3 Least, Vector3 Most) Block(float west, float east, float low, float high, float north, float south) => (new(west, low, north), new(east, high, south));

    private static float Away((Vector3 Least, Vector3 Most) block, Vector3 at) => (at - Vector3.Clamp(at, block.Least, block.Most)).Length();

    private static CameraAtWalls.Sight Among(params (Vector3 Least, Vector3 Most)[] blocks) => (from, to) => blocks.Select(b => Reaches(b, from, to - from)).Append(1).Min();

    // The share of the way that is gone where it comes in to a block.
    private static double Reaches((Vector3 Least, Vector3 Most) block, Vector3 from, Vector3 way)
    {
        var (enters, leaves) = (0f, 1f);
        for (var i = 0; i < 3; i++)
        {
            if (Math.Abs(way[i]) < 1e-9f)
            {
                if (from[i] < block.Least[i] || from[i] > block.Most[i])
                {
                    return 1;
                }

                continue;
            }

            var (one, other) = ((block.Least[i] - from[i]) / way[i], (block.Most[i] - from[i]) / way[i]);
            (enters, leaves) = (Math.Max(enters, Math.Min(one, other)), Math.Min(leaves, Math.Max(one, other)));
        }

        return enters <= leaves ? enters : 1;
    }
}
