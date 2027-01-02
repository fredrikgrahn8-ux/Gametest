using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Somebody in the cell whom no window steers: the one who keeps watch where one practises. He is a member, so that he is seen, heard,
// marked, hit, felled and stood up again by the rules that everybody goes by, and he goes over to a neighbour with the copies.
//
// What sets him apart is said here and asked by IsWatch: he is in no save, is handed over to nobody though he may stand on a neighbour's
// ground, is given nothing, does not let a town's clock go, and what a tick makes for him, what he is told of shots and what his presses are
// answered are kept here (WatchSees, WatchIsTold, WatchAnswers) and told to nobody.
// He has no client: no turn has been heard of him before he is steered for the first time (Steer), and what steers him comes in by the same doors
// as what a window sends.
public sealed partial class Cell
{
    // The turn he was born here in, while he is here.
    private uint watchBornIn;

    // The most he turns in a turn: thirty degrees.
    private const int WatchTurnsCentiDegrees = 3_000;

    // What has been said of him, and how much of it was there when he was steered last.
    private readonly List<WatchSaid> watchSaid = [];
    private int watchSaidBefore;

    // What the last run of the fight has to answer him.
    private readonly List<PressAnswer> watchAnswers = [];

    // What he knows of his place (WatchWorld.Spots), once it has been asked for.
    private WatchCover? watchCover;

    // His eyes and what he remembers, while he is here.
    private Steering? steering;

    /// <summary>
    /// Somebody keeps watch in this world, where the cell server that owns his first post bears him (<see cref="KeepWatch"/>); null by
    /// default, and then there is nobody. He needs a <see cref="Fight"/> with his figures (<see cref="FightFigures.Opponent"/>) and a
    /// <see cref="Trial"/>.
    /// </summary>
    public WatchWorld? Watch { get; init; }

    /// <summary>
    /// What the last <see cref="Tick"/> made for the one who keeps watch, as it makes one for every member: all that he may know of
    /// others. Null while he is not here.
    /// </summary>
    public WorldState? WatchSees { get; private set; }

    /// <summary>
    /// What the one who keeps watch is told of the shots of the turn of the last <see cref="Tick"/>, by the rules that everybody is told by
    /// (<see cref="ShotsToTell"/>). Null when he is told of none, and while he is not here.
    /// </summary>
    public ShotsTold? WatchIsTold { get; private set; }

    /// <summary>The <see cref="Members"/> that a player steers: all but the one who keeps watch.</summary>
    public IReadOnlyList<(int PlayerId, State State)> Steered => [.. members.Where(m => !IsWatch(m.Key)).Select(m => (m.Key, m.Value.State))];

    /// <summary>
    /// Sees to it that the one who keeps watch is here when he is this server's, and else is not. It is asked in every turn, after the
    /// turn's messages and before <see cref="Steer(uint)"/> and <see cref="RunFight"/>: an aim that is let go of here is over before anybody
    /// can mark the new one. He is born at his first post, whole and with nobody marked, wherever he was seen until then, and let go
    /// as somebody who left: he takes nothing along from server to server. At his birth nobody here has him marked or remembers to have
    /// seen him, and whoever comes here later with a mark from before it has nobody marked. A server where he is not born keeps the
    /// marks on him that it has, and takes those that come to it, but for a hand-over that goes again (<see cref="Adopt"/>). Nothing
    /// without a <see cref="Watch"/>.
    /// </summary>
    /// <param name="turn">The turn.</param>
    /// <param name="isMine">Whether his first post is this server's.</param>
    /// <returns>
    /// The leave message for each player here, when he is let go and when he is born: a client may still have him where he was a while ago,
    /// and would show him gliding to his post.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// There is a <see cref="Watch"/> in a world without a fight, without his figures in it or without a trial, or in one whose trial has him stand up
    /// anywhere but at his first post.
    /// </exception>
    public IReadOnlyList<(int PlayerId, PlayerLeft Message)> KeepWatch(uint turn, bool isMine)
    {
        if (Watch is not { } world)
        {
            return [];
        }

        if (Fight is null || Trial is null)
        {
            throw new InvalidOperationException($"Somebody keeps watch, and the world has no {(Fight is null ? nameof(Fight) : nameof(Trial))}.");
        }

        if (Fight.Figures.Opponent is not { } figures)
        {
            throw new InvalidOperationException($"Somebody keeps watch, and the fight has no figures of his ({nameof(FightFigures.Opponent)}).");
        }

        var post = world.FirstPost;
        if (StartOf(Trial, Fights.Watch.Place) is var start && start != post)
        {
            throw new InvalidOperationException($"Somebody keeps watch, and the trial has him stand up at {start} and not at his first post, {post}.");
        }

        var isHere = members.ContainsKey(Fights.Watch.Id);
        if (isMine == isHere)
        {
            return [];
        }

        // A mark is by number, and would go on to the one who is born.
        foreach (var marker in locks.Where(l => l.Value.Target == Fights.Watch.Id).Select(l => l.Key).ToList())
        {
            Unmark(marker);
        }

        if (isHere)
        {
            (WatchSees, WatchIsTold, steering) = (null, null, null);
            watchSaid.Add(new(WatchDid.LetGo, 0));
            return Leave(Fights.Watch.Id);
        }

        foreach (var member in members.Values)
        {
            member.Forget(Fights.Watch.Id);
        }

        watchBornIn = turn;
        steering = new(turn, figures.SeesLateTurns);
        watchSaid.Add(new(WatchDid.Born, 0));
        Add(Fights.Watch.Id, new Member(post, null, Fights.Watch.Place, HelmetKind.Simple, Condition.Fresh, 0, new TurnCredit(turn)));
        return [.. Steered.Select(m => (m.PlayerId, new PlayerLeft(Fights.Watch.Id)))];
    }

