using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// He is steered: he walks the car's own round on the ground, among what stands there, and every step is one that the cell judges. Places
// are said in centimetres from the car's middle, with +z the way to the half that he passes first. The figures are the tests' own but
// where a test says otherwise.
public partial class CellWatchTests
{
    // With the angle, the ways and the times that the plan gives him.
    internal static readonly FightFigures AsPlanned = Ours with
    {
        LockGrows = 750,
        LockGrowsSlow = 300,
        Opponent = new()
        {
            StandsTurns = 60,
            SeesDegrees = 200,
            LooksTurns = 40,
            LooksAgainTurns = 120,
            RaisesWithinCm = 4_000,
            LowersBeyondCm = 4_200,
            KeepsWithinCm = 3_600,
            SeesLateTurns = 12,
            WarnsTurns = 50,
            WarnsAtLeastTurns = 30,
            WarnsUntilCm = 1_000,
            WaitsTurns = 24,
            StandsBeforeAimTurns = 8,
            HeavyEveryTurns = 160,
            LooksForTurns = 30,
            GivesUpTurns = 140,
            QuietTurns = 140,
        },
    };

    // Where one's own starting place is in the world that he is made for: 50 m from the middle, in the west.
    private static readonly State AtTheStart = FromTheMiddle(-4_800, 1_400);

