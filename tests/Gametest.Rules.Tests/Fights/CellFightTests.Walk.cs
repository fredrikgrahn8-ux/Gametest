using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// Whoever is hit by a shot that slows can only walk for a while: what the server takes of his steps meanwhile, and what he is told.
// The figures are the tests' own: he walks for 15 turns. Player 2 goes east, and player 1 stands where it all began.
public partial class CellFightTests
{
    private const byte Heavy = (byte)FightAbility.CoveringFire;
    private const uint Walks = 15;
    private const uint WalksInTheGame = 30;

    // In centimetres a client turn, of which a second has fifteen: a calm walk, a jog and a run.
    private const int Stroll = 11;
    private const int Jog = 33;
    private const int Sprint = 53;

    private static readonly State Start = FindRun();

    // How he goes on whom a line is tried with.
    private static readonly string[] Ways = ["ahead", "to and fro", "round"];

    // It is the ability that says so, whichever kind it is.
    [Theory]
    [InlineData(Burst)]
    [InlineData(Heavy)]
    public void AJogIsRefusedWhileOneOnlyWalks(byte ability)
    {
        var (cell, hit, two) = Slowed(ability: ability);
        var turn = Goes(cell, two, hit, Cell.WalksFromTurns, Jog);

        var good = new PutBack(two.ClientTurn, two.At);
        var refusal = two.IsRefused(Jog);
        Assert.Equal((StepVerdict.TooFast, good), (refusal.Verdict, refusal.PutBack));
        Assert.Equal(good.State, PlaceOf(cell, Two));

        // From there he walks, and at any other pace he is refused again, until it is over. He was put back for that just now.
        Turn(cell, ++turn);
        turn = Goes(cell, two, turn, 3, Stroll);
        Assert.Null(two.IsRefused(Jog).PutBack);
        Assert.Equal(two.At, PlaceOf(cell, Two));
        Turn(cell, ++turn);
        Goes(cell, two, turn, hit + Walks - turn, Stroll);
    }

    // What he did before he could know of it is no fault of his.
    [Theory]
    [InlineData(Jog)]
    [InlineData(Sprint)]
    public void StepsOnTheirWayAtTheHitArePutBackByNobody(int step)
    {
        var (cell, hit, two) = Slowed();
        Assert.Equal(5u, Cell.WalksFromTurns);
        var from = two.At.XCm;
        var turn = Goes(cell, two, hit, 5, step);
        Assert.Equal(from + (5 * step), PlaceOf(cell, Two).XCm);
        Goes(cell, two, turn, Walks - 5, Stroll);
    }

    [Theory]
    [InlineData(Jog)]
    [InlineData(Sprint)]
    public void ThenHeJogsAgain(int step)
    {
        var (cell, hit, two) = Slowed();
        var turn = Goes(cell, two, hit, Walks - 2, Stroll);
        two.IsRefused(step);
        Assert.Equal(1, YouOf(Turn(cell, ++turn).States, Two).OnlyWalksTurns);

        // This is the turn it is over in.
        two.IsTaken(step);
        Assert.Equal(0, YouOf(Turn(cell, ++turn).States, Two).OnlyWalksTurns);
        Assert.Equal(hit + Walks, turn);
        Goes(cell, two, turn, 5, step);
    }

    // Over a second: the calm walk with what he carries, and the quarter more that every step is given.
    [Theory]
    [InlineData(0, 212)]
    [InlineData(6, 205)]
    [InlineData(27, 183)]
    public void WhoIsLoadedWalksAsSlowlyAsALoadedWalk(int kilograms, int atMostCm)
    {
        var recipe = kilograms switch { 0 => null, 6 => CrateRecipe.First, _ => CrateRecipe.Heavy };
        var (cell, hit, two) = Slowed(recipe: recipe);
        Assert.Equal(kilograms, CarriedLoad.Kilograms(cell.CarriedG(Two)));
        Goes(cell, two, hit, Cell.WalksFromTurns, Stroll);

        two.IsRefused(atMostCm + 1, over: 15);
        two.IsTaken(0);
        two.IsTaken(atMostCm, over: 15);
    }

    [Fact]
    public void HeIsToldHowLong()
    {
        // The first of it was told in the turn of the hit.
        var (cell, hit, two) = Slowed();
        var told = new List<int>();
        for (var turn = hit + 1; turn <= hit + Walks + 2; turn++)
        {
            two.IsTaken(0);
            var states = Turn(cell, turn).States;
            told.Add(YouOf(states, Two).OnlyWalksTurns);
            Assert.Equal(0, YouOf(states, One).OnlyWalksTurns);
        }

        Assert.Equal([14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0, 0, 0], told);
    }