    /// <summary>
    /// The one who keeps watch does what he does in a turn: he is told what is old enough of what <see cref="Tick"/> has made for him
    /// (<see cref="WatchEyes"/>), his mind (<see cref="OpponentMind"/>) says what he wants, and it is asked for as a window asks: a mark by
    /// <see cref="Mark"/> and <see cref="ClearMark"/>, one state by <see cref="Update(int, PlayerState)"/>, and a key by <see cref="Press"/>.
    /// All that it comes to is for the rules to say, and he begins each turn from where they have him. It is asked in every turn, after the
    /// turn's messages and <see cref="KeepWatch"/> and before <see cref="RunFight"/>; in a turn that has been before he does nothing, and
    /// nothing while he is not here.
    /// </summary>
    /// <param name="turn">The turn. Some may have been left out since the last: he goes on from where he was, a second's way at most.</param>
    public void Steer(uint turn)
    {
        watchSaid.RemoveRange(0, watchSaidBefore);
        if (steering is { } he && (he.SteeredIn is null || turn > he.SteeredIn) && members.TryGetValue(Fights.Watch.Id, out var member))
        {
            Steer(turn, he, member);
        }

        watchSaidBefore = watchSaid.Count;
    }

    /// <summary>
    /// What the one who keeps watch has done in the turn that he was last steered in, in the order he did it, and before it that he was born or
    /// let go since the turn before (<see cref="KeepWatch"/>). It is for the log. A step that is refused is in it, and a mark
    /// that is refused is not.
    /// </summary>
    /// <returns>Each thing once, until the next <see cref="Steer(uint)"/>.</returns>
    public IReadOnlyList<WatchSaid> WatchToLog() => watchSaid;

    /// <summary>
    /// What the last <see cref="RunFight"/> has to answer the one who keeps watch, as <see cref="AnswersToTell"/> has it for everybody else. It
    /// is for the log: what he goes by himself is how his fighter stands.
    /// </summary>
    /// <returns>The answers, until the next run.</returns>
    public IReadOnlyList<PressAnswer> WatchAnswers() => watchAnswers;

    private void Steer(uint turn, Steering he, Member member)
    {
        // What he saw where he fell and lay does not go along to his post: he gets up with new eyes, and no message from before that waits in them.
        if (member.Condition.Body == BodyState.Downed)
        {
            he.Eyes = new(Fight!.Figures.Opponent!.SeesLateTurns);
        }
        else if (WatchSees is { } told)
        {
            he.Eyes.Take(told, WatchIsTold);
        }

        he.ComesTo(turn);
        var before = he.Memory;
        var (does, memory) = OpponentMind.Next(he.Eyes.Now(turn, WatchKnowsOfHimself(member)), before, Watch!.Round, Fight!.Figures.Opponent!, WatchKnowsOfHisPlace());
        he.Memory = memory;
        MarksAsHeWants(turn, he, does.Marks);
        SaysHowHeFights(before, memory);
        SaysHowHeTakesCover(turn, before, memory);
        if (memory.LooksSince == turn)
        {
            watchSaid.Add(new(WatchDid.Looks, memory.LooksAt));
        }

        GoesAsHeWants(he, member, does);
        if (does.Presses is { } ability)
        {
            var number = he.NextPress();
            watchSaid.Add(new(WatchDid.Presses, does.Marks, ability, number));
            Press(Fights.Watch.Id, (byte)ability, number, turn);
        }
    }

