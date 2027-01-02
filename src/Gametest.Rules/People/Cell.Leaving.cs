using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The body outlives the window (step E6). One who logs out, and one whose window is closed or whose line breaks, stands for a
// while (Gametest.Logic.Outposts.LogOut) and can be met and hit there; then the body goes. The cell alone says when. Whether a
// window is there it is told by its host (WindowLeft, WindowBack), and whoever is back while the body stands has that body.
//
// The clock is one turn, LeavesAt, the same for a chosen logout and a lost window. A chosen one ends when its player does
// anything but look, turn the head and mark; a lost one ends only when a window is there again. Both turns and whether the window
// is gone go with the player to another cell server and into its save, so that the clock goes on whoever has the body.
//
// In such a world a town mends whoever stands in it (MendInTown), and out of town a wound follows its player.
public sealed partial class Cell
{
    private const uint BackTurns = Gametest.Logic.Outposts.LogOut.BackSeconds * ServerTurnsPerSecond;

    /// <summary>
    /// How long one that is expected with nobody at its window is waited for, when neither a save nor a shadow says where it is:
    /// five seconds. The AI's first figure of 26 December 2026; a save is waited for at most <see cref="SaveWaitTurns"/>.
    /// </summary>
    public const uint GiveUpTurns = 5 * ServerTurnsPerSecond;

    // Those among the expected whose window is gone, each with the turn it is waited for from: no client's state takes them up, so
    // the cell does it itself.
    private readonly Dictionary<int, uint> expectedAway = [];

    // Those that it has taken up so, until the host has asked.
    private readonly List<int> takenUpAlone = [];

    /// <summary>
    /// Whether a body stands on after its player has left; the cell server sets it from the preset's <c>"logOut"</c>. False by
    /// default: then a body goes in the turn its window does, nobody can ask to log out, one who comes back waits for nothing, and
    /// no town mends a suit or a body.
    /// </summary>
    public bool LogOut { get; init; }

    /// <summary>
    /// A member asks to log out, or to stay. The clock starts at the ask, and what it pressed in a fight and waits is refused
    /// (<see cref="Press"/>), and an aim it took is let go of; asked again while it counts, it goes on as it was.
    /// Ignored without <see cref="LogOut"/>, for one who is down or whose window is gone, and for one who is not a member.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="on">True to log out, false to stay.</param>
    public void AskLogOut(int playerId, bool on)
    {
        if (!LogOut || !members.TryGetValue(playerId, out var member) || member.Away)
        {
            return;
        }

        if (!on)
        {
            member.Stay();
        }
        else if (member.LeavesAt == 0 && member.Condition.Body != BodyState.Downed)
        {
            member.LeavesAt = ClockFrom(playerId, member);
            member.AskedAt = member.State;
            DropsPress(playerId);
            member.ShutBeside();
        }
    }

    /// <summary>
    /// The player's window is gone. From this turn on the body stands with its hands at rest: its work and a safe run of its
    /// stop, a thing on its way onto it stays where it was, its mark and its lock are dropped, and its lamp stays as it was. The
    /// clock starts, unless a logout counts already. For one who is down in a world with the distress signal it is the call for
    /// help; there, and in a trial, the clock waits until it stands. Of one that is expected here (<see cref="Expect"/>) the cell
    /// remembers it, and takes it up without a client.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>False when there is no such member here.</returns>
    public bool WindowLeft(int playerId)
    {
        if (!members.TryGetValue(playerId, out var member))
        {
            if (LogOut && expected.Contains(playerId))
            {
                expectedAway.TryAdd(playerId, Turn);
            }

            return false;
        }

        if (member.Away || !LogOut)
        {
            member.Away = true;
            return true;
        }

        member.LetGo();
        Unmark(playerId);
        safelyAsks[playerId] = false;
        KeepLeaving(playerId, member);
        return true;
    }

    /// <summary>
    /// The player has a window again, or a newer one than it had. The body is the same as it stands now, with all it has: a logout
    /// that counts is broken off, and all that it was told is told again. The new window counts its turns and its presses from
    /// the start, and what was pressed in a fight at the one before (<see cref="Press"/>) and waits is forgotten. An aim is let go of, at no cost,
    /// and the new window is not told that it ended.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>False when there is no such member here; also for one that is expected and not taken up yet.</returns>
    public bool WindowBack(int playerId)
    {
        if (!members.TryGetValue(playerId, out var member))
        {
            return false;
        }

        member.Return(Turn, Outpost);
        ForgetPresses(playerId);
        LetsAimGo(playerId);
        takeUpBackpacks.Add((playerId, BackpackOf(playerId)!));
        return true;
    }