    // Nobody walks who fell, or whom all that was done to him has been taken from.
    [Theory]
    [InlineData("falls")]
    [InlineData("is made whole")]
    public void ThenNothingIsLeftOfIt(string he)
    {
        var (cell, hit, two) = Slowed();
        var turn = Goes(cell, two, hit, 7, Stroll);
        if (he == "falls")
        {
            Harms(cell, ++turn, Two, 1_300);
            Assert.Equal((BodyState.Downed, 0), (Of(cell, Two).Body, YouOf(Turn(cell, ++turn).States, Two).OnlyWalksTurns));
            return;
        }

        cell.FighterOf(Two)!.MakeWhole(Ours, turn);
        two.IsTaken(Sprint);
        Assert.Equal(0, YouOf(Turn(cell, ++turn).States, Two).OnlyWalksTurns);
    }

    // The one who fires jogs all the while, and so does one in a world without a fight.
    [Fact]
    public void WhoIsNotHitGoesAsEver()
    {
        var (cell, hit, two) = Slowed();
        var one = new Walker(cell, One, PlaceOf(cell, One), 2);
        for (var turn = hit + 1; turn <= hit + Walks; turn++)
        {
            two.IsTaken(Stroll);
            one.IsTaken(Sprint);
            Turn(cell, turn);
        }

        var without = new Cell(Ground.SmallWorld);
        without.Join(Two, Start, "abc");
        two = new Walker(without, Two, Start, 0);
        for (var turn = 1u; turn <= 20; turn++)
        {
            two.IsTaken(Sprint);
            Assert.Equal(0, YouOf(without.Tick(turn), Two).OnlyWalksTurns);
        }
    }

    // Slowed anew in the very turn it was over, where the file lets one be: it is a new walk, and as long before a step is refused for it.
    [Fact]
    public void WhoIsSlowedAgainHasTheSameTimeToHearOfIt()
    {
        var figures = Slowing(Heavy, rest: 0);
        var (cell, hit, two) = Slowed(figures);
        var turn = Goes(cell, two, hit, Walks - 1, Stroll) + 1;
        new FightTurn(figures, Seed).Take(turn, cell.FighterOf(Two)!, 99, 10, FightAbility.CoveringFire, []);
        two.IsTaken(Jog);
        Assert.Equal((int)Walks, YouOf(Turn(cell, turn).States, Two).OnlyWalksTurns);
        Goes(cell, two, turn, Cell.WalksFromTurns, Jog);
        two.IsRefused(Jog);
    }

    // The line was gone as he was hit, and what comes when it is back is a jog over all that time.
    [Fact]
    public void AWalkStretchedOverTheHitIsPutBackOnce()
    {
        var (cell, hit, two) = Slowed();
        var turn = Run(cell, hit, 8);
        var good = new PutBack(two.ClientTurn, two.At);
        Assert.Equal(good, two.IsRefused(12 * Jog, over: 12).PutBack);
        Turn(cell, ++turn);
        Goes(cell, two, turn, 5, Stroll);
    }

    // What he sent before the put-back came to him is still on its way. None of it is a new fault, and none of it is taken: he would be
    // put to a place that he is just being taken from.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void WhatWasOnItsWayAtThePutBackIsLetGoBy(uint back)
    {
        var (cell, hit, two) = Slowed(Slowing(Heavy, walks: 40));
        var turn = Goes(cell, two, hit, Cell.WalksFromTurns, Jog);
        var good = PlaceOf(cell, Two);
        Assert.NotNull(two.IsRefused(Jog).PutBack);
        for (var on = 1; on <= 12; on++)
        {
            Turn(cell, ++turn);
            Assert.Null(two.IsRefused(Jog + (on * Stroll)).PutBack);
        }

        // And then he is heard from there, though the first of it may be lost.
        Turn(cell, ++turn);
        two.IsTaken((int)back * Stroll, over: back);
        Assert.Equal(good.XCm + ((int)back * Stroll), PlaceOf(cell, Two).XCm);
        Turn(cell, ++turn);
        two.IsRefused(Jog);
    }