    // What a window shows of oneself, all of it as it is now. The turn he may press again from is handed on as it stands also when it has
    // passed, for he counts his own waiting from it.
    private OpponentSelf WatchKnowsOfHimself(Member member)
    {
        var he = fighters[Fights.Watch.Id];
        return new(
            member.State.XCm, member.State.ZCm, member.State.HeadingCentiDegrees, member.Condition.Body == BodyState.Downed,
            OnlyWalksTurnsOf(Fights.Watch.Id) > 0, WatchMarks().Quality / 10, WatchMarks().Target,
            he.GoesAt, he.ActsFrom, he.ReadyFrom(FightAbility.CoveringFire));
    }

    // The spots, and what is solid and hides in this world, with the ground and the reach that the rules go by: the same as long as the world stands.
    private WatchCover? WatchKnowsOfHisPlace() =>
        Watch!.Spots is { } spots ? watchCover ??= new(spots, Solids.Hiding, ground, Fight!.Figures.Reach) : null;

    // A fight that has begun, one that is over, and that he begins to hold his fire in it.
    private void SaysHowHeFights(OpponentMemory before, OpponentMemory now)
    {
        if (before.Fight is { } over && over.Id != now.Fight?.Id)
        {
            watchSaid.Add(new(now.IsQuietFor(over.Id) ? WatchDid.Quiet : WatchDid.GivesUp, over.Id));
        }

        if (now.Fight is not { } fight)
        {
            return;
        }

        if (before.Fight?.Id != fight.Id)
        {
            watchSaid.Add(new(WatchDid.Fights, fight.Id));
        }

        if (fight.HoldsFireAt is not null && before.Fight?.HoldsFireAt is null)
        {
            watchSaid.Add(new(WatchDid.HoldsFire, fight.Id));
        }
    }

    // A spot that he goes for, and one that he means no longer, which may be the same one again in the same turn; that he sets out to come round
    // somebody; and that he has got nowhere.
    private void SaysHowHeTakesCover(uint turn, OpponentMemory before, OpponentMemory now)
    {
        var (was, cover, whom) = (before.Cover, now.Cover, now.Fight?.Id ?? before.Fight?.Id ?? 0);
        var takes = cover.Spot is not null && cover.LooksSince == turn;
        if (cover.StuckIn == turn)
        {
            watchSaid.Add(new(WatchDid.Stuck, whom, At: was.Spot?.Name));
        }
        else if (was.Spot is { } left && (cover.Spot is null || takes))
        {
            watchSaid.Add(new(WatchDid.LeavesCover, whom, At: left.Name));
        }

        if (takes)
        {
            watchSaid.Add(new(WatchDid.TakesCover, whom, At: cover.Spot!.Name));
        }

        // At a run he has a place to come to. A few steps off he has the stretch that he is to go to and fro on at once, and the count of how long the
        // other has stayed begins anew in that turn.
        if (was.ComesTo is null && (cover.ComesTo is not null || (cover.Keeps is not null && cover.Sits?.Since == turn)))
        {
            watchSaid.Add(new(WatchDid.ComesRound, whom));
        }
    }