    /// <summary>What a member's window is told first of all: who it is, where its body stands now, and what world it is in.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="serverCommit">The build of the cell server.</param>
    /// <returns>The welcome; null when there is no such member here.</returns>
    public Welcome? WelcomeOf(int playerId, string serverCommit) => members.TryGetValue(playerId, out var member)
        ? new Welcome(playerId, Turn, member.State, serverCommit, (byte)member.Helmet, DayMs, DayFixed, (byte)Weather, WorkSites, Silo, Outpost, BuoyLine, Car: Car, Lamp: LogOut && member.Lamp, Fight: Fight?.Json)
        : null;

    /// <summary>Whether a player is expected here (<see cref="Expect"/>) and not taken up yet.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>False also for a member.</returns>
    public bool Expects(int playerId) => expected.Contains(playerId);

    /// <summary>Those that the cell has taken up by itself since this was last asked, because nobody sits at their windows.</summary>
    /// <returns>The players.</returns>
    public IReadOnlyList<int> TakenUpAlone()
    {
        int[] taken = [.. takenUpAlone.Where(members.ContainsKey)];
        takenUpAlone.Clear();
        return taken;
    }

    /// <summary>
    /// Those that are expected with nobody at their windows, and have been waited for for <see cref="GiveUpTurns"/> while no save
    /// and no shadow said where they are. The host lets them go (<see cref="Leave"/>): nobody would ever take them up.
    /// </summary>
    /// <returns>The players, in order.</returns>
    public IReadOnlyList<int> GivenUp() => [.. expectedAway.Where(e => expected.Contains(e.Key) && Turn >= e.Value && Turn - e.Value >= GiveUpTurns).Select(e => e.Key).Order()];

    /// <summary>
    /// A player is on another cell server after all, says the gateway: it is no longer expected here, and if the cell had taken it
    /// up by itself (<see cref="TakenUpAlone"/>) that body was a second one, and is no more. Nothing else is changed: one that came
    /// by its client or by a hand-over has its only body here, and the word is older than that.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The leave message for each remaining player, when a body goes.</returns>
    public IReadOnlyList<(int PlayerId, PlayerLeft Message)> Elsewhere(int playerId) =>
        expected.Contains(playerId) || (members.TryGetValue(playerId, out var member) && member.IsTakenUpAlone) ? Leave(playerId) : [];

    /// <summary>Whether a member's window is gone.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>False also for one that is not a member.</returns>
    public bool IsAway(int playerId) => members.TryGetValue(playerId, out var member) && member.Away;

    /// <summary>Whether a member came back so lately that it neither works nor shoots yet.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>False also for one that is not a member.</returns>
    public bool IsJustBack(int playerId) => members.TryGetValue(playerId, out var member) && IsJustBack(member, Turn);

    /// <summary>
    /// The members whose bodies go in a turn, for the host to take away (<see cref="Leave"/>): the clock is over, and nothing of
    /// theirs is on its way to the ledger, or it has been waited for <see cref="ThingsWaitTurns"/>. Nobody who is down in a world
    /// with the distress signal, or in a trial. Without <see cref="LogOut"/> everyone whose window is gone, at once. It changes nothing.
    /// </summary>
    /// <param name="turn">The turn.</param>
    /// <returns>The players, in the order of their ids.</returns>
    public IReadOnlyList<int> Leaving(uint turn) => [.. members.Where(m => LogOut ? Goes(m.Key, m.Value, turn) : m.Value.Away).Select(m => m.Key)];

    /// <summary>What a logout takes, and whether one counts, to each member with a window when that is new or has changed. None without <see cref="LogOut"/>.</summary>
    /// <returns>Each such member's message.</returns>
    public IReadOnlyList<(int PlayerId, LeavingNow Now)> LeavingToTell()
    {
        List<(int PlayerId, LeavingNow Now)> told = [];
        foreach (var (playerId, member) in members.Where(m => LogOut && !m.Value.Away))
        {
            var seconds = member.Condition.Body == BodyState.Downed ? -1 : SecondsHere(playerId, member);
            var now = new LeavingNow(seconds, member.LeavesAt, member.ReadyAt);
            if (now != member.LeavingTold)
            {
                member.LeavingTold = now;
                told.Add((playerId, now));
            }
        }

        return told;
    }