    // He had turned round, and passes the very place again before the put-back has come to him. The server follows him from there, and
    // hears him from where he was put all the same.
    [Fact]
    public void WhoHadTurnedRoundIsHeardFromWhereHeWasPut()
    {
        var (cell, hit, two) = Slowed(Slowing(Heavy, walks: 40));
        var turn = Goes(cell, two, hit, Cell.WalksFromTurns, Jog);
        var good = two.At;
        Assert.NotNull(two.IsRefused(Jog).PutBack);
        Turn(cell, ++turn);
        turn = Goes(cell, two, turn, 10, -Stroll);
        Assert.Equal(good.XCm - (10 * Stroll), PlaceOf(cell, Two).XCm);

        two.IsTaken((10 * Stroll) + Stroll);
        Assert.Equal(good.XCm + Stroll, PlaceOf(cell, Two).XCm);
        Turn(cell, ++turn);
        Goes(cell, two, turn, 10, Stroll);
    }

    // By then he may go as he likes again. From where he was put he is heard while he can have walked from there to where he is, and not
    // from any place farther away.
    [Theory]
    [InlineData(2, true)]
    [InlineData(5, false)]
    public void HeIsHeardFromWhereHeWasPutWhileThatIsAWalkAway(uint runs, bool isHeard)
    {
        var (cell, hit, two) = Slowed(Slowing(Heavy, walks: 10));
        var turn = Goes(cell, two, hit, Cell.WalksFromTurns, Jog);
        var put = two.At;
        Assert.NotNull(two.IsRefused(Jog).PutBack);
        Turn(cell, ++turn);
        turn = Goes(cell, two, turn, 3, Stroll);
        Goes(cell, two, turn, runs, Sprint);

        var back = put.XCm - two.At.XCm;
        if (isHeard)
        {
            two.IsTaken(back);
            Assert.Equal(put, PlaceOf(cell, Two));
            return;
        }

        two.IsRefused(back);
        Assert.Equal(two.At, PlaceOf(cell, Two));
        Goes(cell, two, cell.Turn, 1, Sprint);
    }

    // The window goes back there once for one put-back.
    [Fact]
    public void HeIsHeardFromWhereHeWasPutOnce()
    {
        var (cell, hit, two) = Slowed(Slowing(Heavy, walks: 40));
        var turn = Goes(cell, two, hit, Cell.WalksFromTurns, Jog);
        two.IsRefused(Jog);
        Turn(cell, ++turn);
        turn = Goes(cell, two, turn, 4, -Stroll);
        two.IsTaken(4 * Stroll);
        Turn(cell, ++turn);
        turn = Goes(cell, two, turn, 4, -Stroll);
        Assert.Null(two.IsRefused(4 * Stroll).PutBack);
        Turn(cell, ++turn);
        Goes(cell, two, turn, 4, Stroll);
    }

    // A state older than one that was refused says nothing, nor does that one if it comes twice.
    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void AnOlderStateAfterARefusedOneIsIgnored(uint older)
    {
        var (cell, hit, two) = Slowed();
        Goes(cell, two, hit, Cell.WalksFromTurns, Jog);
        two.IsRefused(3 * Jog, over: 3);
        var again = new PlayerState(two.ClientTurn - older, two.At with { XCm = two.At.XCm + (3 * Jog) });
        Assert.Equal(UpdateResult.Ignored, cell.Update(Two, again, out var refusal));
        Assert.Null(refusal);
    }

    [Fact]
    public void WhoIsNotHeardFromWhereHeWasPutIsPutThereAgainTwoSecondsLater()
    {
        var (cell, hit, two) = Slowed(Slowing(Heavy, walks: 60));
        var turn = Goes(cell, two, hit, Cell.WalksFromTurns, Jog);
        var sent = new List<uint>();
        for (var on = 1; turn < hit + 59; on++)
        {
            if (two.IsRefused(on * Jog).PutBack is not null)
            {
                sent.Add(turn - hit);
            }

            Turn(cell, ++turn);
        }

        Assert.Equal([5, 25, 45], sent);
    }

    // A new window counts its turns from the server's, and was put back nowhere.
    [Fact]
    public void ANewWindowIsHeardFromItsFirstState()
    {
        var (cell, hit, two) = Slowed(logOut: true);
        Goes(cell, two, hit, Cell.WalksFromTurns, Jog);
        Assert.NotNull(two.IsRefused(Jog).PutBack);
        Assert.True(cell.WindowLeft(Two));
        Assert.True(cell.WindowBack(Two));

        two = new Walker(cell, Two, two.At, 0);
        two.IsTaken(0);
        two.IsTaken(Stroll);
        two.IsRefused(Jog);
    }

