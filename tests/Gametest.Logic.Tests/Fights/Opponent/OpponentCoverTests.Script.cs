using System.Security.Cryptography;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Fights.Opponent;

/// <summary>A long script with everything in it, and what he does in it.</summary>
public partial class OpponentCoverTests
{
    // His deeds in the script as one number, as the mind gave it before it knew of any spot. Each thing that he can do is in it, more than once.
    [Fact]
    public void WithoutSpotsHeIsAsHeWas()
    {
        const string before = "B5C56522CF0565F2";
        var (deeds, did) = Scripted(10_000);
        Assert.All(did, d => Assert.True(d.Value >= 3, $"{d.Key}: {d.Value}"));
        Assert.Equal(before, deeds);
        Assert.Equal(before, Scripted(10_000, Covers).Deeds);
        Assert.Equal(before, Scripted(10_000, figures: Ours).Deeds);
        Assert.NotEqual(before, Scripted(10_000, Covers, Ours).Deeds);
    }

    // And as one number what he does in it with the spots, as it was before he came round anybody: nobody in it stays for ten minutes.
    [Fact]
    public void WhenNobodyStaysForLongHeComesRoundNobody() =>
        Assert.Equal("553EF429B2904B26", Scripted(10_000, Covers, Ours with { Cover = Ours.Cover! with { SitsTurns = 6_000 } }).Deeds);

    // Also when they often stay behind something for long and he comes round them, and when he has been slowed, has lost the one he fights, has fallen or has been let go of: he never goes anywhere by himself but along his round.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OffTheRoundEveryStepHasAPlaceToGoTo(bool theyStay)
    {
        var often = Ours with { Cover = Ours.Cover! with { HurtPercent = 1, BeyondCm = 0, WithinCm = 1_500, RestsTurns = 10, SitsTurns = 30 } };
        var (towards, comesHome, along) = (0, 0, 0);
        var (stoodAt, drivenOut, cameRound, ran, isComing, keeps) = (new HashSet<(string, uint)>(), new HashSet<uint>(), 0, 0, false, false);
        for (var seed = 1UL; seed <= 9; seed++)
        {
            var (_, did) = Scripted(10_000, Covers, often, Each, seed, theyStay);
            Assert.All(did, d => Assert.True(d.Value >= 3, $"{d.Key}: {d.Value}"));
        }

        Assert.True(towards >= 300 && comesHome >= 300 && along >= 3_000, $"{towards}, {comesHome}, {along}");
        output.WriteLine($"{towards}, {comesHome}, {along}, {drivenOut.Count}, {cameRound}, {ran}");
        Assert.True(cameRound >= (theyStay ? 50 : 1), $"{cameRound}");
        Assert.True(ran >= (theyStay ? 30 : 1), $"{ran}");
        Assert.True(stoodAt.Select(s => s.Item1).Distinct().Count() >= 5 && drivenOut.Count >= 3, $"{string.Join(", ", stoodAt)}, {drivenOut.Count}");

        void Each((int XCm, int ZCm) was, OpponentDoes does, OpponentMemory memory)
        {
            _ = memory.Cover is { Spot.Name: var name, ThereSince: { } there } && stoodAt.Add((name, there));
            _ = memory.Cover.DrivenOutIn is { } driven && drivenOut.Add(driven);
            // The stretch he keeps to is forgotten whenever something else takes him from it.
            Assert.True(
                memory.Cover.Keeps is null
                || (memory.Cover is { Spot: null, Leg: null, DrivenOutIn: null, ComesTo: null } && memory.Fight is { } fight && (!fight.Searches || does.Goes == OpponentGoes.Stands)),
                $"{memory.AskedIn}: {does} {memory.Cover} {memory.Fight}");

            // At a run, or a few steps with the weapon up.
            ran += memory.Cover.ComesTo is not null && !isComing ? 1 : 0;
            cameRound += (memory.Cover.ComesTo is not null && !isComing) || (memory.Cover.Keeps is not null && !keeps && !isComing) ? 1 : 0;
            (isComing, keeps) = (memory.Cover.ComesTo is not null, memory.Cover.Keeps is not null);
            var isOff = CmFromTheRound(was) > 5;
            if (does.Goes == OpponentGoes.Stands)
            {
                Assert.Null(does.To);
                return;
            }

            if (does.To is not { } to)
            {
                Assert.False(isOff, $"{was}");
                along++;
                return;
            }

            var leg = Assert.NotNull(memory.Cover.Leg);
            var isSpot = TheCar.Spots.Any(s => (s.XCm, s.ZCm) == to && s.Legs.Contains(leg));
            var spot = RoundWalk.Nearest(Round, to.XCm, to.ZCm);
            Assert.True(isSpot || (RoundWalk.At(Round, spot) == to && (spot.Leg == leg || spot == new RoundSpot((leg + 1) % 8, 0))), $"{to}");
            towards += isSpot ? 1 : 0;
            comesHome += isSpot ? 0 : 1;
        }
    }

