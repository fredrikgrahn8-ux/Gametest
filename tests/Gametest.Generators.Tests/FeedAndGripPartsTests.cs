using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What makes the library's own feeds and grips what they are, on both weapons and in all sizes that are asked; that they fit and come out is asked of every feed in <see cref="CarbineRules"/>.</summary>
public class FeedAndGripPartsTests
{
    private const float Millimetre = 0.001f;

    private static readonly (WeaponFrame Frame, WeaponSize Size)[] Asked =
        [.. CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size)))];

    private static Dictionary<string, TargetPart> Bodies(WeaponFrame frame, WeaponSize size, params string[] keys) =>
        frame.Assemble(size, CarbineParts.Stored(keys)).ToDictionary(b => b.Name);

    private static MeshGeometry.Solid Solid(TargetPart body) => new(body.Mesh);

    private static MeshGeometry.Solid Moved(MeshGeometry.Solid solid, Vector3 by) =>
        new(solid.Triangles.Select(t => new MeshGeometry.Triangle(t.A + by, t.B + by, t.C + by)));

    /// <summary>In the usual size every one of them goes with every other part, on both weapons, but for what the outlines already said.</summary>
    [Fact]
    public void EachFitsEveryPartInTheUsualSize()
    {
        foreach (var frame in CarbineLibrary.AllFrames)
        {
            var fit = new CarbineFit(frame, frame.Range.Usual);
            foreach (var part in CarbineLibrary.All.Where(p => p.Slot is CarbineSlot.Feed or CarbineSlot.Grip))
            {
                Assert.All(CarbineLibrary.All.Where(p => p.Slot != part.Slot), other => Assert.Equal(Told(frame, part, other), fit.WhyNot(other.Slot == CarbineSlot.Grip ? CarbineMixes.With(other).With(part) : CarbineMixes.With(part).With(other))));
            }
        }
    }

    /// <summary>What the bench says of a feed or a grip with another part where they cannot be together, or null.</summary>
    private static string? Told(WeaponFrame frame, CarbinePart part, CarbinePart other)
    {
        var (keys, rear) = (new[] { part.Key, other.Key }, "feed-rear");
        return keys switch
        {
            _ when keys.Contains(rear) && frame != CarbineTarget.Frame => "the bolt is pulled back by hand, and goes only 84 mm: too short to fetch a cartridge from behind the grip",
            _ when keys.Contains(rear) && keys.Contains("grip-thumb") => "the thumb-hole grip is in the way of the rear magazine",
            ["feed-tray", "sight-telescope"] => "the telescope is in the way of the top tray",
            ["grip-thumb", "stock-hook" or "stock-solid" or "stock-precise"] => $"the thumb-hole grip is one piece with the stock, and the {other.Name} has nothing for it to run into",
            _ => null,
        };
    }

    /// <summary>The guard round the trigger has no end that is seen, whatever grip it ends in and however far that leans.</summary>
    [Fact]
    public void TheTriggerGuardEndsInsideEveryGrip()
    {
        foreach (var (frame, size) in CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Ends(frame).Select(size => (frame, size))))
        {
            foreach (var grip in CarbineLibrary.In(CarbineSlot.Grip))
            {
                var bodies = Bodies(frame, size, grip.Key);
                var end = Solid(bodies["trigger guard"]).Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Distinct().OrderBy(p => p.X).Take(4).ToArray();
                var inside = grip.Build(frame.Layout(size)).SelectMany(b => MeshGeometry.Pieces(b.Mesh)).Select(p => new MeshGeometry.Solid(p)).ToArray();
                Assert.All(end, p => Assert.True(inside.Any(solid => MeshGeometry.Inside(solid, p)), $"the guard's end is outside the {grip.Name} on the {frame.Name}: {size}"));
            }
        }
    }

    /// <summary>Of the two magazines side by side each comes out by itself, along its own way, past everything but the mouth it sits in, and past the other.</summary>
    [Fact]
    public void EachOfThePairIsDrawnOutAlongItsOwnWay()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-pair");
            string[] moving = ["pair magazines", "pair soles"];
            var pieces = moving.SelectMany(name => MeshGeometry.Pieces(bodies[name].Mesh)).Select(p => new MeshGeometry.Solid(p)).ToArray();
            var still = bodies.Values.Where(b => !moving.Contains(b.Name)).Select(b => (b.Name, Solid: Solid(b))).ToArray();
            foreach (var side in new[] { -1, 1 })
            {
                bool Own(MeshGeometry.Solid piece) => side * (piece.Box.Min.Z + piece.Box.Max.Z) > 0;
                var (mine, others) = (pieces.Where(Own).ToArray(), pieces.Where(p => !Own(p)).ToArray());
                Assert.Equal(5, mine.Length);
                for (var far = 6; far <= 60; far += 6)
                {
                    var drawn = mine.Select(p => Moved(p, CarbinePair.Way(side).ToVector3() * far * Millimetre)).ToArray();
                    Assert.All(drawn, p => Assert.All(others, o => Assert.False(MeshGeometry.Meet(p, o), $"they meet {far} mm out: {size}")));
                    Assert.All(still, o => Assert.True(
                        (o.Name is "magazine well" or "pair catches" && far < 48) || drawn.All(p => !MeshGeometry.Meet(p, o.Solid)), $"the {o.Name} is in the way {far} mm out on side {side}: {size}"));
                }
            }
        }
    }

    /// <summary>It is as thick as the cartridges are long and no more, so that it lies flat against the body; but for the wing that winds it.</summary>
    [Fact]
    public void TheDrumIsThinAndItsWingIsOnTheLeft()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-drum");
            var (drum, key) = (Solid(bodies["drum"]).Box, Solid(bodies["drum key"]).Box);
            Assert.InRange((drum.Max.Z - drum.Min.Z) * 1000, 54, 60);
            Assert.True(key.Min.Z < drum.Min.Z - 7 * Millimetre && key.Max.Z < drum.Max.Z + 4 * Millimetre);
        }
    }

    /// <summary>Straight from the side every cartridge in the rack is seen, between the channel and the rail and ahead of that.</summary>
    [Fact]
    public void TheCartridgesInTheRackAreSeen()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-rack").ToDictionary(b => b.Key, b => Solid(b.Value));
            foreach (var name in new[] { "rack cartridges", "rack bullets" })
            {
                foreach (var one in MeshGeometry.Pieces(Bodies(frame, size, "feed-rack")[name].Mesh).Select(p => new MeshGeometry.Solid(p)))
                {
                    // Somewhere along it, from both sides.
                    Assert.All(new[] { 1f, -1f }, side => Assert.Contains(Enumerable.Range(1, 9), step =>
                    {
                        var at = Vector3.Lerp(one.Box.Min, one.Box.Max, step / 10f) with { Y = (one.Box.Min.Y + one.Box.Max.Y) / 2, Z = side };
                        float First(MeshGeometry.Solid solid) => MeshGeometry.Crossings(solid, at, -side * Vector3.UnitZ).DefaultIfEmpty(9).Min();
                        var own = First(one);
                        return own < 9 && bodies.All(b => b.Key == name || First(b.Value) > own);
                    }));
                }
            }
        }
    }

    /// <summary>From the left the magazine rises over the arm, and under the receiver there is nothing but the cover.</summary>
    [Fact]
    public void TheMagazineFromTheLeftRisesAndLeavesTheUndersideFree()
    {
        foreach (var (frame, size) in Asked)
        {
            var side = Solid(Bodies(frame, size, "feed-side")["side magazine"]).Box;
            Assert.True(side.Max.Z < -20 * Millimetre);
            Assert.True(side.Min.Y > -size.ReceiverHeightMm / 2f * Millimetre, $"it hangs under the receiver: {size}");
            Assert.True(side.Max.Y > 45 * Millimetre);
        }
    }

    /// <summary>A gloved finger is some 25 mm thick, and has room ahead of the grip inside the strap also on the shortest receiver.</summary>
    [Fact]
    public void TheStrapLeavesRoomForAGlove()
    {
        foreach (var (frame, size) in Asked)
        {
            var (bodies, hand) = (Bodies(frame, size, "grip-guarded"), frame.Layout(size).Measures.GripHand);
            var from = new Vector3(hand.X, hand.Y - 8, 0.3f) * Millimetre;
            var grip = MeshGeometry.Crossings(Solid(bodies["grip"]), from, Vector3.UnitX)[0];
            var strap = MeshGeometry.Crossings(Solid(bodies["knuckle strap"]), from, Vector3.UnitX)[0];
            Assert.True(strap - grip > 34 * Millimetre, $"{(strap - grip) * 1000} mm: {size}");
        }
    }

    /// <summary>The bench's slider for the magazine does something with every feed but those that say that they keep their length.</summary>
    [Fact]
    public void ALongerMagazineIsAskedOfEveryFeedThatDoesNotKeepItsLength() => Assert.All(
        from frame in CarbineLibrary.AllFrames from feed in CarbineLibrary.In(CarbineSlot.Feed) select (frame, feed), asked =>
        {
            string Form(int length) => string.Join(' ', asked.feed.Build(asked.frame.Layout(asked.frame.Range.Usual with { MagazineMm = length })).Select(b => MeshAssert.Hash(b.Mesh)));
            var (least, usual, most) = (Form(asked.frame.Range.Least.MagazineMm), Form(asked.frame.Range.Usual.MagazineMm), Form(asked.frame.Range.Most.MagazineMm));
            Assert.Equal(asked.feed.Feeding!.KeepsItsLength, least == usual);
            Assert.Equal(asked.feed.Feeding.KeepsItsLength, least == most);
        });

    /// <summary>From above every cartridge in the tray is seen, and one lies half turned in the round end; and all of it is under the line of sight.</summary>
    [Fact]
    public void TheTrayIsSeenIntoFromAboveAndLiesUnderTheLineOfSight()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-tray").Where(b => b.Key.StartsWith("tray", StringComparison.Ordinal)).ToDictionary(b => b.Key, b => Solid(b.Value));
            var cases = MeshGeometry.Pieces(Bodies(frame, size, "feed-tray")["tray cartridges"].Mesh).Select(p => new MeshGeometry.Solid(p)).ToArray();
            Assert.Single(cases, c => c.Box.Max.X - c.Box.Min.X > 25 * Millimetre && c.Box.Max.Z - c.Box.Min.Z > 25 * Millimetre);
            Assert.All(cases, one => Assert.Contains(Enumerable.Range(1, 9), step =>
            {
                var at = Vector3.Lerp(one.Box.Min, one.Box.Max, step / 10f) with { Y = 1 };
                float First(MeshGeometry.Solid solid) => MeshGeometry.Crossings(solid, at, -Vector3.UnitY).DefaultIfEmpty(9).Min();
                return First(one) < 9 && bodies.All(b => b.Key == "tray cartridges" || First(b.Value) > First(one));
            }));
            Assert.True(bodies.Values.Max(b => b.Box.Max.Y) * 1000 < frame.Layout(size).Top + 30, $"it stands high: {size}");
            Assert.True(bodies["tray hook"].Box.Max.X * 1000 < frame.Layout(size).Measures.SupportHand.X + 12, $"the hook is under the thumb: {size}");
        }
    }

    /// <summary>The tube is closed but for its slits, slim and close under the weapon, and ends well behind the hand at the handguard, whose point is where it was.</summary>
    [Fact]
    public void TheScrewIsClosedAndLeavesTheHandItsPlace()
    {
        foreach (var (frame, size) in Asked)
        {
            var (bodies, m) = (Bodies(frame, size, "feed-screw"), frame.Layout(size));
            // What is seen of the cartridges is in the slits, and stands out no further than their rims.
            Assert.True(Solid(bodies["screw cartridges"]).Box.Max.Z < Solid(bodies["screw windows"]).Box.Max.Z);
            Assert.True(Solid(bodies["screw cap"]).Box.Max.X * 1000 < m.Measures.SupportHand.X - 50, $"the cap is at the hand: {size}");
            Assert.True(Solid(bodies["screw tube"]).Box.Min.Y * 1000 > -m.Top - 60, $"it hangs low: {size}");
        }
    }

    /// <summary>Three strips wait on the right, one is on its way under the receiver, and one with empty cases has come out on the left: five in each.</summary>
    [Fact]
    public void ThreeStripsWaitOneGoesThroughAndOneIsSpent()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-strips");
            MeshGeometry.Solid[] Pieces(string name) => [.. MeshGeometry.Pieces(bodies[name].Mesh).Select(p => new MeshGeometry.Solid(p))];
            Assert.Equal((15, 15, 10, 5), (Pieces("waiting cartridges").Length, Pieces("waiting bullets").Length, Pieces("strip cartridges").Length, Pieces("strip bullets").Length));
            Assert.All(Pieces("waiting cartridges"), c => Assert.True(c.Box.Min.Z > 20 * Millimetre));
            // The empty ones have no bullet, and most of them are out from under the weapon.
            Assert.Equal(5, Pieces("strip cartridges").Count(c => c.Box.Max.Z < Pieces("strip bullets").Min(b => b.Box.Min.Z)));
            Assert.True(Solid(bodies["spent strip"]).Box.Min.Z < -60 * Millimetre && Solid(bodies["strip pusher"]).Box.Max.Z > 100 * Millimetre);
        }
    }

    /// <summary>
    /// The slits of the rear magazine are in its lower end, under where the forearm goes past, so that it is seen to be a magazine; and it reaches further down than the grip.
    /// </summary>
    [Fact]
    public void TheRearMagazineIsSeenUnderTheArm()
    {
        foreach (var size in Asked.Where(a => a.Frame == CarbineTarget.Frame).Select(a => a.Size))
        {
            var (bodies, m) = (Bodies(CarbineTarget.Frame, size, "feed-rear"), CarbineTarget.Frame.Layout(size));
            var (foot, slits, grip) = (Solid(bodies["rear magazine foot"]).Box, Solid(bodies["rear magazine slits"]).Box, Solid(bodies["grip"]).Box);
            Assert.True(foot.Min.Y < grip.Min.Y - 5 * Millimetre, $"it ends over the grip's foot: {size}");
            Assert.True(slits.Max.Y * 1000 < m.Measures.GripHand.Y + 20, $"the slits are up behind the hand: {size}");
            Assert.True(foot.Max.X * 1000 < m.Places.GripX - 40, $"it is where the hand is: {size}");
        }
    }

    /// <summary>With the cell there is nothing left that a cartridge needs: no port, no handle, no brass but the contacts, and nothing that shines.</summary>
    [Fact]
    public void TheCellIsThePackAndItsContactsTouchTheSockets()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-cell");
            var pack = CellPack.Build(default).ToDictionary(b => b.Name);
            Assert.Equal(CellPack.Bodies.Order(), pack.Keys.Order());
            // The same thing wherever it is.
            Assert.All(CellPack.Bodies, name => Assert.Equal(pack[name].Mesh.Indices, bodies[name].Mesh.Indices));
            Assert.Equal(["cell contacts", "socket contacts"], bodies.Values.Where(b => b.Treatment == Treatment.Brass).Select(b => b.Name).Order());
            var plates = MeshGeometry.Pieces(bodies["cell contacts"].Mesh).Select(p => new MeshGeometry.Solid(p)).ToArray();
            var springs = MeshGeometry.Pieces(bodies["socket contacts"].Mesh).Select(p => new MeshGeometry.Solid(p)).ToArray();
            Assert.Equal((4, 4), (plates.Length, springs.Length));
            Assert.All(plates, plate => Assert.Single(springs, spring => MeshGeometry.Meet(plate, spring)));
        }
    }

    /// <summary>One piece with the stock: of the same stuff whatever that is, and round a hole that a gloved thumb and the web of the hand go through.</summary>
    [Fact]
    public void TheThumbsHoleGoesThroughAndIsOfTheStocksOwnStuff()
    {
        foreach (var (frame, size) in Asked)
        {
            var m = frame.Layout(size);
            foreach (var (key, made) in new[] { ("stock-wooden", Treatment.Wood), ("stock-smooth", Treatment.Painted) })
            {
                var parts = CarbineParts.Stored(key, "grip-thumb");
                var bodies = frame.Assemble(size, parts, CarbineLibrary.FindFinish("finish-green"));
                Assert.All(bodies.Where(b => b.Name is "grip" or "grip bow"), b => Assert.Equal(made, b.Treatment));
                // A rod as thick as a glove, straight through behind the grip.
                var y = -m.Top - 35;
                var x = 1000 * MeshAssert.Positions(bodies.Single(b => b.Name == "grip").Mesh).Where(p => p.Y * 1000 > y - 34).Min(p => p.X) - 17;
                var thumb = new MeshGeometry.Solid(CarbinePlainParts.Box(new(x - 16, x + 16, y - 15, y + 15, 60)));
                Assert.Equal("", string.Join(", ", bodies.Where(b => MeshGeometry.Pieces(b.Mesh).Any(p => MeshGeometry.Meet(new(p), thumb))).Select(b => $"{b.Name}: {size}")));
            }
        }
    }

    /// <summary>Where a bolt goes back and forth there is nothing of a feed or a grip, though nobody sees it there.</summary>
    [Fact]
    public void NothingIsInTheBoltsWay()
    {
        foreach (var (frame, size) in Asked)
        {
            foreach (var part in CarbineLibrary.All.Where(p => p.Slot is CarbineSlot.Feed or CarbineSlot.Grip && p.Key is not ("feed-box" or "feed-cell")))
            {
                var bolt = Solid(Bodies(frame, size, "feed-box")["bolt"]);
                var way = new MeshGeometry.Solid(CarbinePlainParts.Box(new(1000 * bolt.Box.Min.X - 40, 1000 * bolt.Box.Max.X, 1000 * bolt.Box.Min.Y + 3, 1000 * bolt.Box.Max.Y - 3, 1000 * bolt.Box.Min.Z + 3, 1000 * bolt.Box.Max.Z - 3)));
                Assert.All(part.Build(frame.Layout(size)), b => Assert.False(MeshGeometry.Meet(Solid(b), way), $"the {b.Name} is in the bolt's way on the {frame.Name}: {size}"));
            }
        }
    }

    /// <summary>What goes through a thin thing does not come out at its sides, as a rivet through a strip that is no wider than the two of them.</summary>
    [Fact]
    public void TheStrapsRivetsAreWithinTheTriggersGuard()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "grip-guarded");
            var guard = Solid(bodies["trigger guard"]).Box;
            var rivets = MeshGeometry.Pieces(bodies["knuckle strap screws"].Mesh).Select(p => new MeshGeometry.Solid(p).Box).Where(b => b.Max.X > guard.Min.X + 30 * Millimetre).ToArray();
            Assert.Equal(2, rivets.Length);
            Assert.All(rivets, r => Assert.True(r.Min.Z > guard.Min.Z + 0.3f * Millimetre && r.Max.Z < guard.Max.Z - 0.3f * Millimetre, $"it stands out at the guard's side on the {frame.Name}: {size}"));
        }
    }

    /// <summary>What holds a magazine is in it or under something of it: the side magazine's latch has its nose in the magazine, and each of the pair stands with a tooth on its own catch.</summary>
    [Fact]
    public void TheCatchesHoldWhatTheyAreFor()
    {
        foreach (var (frame, size) in Asked)
        {
            var (side, pair) = (Bodies(frame, size, "feed-side"), Bodies(frame, size, "feed-pair"));
            Assert.True(MeshGeometry.Pieces(side["side latch"].Mesh).Any(p => MeshGeometry.Pieces(side["side magazine"].Mesh).Any(m => MeshGeometry.Meet(new(p), new(m)))), $"the latch does not reach the side magazine: {size}");
            var catches = Solid(pair["pair catches"]);
            foreach (var way in new[] { -1, 1 })
            {
                // Drawn a little out, it is stopped.
                var magazine = MeshGeometry.Pieces(pair["pair magazines"].Mesh).Select(p => Moved(new(p), CarbinePair.Way(way).ToVector3() * 3 * Millimetre)).Where(p => way * (p.Box.Min.Z + p.Box.Max.Z) > 0);
                Assert.True(magazine.Any(m => MeshGeometry.Meet(m, catches)), $"nothing holds the one on side {way}: {size}");
            }
        }
    }

    /// <summary>The two are spread so far that a hand gets round each, and the rocker lies against the front of the well, with a pad before each mouth: the one that feeds is down.</summary>
    [Fact]
    public void ThePairIsSpreadAndTheRockerIsBeforeBothMouths()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-pair");
            var soles = MeshGeometry.Pieces(bodies["pair soles"].Mesh).Select(p => new MeshGeometry.Solid(p).Box).OrderBy(b => b.Min.Z).ToArray();
            Assert.True(soles[1].Min.Z - soles[0].Max.Z > 35 * Millimetre, $"no fingers go between them: {size}");
            var (well, rocker) = (Solid(bodies["magazine well"]).Box, MeshGeometry.Pieces(bodies["pair rocker"].Mesh).Select(p => new MeshGeometry.Solid(p).Box).ToArray());
            var (left, right) = (rocker.MinBy(b => b.Min.Z), rocker.MaxBy(b => b.Max.Z));
            var mouths = MeshGeometry.Pieces(bodies["pair magazines"].Mesh).Select(p => new MeshGeometry.Solid(p).Box).ToArray();
            Assert.True(rocker.Min(b => b.Min.X) < well.Max.X + 3 * Millimetre && rocker.Min(b => b.Min.X) > well.Max.X - Millimetre, $"it is not against the well: {size}");
            Assert.True(right.Min.Y < left.Min.Y - 4 * Millimetre, $"neither is down: {size}");
            Assert.All(new[] { left, right }, pad => Assert.True(pad.Max.Y < (4 - (float)frame.Layout(size).Top) * Millimetre && pad.Min.Y > well.Min.Y, $"it is over or under the well: {size}"));
            // As far out as the middle of the magazine is where it goes into its mouth, and more.
            Assert.All(new[] { left, right }, pad => Assert.InRange(1000 * Math.Max(-pad.Min.Z, pad.Max.Z), 27, 1000 * well.Max.Z));
        }
    }

    /// <summary>The wheel is as high as the well and the handguard let it: no neck hangs under the weapon.</summary>
    [Fact]
    public void TheDrumIsHeldCloseUnderTheWeapon()
    {
        foreach (var (frame, size) in Asked)
        {
            var (bodies, m) = (Bodies(frame, size, "feed-drum"), frame.Layout(size));
            var wheel = MeshGeometry.Pieces(bodies["drum"].Mesh).Select(p => new MeshGeometry.Solid(p).Box).MaxBy(b => b.Max.Y - b.Min.Y);
            // Drawn up by 9 it is in the well, or in the handguard's room.
            var up = Moved(Solid(bodies["drum"]), Vector3.UnitY * 9 * Millimetre);
            var room = new MeshGeometry.Solid(CarbinePlainParts.Box(new(m.Receiver - 5, wheel.Max.X * 1000 + 50, -m.BarrelRadius - 35, 0, 20)));
            Assert.True(1000 * wheel.Max.Y > -m.Top - m.Places.Well.Deep - 4 || MeshGeometry.Meet(up, room), $"it hangs low: {size}");
        }
    }

    /// <summary>A finger in a glove, 25 mm thick, goes through the rack's loop; and the last cartridge lies on the follower, whose spring stands on the floor.</summary>
    [Fact]
    public void AFingerGoesThroughTheRacksLoopAndTheFollowerLiftsTheLast()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-rack");
            var (loop, floor) = (Solid(bodies["rack loop"]), Solid(bodies["rack"]));
            var middle = 1000 * (loop.Box.Min + loop.Box.Max) / 2;
            var finger = Enumerable.Range(-8, 17).Select(up => new MeshGeometry.Solid(CarbineShapes.Round(CarbineShapes.Axis.Z, (middle.X, middle.Y + up, 0), 16, (-30, 12.5), (30, 12.5))));
            Assert.Contains(finger, f => !MeshGeometry.Meet(f, loop) && !MeshGeometry.Meet(f, floor));
            var follower = Solid(bodies["rack follower"]);
            Assert.True(MeshGeometry.Meet(follower, floor), $"the spring stands on nothing: {size}");
            var last = MeshGeometry.Pieces(bodies["rack cartridges"].Mesh).Select(p => new MeshGeometry.Solid(p)).MinBy(c => c.Box.Min.Y)!;
            Assert.True(MeshGeometry.Meet(Moved(last, -Vector3.UnitY * 1.5f * Millimetre), follower), $"the last lies on nothing: {size}");
        }
    }

    /// <summary>Between its heel and its toe the upright grip has the palm at its middle, which is a little lower than the measures' point.</summary>
    [Fact]
    public void TheUprightGripIsHeldBetweenItsHeelAndItsToe() => Assert.InRange(CarbineLibrary.Find("grip-upright").HeldLower, 3, 6);

    /// <summary>What a latch, a pusher or a bow is for it must reach: the cell's ledge, the screw's tube, the strip that is next, and the stock that the thumb's grip is one with.</summary>
    [Fact]
    public void WhatHoldsOrPushesReachesWhatItIsFor()
    {
        static bool Meet(TargetPart one, TargetPart other) => MeshGeometry.Pieces(one.Mesh).Any(a => MeshGeometry.Pieces(other.Mesh).Any(b => MeshGeometry.Meet(new(a), new(b))));
        static TargetPart Drawn(TargetPart body, Vector3 by) => body with { Mesh = new Mesh([.. MeshAssert.Positions(body.Mesh).Select(p => p + by * Millimetre).SelectMany(p => new[] { p.X, p.Y, p.Z })], body.Mesh.Normals, body.Mesh.Indices) };
        foreach (var (frame, size) in Asked)
        {
            var cell = Bodies(frame, size, "feed-cell");
            // Drawn down a little, the pack hangs by its ledge on the latch.
            Assert.True(Meet(Drawn(cell["cell caps"], new(0, -2, 0)), cell["socket latch"]), $"the cell hangs on nothing: {size}");
            var screw = Bodies(frame, size, "feed-screw");
            Assert.True(Meet(screw["screw latch"], screw["screw tube"]), $"the lever does not reach the tube: {size}");
            var strips = Bodies(frame, size, "feed-strips");
            // Pushed in by as much as one cartridge takes, it has shoved the strip.
            Assert.True(Meet(Drawn(strips["strip pusher"], new(0, 0, -11.6f)), strips["strip cartridges"]), $"the pusher does not reach the strip: {size}");
            // Let down a little, the box lies on its arms by its hooks.
            Assert.True(Meet(Drawn(strips["strip box"], new(0, -1.5f, 0)), strips["strip arms"]), $"the box hangs on nothing: {size}");
            foreach (var stock in CarbineLibrary.In(CarbineSlot.Stock).Where(s => s.JoinsGrip))
            {
                var bodies = frame.Assemble(size, CarbineParts.Stored(stock.Key, "grip-thumb"));
                var bow = bodies.Single(b => b.Name == "grip bow");
                Assert.True(stock.Build(frame.Layout(size)).Any(b => Meet(bow, b)) && Meet(bow, bodies.Single(b => b.Name == "grip")), $"it is not one piece with the {stock.Name}: {size}");
            }
        }
    }

    /// <summary>Under the round end of the tray the floor is open where a cartridge that has turned drops, down to a throat into the receiver.</summary>
    [Fact]
    public void TheTrayIsOpenOverTheChamber()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-tray");
            var (tray, throat) = (Solid(bodies["tray"]), Solid(bodies["tray throat mouth"]));
            var middle = (throat.Box.Min + throat.Box.Max) / 2;
            foreach (var along in new[] { -0.4f, 0, 0.4f })
            {
                var over = middle with { X = middle.X + along * (throat.Box.Max.X - throat.Box.Min.X), Y = 1, Z = 0.001f };
                Assert.Empty(MeshGeometry.Crossings(tray, over, -Vector3.UnitY));
            }

            Assert.InRange(1000 * middle.X, frame.Layout(size).Places.FeedX - 25, frame.Layout(size).Places.FeedX + 70);
        }
    }
}