    // The whole way there and back: a window that does as it is told as soon as it is told, however late that is, and that loses some of what
    // it sends and of what it is told. Where the line is even it is never put back for what it did in time, and else once. Where it is
    // not, each message is late by some of what is said, and a put-back, which is never lost, by as long as it takes to send it again. It is once as long as he is heard from there within two seconds.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 0)]
    [InlineData(100, 0)]
    [InlineData(180, 0)]
    [InlineData(300, 1)]
    [InlineData(500, 1)]
    [InlineData(50, 1, 10)]
    [InlineData(180, 1, 10)]
    [InlineData(300, 1, 25)]
    [InlineData(500, 1, 25)]
    [InlineData(100, 0, 0, 60)]
    [InlineData(100, 1, 10, 150)]
    [InlineData(180, 1, 10, 100)]
    [InlineData(300, 1, 25, 150)]
    public void AnHonestPlayerIsPutBackOnceAtMost(int delayMs, int atMost, int lostPercent = 0, int unevenMs = 0)
    {
        foreach (var walks in new[] { Walks, WalksInTheGame })
        {
            for (var seed = 1; seed <= 40; seed++)
            {
                foreach (var way in Ways)
                {
                    var (sent, taken, behind) = IsSlowedAndGoesOn(walks, delayMs, lostPercent, unevenMs, way, new Random(seed));
                    var he = $"{way}, {walks} turns, {seed}";
                    Assert.True(sent <= atMost && taken == sent, $"{he}: put back {sent} times, and {taken} came to him");
                    Assert.True(behind <= ((delayMs + unevenMs) / 60) + 10, $"{he}: the last step that was taken is {behind} of his turns old");
                    Assert.True(lostPercent + unevenMs > 0 || way != "ahead" || sent == atMost, $"{he}: put back {sent} times");
                }
            }
        }
    }

    // The worst line there is: half a second each way, a quarter of it lost, and the put-back itself comes most of two seconds after it was
    // sent. What he sends from there is then heard after the two seconds in which the server remembers it, so it takes him somewhere else, and
    // sends the next while that one is on its way. Most have it once all the same, and some far oftener than that.
    [Theory]
    [InlineData(500, 25, 150, 8, 37)]
    public void AcrossTheWorstLineSomeArePutBackAgainAndAgain(int delayMs, int lostPercent, int unevenMs, int atMost, int oftener)
    {
        var sent = (from walks in new[] { Walks, WalksInTheGame } from seed in Enumerable.Range(1, 40) from way in Ways select IsSlowedAndGoesOn(walks, delayMs, lostPercent, unevenMs, way, new Random(seed)).Sent).ToList();
        Assert.Equal((240, 1), (sent.Count, sent.Min()));
        Assert.InRange(sent.Max(), 1, atMost);
        Assert.InRange(sent.Count(s => s > 1), 0, oftener);
    }

    // How often the server put him back, how often he went back, and how old the last of his steps is that it has taken, six seconds after
    // the hit. Where in his own turns he is hit differs.
    private static (int Sent, int Taken, uint Behind) IsSlowedAndGoesOn(uint walks, int delayMs, int lostPercent, int unevenMs, string way, Random random)
    {
        var hitAt = 1_000 + (random.Next(2) * TurnClock.TurnMilliseconds);
        var firstLook = random.Next(6);
        var figures = Slowing(Heavy, walks);
        var cell = new Cell(Ground.SmallWorld) { Fight = World(figures) };
        cell.Join(Two, Start with { XCm = Start.XCm + 2_000 }, "abc");
        var client = new SimulatedClient(PlaceOf(cell, Two), delayMs, LateMs);
        var sent = 0;
        for (var look = 0; ; look++)
        {
            var now = look * 1000L / SimulatedClient.LooksPerSecond;
            if (now % TurnClock.TurnMilliseconds == 0)
            {
                foreach (var state in client.Arrived(now).Where(s => !IsLost()))
                {
                    cell.Update(Two, state, out var refusal);
                    if (refusal?.PutBack is { } back)
                    {
                        sent++;
                        client.Tell(back, now, LateMs() + (unevenMs > 0 && IsLost() ? (2 * delayMs) + 100 : 0));
                    }
                }

                if (now >= hitAt + 6_000)
                {
                    var last = cell.SaveOf(Two)!;
                    Assert.Equal(client.Sent[last.LastTurn!.Value], last.State);
                    return (sent, client.PutBackAtMs.Count, client.Sent.Keys.Max() - last.LastTurn.Value);
                }

                var turn = cell.Turn + 1;
                if (now == hitAt)
                {
                    new FightTurn(figures, Seed).Take(turn, cell.FighterOf(Two)!, 99, 10, FightAbility.CoveringFire, []);
                }

                cell.RunFight(turn);
                var told = cell.Tick(turn).Single().Message;
                if (!IsLost())
                {
                    client.Tell(told, now, LateMs());
                }
            }

            var (sin, cos) = way switch
            {
                "ahead" => (0, 1),
                "to and fro" => (0, (now / 700) % 2 == 0 ? 1 : -1),
                _ => Math.SinCos(now / 400.0),
            };
            var speed = client.OnlyWalks ? FootSpeeds.StrollCmPerSecond : FootSpeeds.WalkCmPerSecond;
            client.Walks = ((int)(speed * cos), (int)(speed * sin));
            if (look >= firstLook)
            {
                client.Look(now);
            }
        }

        bool IsLost() => random.Next(100) < lostPercent;
        long LateMs() => random.Next(unevenMs + 1);
    }