    // Whether the player is under threat, so that its body stands for longer. F14 says when, from the cell; until then nobody is.
    private static bool UnderThreat(int playerId) => false;

    private int SecondsHere(int playerId, Member member) => Gametest.Logic.Outposts.LogOut.SecondsFor((Zone?)ZoneOf(member.State), UnderThreat(playerId));

    // The turn a clock that starts now runs out in; never 0, which is no clock.
    private uint ClockFrom(int playerId, Member member) => Math.Max(1, Turn + (uint)(SecondsHere(playerId, member) * ServerTurnsPerSecond));

    private bool Goes(int playerId, Member member, uint turn) =>
        member.LeavesAt != 0
        && turn >= member.LeavesAt
        && !LiesDown(playerId, out _)
        && !(turn - member.LeavesAt < ThingsWaitTurns && HasPendingThings(playerId));

    private static bool IsJustBack(Member member, uint turn) => turn < member.ReadyAt;

    // The clocks of a turn, and those that no client takes up.
    private void KeepLeaving()
    {
        if (!LogOut)
        {
            return;
        }

        TakeUpTheAway();
        foreach (var (playerId, member) in members)
        {
            KeepLeaving(playerId, member);
            MendInTown(playerId, member);
        }
    }

    // A town mends: suit and body are whole for whoever stands on their feet there, walked in, begun there or come back, before
    // anybody is shown them in this turn. One who lies there waits for the distress signal. Only where a body outlives its window:
    // there a wound follows over a logout and over the night, and would else never heal. In a fight the heat stays.
    private void MendInTown(int playerId, Member member)
    {
        if (member.Condition.Body != BodyState.Downed && InTown(member.State))
        {
            Mend(playerId, member);
        }
    }

    // One who is down does not leave: with the distress signal it wakes first, and is called for when nobody sits there to call; in a
    // trial it stands up first; without either a logout that was asked for ends, and only a body whose window is gone goes as it
    // lies. A body on its feet with no window has a clock, which is over at once in a town and only grows longer under threat.
    private void KeepLeaving(int playerId, Member member)
    {
        if (member.Condition.Body == BodyState.Downed && (GetsUpHere || !member.Away))
        {
            member.Stay();
            member.CalledAt ??= HasDistress && member.Away ? Turn : null;
        }
        else if (member.Away && member.LeavesAt == 0)
        {
            member.LeavesAt = ClockFrom(playerId, member);
        }
        else if (member.LeavesAt != 0 && InTown(member.State))
        {
            member.LeavesAt = Math.Min(member.LeavesAt, ClockFrom(playerId, member));
        }
        else if (member.LeavesAt != 0 && UnderThreat(playerId))
        {
            member.LeavesAt = Gametest.Logic.Outposts.LogOut.Later(member.LeavesAt, Turn, Gametest.Logic.Outposts.LogOut.UnderThreatSeconds, ServerTurnsPerSecond);
        }
    }

    // A player did something, or asked for it: one who had asked to log out stays. It ends no clock of a window that is gone.
    private void Stays(int playerId)
    {
        if (members.TryGetValue(playerId, out var member) && member.AskedAt is not null)
        {
            member.Stay();
        }
    }

    // The same by a state that was taken: a step away from where it asked, or work. Turning the head is neither.
    private static void StaysIfItMoves(Member member)
    {
        if (member.AskedAt is { } asked
            && (member.Working || !Gametest.Logic.Outposts.LogOut.StandsStill(asked.XCm, asked.ZCm, member.State.XCm, member.State.ZCm)))
        {
            member.Stay();
        }
    }

    // Where one who comes back stands: where it stood, or, when a newer build has put something there, where the distress signal
    // wakes people.
    private State PlaceOfReturn(int playerId, State place)
    {
        if (!Outpost || (Stands(place) is null && !Solids.Obstacles.Any(o => o.Contains(place.XCm, place.ZCm))))
        {
            return place;
        }

        var (xCm, zCm) = DistressSignal.WakesAt(playerId);
        return new State(xCm, zCm, DistressSignal.HeadingCentiDegrees);
    }

