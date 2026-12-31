using System.Globalization;
using System.Text.RegularExpressions;
using Gametest.CellServer;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Rules;
using Gametest.Rules.Fights;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Sending;
using Gametest.Rules.Tests.Fights;

namespace Gametest.Services.Tests;

/// <summary>
/// What the cell server makes of a press in a fight, on the real clock (<see cref="OneCellServer"/>): it runs the fight in the turn
/// the press comes, and answers in it. The pause is 3 turns here, a lock takes 2 seconds, and a burst is 90 points of the 250 there are.
/// </summary>
public partial class CellHostFightTests
{
    private const byte Burst = (byte)FightAbility.ControlledBurst;

    private static readonly string Json = OurFight.Json
        .Replace("\"pauseSeconds\": 1.0", "\"pauseSeconds\": 0.3", StringComparison.Ordinal)
        .Replace("\"growsPercentPerSecondOnOneStillAndSilent\": 20", "\"growsPercentPerSecondOnOneStillAndSilent\": 50", StringComparison.Ordinal)
        .Replace("\"harm\": 21", "\"harm\": 90", StringComparison.Ordinal);

    [GeneratedRegex(@"\((?:graze|hit|bite)\)")]
    private static partial Regex HowItHit();

    [Fact]
    public async Task TheHostAnswersInTheSameTurnAsItFires()
    {
        var server = New(outpost: false);
        await using (server)
        {
            await LocksAsync(server);
            server.Send(new PressAbility(Burst, 9));
            await server.UntilAsync(() => server.Told<Positions>(2).Any(p => p.You?.Suit < 100));
            await server.UntilAsync(() => server.Told<PressAnswer>().Count == 1);
        }

        Assert.Equal(new PressAnswer(9, 0, 3), server.Told<PressAnswer>().Single());
        var turn = server.Cell.Copies.Single(c => c.PlayerId == 1).ShotTurn;
        var hit = server.Told<Positions>(2).First(p => p.You?.Suit < 100);
        Assert.Equal(turn, hit.Turn);

        // It is sent so that it cannot be lost: the key stays dark by it.
        Assert.True(server.ToPlayer().Single(e => !e.Gone && Codec.Decode(e.Payload) is PressAnswer).Reliable);

        // The answer comes after all that was said in the turn before, and before what each is shown of this one. The turns are not told
        // apart by their numbers: on the clock two can have the same, and one can be passed over.
        var answered = server.IndexOf((subject, data) => Said(subject, data, 1) is PressAnswer);
        var struck = server.Told<Positions>(2).TakeWhile(p => !(p.You?.Suit < 100)).Count();
        Assert.InRange(answered, Shown(2, struck - 1), Shown(2, struck));
        var before = server.Told<Positions>(1).TakeWhile((_, i) => Shown(1, i) < answered).Count();
        Assert.Equal(turn, server.Told<Positions>(1)[before].Turn);

        // The log has the shot, to the tenth.
        var he = server.Cell.FighterOf(2)!;
        var shot = Assert.Single(server.Log, l => l.StartsWith("fight:", StringComparison.Ordinal));
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"fight: player 1 at player 2, Controlled Burst, {(2_000 - he.SuitTenths) / 10m:0.#} (how), suit {he.SuitTenths / 10m:0.#}, body 50"), HowItHit().Replace(shot, "(how)"));

        int Shown(int player, int time) => server.IndexOf((subject, data) => Said(subject, data, player) is Positions, time);
    }

    // In the turn it is fired in, so that it cannot be lost, and not also as a sound.
    [Fact]
    public async Task TheHostTellsOfAShotToWhoSeesIt()
    {
        await using var server = New(outpost: false);
        await LocksAsync(server);
        server.Send(new PressAbility(Burst, 1));
        await server.UntilAsync(() => server.Told<ShotsTold>(1).Count == 1 && server.Told<ShotsTold>(2).Count == 1);
        var after = server.Told<Positions>(2).Count + 5;
        await server.UntilAsync(() => server.Told<Positions>(2).Count > after);

        var turn = server.Cell.Copies.Single(c => c.PlayerId == 1).ShotTurn;
        var heft = Enum.Parse<FightHeft>(HowItHit().Match(Assert.Single(server.Log, l => l.StartsWith("fight:", StringComparison.Ordinal))).Value.Trim('(', ')'), ignoreCase: true);
        foreach (var player in (int[])[1, 2])
        {
            var told = Assert.Single(server.Told<ShotsTold>(player));
            Assert.Equal((turn, new ToldShot(1, 2, Burst, (byte)heft, 0)), (told.Turn, Assert.Single(told.Shots)));
            Assert.Empty(server.Told<Heard>(player));
        }

        Assert.All(server.ToPlayer().Where(e => !e.Gone && Codec.Decode(e.Payload) is ShotsTold), e => Assert.True(e.Reliable));
    }

    // So many stand close by that their positions fill the turn to the ceiling: what is told of twenty shots a turn is taken from them.
    [Fact]
    public async Task WhatTheHostTellsOfShotsIsWithinTheTurnsBytes()
    {
        const int people = 300;
        await using var server = New(outpost: false, owners: (2, 1));
        server.Join(default);
        Other[] crowd = [.. Enumerable.Range(100, people).Select(id => new Other(id, new((id % 20) * 100, (id / 20) * 100, 0)))];
        var (last, turns, number) = (0u, 0, 0u);
        server.WhenPublished = Stalls;
        await server.UntilAsync(() => Comes() >= 40);

        // Each turn that the server ran, whatever its number (OneCellServer.TurnsRun), with the bytes of its shots and of its positions.
        var ran = server.TurnsRun(neighbour: 2)
            .Select(t => (Turn: t.OfType<Positions>().Select(p => p.Turn).Concat(t.OfType<ShotsTold>().Select(s => s.Turn)).FirstOrDefault(), Shots: Bytes<ShotsTold>(t), Positions: Bytes<Positions>(t)))
            .Where(t => t.Turn > 0).ToList();

        // It runs one for each number that the clock passes. There can be one more when the first or the last lies at the edge of its
        // number, and one more when the first was held up and the next came in its own time; but not more, however uneven they are. It is
        // counted from the sixth: in the first ones there is so much to do that some numbers are passed over.
        var steady = ran.Skip(5).ToList();
        var passed = steady[^1].Turn - steady[0].Turn + 1;
        Assert.True(steady.Count <= passed + 2, $"{steady.Count} turns while the clock passed {passed}");

        // The last few are left out, since some of what was sent in them may be missing here, and the first ones, since all three
        // hundred were new then.
        var measured = ran.Where(t => t.Turn < last - 2 && t.Turn > last - 20).ToList();
        Assert.All(measured, t => Assert.InRange(t.Shots + t.Positions, 0, Outbox.MaxDownBytesPerTurn));

        // And it is no more by the clock, whose 17 turns these are: only one that was late from before them can have been run in them too.
        Assert.InRange(measured.Count, 0, 17 + 1);

        var full = measured.Where(t => t.Shots > 100).Select(t => t.Shots + t.Positions).ToList();
        Assert.True(full.Count >= 5, $"hardly tried: {full.Count} turns");
        Assert.True(full.Max() > 2_900, $"at most {full.Max()} bytes, so there was room for all");

        static int Bytes<T>(IEnumerable<IMessage> sent)
            where T : IMessage => sent.OfType<T>().Sum(m => Codec.Encode(m).Length);

        // As on a slow machine: a turn lasts until the clock has gone on by two. One number is then passed over, and the late
        // turn has the same as the one after it, unless the clock's turn begins just when the host's does.
        static void Stalls()
        {
            var turn = OneCellServer.Ago(0);
            while (turn % 6 == 0 && OneCellServer.Ago(0) < turn + 2)
            {
                Thread.Sleep(1);
            }
        }

        // Once a turn the other server shows them, and twenty of them have fired.
        int Comes()
        {
            var turn = OneCellServer.Ago(0);
            if (turn != last)
            {
                (last, turns) = (turn, turns + 1);
                FightShot[] shots = [.. crowd.Take(20).Select(o => new FightShot(o.PlayerId, ++number, turn, o.PlayerId + 20, 0, Burst, (byte)FightHeft.Hit))];
                server.Give(Subjects.Cell(1, "shadows"), Codec.EncodeInternal(new ShadowCopies(2, crowd, Shots: shots)));
            }

            return turns;
        }
    }

    // Two of one server shoot by the border: whoever stands on the other side may see it, and is told by its own server.
    [Fact]
    public async Task TheHostSendsAShotToTheNeighbourWhosePlayersMaySeeIt()
    {
        await using var server = New(outpost: false, owners: (1, 2));
        server.Join(new(-150_300, 0, 0));
        server.Join(new(-150_800, 0, 0), 2);
        server.Send(new Mark());
        await server.UntilAsync(() => server.Told<Effect>().Any(e => e is { PlayerId: 2, YourLock: 100 }));
        server.Send(new PressAbility(Burst, 1));
        await server.UntilAsync(() => Shots().Any());

        var shot = Assert.Single(Shots().Distinct());
        Assert.Equal((1, 2, 0, server.Cell.Copies.Single(c => c.PlayerId == 1).ShotTurn), (shot.Who, shot.At, shot.HarmTenths, shot.Turn));
        Assert.NotEqual(0, shot.Heft);

        IEnumerable<FightShot> Shots() => server.All<ShadowCopies>(Subjects.Cell(2, "shadows")).SelectMany(l => l.Shots ?? []);
    }

    // An aim that goes, one that a step breaks, and one whose mark is let go of: each is answered at the press, and the two that came to
    // nothing once more, without a number. The log has them all.
    [Fact]
    public async Task TheHostSaysHowAnAimWent()
    {
        var json = Json.Replace("\"recoverySeconds\": 5.5", "\"recoverySeconds\": 0.2", StringComparison.Ordinal);
        await using var server = new OneCellServer(new MemorySaveStore(), new MemoryLedgerStore(), keepsWorld: false, cell: new Cell { Fight = new(FightFile.Parse(json), 20_261_230, json) });
        await LocksAsync(server);
        server.Send(new PlayerState(1, default));
        server.Send(new PlayerState(2, default));
        await TakesAimAsync(1);
        await server.UntilAsync(() => Fight().Count == 2);

        // The pause after it has to be over.
        await Task.Delay(500);
        await TakesAimAsync(2);
        server.Send(new PlayerState(3, new(0, 20, 0)));
        server.Send(new PlayerState(4, new(0, 20, 0)));
        await server.UntilAsync(() => server.Told<PressAnswer>().Count == 3);

        await Task.Delay(1_000);
        await TakesAimAsync(3);
        server.Send(new ClearMark());
        await server.UntilAsync(() => server.Told<PressAnswer>().Count == 5);

        Assert.Equal([(1, FightRefusal.None), (2, FightRefusal.None), (0, FightRefusal.Broke), (3, FightRefusal.None), (0, FightRefusal.Stopped)], server.Told<PressAnswer>().Select(a => ((int)a.Number, (FightRefusal)a.Why)));
        var said = Fight();
        Assert.Equal(6, said.Count);
        var goes = server.Cell.Copies.Single(c => c.PlayerId == 1).ShotTurn;
        Assert.InRange(goes - uint.Parse(said[0].Split(' ')[^1], CultureInfo.InvariantCulture), 0u, 2u); // a turn may be passed over
        Assert.StartsWith("fight: player 1 takes aim, goes in turn ", said[0], StringComparison.Ordinal);
        Assert.StartsWith("fight: player 1 at player 2, Covering Fire, ", said[1], StringComparison.Ordinal);
        Assert.StartsWith("fight: player 1 takes aim, goes in turn ", said[2], StringComparison.Ordinal);
        Assert.Equal("fight: player 1's aim is broken", said[3]);
        Assert.StartsWith("fight: player 1 takes aim, goes in turn ", said[4], StringComparison.Ordinal);
        Assert.Equal("fight: player 1's aim is stopped", said[5]);

        List<string> Fight() => [.. server.Log.Where(l => l.StartsWith("fight:", StringComparison.Ordinal))];

        async Task TakesAimAsync(byte number)
        {
            server.Send(new PressAbility((byte)FightAbility.CoveringFire, number));
            await server.UntilAsync(() => server.Told<PressAnswer>().Any(a => a.Number == number));
        }
    }

    [Fact]
    public async Task TheHostSaysWhoFalls()
    {
        await using var server = New(outpost: false);
        await LocksAsync(server);

        byte number = 0;
        while (!server.Told<Positions>(2).Any(p => p.You is { Body: 2 }))
        {
            Assert.True(number < 100, "he never falls");
            server.Send(new PressAbility(Burst, number++));
            await Task.Delay(100);
        }

        await server.UntilAsync(() => server.Log.Contains("fight: player 2 falls"));
        var said = server.Log.Where(l => l.StartsWith("fight:", StringComparison.Ordinal)).ToList();
        Assert.Equal("fight: player 2 falls", said[^1]);
        Assert.EndsWith(", suit 0, body 0", said[^2], StringComparison.Ordinal);
        Assert.InRange(said.Count, 4, 8);
        await server.UntilAsync(() => server.Told<PressAnswer>().Count(a => a.Why == 0) == said.Count - 1);
    }

    // Once a second, however often he presses, and again after it: he presses anew as soon as he is answered, until he has been told
    // twice. The second is counted in the turns he pressed in, so a slow machine gives fewer presses and the same rule. The first is
    // among the first messages the server gets.
    [Fact]
    public async Task InTownTheHostSaysTheOldWordsAndTakesThePressBack()
    {
        await using var server = New(outpost: true);
        server.Join(OneCellServer.AtLocker);
        byte pressed = 0;
        while (server.Told<Told>().Count < 2)
        {
            Assert.True(pressed < 100, "he is never told again");
            server.Send(new PressAbility(Burst, ++pressed));
            await server.UntilAsync(() => server.Told<PressAnswer>().Count == pressed);
        }

        Assert.Equal(Enumerable.Range(1, pressed).Select(n => new PressAnswer((byte)n, (byte)FightRefusal.NobodyMarked, 0)), server.Told<PressAnswer>());

        var asked = new List<uint>();
        for (var n = 0; n < pressed; n++)
        {
            asked.Add(await TurnOfAsync(server, server.IndexOf((subject, data) => Said(subject, data, 1) is PressAnswer, n)));
        }

        uint[] told = [await TurnOfAsync(server, Words(0)), await TurnOfAsync(server, Words(1))];
        Assert.Equal([asked[0], asked.First(turn => turn >= asked[0] + 10)], told);
        Assert.All(server.Told<Told>(), t => Assert.Equal((byte)ToldWhat.NoShotsInTown, t.What));
        Assert.Equal(2, server.Log.Count(l => l == "1 did not shoot: town"));
        Assert.DoesNotContain(server.Log, l => l.StartsWith("fight:", StringComparison.Ordinal));

        int Words(int time) => server.IndexOf((subject, data) => Said(subject, data, 1) is Told, time);
    }

    [Fact]
    public async Task InAnotherWorldTheHostSaysNothingToAPress()
    {
        await using var server = new OneCellServer(new MemorySaveStore(), new MemoryLedgerStore(), keepsWorld: false, cell: new Cell { Outpost = true });
        server.Join(OneCellServer.AtLocker);
        await server.UntilAsync(() => server.Told<Positions>().Count > 0);

        server.Send(new PressAbility(Burst, 1));
        var before = server.Told<Positions>().Count;
        await server.UntilAsync(() => server.Told<Positions>().Count > before + 5);
        Assert.Empty(server.Told<PressAnswer>());
        Assert.Empty(server.Told<Told>());

        // Today's shot is told as before.
        server.Send(new Fire());
        await server.UntilAsync(() => server.Told<Told>().Count == 1);
        Assert.Single(server.Log, "1 did not shoot: town");
    }

    // All in the first messages that a new server gets, when it has no turn behind it.
    [Fact]
    public async Task TheFirstMarkOfAServerIsShownAtNought()
    {
        await using var server = New(outpost: false);
        server.Join(default);
        server.Join(new(500, 0, 0), 2);
        server.Send(new Mark());

        await server.UntilAsync(() => server.Told<Effect>().Any(e => e.YourLock > 20));
        var first = server.Told<Effect>().First(e => e.Marked);
        Assert.Equal((2, 0), (first.PlayerId, first.YourLock));
    }

    // What the world module says of his body reaches the fight, and what he has left when he goes reaches the world module.
    [Fact]
    public async Task ABodyIsAsHurtAfterTheHostHasTakenItInAndLetItGo()
    {
        await using var server = New(outpost: false);
        server.Join(default, reply: new JoinReply(1, default, 1, Suit: 0, Body: (byte)BodyState.Damaged, Returns: true, BodyTenths: 140));
        await server.UntilAsync(() => server.Told<Positions>().Count > 0);
        server.Leave();
        await server.UntilAsync(() => server.LeftTheWorld().Count > 0);

        Assert.Equal((1, new LastSeen(default, 0, (byte)BodyState.Damaged, BodyTenths: 140)), Assert.Single(server.LeftTheWorld()));
    }

    // It is saved in the turn it comes, and nothing of it is lost on the way: only the heat has cooled.
    [Fact]
    public async Task TheHostTakesAFighterOverWithAllHeHas()
    {
        var reckoned = OneCellServer.Ago(3);
        var fight = new SavedFight(1_235, 500, 6_000, reckoned, reckoned + 3, 0, 0, 9, [0, 0, reckoned + 80], 0, 0);
        await using var server = New(outpost: false);
        server.HandOver(new HandOver(1, default, 5, Suit: 62, Fight: fight));
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Length > 0));

        var row = server.Saves.First(s => s.Players.Length > 0);
        var saved = row.Players.Single().Player.Fight!;
        Assert.Equal(fight with { Heat = saved.Heat, Reckoned = row.Turn }, saved);
        Assert.Equal(6_000 - ((row.Turn - reckoned) * FightFile.Parse(Json).HeatCools), saved.Heat);
    }

    // The next cell server fell before anybody knew whether it had taken him up, and he comes back here. Nobody saw the turns between.
    [Fact]
    public async Task WhoIsTakenBackKeepsHisMarkAndTheLockBeginsAnew()
    {
        var before = 0;
        await using var server = await FallsAsHeGoesAsync(s =>
        {
            before = s.Saves.Count;
            s.TakesOverFrom(2);
        });

        var row = await FirstRowAsync(server, before);
        Assert.Contains("took back 1: cell server 2 fell", server.Log);
        Assert.Equal((2, 0), (row.Marked, row.Lock));
    }

    // Or he goes on to a third server, which must be told that he was sent again. The one he was sent to first gives him the lock he had.
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public async Task OnlyWhoIsSentAgainHasHisLockBegunAnew(int to)
    {
        await using var server = to == 2 ? New(outpost: false, owners: (1, 2)) : await FallsAsHeGoesAsync(s => s.TheEastGoes(2, to));
        var had = to == 2 ? await GoesOverAsync(server) : null;
        if (to != 2)
        {
            await server.UntilAsync(() => server.Log.Contains("handed over 1 to 3 again: cell server 2 fell"));
        }

        await using var next = New(outpost: false, owners: (1, to), server: to);
        next.HandOver(new HandOver(2, new(-149_000, 0, 0), 5));
        next.HearsWhatWasSentBy(server);

        var row = await FirstRowAsync(next, 0);
        Assert.Contains("adopted 1 from 1", next.Log);
        Assert.Equal(2, row.Marked);

        // On a machine so slow that he was held for more than a second it is as when he is sent again (WhoWasHeldTooLong).
        if (had is not null && await TurnOfAsync(server, Sent(server), 2) - had.Reckoned <= 10)
        {
            Assert.InRange(row.Lock, had.Lock, FightLock.Full);
        }
        else
        {
            Assert.Equal(0, row.Lock);
        }
    }

    // The world module is silent for more than a second, and so long the hand-over waits: those turns nobody saw either.
    [Fact]
    public async Task WhoWasHeldTooLongHasHisLockBegunAnew()
    {
        await using var server = New(outpost: false, owners: (1, 2));
        await GoesOverAsync(server, isHeld: true);
        await using var next = New(outpost: false, owners: (1, 2), server: 2);
        next.HandOver(new HandOver(2, new(-149_000, 0, 0), 5));
        next.HearsWhatWasSentBy(server);

        var row = await FirstRowAsync(next, 0);
        Assert.Contains("adopted 1 from 1", next.Log);
        Assert.Equal((2, 0), (row.Marked, row.Lock));
    }

    // He is fired at across the border: his server is told of it with the copies of five turns, and the log has no suit to say. On the
    // clock a turn's number can be passed over, or come twice, so it is asked of each list by its turn, and not how many they are.
    [Fact]
    public async Task TheHostSendsAHitToTheServerOfWhoWasHit()
    {
        await using var server = New(outpost: false, owners: (1, 2));
        server.Join(new(-150_300, 0, 0));
        Shows();
        server.Send(new Mark());
        await server.UntilAsync(() => Shows() && server.Told<Effect>().Any(e => e is { PlayerId: 7, YourLock: 100 }));
        server.Send(new PressAbility(Burst, 1));
        await server.UntilAsync(() => Shows() && Lists().SkipWhile(l => l.Shots is null).Any(l => l.Shots is null));

        var shot = Assert.Single(Lists().SelectMany(l => l.Shots ?? []).Distinct());
        var lists = Lists().SkipWhile(l => l.Shots is null).ToList();
        var before = Lists().TakeWhile(l => l.Shots is null).Count();
        for (var i = 0; i < lists.Count; i++)
        {
            var turn = await TurnOfAsync(server, server.IndexOf((subject, _) => subject == Subjects.Cell(2, "shadows"), before + i));
            Assert.True(i > 0 || turn == shot.Turn, "it is not told of in the turn it is fired");
            Assert.Equal(turn < shot.Turn + 5 ? [shot] : null, lists[i].Shots);
        }

        Assert.Equal((1, 7, Burst, server.Cell.Copies.Single().ShotTurn), (shot.Who, shot.At, shot.Ability, shot.Turn));
        Assert.InRange(shot.HarmTenths, 700, 1_100);
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"fight: player 1 at player 7, Controlled Burst, {shot.HarmTenths / 10m:0.#} ({$"{(FightHeft)shot.Heft}".ToLowerInvariant()})"), Assert.Single(server.Log, l => l.StartsWith("fight:", StringComparison.Ordinal)));

        IEnumerable<ShadowCopies> Lists() => server.All<ShadowCopies>(Subjects.Cell(2, "shadows"));

        // The other server says each time that he is there.
        bool Shows()
        {
            server.Give(Subjects.Cell(1, "shadows"), Codec.EncodeInternal(new ShadowCopies(2, [new Other(7, new(-149_500, 0, 0))])));
            return true;
        }
    }

    [Fact]
    public async Task TheHostTakesAHitFromTheNeighbourOnceAndSaysSo()
    {
        await using var server = New(outpost: false);
        server.Join(default);
        await server.UntilAsync(() => server.Told<Positions>().Count > 0);
        var shot = new FightShot(7, 3, OneCellServer.Ago(1), 1, 900, Burst, (byte)FightHeft.Hit);
        for (var time = 0; time < 5; time++)
        {
            Comes(shot);
            await Task.Delay(100);
        }

        await server.UntilAsync(() => server.Told<Positions>().Any(p => p.You?.Suit == 55));
        Comes(shot with { Number = 4, Turn = OneCellServer.Ago(1), HarmTenths = 2_000, Heft = (byte)FightHeft.Bite });
        await server.UntilAsync(() => server.Told<Positions>().Any(p => p.You?.Body == (byte)BodyState.Downed));
        Assert.Equal(
            [
                "fight: player 7 across the border at player 1, Controlled Burst, 90 (hit), suit 110, body 50",
                "fight: player 7 across the border at player 1, Controlled Burst, 200 (bite), suit 0, body 0",
                "fight: player 1 falls",
            ],
            server.Log.Where(l => l.StartsWith("fight:", StringComparison.Ordinal)));

        void Comes(FightShot one) => server.Give(Subjects.Cell(1, "shadows"), Codec.EncodeInternal(new ShadowCopies(2, [], Shots: [one])));
    }

    // The hit was on its way when the one it was fired at left, or walked into town. The server that fired it has said that it went; that
    // it is lost only this one knows, so it says so, once.
    [Fact]
    public async Task AHitThatNobodyTakesIsSaidOnce()
    {
        await using var server = New(outpost: true);
        server.Join(new(Outpost.XCm, Outpost.ZCm + 1_500, 0));
        await server.UntilAsync(() => server.Told<Positions>().Count > 0);
        var shot = new FightShot(7, 3, OneCellServer.Ago(1), 1, 900, Burst, (byte)FightHeft.Hit);
        for (var time = 0; time < 3; time++)
        {
            server.Give(Subjects.Cell(1, "shadows"), Codec.EncodeInternal(new ShadowCopies(2, [], Shots: [shot, shot with { At = 2, Number = 4 }])));
            await Task.Delay(100);
        }

        await server.UntilAsync(() => server.Log.Count(l => l.StartsWith("fight:", StringComparison.Ordinal)) >= 2);
        Assert.Equal(
            [
                "fight: player 7 across the border at player 1, Controlled Burst, 90: not taken, in town",
                "fight: player 7 across the border at player 2, Controlled Burst, 90: not taken, not here",
            ],
            server.Log.Where(l => l.StartsWith("fight:", StringComparison.Ordinal)));
    }

    // Player 1 locks on player 2, who stands by the border, and walks over it. The hand-over goes at once, or is held for more than a
    // second first.
    private static async Task<SavedFight> GoesOverAsync(OneCellServer server, bool isHeld = false)
    {
        var at = new State(-150_300, 0, 0);
        server.Join(at);
        server.Join(at with { XCm = -150_500 }, 2);
        server.Send(new Mark());
        await server.UntilAsync(() => server.Told<Effect>().Any(e => e is { PlayerId: 2, YourLock: 100 }));
        if (isHeld)
        {
            server.WorldFallsSilent();
        }

        for (uint turn = 1; !server.Log.Contains(isHeld ? "cell server 1 holds the hand-over of 1: no accepted report" : "handed over 1 to 2"); turn++)
        {
            Assert.True(turn < 200, "he never gets over");
            server.TheOtherSpeaks();
            server.Send(PlayerState.Of(turn, at with { XCm = Math.Min(at.XCm + (40 * (int)turn), -149_000) }, false, false, 0));
            await Task.Delay(100);
        }

        server.WorldAnswers();
        await server.UntilAsync(() => server.All<HandOver>(Subjects.Cell(2, "handover")).Any());
        var fight = server.All<HandOver>(Subjects.Cell(2, "handover")).Single().Fight!;
        Assert.True(fight is { Marked: 2, Lock: > 0 }, "he has no lock to take along");
        return fight;
    }

    // And in the very turn he is sent, the server he goes to falls. The one that sent him keeps him for a second after it last heard of
    // him. If it stands still for so long just then it has let him go, which is another story: then all of it is begun anew.
    private static async Task<OneCellServer> FallsAsHeGoesAsync(Action<OneCellServer> falls)
    {
        for (var time = 0; time < 20; time++)
        {
            var server = New(outpost: false, owners: (1, 2));
            server.WhenHandedOver = () =>
            {
                server.WhenHandedOver = null;
                falls(server);
            };
            await GoesOverAsync(server);
            await server.UntilAsync(() => server.TurnsShownFrom(Sent(server), 2).Skip(1).Any());
            var turns = server.TurnsShownFrom(Sent(server), 2).Take(2).ToList();
            if (turns[1] - turns[0] <= CellHost.ForwardTurns)
            {
                return server;
            }

            await server.DisposeAsync();
        }

        throw new InvalidOperationException("the server stood still for a second each time");
    }

    // Where in all that it published the first hand-over to the other server comes.
    private static int Sent(OneCellServer server) => server.IndexOf((subject, _) => subject == Subjects.Cell(2, "handover"));

    // The turn in which it published something: a player is shown each turn last of all.
    private static async Task<uint> TurnOfAsync(OneCellServer server, int at, int player = 1)
    {
        await server.UntilAsync(() => server.TurnsShownFrom(at, player).Any());
        return server.TurnsShownFrom(at, player).First();
    }

    // Player 1 as the first save has him after so many: he is saved in the turn he comes.
    private static async Task<SavedFight> FirstRowAsync(OneCellServer server, int after)
    {
        await server.UntilAsync(() => Rows().Any());
        return Rows().First().Fight!;

        IEnumerable<HandOver> Rows() => server.Saves.Skip(after).SelectMany(s => s.Players).Select(p => p.Player).Where(p => p.PlayerId == 1);
    }

    private static OneCellServer New(bool outpost, (int West, int East)? owners = null, int server = 1) =>
        new(new MemorySaveStore(), new MemoryLedgerStore(), server, owners, keepsWorld: false, cell: new Cell { Fight = new(FightFile.Parse(Json), 20_261_228, Json), Outpost = outpost });

    // Player 1, 5 m from player 2, with a full lock on them.
    private static async Task LocksAsync(OneCellServer server)
    {
        server.Join(default);
        server.Join(new(500, 0, 0), 2);
        server.Send(new Mark());
        await server.UntilAsync(() => server.Told<Effect>().Any(e => e is { PlayerId: 2, YourLock: 100 }));
    }

    private static IMessage? Said(string subject, byte[] data, int player) =>
        subject == Subjects.ToPlayer && Codec.DecodeEnvelope(data) is { Gone: false } to && to.PlayerId == player ? Codec.Decode(to.Payload) : null;
}