    private static FightFigures Slowing(byte ability, uint walks = Walks, uint rest = 12)
    {
        var abilities = Abilities(310);
        abilities[(FightAbility)ability] = abilities[(FightAbility)ability] with { OnlyWalksTurns = (int)walks, OnlyWalksRestTurns = (int)rest };
        return Ours with { Abilities = abilities };
    }

    // Player 2 jogs, and is hit by player 1 with a shot that slows. The turn of the hit has been run.
    private static (Cell Cell, uint Hit, Walker Two) Slowed(FightFigures? figures = null, byte ability = Heavy, CrateRecipe? recipe = null, bool logOut = false)
    {
        figures ??= Slowing(ability);
        var cell = new Cell(Ground.SmallWorld) { Fight = World(figures), LogOut = logOut, GroundThings = recipe is null ? [] : [(1, Start.XCm, Start.ZCm, recipe)] };
        cell.Join(One, Start, "abc");
        cell.Join(Two, Start, "abc");
        Moves(cell, One, 1, Start);
        Moves(cell, One, 2, Start);
        if (recipe is not null)
        {
            cell.Settle(cell.TryPickUp(Two, 1, 1).Booking!.Key, BookOutcome.Booked, 1);
        }

        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        var turn = Run(cell, 0, FullOnStill);
        var two = new Walker(cell, Two, Start, 0);
        cell.Press(One, ability, 1, turn + 1);
        while (true)
        {
            two.IsTaken(recipe is null ? Jog : 0);
            if (Turn(cell, ++turn) is var (events, states) && events.Any(e => e is { Kind: FightEventKind.Went, HarmTenths: > 0 }))
            {
                Assert.Equal((int)figures.Of((FightAbility)ability)!.OnlyWalksTurns, YouOf(states, Two).OnlyWalksTurns);
                return (cell, turn, two);
            }
        }
    }

    // A step of one client turn in each of so many turns, and every one is taken.
    private static uint Goes(Cell cell, Walker he, uint from, uint turns, int step)
    {
        for (var turn = from + 1; turn <= from + turns; turn++)
        {
            he.IsTaken(step);
            Turn(cell, turn);
        }

        return from + turns;
    }

    // A place with sixty metres that one can walk on to the east of it.
    private static State FindRun()
    {
        for (var x = -190_000; x < 190_000; x += 997)
        {
            for (var z = -110_000; z < 190_000; z += 991)
            {
                if (Enumerable.Range(0, 61).All(i => Enumerable.Range(-10, 21).All(j => Ground.SmallWorld.Passable(x + (i * 100), z + (j * 100)))))
                {
                    return new(x, z, 0);
                }
            }
        }

        throw new InvalidOperationException("no place to walk in the small world");
    }

    // One who goes east, and the turns his window counts. Where he is, is where the server last took him to.
    private sealed class Walker(Cell cell, int who, State at, uint clientTurn)
    {
        public State At { get; private set; } = at;

        public uint ClientTurn { get; private set; } = clientTurn;

        public void IsTaken(int cm, uint over = 1)
        {
            Assert.Equal(UpdateResult.Updated, Sends(cm, over, out var refusal));
            Assert.Null(refusal);
            At = At with { XCm = At.XCm + cm };
        }

        public StepRefusal IsRefused(int cm, uint over = 1)
        {
            Assert.Equal(UpdateResult.Refused, Sends(cm, over, out var refusal));
            return refusal!;
        }

        private UpdateResult Sends(int cm, uint over, out StepRefusal? refusal) =>
            cell.Update(who, new PlayerState(ClientTurn += over, At with { XCm = At.XCm + cm }), out refusal);
    }
}