    // Takes up the expected whose window is gone, as TakeUp does from a client's state: where the shadow of the fallen server last
    // showed them, else where the save has them, and with what the save says they carry. While a save is waited for the shadow's
    // copy is kept, and one that nothing is known of is waited for. One that a neighbour shows is that neighbour's: a second body
    // would stand here.
    private void TakeUpTheAway()
    {
        foreach (var other in expectedAway.Keys.Where(p => !expected.Contains(p)).ToList())
        {
            expectedAway.Remove(other);
        }

        if (expectedAway.Count == 0)
        {
            return;
        }

        var elsewhere = shadows.Values.SelectMany(s => s.Players).Select(p => p.PlayerId).ToHashSet();
        foreach (var playerId in expectedAway.Keys.Order().ToList())
        {
            if (elsewhere.Contains(playerId))
            {
                expectedAway[playerId] = Turn;
                continue;
            }

            var save = KeptSaveOf(playerId);
            var isShown = bridges.TryGetValue(playerId, out var bridge);
            if (save is null && (!isShown || Turn <= awaitSaveUntil))
            {
                KeepBridge(playerId, Turn);
                continue;
            }

            var saved = save?.Player;
            var member = isShown
                ? new Member(bridge.State, null, bridge.Place, bridge.Helmet, bridge.Condition, bridge.ShotTurn, bridge.Credit)
                : new Member(saved!.State, null, saved.Place, (HelmetKind)saved.Helmet, ConditionOf(save!), saved.ShotTurn, new TurnCredit(Turn));
            member.IsTakenUpAlone = true;
            AddTakenUp(playerId, member, save, isShown);
            takenUpAlone.Add(playerId);
            if (save is not null)
            {
                savedAges[playerId] = Turn > save.Turn ? Turn - save.Turn : 0;
            }
        }
    }

    // How it is with the leaving of one that is taken up. Whether it has a window its host has said, not the save, which is older.
    // Without one its lamp stays as it was saved, and nothing that it does ends its clock.
    private void TakeUpLeaving(int playerId, Member member, HandOver? saved)
    {
        var isAway = expectedAway.ContainsKey(playerId);
        if (saved is not null)
        {
            member.SetLeaving(isAway || !saved.Away ? saved : saved with { LeavesAt = 0 });
        }

        member.Away = isAway;
        StaysIfItMoves(member);
        if (isAway)
        {
            (member.AskedAt, member.Lamp) = (null, saved is { Lamp: true });
        }
    }

    private sealed partial class Member
    {
        /// <summary>Whether its window is gone.</summary>
        public bool Away { get; set; }

        /// <summary>Whether the cell took it up by itself, and nobody has had it since.</summary>
        public bool IsTakenUpAlone { get; set; }

        /// <summary>The turn its body goes in; 0 while it stays.</summary>
        public uint LeavesAt { get; set; }

        /// <summary>Where it asked to log out, while that counts and it has its window; else null, also when only its window is gone.</summary>
        public State? AskedAt { get; set; }

        /// <summary>From this turn on it works and shoots; 0 for one who did not come back.</summary>
        public uint ReadyAt { get; set; }

        /// <summary>What it was last told of leaving; null before the first here.</summary>
        public LeavingNow? LeavingTold { get; set; }

        /// <summary>The three that go with it, as another server or its save has them. One who asked did so where it stands.</summary>
        public void SetLeaving(HandOver from)
        {
            (LeavesAt, Away, ReadyAt) = (from.LeavesAt, from.Away, from.ReadyAt);
            AskedAt = LeavesAt != 0 && !Away ? from.State : null;
        }

        /// <summary>No logout counts.</summary>
        public void Stay() => (LeavesAt, AskedAt) = (0, null);

        /// <summary>Its window is gone: it stands still with its hands at rest, and the client that counted its turns is no more.</summary>
        public void LetGo()
        {
            (Away, AskedAt) = (true, null);
            (LastTurn, HeardTurn, Previous) = (null, null, null);
            Working = false;
            Gear.Cancel();
            ForgetBeside();
        }

        /// <summary>It has a new window, which knows nothing: it is heard from the start, and told all that it has been told.</summary>
        public void Return(uint turn, bool hasOutpost)
        {
            Away = false;
            Stay();
            (LastTurn, HeardTurn, Previous, SaysItLiesAt, PutBackToWalk) = (null, null, null, null, null);
            Working = false;
            HeardAt = turn;
            SetPress(0, spent: false);
            LampSent = null;
            JobSent = JobSent with { StepsDone = byte.MaxValue };
            LockerTold = null;
            ForgetBeside();
            OutpostTold = null;
            OrderToTell = hasOutpost;
            BarredToldAt = null;
            DistressTold = null;
            IsToldOfBackpacks = false;
            LeavingTold = null;
            TrialTold = null;
        }
    }
}