    // On his round he turns first, and goes when he faces the way that he is to go. In a fight he goes whichever way he faces, and straight to a place
    // when he nearly faces it: it is never quite the way that he went until then.
    private void GoesAsHeWants(Steering he, Member member, OpponentDoes does)
    {
        var (round, memory) = (Watch!.Round, he.Memory);
        var heading = TurnedTowards(member.State.HeadingCentiDegrees, does.HeadingCentiDegrees);
        var at = member.State with { HeadingCentiDegrees = heading };
        var (comesToAPost, jogs) = (false, does.Goes == OpponentGoes.Jogs);
        var wayCm = does.Goes == OpponentGoes.Stands ? 0 : he.WayCm(jogs ? FootSpeeds.WalkCmPerSecond : FootSpeeds.StrollCmPerSecond);
        if (does.To is { } to)
        {
            if (memory.Fight is not null || Math.Abs((int)Heading.Normalise(does.HeadingCentiDegrees - heading)) <= OpponentCover.FacesCentiDegrees)
            {
                var stood = at;
                at = Towards(at, to, wayCm);
                comesToAPost = at != stood && RoundWalk.Nearest(round, at.XCm, at.ZCm) is var spot && RoundWalk.IsAtPost(round, spot) && RoundWalk.At(round, spot) == (at.XCm, at.ZCm);
            }
        }
        else if (does.Goes != OpponentGoes.Stands && (memory.Fight is not null || heading == member.State.HeadingCentiDegrees))
        {
            var spot = RoundWalk.Step(round, memory.Spot, wayCm, does.Back, stopsAtPosts: true);
            comesToAPost = RoundWalk.IsAtPost(round, spot);
            var (xCm, zCm) = RoundWalk.At(round, spot);
            at = new(xCm, zCm, heading);
        }

        var came = Update(Fights.Watch.Id, PlayerState.Of(he.ClientTurn, at, lamp: false, working: false, way: 0, strolls: !jogs));
        if (came == UpdateResult.Refused)
        {
            if (!he.IsRefused)
            {
                watchSaid.Add(new(WatchDid.Refused, 0));
            }
        }
        else if (comesToAPost)
        {
            watchSaid.Add(new(WatchDid.AtPost, 0));
        }

        he.IsRefused = came == UpdateResult.Refused;
    }

    // So far straight to a place, and never past it.
    private static State Towards(State stood, (int XCm, int ZCm) to, int wayCm)
    {
        var (dx, dz) = ((double)to.XCm - stood.XCm, (double)to.ZCm - stood.ZCm);
        var away = Math.Sqrt((dx * dx) + (dz * dz));
        return away <= wayCm
            ? stood with { XCm = to.XCm, ZCm = to.ZCm }
            : stood with { XCm = stood.XCm + (int)Math.Round(dx * wayCm / away), ZCm = stood.ZCm + (int)Math.Round(dz * wayCm / away) };
    }

    // A mark that is refused is asked for again in the next turn, as his mind says. It is not asked for on one who was not in his last picture, whom a
    // window could not point at either: it would be refused, and the cell looks through everybody to say so. Whoever he had marked until then he lets go
    // of all the same, for he no longer means that one, and would stand with the weapon raised there for as long as he cannot mark the other. What is
    // said is what has come of it: also that the rules have let go of one, as when that one fell.
    private void MarksAsHeWants(uint turn, Steering he, int whom)
    {
        if (whom == 0)
        {
            ClearMark(Fights.Watch.Id);
        }
        else if (whom != WatchMarks().Target)
        {
            var isInHisPicture = WatchSees?.Others.Any(o => o.PlayerId == whom) == true;
            if (!isInHisPicture || Mark(Fights.Watch.Id, turn, whom) is null)
            {
                ClearMark(Fights.Watch.Id);
            }
        }

        var marked = WatchMarks().Target;
        if (marked == he.WeaponIsUpAt)
        {
            return;
        }

        if (he.WeaponIsUpAt != 0)
        {
            watchSaid.Add(new(WatchDid.Lowers, he.WeaponIsUpAt));
        }

        if (marked != 0)
        {
            watchSaid.Add(new(WatchDid.Raises, marked));
        }

        he.WeaponIsUpAt = marked;
    }

    // Whom he has marked, and his lock in tenths of a percent.
    private (int Target, int Quality) WatchMarks() => locks.GetValueOrDefault(Fights.Watch.Id);

    // The shorter way round, and no faster than a body turns.
    private static short TurnedTowards(short from, int to) =>
        Heading.Normalise(from + Math.Clamp(Heading.Normalise(to - from), (short)-WatchTurnsCentiDegrees, (short)WatchTurnsCentiDegrees));

    /// <summary>Whether this is the one who keeps watch, and not a player: his number (<see cref="Fights.Watch.Id"/>) is his only where somebody keeps watch.</summary>
    /// <param name="playerId">The number.</param>
    /// <returns>True when it is he, whether he is here or not.</returns>
    public bool IsWatch(int playerId) => playerId == Fights.Watch.Id && Watch is not null;

