using System.Numerics;
using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

/// <summary>The camera beside what is solid, among plain blocks. The player looks north, where z falls; what is behind is in the south.</summary>
public class CameraAtWallsTests
{
    private const double Frame = 1 / 60.0;

    // The corners of the nearest that the camera draws are so far from it: 0.05 m ahead, 75 degrees high, in a wide window.
    private const float Nearest = 0.1f;

    private static readonly Vector3 Head = new(0, 1.5f, 0);

    [Fact]
    public void WithNothingBehindItIsExactlyWhereItIsWanted()
    {
        var walls = new CameraAtWalls();

        foreach (var wanted in new[] { Usual(), Over(1), Over(-1), Usual(pitch: 60), Usual(pitch: -5), Usual(metres: 12) })
        {
            Assert.Equal(wanted, walls.Of(wanted, Head, Among(), false, Frame));
            Assert.Equal(wanted, walls.Of(wanted, Head, Among(Block(-50, 50, 0, 5, 14, 15)), false, Frame));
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
            var shelf = Block(-50, 50, 1.95f, 2.1f, away - 0.25f, away);
            foreach (var sight in new[] { Among(wall), Among(wall, shelf), Among(wall, Block(-50, 50, 2.8f, 3, -5, 9)) })
            {
                foreach (var wanted in new[] { Usual(), Over(1), Over(-1), Usual(pitch: 60), Usual(pitch: -5) })
                {
                    Assert.InRange(CameraPicture.Of(Still(wanted, sight), new Vector3(0, 1.8f, -0.12f), 75)!.Value.Up, -0.485, 0.5);
                }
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
                var at = walls.Of(Usual(), Head, wall, works, Frame);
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
            var at = Place(walls.Of(Moved(Usual(), step), Head + step, wall, false, Frame)) - step;
            Assert.InRange((at - (last ?? at)).Length(), 0, 0.3f);
            last = at;
        }
    }

    [Fact]
    public void WhoTurnsTheBackToTheWallSeesItComeInAndNoOtherJump()
    {
        var walls = new CameraAtWalls();
        var wall = Among(Block(-50, 50, 0, 6, 0.4f, 1));
        var last = Place(walls.Of(Usual(turned: -180), Head, wall, false, Frame));
        for (var turned = -178.0; turned < 180; turned += 2)
        {
            var at = Place(walls.Of(Usual(turned: turned), Head, wall, false, Frame));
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
            var at = Place(walls.Of(Usual(), Head, Among(), false, Frame));
            Assert.InRange((at - before).Length(), 0, 0.2f);
            before = at;
        }

        Assert.Equal(Usual(), walls.Of(Usual(), Head, Among(), false, Frame));
    }

    [Fact]
    public void WhatIsNoPostFromNearerIsNotBetween()
    {
        // Something hangs behind the player: the whole way goes past it, as past a post, and a shorter one does not.
        CameraAtWalls.Sight sight = (from, to) =>
        {
            var wall = Among(Block(-50, 50, 0, 1.2f, 3, 4))(from, to);
            return (to - from).Length() is < 3.5f and > 0.5f ? Math.Min(wall, 0.5) : wall;
        };

        var at = Place(Still(Usual(pitch: 0), sight));

        Assert.InRange((at - Head).Length(), 0, 2);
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
                Assert.Equal(rests, walls.Of(wanted, Head, Among(blocks), false, Frame));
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
                    var at = CameraPicture.Of(walls.Of(Over(-1), Head, Among(Block(-50, 50, 0, 6, away, 9)), works, Frame), new Vector3(0, 1.2f, 0), 75);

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
                var at = Place(walls.Of(Usual(pitch: pitch, turned: turned), Head, Among(blocks), false, Frame));

                Assert.Equal(1, Among(blocks)(Head, at));
                Assert.All(blocks, b => Assert.InRange(Away(b, at), Nearest, 100));
            }
        }
    }

    private static CameraPose Usual(double pitch = 26.565, double metres = 4.472, double turned = 0) => CameraRig.Pose(0, 0, 0, turned, 0, pitch, metres, (_, _) => 0, 0.3);

    private static CameraPose Over(double side) => Shoulder.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, side, Shoulder.AtFirst, (_, _) => 0, 0.3);

    private static CameraPose Moved(CameraPose pose, Vector3 by) => new(pose.X + by.X, pose.Y + by.Y, pose.Z + by.Z, pose.LookX + by.X, pose.LookY + by.Y, pose.LookZ + by.Z);

    private static Vector3 Place(CameraPose pose) => new((float)pose.X, (float)pose.Y, (float)pose.Z);

    // As it is when nobody has moved for two seconds.
    private static CameraPose Still(CameraPose wanted, CameraAtWalls.Sight sight, CameraAtWalls? walls = null, bool works = false)
    {
        walls ??= new CameraAtWalls();
        for (var i = 0; i < 120; i++)
        {
            walls.Of(wanted, Head, sight, works, Frame);
        }

        return walls.Of(wanted, Head, sight, works, Frame);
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