    // Three rounds, and one who comes in at a jog each time he is on his way to the first post, is marked for four seconds, and goes.
    [Fact]
    public void NoStepOfHisIsRefused()
    {
        var watch = new Steered(Ours);
        var (outCm, isMarkedFor) = (4_000, 0);
        watch.Joins(1, _ =>
        {
            var isComing = RoundWalk.Nearest(TheCar.Watch, watch.Him.XCm, watch.Him.ZCm).Leg == 7;
            isMarkedFor = isComing ? isMarkedFor + (watch.Raised == 1 ? 1 : 0) : 0;
            outCm = Math.Clamp(outCm + (isComing && isMarkedFor < 40 ? -50 : 50), 2_200, 4_000);
            return FromTheMiddle(outCm, 500);
        });

        var (posts, was) = (0, watch.Him);
        while (posts < 12)
        {
            watch.Run(1);
            var him = watch.Him;
            var hasGone = (him.XCm, him.ZCm) != (was.XCm, was.ZCm);
            Assert.Equal(hasGone && IsAtAPost(him), watch.Did(WatchDid.AtPost));
            posts += watch.Did(WatchDid.AtPost) ? 1 : 0;
            Assert.True(!hasGone || him.HeadingCentiDegrees == was.HeadingCentiDegrees, "He goes and turns at once.");
            Assert.InRange(Cell.DistanceCm(was, him), 0, 24);
            was = him;
            Assert.True(watch.Turn < Start + 10_000, "He never comes round.");
        }

        Assert.True(IsAt(watch.Him, 0));
        Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.Refused);
        Assert.Equal((3, 3), (watch.Said.Count(s => s.Did == WatchDid.Raises), watch.Said.Count(s => s.Did == WatchDid.Lowers)));
    }

    // A round that goes straight through a crate. He comes up to it, where a longer step is refused and a shorter one after it is still taken, and
    // from then on he is refused in every turn. It is said when it begins, and not again while it goes on; and where the next post is just inside, he has
    // not come to it.
    [Theory]
    [InlineData(700)]
    [InlineData(1_305)]
    public void AStepThatIsRefusedIsSaid(int nextPostCm)
    {
        var corners = new[] { (1_700, 0), (1_400, 0), (nextPostCm, 0), (1_400, 400) }.Select(c => FromTheMiddle(c.Item1, c.Item2)).Select(at => (at.XCm, at.ZCm));
        var watch = new Steered(Ours, new(new WatchRound(TheCar.Watch.MiddleXCm, TheCar.Watch.MiddleZCm, [.. corners])));
        var isAtTheCrate = FromTheMiddle(1_340, 0).XCm;
        var (was, stood) = (watch.Him, false);
        watch.Run(200, () =>
        {
            var stands = watch.Him == was && watch.Him.XCm <= isAtTheCrate;
            Assert.Equal((watch.Turn, stands && !stood), (watch.Turn, watch.Did(WatchDid.Refused)));
            (was, stood) = (watch.Him, stands);
        });

        Assert.True(stood);
        Assert.InRange(watch.Him.XCm, FromTheMiddle(1_310, 0).XCm, isAtTheCrate);
        Assert.InRange(watch.Said.Count(s => s.Did == WatchDid.Refused), 1, 2);
        Assert.All(watch.Said, s => Assert.True(s.Did is WatchDid.Born or WatchDid.Refused && s.Whom == 0));
    }

    [Fact]
    public void HisStepsAreThoseOfTheCalmWalk()
    {
        var watch = new Steered(Ours);
        watch.Run(1);
        var (was, paces, ways) = (watch.Him, new List<Pace>(), new List<int>());
        for (var i = 0; i < 1_100; i++)
        {
            watch.Run(1);
            var him = watch.Him;
            var way = Cell.DistanceCm(was, him);
            ways.Add(way);

            // The step that comes to a post is only as long as it needs to be.
            var comesToAPost = way > 0 && IsAtAPost(him);
            var movement = watch.Cell.MovementOf(Watch.Id);
            if (comesToAPost)
            {
                Assert.True(movement is Movement.Still or Movement.Walking);
                Assert.InRange(way, 1, 24);
            }
            else
            {
                Assert.Equal((i, way == 0 ? Movement.Still : Movement.Walking), (i, movement));
                Assert.True(way == 0 || way is >= 10 and <= 24);
            }

            // What others are told of him for the eye and the ear is settled every fifth turn, and holds until the next.
            var pace = (Pace)watch.Cell.Copies.Single(c => c.PlayerId == Watch.Id).Pace;
            Assert.True(watch.Cell.Copies.Single(c => c.PlayerId == Watch.Id).Strolls);
            if (watch.Turn % Buoy.DecideEveryTurns == 0)
            {
                paces.Add(pace);
                Assert.True(comesToAPost ? pace is Pace.Still or Pace.Stroll : pace == (way == 0 ? Pace.Still : Pace.Stroll), $"turn {i}: {way} cm and {pace}");
            }
            else if (paces.Count > 0)
            {
                Assert.Equal(paces[^1], pace);
            }

            was = him;
        }

        // Between two corners he goes all the time, at 170 cm a second.
        var firstLeg = ways[(ways.FindIndex(w => w > 0))..][..90];
        Assert.InRange(firstLeg.Sum(), (90 * 17) - 5, (90 * 17) + 5);
        Assert.All(firstLeg, w => Assert.InRange(w, 10, 24));
    }

    [Fact]
    public void HeTurnsNoFasterThanABody()
    {
        // Somebody jogs behind his back, out of his view and outside what he keeps, while he stands at his post and looks east.
        var watch = new Steered(Ours);
        watch.Joins(1, turn => FromTheMiddle(-4_500, Math.Abs(((int)(turn - Start) * 50 % 3_000) - 1_500)));
        var headings = new List<int> { Post.HeadingCentiDegrees };
        var places = new HashSet<(int, int)>();
        while (watch.Said.All(s => s.Did != WatchDid.Looks) || watch.Turn < watch.Said.Single(s => s.Did == WatchDid.Looks).Turn + 8)
        {
            watch.Run(1);
            headings.Add(watch.Him.HeadingCentiDegrees);
            places.Add((watch.Him.XCm, watch.Him.ZCm));
            Assert.True(watch.Turn < Start + 100);
        }

        Assert.Single(places);

        // From east to west is half a turn: thirty degrees a turn, and then he faces the one he hears.
        Assert.All(headings.Zip(headings.Skip(1)), h => Assert.InRange(Math.Abs(Between(h.First, h.Second)), 0, 3_000));
        Assert.InRange(Math.Abs(Between(headings[^1], -9_000)), 0, 1_500);

        // And over a whole round.
        watch = new Steered(Ours);
        for (var i = 0; i < 1_200; i++)
        {
            var was = watch.Him.HeadingCentiDegrees;
            watch.Run(1);
            Assert.InRange(Math.Abs(Between(was, watch.Him.HeadingCentiDegrees)), 0, 3_000);
        }
    }

    [Theory]
    [InlineData(40)]
    [InlineData(3)]
    [InlineData(400)]
    public void SkippedTurnsMoveHimNoFartherThanAPerson(int skipped)
    {
        var watch = new Steered(Ours);
        watch.Run(80);
        for (var stall = 0; stall < 5; stall++)
        {
            var was = watch.Him;
            Assert.False(IsAtAPost(was));
            watch.Turn += (uint)skipped;
            watch.Run(1);
            Assert.Equal(was.HeadingCentiDegrees, watch.Him.HeadingCentiDegrees);
            Assert.InRange(Cell.DistanceCm(was, watch.Him), (Math.Min(skipped + 1, 10) * 17) - 12, Math.Min(skipped + 1, 10) * 17 + 12);

            // And on from there as if nothing had been, so nothing was refused.
            was = watch.Him;
            watch.Run(2);
            Assert.InRange(Cell.DistanceCm(was, watch.Him), 32, 36);
        }
    }

    // The same turn over again: he has done what he does in it.
    [Fact]
    public void ATurnThatComesTwiceMovesHimOnce()
    {
        var (once, twice) = (new Steered(Ours), new Steered(Ours));
        for (var i = 0; i < 300; i++)
        {
            once.Run(1);
            twice.Run(1);
            twice.Cell.Steer(twice.Turn);
            Assert.Empty(twice.Cell.WatchToLog());
            Assert.Equal(once.Him, twice.Him);
        }
    }

    // By the way that the page tells: from north of the half, with the half between them, while he is on the other side; to the west end of it; by
    // the inside of it, while he walks along the outside; and out past its other end, but not before his steps have fallen silent, for then he
    // stands at the post there. The one who creeps goes by what he is told himself. Nobody counts seconds as a clock does: neither before he sets
    // off, nor from when he hears steps; and steps that fall silent before he has counted are not the ones, so he counts anew from the next. He stands
    // at each post for six seconds, and for the eight that the game's own file gives him.
    [Theory]
    [InlineData(6, 4, 10)]
    [InlineData(6, 6, 10)]
    [InlineData(6, 8, 10)]
    [InlineData(6, 10, 10)]
    [InlineData(6, 12, 10)]
    [InlineData(6, 8, 9)]
    [InlineData(6, 8, 12)]
    [InlineData(6, 4, 9)]
    [InlineData(6, 12, 12)]
    [InlineData(8, 6, 9)]
    [InlineData(8, 6, 10)]
    [InlineData(8, 6, 12)]
    [InlineData(8, 8, 9)]
    [InlineData(8, 8, 10)]
    [InlineData(8, 8, 12)]
    [InlineData(8, 10, 9)]
    [InlineData(8, 10, 10)]
    [InlineData(8, 10, 12)]
    [InlineData(8, 12, 9)]
    [InlineData(8, 12, 10)]
    [InlineData(8, 12, 12)]
    public void ACreeperCanComeUpBehindHim(int standsSeconds, int countsTo, int countsStepsTo)
    {
        var watch = new Steered(AsPlanned with { Opponent = AsPlanned.Opponent! with { StandsTurns = 10 * standsSeconds } });
        var (at, nearest, creepsFrom) = ((X: -750.0, Z: 4_500.0), int.MaxValue, 0u);
        var way = new Queue<(double X, double Z)>([(-1_000, 2_000), (-1_050, 1_350)]);
        var (hasSeenHim, goneSince, stepAt, stepsSince, goesIn, comesUp) = (false, 0u, 0u, 0u, false, false);
        (int XCm, int ZCm)? heardAt = null;
        watch.Joins(1, _ => FromTheMiddle((int)Math.Round(at.X), (int)Math.Round(at.Z)));
        while (nearest > 1_160)
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 2_500, $"He never came nearer than {nearest}, and stood at {at}.");
            var told = OthersOf(watch.States, 1).SingleOrDefault(o => o.PlayerId == Watch.Id);
            var isInSight = told is { Hands: not (byte)HandsHold.NotTold };
            hasSeenHim |= isInSight;
            goneSince = isInSight ? watch.Turn : goneSince;
            (int, int)? now = told is null ? null : (told.State.XCm, told.State.ZCm);
            stepAt = now is not null && now != heardAt ? watch.Turn : stepAt;
            heardAt = now;
            if (!hasSeenHim || (creepsFrom == 0 && watch.Turn < goneSince + (10 * countsTo)))
            {
                continue;
            }

            creepsFrom = creepsFrom == 0 ? watch.Turn : creepsFrom;
            var isSilent = watch.Turn > stepAt + 10;
            if (way.Count > 0)
            {
                if (Creeps(way.Peek()))
                {
                    way.Dequeue();
                }
            }
            else if (!goesIn)
            {
                stepsSince = isSilent ? 0 : stepsSince == 0 ? watch.Turn : stepsSince;
                goesIn = stepsSince != 0 && watch.Turn >= stepsSince + (10 * countsStepsTo);
                way = goesIn ? new([(-950, 1_100), (-300, 960)]) : way;
            }
            else if (!comesUp)
            {
                comesUp = isSilent;
                way = comesUp ? new([(50, 750), (90, 870)]) : way;
            }
            else
            {
                // He has come out, and never saw a back within twelve metres.
                Assert.Fail($"He came to {at} and no nearer than {nearest}.");
            }

            nearest = isInSight && comesUp ? Math.Min(nearest, Cell.DistanceCm(watch.Him, FromTheMiddle((int)at.X, (int)at.Z))) : nearest;
        }

        // He stands at the post by the half and looks outward, and the other comes a little nearer meanwhile: not so near that a creeper is
        // noticed behind his back, which is ten metres.
        var (outward, came) = (watch.Him.HeadingCentiDegrees, watch.Turn);
        while (watch.Him.HeadingCentiDegrees == outward && watch.Turn < came + 100)
        {
            watch.Run(1);
            if (way.Count > 0 && Creeps(way.Peek()))
            {
                way.Dequeue();
            }
        }

        // He looks at one who stands out there before that, and never at the one who creeps: he stands there his whole time, and turns to go on.
        // The other has had his back for two seconds at least.
        var atPost = watch.Said.Last(s => s.Did == WatchDid.AtPost).Turn;
        Assert.Contains(watch.Said, s => s.Did == WatchDid.Looks);
        Assert.All(watch.Said.Where(s => s.Turn >= creepsFrom && s.Turn < watch.Turn), s => Assert.Equal(WatchDid.AtPost, s.Did));
        Assert.InRange(watch.Turn - atPost, 10 * (uint)standsSeconds, (10 * (uint)standsSeconds) + 2);
        Assert.InRange(watch.Turn - came, 20u, 10 * (uint)standsSeconds);
        Assert.InRange(Cell.DistanceCm(watch.Him, FromTheMiddle((int)at.X, (int)at.Z)), 1_001, 1_160);

        bool Creeps((double X, double Z) to)
        {
            var (dx, dz) = (to.X - at.X, to.Z - at.Z);
            var left = Math.Sqrt((dx * dx) + (dz * dz));
            at = left <= 15 ? to : (at.X + (dx * 15 / left), at.Z + (dz * 15 / left));
            return left <= 15;
        }
    }

    // In the open, with nothing between them: the message says all the way that he sees the other, and he has his back to that one. The one who creeps he
    // knows nothing of, and at one who goes as slowly but at the calm walk he turns.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BehindHisBackHeOnlyHears(bool strolls)
    {
        var watch = new Steered(AsPlanned);
        watch.Joins(1, turn => FromTheMiddle(1_000 + (6 * Gone(turn)), -1_700 + (13 * Gone(turn))));
        watch.Strolls = strolls;
        watch.Run(150, () => Assert.True(Assert.Single(watch.Cell.WatchSees!.Others) is { Hands: (byte)HandsHold.Carbine, PlayerId: 1 }));
        if (strolls)
        {
            Assert.Contains(watch.Said, s => (s.Did, s.Whom) == (WatchDid.Looks, 1));
        }
        else
        {
            Assert.Equal([(Start + 1, WatchDid.Born, 0)], watch.Said);
        }

        // From when he has turned to go, and for seven seconds.
        static int Gone(uint turn) => Math.Clamp((int)(turn - Start) - 65, 0, 70);
    }

    // Whoever stands at the starting place is never marked, for as long as they like. He may look at them, when he has had his back to them.
    [Fact]
    public void WhoStandsAtTheStartIsNeverMarked()
    {
        var watch = new Steered(AsPlanned);
        watch.Joins(1, _ => AtTheStart);
        watch.Run(4_400);
        Assert.All(watch.Said, s => Assert.True(s.Did is WatchDid.Born or WatchDid.Looks or WatchDid.AtPost));
        Assert.InRange(watch.Said.Count(s => s.Did == WatchDid.Looks), 3, 9);
        Assert.Equal(0, OthersOf(watch.States, 1).Where(o => o.PlayerId == Watch.Id).Sum(o => o.WarnPercent));
    }

    [Theory]
    [InlineData(true, 7)]
    [InlineData(false, 17)]
    public void HeMarksByTheSameRule(bool walksIn, int turns)
    {
        // He sees a figure that is late, so the one who walks in goes on for a while after coming in, across what he sees.
        var watch = new Steered(AsPlanned);
        const uint Goes = Start + 45;
        watch.Joins(1, turn => turn >= Goes
            ? FromTheMiddle(2_800 + ((int)(turn - Goes) * 50), 100)
            : walksIn ? FromTheMiddle(4_600 - ((int)(turn - Start) * 40), 100) : FromTheMiddle(2_800, 100));
        List<(uint Turn, int Lock, byte Warns)> locks = [];
        watch.Run(90, () => locks.Add((watch.Turn, HimIn(watch.Cell).Lock, OthersOf(watch.States, 1).Where(o => o.PlayerId == Watch.Id).Select(o => o.WarnPercent).SingleOrDefault())));

        var raises = watch.Said.Single(s => s.Did == WatchDid.Raises);
        var lowers = watch.Said.Single(s => s.Did == WatchDid.Lowers);
        Assert.Equal((1, 1), (raises.Whom, lowers.Whom));
        Assert.Equal(raises.Turn + (uint)turns, locks.First(l => l.Lock >= 5_000).Turn);
        Assert.All(locks, l => Assert.Equal((l.Turn, l.Turn >= raises.Turn + turns && l.Turn < lowers.Turn), (l.Turn, l.Warns > 0)));
        Assert.True(lowers.Turn > raises.Turn + turns);
        Assert.Equal(0, locks.Single(l => l.Turn == lowers.Turn).Lock);
    }

    // He is felled on his way by one who stands outside what he keeps, and whom he fires back at. He looks at nobody while he lies there, also
    // when one jogs by, and up again he begins at his first post, and goes the first leg.
    [Fact]
    public void HeIsBackAtHisPostAfterAFall()
    {
        var watch = new Steered(Ours);
        watch.Joins(1, _ => FromTheMiddle(5_000, 1_000));
        watch.Run(80);
        Assert.False(IsAt(watch.Him, 0));
        Assert.Equal(Watch.Id, watch.Cell.Mark(1, watch.Turn, Watch.Id));
        while (!HimIn(watch.Cell).IsDown)
        {
            watch.Cell.Press(1, Burst, 1, watch.Turn + 1);
            watch.Run(1);
            Assert.True(watch.Turn < Start + 600);
        }

        var (lies, fell) = (watch.Him, watch.Turn);
        Assert.False(IsAtAPost(lies));
        Assert.NotEmpty(watch.Presses);
        var said = watch.Said.Count;
        watch.Joins(2, turn => FromTheMiddle(-4_500, Math.Abs(((int)turn * 50 % 3_000) - 1_500)));
        watch.Run((int)UpAfter - 1, () => Assert.Equal(lies, watch.Him));

        // That the fight is over is all that is said meanwhile.
        Assert.Equal([(fell + 1, WatchDid.Lowers, 1), (fell + 1, WatchDid.Quiet, 1)], watch.Said[said..]);
        said = watch.Said.Count;
        watch.Run(1);
        Assert.Equal(Post, watch.Him);
        Assert.False(HimIn(watch.Cell).IsDown);
        var rose = watch.Turn;

        // His first state from there was taken, or he would be waited for still, and told to go back.
        watch.Run(1);
        Assert.DoesNotContain(watch.Cell.RisenToTell(), r => r.PlayerId == Watch.Id);
        while (IsAt(watch.Him, 0))
        {
            watch.Run(1);
        }

        // What he sees begins anew, as late as ever: at the one before him, and then at the one who jogs, whom he has turned his back to. That is longer
        // than he stands at a post, and he turns before he goes.
        Assert.Equal([(rose + 9, WatchDid.Looks, 1), (rose + 39, WatchDid.Looks, 2)], watch.Said[said..]);
        Assert.InRange(watch.Turn, rose + 70, rose + 76);
        watch.Run(20);
        Assert.InRange(RoundWalk.Nearest(TheCar.Watch, watch.Him.XCm, watch.Him.ZCm).CmAlong, 300, 400);
        Assert.Equal(0, RoundWalk.Nearest(TheCar.Watch, watch.Him.XCm, watch.Him.ZCm).Leg);
    }

    // He is felled where he sees behind the first half, and there somebody jogs on as he gets up. From his post the half is between them, so he sees
    // nobody: he hears that one, when he has heard for a second, and raises the weapon at nobody.
    [Fact]
    public void WhatHeSawWhereHeLayDoesNotGoAlong()
    {
        var watch = new Steered(AsPlanned);
        watch.Joins(1, _ => FromTheMiddle(5_000, 1_000));
        Assert.Equal(Watch.Id, watch.Cell.Mark(1, watch.Turn + 1, Watch.Id) ?? MarksWhenHeIsBorn(watch));
        while (!HimIn(watch.Cell).IsDown)
        {
            // From when he is at the end of the first leg, for he goes no farther than the end of the next while he fights.
            if (watch.Him.ZCm - TheCar.Watch.MiddleZCm > 1_750)
            {
                watch.Cell.Press(1, Burst, 1, watch.Turn + 1);
            }

            watch.Run(1);
            Assert.True(watch.Turn < Start + 600);
        }

        // On the second leg, or just before it.
        Assert.True(watch.Him.ZCm - TheCar.Watch.MiddleZCm > 1_650, $"He lies at {watch.Him}.");
        var (rises, said) = (watch.Turn + UpAfter, watch.Said.Count + 2);
        watch.Leaves(1);
        watch.Joins(2, turn => OnTheLineFromHisPost(2_900 + (50 * Math.Clamp((int)(turn - rises) + 14, 0, 45))));
        watch.Run((int)UpAfter - 1, () => Assert.True(Assert.Single(watch.Cell.WatchSees!.Others) is { PlayerId: 2, Hands: (byte)HandsHold.Carbine }));
        watch.Run(1);
        Assert.Equal((rises, Post), (watch.Turn, watch.Him));
        Assert.Equal([(rises - UpAfter + 1, WatchDid.Lowers, 1), (rises - UpAfter + 1, WatchDid.Quiet, 1)], watch.Said[(said - 2)..]);
        watch.Run(60, () => Assert.All(watch.Cell.WatchSees!.Others, o => Assert.Equal((2, (byte)HandsHold.NotTold), (o.PlayerId, o.Hands))));
        Assert.Equal([(rises + 22, WatchDid.Looks, 2)], watch.Said[said..]);

        // So far from the post, straight through the half.
        static State OnTheLineFromHisPost(int cm) => FromTheMiddle(1_450 - (cm * 832 / 1_000), 100 + (cm * 555 / 1_000));

        static int? MarksWhenHeIsBorn(Steered watch)
        {
            watch.Run(1);
            return watch.Cell.Mark(1, watch.Turn, Watch.Id);
        }
    }

    // His eyes are late, so he asks for the mark on one who has fallen until he sees it. It is refused each time, and nothing comes of it.
    [Fact]
    public void AMarkThatIsRefusedDoesNothing()
    {
        var watch = new Steered(Ours);
        watch.Joins(1, _ => FromTheMiddle(2_300, 100));
        watch.Joins(2, _ => FromTheMiddle(4_400, 100));
        watch.Joins(3, _ => FromTheMiddle(4_400, 400));
        watch.Run(15);
        Assert.Equal(1, HimIn(watch.Cell).Marked);
        Assert.Equal((1, 1), (watch.Cell.Mark(2, watch.Turn, 1), watch.Cell.Mark(3, watch.Turn, 1)));
        while (!watch.Cell.FighterOf(1)!.IsDown)
        {
            watch.Cell.Press(2, Burst, 1, watch.Turn + 1);
            watch.Cell.Press(3, Burst, 1, watch.Turn + 1);
            watch.Run(1);
            Assert.True(watch.Turn < Start + 600);
        }

        // The rules let go of the mark in the run after the fall, and his mind when he sees it.
        var fell = watch.Turn;
        var before = watch.Said.Count;
        watch.Run(30, () => Assert.Null(HimIn(watch.Cell).Marked));
        Assert.Equal([(fell + 2, WatchDid.Lowers, 1), (fell + 9, WatchDid.Looks, 1)], watch.Said[before..]);
    }

    // The honest one. In the second world the other's suit, heat and recoveries are not the same, the chance is another, and there is one more behind
    // one of the halves, who stands still. He is told nothing of all that, and so he does the same in every turn.
    [Fact]
    public void WhatTheMessageDoesNotSayChangesNothing()
    {
        var (one, other) = (new Steered(Ours), new Steered(Ours with { HarmVariesPerMille = 200 }, seed: 77));
        foreach (var watch in new[] { one, other })
        {
            watch.Joins(1, InAndOut, watch == one ? null : he => he with { SuitTenths = he.SuitTenths - 19, Heat = 9_900, ActsFrom = Start + 500, RepliesFrom = Start + 500, ReadyFrom = [.. he.ReadyFrom.Select(_ => Start + 550)] });
        }

        other.Joins(2, _ => Hidden);
        var (goes, marks) = (0, 0);
        for (var i = 0; i < 600; i++)
        {
            var was = one.Him;
            one.Run(1);
            other.Run(1);
            Assert.Equal(Codec.Encode(one.Cell.WatchSees!), Codec.Encode(other.Cell.WatchSees!));
            Assert.Equal((i, one.Him, HimIn(one.Cell).Marked, HimIn(one.Cell).Lock), (i, other.Him, HimIn(other.Cell).Marked, HimIn(other.Cell).Lock));
            Assert.NotEqual(one.Cell.FighterOf(1)!.SuitTenths, other.Cell.FighterOf(1)!.SuitTenths);

            // It is thirty seconds before the heat has gone, and by then he has long been on his way.
            Assert.True(i > 300 || other.Cell.FighterOf(1)!.Heat > one.Cell.FighterOf(1)!.Heat);
            goes += one.Him.XCm != was.XCm ? 1 : 0;
            marks += HimIn(one.Cell).Marked == 1 ? 1 : 0;
        }

        Assert.Equal(one.Said, other.Said);
        Assert.InRange(goes, 100, 500);
        Assert.InRange(marks, 50, 300);
        Assert.DoesNotContain(OthersOf(other.States, 2), o => o.PlayerId == Watch.Id && o.Hands != (byte)HandsHold.NotTold);

        static State InAndOut(uint turn)
        {
            var at = (int)(turn - Start);
            return at switch
            {
                < 40 => FromTheMiddle(4_400 - (at * 50), 200),
                < 150 => FromTheMiddle(2_400, 200),
                < 190 => FromTheMiddle(2_400 + ((at - 150) * 50), 200),
                _ => FromTheMiddle(4_400, 200 + ((at - 190) * 4)),
            };
        }
    }

    // It is said of what he does in a turn, and of what became of him just before it.
    [Fact]
    public void WhatHeHasDoneIsSaidUntilHeIsSteeredAgain()
    {
        var cell = New();
        Assert.Empty(cell.WatchToLog());
        cell.Steer(Start + 1);
        Assert.Empty(cell.WatchToLog());

        cell.KeepWatch(Start + 2, isMine: true);
        cell.Steer(Start + 2);
        Assert.Equal([new(WatchDid.Born, 0)], cell.WatchToLog());
        Assert.Equal([new(WatchDid.Born, 0)], cell.WatchToLog());
        cell.Steer(Start + 3);
        Assert.Empty(cell.WatchToLog());

        cell.KeepWatch(Start + 4, isMine: false);
        cell.Steer(Start + 4);
        Assert.Equal([new(WatchDid.LetGo, 0)], cell.WatchToLog());
        cell.Steer(Start + 5);
        Assert.Empty(cell.WatchToLog());
        Assert.Empty(cell.Members);
    }

    // The one who is born anew has seen nothing, and stands at his post for the whole of his time.
    [Fact]
    public void WhoIsBornAnewRemembersNothing()
    {
        var watch = new Steered(Ours);
        watch.Joins(1, _ => FromTheMiddle(2_300, 100));
        watch.Run(30);
        Assert.Equal(1, HimIn(watch.Cell).Marked);
        watch.IsHis = false;
        watch.Run(5);
        watch.IsHis = true;
        watch.Run(1);
        var born = watch.Turn;
        Assert.Null(HimIn(watch.Cell).Marked);
        watch.Run(12);
        Assert.Equal((born + 9, WatchDid.Raises, 1), watch.Said.Last());
    }

    internal static State FromTheMiddle(int xCm, int zCm) => new(TheCar.Watch.MiddleXCm + xCm, TheCar.Watch.MiddleZCm + zCm, 0);

    // Behind the half that he passes last (K2 in TheCar): he passes the other in the first minute, and would see one who stands there.
    private static State Hidden => FromTheMiddle(400, -1_900);

    private static bool IsAt(State at, int corner) => (at.XCm, at.ZCm) == TheCar.Watch.Corners[corner];

    private static bool IsAtAPost(State at) => Enumerable.Range(0, 4).Any(i => IsAt(at, i * 2));

    private static int Between(int from, int to) => Heading.Normalise(to - from);

    // The cell's turns, with him in it and players whose windows send where they are said to be, as a host runs them.
    internal sealed class Steered
    {
        public Steered(FightFigures figures, WatchWorld? round = null, ulong seed = 0x9E37_79B9_7F4A_7C15)
        {
            Cell = new Cell(Ground.SmallWorld)
            {
                Car = true,
                Fight = new(figures, seed, "{}"),
                Trial = new(new TrialRules(UpAfter, WholeAfter), place => place == Watch.Place - 1 ? (round ?? Round).FirstPost : AtTheStart),
                Watch = round ?? Round,
            };
            Cell.Tick(Start);
        }

        private readonly Dictionary<int, Func<uint, State>> windows = [];

        public Cell Cell { get; }

        public uint Turn { get; set; } = Start;

        public bool IsHis { get; set; } = true;

        // Whether the players say that they stroll.
        public bool Strolls { get; set; }

        public List<(uint Turn, WatchDid Did, int Whom)> Said { get; } = [];

        // The same with all that is said of it.
        public List<(uint Turn, WatchSaid Said)> Log { get; } = [];

        public IReadOnlyList<(int PlayerId, WorldState Message)> States { get; private set; } = [];

        // What the players do besides, when their states of the turn have come: whom they mark, and what they press.
        public Action? Acts { get; set; }

        // The keys that he has pressed, and what they came to.
        public List<(uint Turn, FightAbility Ability, byte Number)> Presses { get; } = [];

        public List<(uint Turn, PressAnswer Answer)> Answers { get; } = [];

        public List<FightEvent> Events { get; } = [];

        // Before his first turn he is where he is to be born.
        public State Him => Cell.Members.Any(m => m.PlayerId == Watch.Id) ? StateOf(Cell) : Post;

        // Somebody comes in, as hurt and as hot as is said.
        public void Joins(int player, Func<uint, State> window, Func<FighterSaved, FighterSaved>? he = null)
        {
            windows[player] = window;
            Cell.Join(player, window(Turn), "abc", (byte)player);
            if (he is not null)
            {
                var handOver = Cell.Release(player)!;
                Cell.Adopt(handOver with { Fight = SavedFight.Of(he(handOver.Fight!.ToFighterSaved())) });
            }
        }

        public void Leaves(int player)
        {
            windows.Remove(player);
            Cell.Leave(player);
        }

        // Whom the weapon is up at, by what has been said.
        public int Raised => Said.LastOrDefault(s => s.Did is WatchDid.Raises or WatchDid.Lowers) is { Did: WatchDid.Raises, Whom: var whom } ? whom : 0;

        // Whether he has done this in the turn that was run last.
        public bool Did(WatchDid what) => Said.Any(s => s.Turn == Turn && s.Did == what);

        public void Run(int turns, Action? each = null)
        {
            for (var i = 0; i < turns; i++)
            {
                Turn++;
                foreach (var (player, window) in windows)
                {
                    Assert.NotEqual(UpdateResult.Refused, Cell.Update(player, PlayerState.Of(((Turn - Start) * 3 / 2) + 1, window(Turn), lamp: false, working: false, way: 0, strolls: Strolls)));
                }

                Acts?.Invoke();
                Cell.KeepWatch(Turn, IsHis);
                Cell.Steer(Turn);
                Log.AddRange(Cell.WatchToLog().Select(s => (Turn, s)));
                Said.AddRange(Cell.WatchToLog().Select(s => (Turn, s.Did, s.Whom)));
                Presses.AddRange(Cell.WatchToLog().Where(s => s.Did == WatchDid.Presses).Select(s => (Turn, s.Ability!.Value, s.Number)));
                Events.AddRange(Cell.RunFight(Turn));
                Answers.AddRange(Cell.WatchAnswers().Select(a => (Turn, a)));
                States = Cell.Tick(Turn);
                each?.Invoke();
            }
        }
    }
}