    /// <summary>
    /// What one is told who has just been taken up from a save made before the one who keeps watch was born here, or in that turn: that the one
    /// he had in sight until then has gone. At the birth itself he was not here to be told (<see cref="KeepWatch"/>), as when the only server
    /// fell with everybody on it.
    /// Nobody is told whose server fell before the first save, nor whoever comes by a shadow's bridge and not from a save: that takes a neighbour
    /// that takes over both them and the post.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The leave message; null for anybody else, and while nobody keeps watch here.</returns>
    public PlayerLeft? WatchBeforeTo(int playerId) =>
        members.ContainsKey(playerId) && members.ContainsKey(Fights.Watch.Id) && SavedAgeOf(playerId) is { } age && Turn - age <= watchBornIn
            ? new(Fights.Watch.Id)
            : null;

    // The fighter of one who comes here, from a save or a hand-over. A mark is by number: one from before the one who keeps watch was
    // born here is on whoever kept it before him, somewhere else, and it is let go. That goes for the turn he was born in too, for nobody
    // had seen him then. Of a hand-over that goes again nobody knows which of them its sender still saw, so there it is always let go.
    // An aim at him from before that is at nobody: whoever marks the new one begins it over (Fighter.AimsAt).
    private FighterSaved WithoutAnOldMark(FighterSaved he, uint madeIn, bool again)
    {
        var isOld = again || (members.ContainsKey(Fights.Watch.Id) && madeIn <= watchBornIn);
        return isOld && IsWatch(he.Marked) ? he with { Marked = 0, Lock = 0, AimsAt = 0 } : he;
    }

    // What the tick has made goes to the players, and his to him.
    private IReadOnlyList<(int PlayerId, WorldState Message)> KeepsWhatHeSees(IReadOnlyList<(int PlayerId, WorldState Message)> states)
    {
        if (Watch is null)
        {
            return states;
        }

        WatchSees = states.Where(s => IsWatch(s.PlayerId)).Select(s => s.Message).SingleOrDefault();
        WatchIsTold = shotsToTell.Count > 0 && members.TryGetValue(Fights.Watch.Id, out var he) ? AllToldTo(Fights.Watch.Id, he, [.. shotsToTell.Select(ToTell)], []) : null;
        return [.. states.Where(s => !IsWatch(s.PlayerId))];
    }

    /// <summary>What he has of his own while he is here: his eyes, what he remembers, and the count of turns that his window would have.</summary>
    private sealed class Steering(uint turn, int lateTurns)
    {
        // His client counts in halves, for its turns are one and a half to each of the server's.
        private const uint HalvesPerTurn = 2 * Protocol.Protocol.ClientTurnsPerSecond / ServerTurnsPerSecond;

        // No more at once than a second's, however long nobody has steered him: he goes no farther than that in one step.
        private const uint MostHalves = 2 * Protocol.Protocol.ClientTurnsPerSecond;

        private uint halves = 2;

        // What his client had counted to in the turn before.
        private uint before;

        private uint presses;

        public WatchEyes Eyes { get; set; } = new(lateTurns);

        public OpponentMemory Memory { get; set; } = OpponentMemory.Begins(turn);

        // The last turn he was steered in; null before the first.
        public uint? SteeredIn { get; private set; }

        // Whom he had marked when that was last said, 0 for nobody.
        public int WeaponIsUpAt { get; set; }

        // Whether his last state was refused.
        public bool IsRefused { get; set; }

        public uint ClientTurn => halves / 2;

        // The turns until this one have gone.
        public void ComesTo(uint turn)
        {
            before = ClientTurn;
            halves += SteeredIn is { } last ? (uint)Math.Min((ulong)(turn - last) * HalvesPerTurn, MostHalves) : 0;
            SteeredIn = turn;
        }

        // How far one goes in them, in centimetres: of the whole count, so that nothing is lost by rounding.
        public int WayCm(int cmPerSecond)
        {
            return (int)(Of(ClientTurn) - Of(before));

            long Of(uint clientTurns) => (long)clientTurns * cmPerSecond / Protocol.Protocol.ClientTurnsPerSecond;
        }

        // The number of his next press, from 1. They go round, as a window's do.
        public byte NextPress() => (byte)((presses++ % byte.MaxValue) + 1);
    }
}