    // Three who come and go about the car, hide, lie there, fire, hit, lock him and aim; he falls now and then, is slowed, his lock goes up and
    // down, some of what he asks for is refused, and turns are left out.
    private static (string Deeds, Dictionary<string, int> Did) Scripted(
        int turns, WatchCover? cover = null, OpponentFigures? figures = null, Action<(int XCm, int ZCm), OpponentDoes, OpponentMemory>? each = null, ulong seed = 12, bool theyStay = false)
    {
        var dice = new Dice(seed);
        var he = new Played(figures ?? NoCover, new(0, 0), cover);
        var people = Enumerable.Range(1, 3).Select(id => new Person(id) { XCm = -4_800, ZCm = 1_400 + (id * 40) }).ToArray();
        string[] names = ["walks", "stands", "jogs", "looks", "marks", "quick", "heavy", "fights", "holds fire", "searches", "lets go", "quiet", "falls", "turns left out"];
        var did = names.ToDictionary(n => n, _ => 0);
        using var sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var (downUntil, slowUntil, refusesUntil) = (0u, 0u, 0u);
        for (var i = 0; i < turns; i++)
        {
            var leftOut = dice.Once(300) ? dice.Next(1, 60) : 0;
            did["turns left out"] += leftOut > 0 ? 1 : 0;
            he.Stalls(leftOut);
            if (he.Self.IsDown && he.Turn >= downUntil)
            {
                he.GetsUp();
            }
            else if (!he.Self.IsDown && dice.Once(1_500))
            {
                downUntil = he.Turn + 60;
                he.Self = he.Self with { IsDown = true };
                did["falls"]++;
            }

            refusesUntil = dice.Once(900) ? he.Turn + 40 : refusesUntil;
            slowUntil = dice.Once(500) ? he.Turn + 30 : slowUntil;
            (he.RefusesMarks, he.RefusesPresses) = (he.Turn < refusesUntil, he.Turn < refusesUntil);
            he.Self = he.Self with { OnlyWalks = he.Turn < slowUntil };
            he.Lock = he.Self.Marked == 0 ? 0 : Math.Min(100, he.Lock + 8);
            foreach (var p in people)
            {
                p.Goes(dice, he.Turn, theyStay);
            }

            var hitBy = !he.Self.IsDown && dice.Once(25) ? people.FirstOrDefault(p => !p.IsDown && he.Turn < p.LocksUntil)?.Id ?? 0 : 0;
            var (was, before) = (he.Self, he.Memory);
            var does = he.Next(new Told(hitBy, hitBy == 0 ? 0 : dice.Next(1, 30)), [.. people.Where(p => he.Turn >= p.GoneUntil).Select(p => p.Seen(he))]);
            sum.AppendData(System.Text.Encoding.ASCII.GetBytes(
                FormattableString.Invariant($"{he.Turn} {does.Goes} {does.Back} {does.HeadingCentiDegrees} {does.Marks} {does.Presses} {he.Self.XCm} {he.Self.ZCm};")));

            each?.Invoke((was.XCm, was.ZCm), does, he.Memory);
            var now = he.Memory;
            did["walks"] += does.Goes == OpponentGoes.Strolls ? 1 : 0;
            did["stands"] += does.Goes == OpponentGoes.Stands ? 1 : 0;
            did["jogs"] += does.Goes == OpponentGoes.Jogs ? 1 : 0;
            did["looks"] += now.LooksSince is not null && now.LooksSince != before.LooksSince ? 1 : 0;
            did["marks"] += does.Marks != 0 && before.Marks == 0 ? 1 : 0;
            did["quick"] += does.Presses == Quick ? 1 : 0;
            did["heavy"] += does.Presses == Heavy ? 1 : 0;
            did["fights"] += now.Fight is not null && before.Fight is null ? 1 : 0;
            did["holds fire"] += now.Fight?.HoldsFireAt is not null && before.Fight?.HoldsFireAt is null ? 1 : 0;
            did["searches"] += now.Fight?.Searches == true && before.Fight?.Searches != true ? 1 : 0;
            did["lets go"] += now.Fight is null && before.Fight is not null ? 1 : 0;
            did["quiet"] += now.Quiet.Count > before.Quiet.Count ? 1 : 0;
        }

        return (Convert.ToHexString(sum.GetHashAndReset())[..16], did);
    }

    // One of the three, from the car's middle.
    private sealed class Person(int id)
    {
        private int toXCm = -4_800;
        private int toZCm = 1_400;
        private int cm;
        private uint until;
        private uint aimsUntil;
        private uint hiddenUntil;
        private uint downUntil;
        private double wasAway;
        private bool hasFired;

        public int Id => id;

        public int XCm { get; set; }

        public int ZCm { get; set; }

        public uint LocksUntil { get; private set; }

        public uint GoneUntil { get; private set; }

        public bool IsDown { get; private set; }

        public void Goes(Dice dice, uint turn, bool stays)
        {
            hasFired = false;
            IsDown = turn < downUntil;
            if (IsDown)
            {
                return;
            }

            if (turn >= until)
            {
                var (away, angle) = (dice.Next(300, 5_500), dice.Next(0, 360) * Math.PI / 180);
                (toXCm, toZCm, cm) = ((int)(Math.Cos(angle) * away), (int)(Math.Sin(angle) * away), dice.Of(0, 6, 17, 50, 50, 80));
                until = turn + (uint)dice.Next(40, 400);
                if (stays && dice.Once(2))
                {
                    // To the side of a thing in the yard, at a jog.
                    var on = Covers.Things[dice.Next(0, 7)].On;
                    (toXCm, toZCm, cm) = (((on.MinXCm + on.MaxXCm) / 2) - Round.MiddleXCm, ((dice.Once(2) ? on.MinZCm - 60 : on.MaxZCm + 60)) - Round.MiddleZCm, 50);
                }
            }

            var (dx, dz) = (toXCm - XCm, toZCm - ZCm);
            var left = Math.Sqrt(((double)dx * dx) + ((double)dz * dz));
            (XCm, ZCm) = left <= cm ? (toXCm, toZCm) : (XCm + (int)(dx * cm / left), ZCm + (int)(dz * cm / left));
            hiddenUntil = dice.Once(250) ? turn + (uint)dice.Next(1, 200) : hiddenUntil;
            GoneUntil = dice.Once(900) ? turn + (uint)dice.Next(1, 300) : GoneUntil;
            LocksUntil = dice.Once(600) ? turn + (uint)dice.Next(40, 300) : LocksUntil;
            aimsUntil = turn < LocksUntil && dice.Once(60) ? turn + 12 : aimsUntil;
            downUntil = dice.Once(2_500) ? turn + 60 : downUntil;
            hasFired = turn < LocksUntil && dice.Once(20);
        }

        public OpponentOther Seen(Played he)
        {
            var away = Math.Sqrt(Math.Pow(he.At.XCm - XCm, 2) + Math.Pow(he.At.ZCm - ZCm, 2));
            var goesFrom = away > wasAway + 5;
            wasAway = away;
            var pace = cm switch { 0 => Pace.Still, 6 => Pace.Creep, 17 => Pace.Stroll, 50 => Pace.Walk, _ => Pace.Run };
            return Other(XCm, ZCm, IsDown ? Pace.Still : pace) with
            {
                Id = id,
                IsSeen = he.Turn >= hiddenUntil,
                GoesFromHim = goesFrom,
                IsDown = IsDown,
                LocksHim = !IsDown && he.Turn < LocksUntil,
                TakesAimAtHim = !IsDown && he.Turn < aimsUntil,
                HasFired = hasFired,
            };
        }
    }

    // The same throws on every machine.
    internal sealed class Dice(ulong seed)
    {
        private ulong state = (seed * 0x9E37_79B9_7F4A_7C15) | 1;

        public int Next(int from, int to)
        {
            state ^= state << 13;
            state ^= state >> 7;
            state ^= state << 17;
            return from + (int)((state >> 11) % (ulong)(to - from));
        }

        public bool Once(int inSo) => Next(0, inSo) == 0;

        public int Of(params ReadOnlySpan<int> these) => these[Next(0, these.Length)];
    }
}
