using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules;

/// <summary>
/// The authoritative world state of one cell server's players, and read copies (shadows) of its neighbours'
/// players near the border, without a network. Not thread-safe: the cell server calls it from one loop.
/// </summary>
public sealed partial class Cell
{
    /// <summary>
    /// A neighbour's shadows are dropped when they are more than this many turns older than the tick. A live
    /// neighbour sends its list every turn, an empty one too, so a shadow that has left goes at once by replacement;
    /// this only ends the last shadows of a neighbour that has gone silent. They are held, standing still, while the
    /// registry waits to replace it (<see cref="Registry.ReplaceAfter"/>, 3 s, from its last report, which can be one
    /// report interval, 1 s, older than its last shadows), and the cell server drops them when the map says it was
    /// replaced (<see cref="DropShadowsOf"/>). 5 s leaves a second for the news to come; the bound remains for a
    /// silent server the registry never replaces, such as one that never registered or a world module that is gone.
    /// </summary>
    public const uint ShadowLifetimeTurns = 50;

    /// <summary>
    /// A neighbour whose last shadows are more than this many turns older than the turn is silent, and no player is
    /// handed to it (<see cref="Leavers"/>). A live neighbour sends its shadows every turn, an empty list too, so its
    /// shadows are normally 0 or 1 turn old. A neighbour that pauses for longer, such as for garbage collection, only
    /// delays a hand-over: the player stays a member here, owned and reported.
    /// </summary>
    public const uint SilentAfterTurns = 3;

    /// <summary>A released player's bridge ends after this many turns.</summary>
    public const uint BridgeLifetimeTurns = 5;

    /// <summary>
    /// A shadow's movement is taken from its speed over at least this many turns, a second: a shadow comes once a
    /// server turn, holding the client's latest state, and the client counts 15 turns a second to the server's 10, so
    /// over one turn a walking body seems to move one or two client turns' way, and could seem to run. Until a second
    /// of a shadow has come it is still, or, for a player handed over from here, as it moved when it was released.
    /// </summary>
    public const uint ShadowSpeedSpanTurns = 10;

    /// <summary>A put-back is sent at most once in this many server turns to one player.</summary>
    public const uint PutBackEveryTurns = 2;

    /// <summary>The refusals that are counted together for the log rule span this many server turns (10 s).</summary>
    public const uint RefusalWindowTurns = 100;

    /// <summary>A player's refusals are logged from this many within <see cref="RefusalWindowTurns"/>.</summary>
    public const int RefusalsBeforeLog = 3;

    /// <summary>
    /// How many client turns a player's clock may run ahead of the server's before its steps are credited with fewer
    /// turns than it claims: a second, so states that come late and then bunched are taken. A step is credited with at
    /// most the client turns the server's clock has given the player since, at
    /// <see cref="Protocol.Protocol.ClientTurnsPerSecond"/>, with up to <see cref="StepCheck.MaxStepClientTurns"/>
    /// and this many more saved up; a turn number that runs ahead of the server's clock buys no longer step.
    /// </summary>
    public const uint ClockSlackClientTurns = 15;

    /// <summary>Each member is sent the traces near it every this many turns (once a second).</summary>
    public const uint TracesEveryTurns = 10;

    private const int ServerTurnsPerSecond = 1000 / TurnClock.TurnMilliseconds;

    private readonly Ground? ground;

    // The refusals of released and expected players, by id, so a put-back and a log line keep their rate on a bridge.
    private readonly Dictionary<int, RefusalLog> bridgeRefusals = [];

    private readonly SortedDictionary<int, Member> members = [];
    private readonly SortedDictionary<int, (Other[] Players, uint Turn)> shadows = [];

    // How each shadowed player moves, by id, from the shadows' states as they came.
    private readonly Dictionary<int, ShadowTrack> tracks = [];

    // Each marking member's lock, by the marker's id: the target's id and the quality in tenths of a percent. In a world with a fight a
    // copy of what the fighters say, which Mirror alone writes (Cell.Fight.cs).
    private readonly SortedDictionary<int, (int Target, int Quality)> locks = [];

    // Markers whose lock a hit cut since the last tick: it is shown as cut, so it is not stepped in that tick.
    private readonly HashSet<int> locksCutByHit = [];

    // The shots taken here from a shooter's copy on another cell, by the shooter's id and the shot's server turn, so a
    // copy that comes twice is taken once. Each is kept until a copy that old is no longer taken (ShadowLifetimeTurns).
    private readonly HashSet<(int Shooter, uint ShotTurn)> takenShots = [];

    // Players expected to be taken up from their next state, after their cells came here from a fallen server.
    private readonly HashSet<int> expected = [];

    // Released players, still shown at their last state until a neighbour's shadows name them, so no one sees a gap.
    // Turn is the tick it was released at, which its lifetime counts from; LastTurn is the client's last turn;
    // HandedOver is the state the player was handed over with; Place is the player's preset place number, 0 unknown;
    // Movement is how it moved when it was released, which a lock on it, and its first shadow here, go on with;
    // Helmet is its helmet, which a lock on it climbs by; Condition its suit and body; ShotTurn the server turn of its
    // last shot, 0 for none, which a lock on it counts as running for a while.
    // Credit is the client turns its steps may still be credited with (see ClockSlackClientTurns). Hands is what it had in
    // them; what it worked at ends with the cell that counted it. Strolls is whether it said that it strolls, Leaves whether it is leaving.
    // Wait is the wait for one who has stood up in a trial (Cell.Trial.cs).
    private readonly SortedDictionary<int, (State State, uint Turn, uint? LastTurn, State HandedOver, byte Place, Movement Movement, HelmetKind Helmet, Condition Condition, uint ShotTurn, TurnCredit Credit, byte Hands, bool Strolls, bool Leaves, Wait? Wait, BridgeFight Fight)> bridges = [];

    /// <summary>
    /// Makes a cell. With a <paramref name="ground"/> every member's state is checked as a step from its last good
    /// state (<see cref="StepCheck"/>) and a refused one is not applied; without one every state is taken.
    /// </summary>
    /// <param name="ground">The ground to judge steps against, or null for no check.</param>
    public Cell(Ground? ground = null)
    {
        this.ground = ground;
    }

    /// <summary>The turn of the last tick.</summary>
    public uint Turn { get; private set; }

    /// <summary>
    /// The time of day from the last <see cref="SetDay"/>: every <see cref="Welcome"/> and <see cref="WorldState"/>
    /// carries it. 0, midnight, until it is set.
    /// </summary>
    public uint DayMs { get; private set; }

    /// <summary>Whether the time of day stands still, pinned by the preset or waiting; every <see cref="Welcome"/> says so.</summary>
    public bool DayFixed { get; private set; }

    /// <summary>
    /// The world's weather from the last <see cref="SetDay"/>: every <see cref="Welcome"/> and <see cref="WorldState"/>
    /// carries it, and every sensing is done through it with the time of day. Clear until it is set.
    /// </summary>
    public Weather Weather { get; private set; }

    /// <summary>
    /// Whether the world has its work sites (<see cref="WorkSite.InWorld"/>); every <see cref="Welcome"/> says so, and
    /// <see cref="CoarseToSend"/> sends markers only then.
    /// </summary>
    public bool WorkSites { get; init; }

    /// <summary>
    /// Whether the world has the silo (<see cref="Gametest.Logic.Work.Silo"/>); every <see cref="Welcome"/> says so,
    /// and <see cref="Work"/> counts work only then.
    /// </summary>
    public bool Silo { get; init; }

    /// <summary>
    /// Whether the world has the fallen lift car (<see cref="Gametest.Logic.Places.TheCar"/>); every <see cref="Welcome"/> says
    /// so, and its things are solid only then.
    /// </summary>
    public bool Car { get; init; }

    /// <summary>
    /// What the fight of this world is reckoned with, where the preset has the key "fight"; null in every other world. Every
    /// <see cref="Welcome"/> has the text of its file, and nothing but this holds its seed.
    /// </summary>
    public FightWorld? Fight { get; init; }

    /// <summary>
    /// Whether <see cref="Work"/> watches each member's step for its disturbance (<see cref="Disturbances"/>), answers
    /// it (<see cref="TryUseAbility"/>) and sets off the alarm; false by default, so a cell that is not told works as
    /// before (Ruling 10). The cell server sets it with <see cref="Silo"/>.
    /// </summary>
    public bool Disturbs { get; init; }

    /// <summary>
    /// Whether the silo's steps are worked side by side (<see cref="Gametest.Logic.Work.Silo.Before"/>): after the
    /// casing one member may work the lock while another releases the vessel, and every <see cref="JobNow"/> tells the
    /// member's step, the steps done, the steps others keep and whether the disturbance shown is another step's; false
    /// by default, so a cell that is not told works each step after the one before, as before. The cell server sets it
    /// with <see cref="Silo"/>.
    /// </summary>
    public bool SideBySide { get; init; }

    /// <summary>
    /// Whether a step of the silo needs the hands it names (<see cref="JobStep.Hands"/>: the lift aboard two), so that
    /// it counts only in a turn when two keepers both could work and a lone keeper waits for a second hand
    /// (<see cref="JobPause.SecondHand"/>); false by default, so a cell that is not told works every step with one hand,
    /// as before. The cell server sets it with <see cref="Silo"/>.
    /// </summary>
    public bool TwoHands { get; init; }

    /// <summary>
    /// Whether the hands that lift the vessel aboard take the ore left in the silo at the lift's finish: each its share
    /// (<see cref="Gametest.Logic.Work.Silo.Split"/>, in ascending id), but no more of it than fits in its backpack
    /// (<see cref="Backpack.RoomForOre"/>); see <see cref="Taken"/>. What each took is kept for its player
    /// (<see cref="OreCarried"/>), and what it carries is told in <see cref="JobNow.Carried"/>. What does not fit stays in the open silo
    /// (<see cref="SiloOre"/>) and is not given to the other. False by default, so a cell that is not
    /// told leaves all the ore in the silo, as before. The cell server sets it with <see cref="Silo"/>.
    /// </summary>
    public bool TakesOre { get; init; }

    /// <summary>
    /// Whether the fast lock step breaks the silo's lock (<see cref="JobStep.Breaks"/>) and, once the silo is done, the
    /// lock is repaired in steps (<see cref="LockRepair"/>) as a second job; false by default, so a cell that is not
    /// told never breaks the lock and works as before. The cell server sets it from the preset's <c>"repair"</c>.
    /// </summary>
    public bool Repairs { get; init; }

    /// <summary>The silo's figures the disturbances follow from: the silo's own (<see cref="Gametest.Logic.Work.Silo.Numbers"/>) unless set.</summary>
    public SiloNumbers SiloNumbers { get; init; } = Gametest.Logic.Work.Silo.Numbers;

    /// <summary>
    /// A held wish to work counts only for a member whose last state was taken within this many turns of the turn, as
    /// the lamp (<see cref="LampHeardTurns"/>): a frozen or lost client does not keep working. The AI's first figure of
    /// 20 December 2026.
    /// </summary>
    public const uint WorkHeardTurns = 10;

    // The last turn the work was counted in, so a turn that comes twice counts once.
    private uint? workedAt;

    /// <summary>
    /// The steps the last <see cref="Work"/> call finished, for the log: each player, its step, counted from 1, the
    /// way the step was finished in, and the ore that cost the silo; empty after a call that did not count.
    /// </summary>
    public IReadOnlyList<(int PlayerId, int Step, WorkWay Way, int OreLost)> Finished { get; private set; } = [];

    /// <summary>
    /// The disturbance changes of the last <see cref="Work"/> call, for the log: the player whose change it is (the
    /// step's worker, else the step's hand), the step, counted from 1, the way worked, the kind and what changed (never <see cref="DisturbanceChange.None"/>); empty
    /// after a call that did not count, as <see cref="Finished"/>.
    /// </summary>
    public IReadOnlyList<(int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change)> Disturbed { get; private set; } = [];

    // The silo's job, step by step: each step's progress, way, watch, hands and keepers; side by side in the silo's order
    // (SideBySide), else each step after the one before; the lift with two hands (TwoHands), else one. Made on first
    // use, after the init properties are set.
    private SiloJob? siloJob;

    private SiloJob silo => siloJob ??= NewSiloJob();

    private SiloJob NewSiloJob() => new(Gametest.Logic.Work.Silo.Steps, SideBySide ? Gametest.Logic.Work.Silo.Before : null, TwoHands);

    // How many of the silo's steps it begins with (BeginSiloAt), done by nobody.
    private int siloBegunAt;

    // Whether no more of the silo is done than it began with, and it was not taken up from a save: then nothing was done here.
    private bool SiloIsAsBegun => !siloTaken && (siloJob?.StepsDone ?? 0) <= siloBegunAt;

    // The lock's repair, a second job of three steps in order with one hand; made on first use. It opens once the lock
    // has broken (lockBroke, also once mended) and the silo is done; the lock's state is SiloLock.
    private SiloJob? repairJob;

    private SiloJob repair => repairJob ??= new SiloJob(LockRepair.Steps);

    private bool lockBroke;

    // The job the safe run in force started on; it stops when that job is done.
    private SiloJob? safelyOn;

    // The job the cell works now: the repair once the lock has broken and the silo is done, else the silo's.
    private SiloJob CurrentJob => Repairs && lockBroke && silo.Done ? repair : silo;

    private JobKind JobKindOf(SiloJob job) => repairJob is not null && ReferenceEquals(job, repairJob) ? JobKind.Repair : JobKind.Breaching;

    /// <summary>The silo's lock: worn at the start, broken by the fast lock step, then mended by the repair (<see cref="Repairs"/>). Without <see cref="Repairs"/> it still reads (70, 100), and <see cref="JobNow"/> carries no lock. It starts from the fixed <c>Silo.Numbers</c>, while the countdown reads the cell's own <see cref="SiloNumbers"/>.</summary>
    public Durability SiloLock { get; private set; } = LockRepair.Whole;

    /// <summary>What the repair's fast steps have lowered the lock's maximum by so far (<see cref="JobStep.MaxLost"/>).</summary>
    public int SiloLockLowered { get; private set; }

    /// <summary>The job the last counting <see cref="Work"/> call worked; every list of that call is of it.</summary>
    public JobKind WorkedJob { get; private set; }

    /// <summary>The player id of the keeper whose fast lock step broke the lock in the last <see cref="Work"/> call; 0 for none, cleared as <see cref="Finished"/>.</summary>
    public int LockBrokenBy { get; private set; }

    /// <summary>The lock as the repair's last step mended it in the last <see cref="Work"/> call; null for none, cleared as <see cref="Finished"/>.</summary>
    public Durability? LockMended { get; private set; }

    /// <summary>The player id of the silo's hand: the one last given a step of the silo; 0 until the first.</summary>
    public int SiloHand => silo.Hand;

    /// <summary>
    /// The changes of a step's hand in the last <see cref="Work"/> call, for the log, each from an earlier hand (the
    /// step's own, else the hand of the step before it; the first hand the silo ever has is not listed); empty after a call that did not count, as <see cref="Finished"/>.
    /// </summary>
    public IReadOnlyList<HandChange> HandsChanged { get; private set; } = [];

    // The member that does the silo all safely, 0 for no run; and each member's last ask since the last counting Work.
    private int safelyHand;
    private readonly SortedDictionary<int, bool> safelyAsks = [];

    /// <summary>The player id of the member that does the silo all safely; 0 when no run goes.</summary>
    public int SafelyHand => safelyHand;

    /// <summary>
    /// The changes of a safe run in the last <see cref="Work"/> call, for the log: the stop of a run first, then each
    /// ask in ascending player id; empty after a call that did not count, as <see cref="HandsChanged"/>.
    /// </summary>
    public IReadOnlyList<SafelyChange> SafelyChanged { get; private set; } = [];

    /// <summary>
    /// Notes a member's ask to do the silo all safely (<paramref name="on"/>) or to stop. Only the member's last ask
    /// before the next counting <see cref="Work"/> counts; that call decides it. One who has just come back
    /// (<see cref="IsJustBack(int)"/>) asks for nothing.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="on">Whether it asks to start a run (true) or to stop one (false).</param>
    /// <returns>False for a player that is not a member; else true.</returns>
    public bool AskSafely(int playerId, bool on)
    {
        if (!members.TryGetValue(playerId, out var member))
        {
            return false;
        }

        Stays(playerId);
        if (!IsJustBack(member, Turn + 1))
        {
            safelyAsks[playerId] = on;
        }

        return true;
    }

    /// <summary>
    /// The ore the silo holds in this cell's count: <see cref="Gametest.Logic.Work.Silo.Ore"/> at the start, less the
    /// price of every step finished fast here (<see cref="JobStep.OreLost"/>), what the lift took (<see cref="TakesOre"/>)
    /// and what was fetched since (<see cref="TryFetchOre"/>), plus what was put back (<see cref="TryBesideOre"/>), never below 0. A refused booking does not give it back
    /// (Ruling 8); once the silo is lifted, the ledger's next answer sets the count right.
    /// </summary>
    public int SiloOre { get; private set; } = Gametest.Logic.Work.Silo.Ore;

    /// <summary>Losses of ore settled as booked (a Duplicate is the same loss booked before), in ore.</summary>
    public int OreLostBooked { get; private set; }

    /// <summary>Losses of ore settled with a refusal.</summary>
    public int OreLossesRefused { get; private set; }

    // The losses of the last counting Work call and its turn, until OreLosses takes them; then the losses on their way.
    private (uint Turn, List<(int Step, int Ore)> Losses)? unbookedLosses;
    private readonly Dictionary<string, int> oreLosses = [];

    /// <summary>
    /// The ore taken from the silo in the last <see cref="Work"/> call, for the log: each lifting hand that got some, in
    /// ascending id, what it took of its share (1 or more) and whether it lies on one anchor point; a hand with no room for
    /// any is not here. Empty after a call that did not count, as <see cref="Finished"/>.
    /// </summary>
    public IReadOnlyList<(int PlayerId, int Ore, bool OneAnchor)> Taken { get; private set; } = [];

    /// <summary>Takes of ore settled as booked (a resent Duplicate counts as booked), in ore.</summary>
    public int OreTakenBooked { get; private set; }

    /// <summary>Takes of ore settled with a refusal.</summary>
    public int OreTakesRefused { get; private set; }

    // What each player took from the silo here, and whether it lies on one anchor point.
    private readonly Dictionary<int, (int Ore, bool OneAnchor)> carried = [];

    // The takes of the last counting Work call and its turn, until OreTakes takes them; then the takes on their way.
    private (uint Turn, List<(int PlayerId, int Ore, bool OneAnchor)> Takes)? unbookedTakes;
    private readonly Dictionary<string, (int PlayerId, int Ore)> oreTakes = [];

    // The takes in a silo saved by another server, booked again here: the server may have fallen between lift and booking.
    private readonly List<(int PlayerId, int Ore)> takesToBookAgain = [];

    /// <summary>Whether the last <see cref="TryTakeSiloSave"/> that took a silo did a half step here over.</summary>
    public bool SiloTakeDidOver { get; private set; }

    // True once a saved silo was taken up here (TryTakeSiloSave), so that what it held is saved on from here.
    private bool siloTaken;

    /// <summary>
    /// Whether the silo holds anything a save must keep: a step of the silo or of the repair finished, the lock or the ore changed, a hand holding ore, or a saved silo taken up. A pristine silo carries nothing, so
    /// sending it could only overwrite a better row; and one that is as the preset began it (<see cref="BeginSiloAt"/>) is pristine.
    /// </summary>
    public bool SiloWorthSaving => Silo
        && (!SiloIsAsBegun || repairJob?.StepsDone > 0
            || SiloLock != LockRepair.Whole || SiloLockLowered > 0 || lockBroke || SiloOre != Gametest.Logic.Work.Silo.Ore
            || carried.Values.Any(c => c.Ore >= 1));

    /// <summary>
    /// The silo as it stands at a checkpoint, for the saving service: the steps finished (by index), the ore left, the
    /// lock (now, at most, lowered, broken), how many of the repair's steps are finished and each hand's ore taken
    /// with its anchor, in ascending player id. A half-done step, the hands, the watches, the ways and the safe run are
    /// not in it (a step left half done is done over). Changes nothing: a job not yet made is not made by asking.
    /// </summary>
    /// <returns>The silo, always one that <see cref="SavedSilo.IsValid"/> accepts; null without <see cref="Silo"/>.</returns>
    public SavedSilo? SiloSave()
    {
        if (!Silo)
        {
            return null;
        }

        var holders = carried.Where(c => c.Value.Ore >= 1).OrderBy(c => c.Key).ToArray();
        return new SavedSilo(
            [.. (siloJob?.DoneIndexes ?? []).Select(i => (byte)i)],
            SiloOre,
            SiloLock.Now,
            SiloLock.Max,
            SiloLockLowered,
            lockBroke,
            (byte)(repairJob?.StepsDone ?? 0),
            [.. holders.Select(c => c.Key)],
            [.. holders.Select(c => c.Value.Ore)],
            [.. holders.Select(c => c.Value.OneAnchor)]);
    }

    /// <summary>
    /// Takes a saved silo up on a fresh one: marks its steps finished and the repair's first steps finished (no hand
    /// and no keeper), and sets the ore left, the lock, what the repair lowered it by, whether it broke and each hand's
    /// ore. Nothing else changes: not the members, the watches, the alarms or the safe run.
    /// </summary>
    /// <param name="saved">The saved silo.</param>
    /// <returns>False, with nothing changed (<see cref="TryTakeSiloSave"/> tells why), without <see cref="Silo"/>, for a silo that does not fit (<see cref="SavedSilo.IsValid"/>, or a lock with no maximum) and when a step of the silo or of the repair is already finished here; else true.</returns>
    public bool TakeSiloSave(SavedSilo saved) => TryTakeSiloSave(saved) == SiloTake.Taken;

    /// <summary>
    /// <see cref="TakeSiloSave"/> with its reason: <see cref="SiloTake.DoesNotFit"/> for no <see cref="Silo"/>, a silo
    /// that is not valid or whose step order does not fit this cell, and <see cref="SiloTake.WorkedHere"/> when a step
    /// of the silo or of the repair is finished here. The steps the silo began with (<see cref="BeginSiloAt"/>) nobody has
    /// finished: a save is taken over them, also one with fewer done. A half step here does not refuse it: the save is taken and the
    /// half step is done over (<see cref="SiloTakeDidOver"/>).
    /// </summary>
    /// <param name="saved">The saved silo.</param>
    /// <returns>What came of it; nothing changes unless <see cref="SiloTake.Taken"/>.</returns>
    public SiloTake TryTakeSiloSave(SavedSilo saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        if (!Silo || !saved.IsValid() || saved.LockMax < 1)
        {
            return SiloTake.DoesNotFit;
        }

        List<int> done = [.. saved.Done.Select(d => (int)d)];
        List<int> mended = [.. Enumerable.Range(0, saved.RepairDone)];
        if ((siloJob?.StepsDone > 0 && !SiloIsAsBegun) || repairJob?.StepsDone > 0)
        {
            return SiloTake.WorkedHere;
        }

        // The steps it began with are not kept: the save goes on a silo with none done.
        var fresh = silo.StepsDone > 0 ? NewSiloJob() : silo;
        if (!fresh.CanRestore(done) || !repair.CanRestore(mended))
        {
            return SiloTake.DoesNotFit;
        }

        var didOver = silo.Steps.Concat(repair.Steps).Any(s => s.Progress.TurnsIntoStep > 0);
        if (ReferenceEquals(safelyOn, siloJob))
        {
            safelyOn = fresh;
        }

        siloJob = fresh;
        silo.Restore(done);
        SiloOre = saved.Ore;
        siloHeld++;
        if (Repairs)
        {
            repair.Restore(mended);
            SiloLock = new Durability(saved.LockNow, saved.LockMax);
            SiloLockLowered = saved.LockLowered;
            lockBroke = saved.LockBroke;
        }

        carried.Clear();
        for (var i = 0; i < saved.Holders.Length; i++)
        {
            var holder = saved.Holders[i];
            carried[holder] = (saved.HeldOre[i], saved.OneAnchor[i]);
            takesToBookAgain.Add((holder, saved.HeldOre[i]));
            if (members.TryGetValue(holder, out var present))
            {
                TakeUpLiftedOre(holder, present);
            }
        }

        siloTaken = true;
        SiloTakeDidOver = didOver;
        return SiloTake.Taken;
    }

    /// <summary>
    /// The turns a cell server waits, after it gains the silo's place in a live move, before it asks for the silo's row,
    /// so that the loser's last send has landed first. The AI's first figure of 21 December 2026.
    /// </summary>
    public const uint SiloMoveWaitTurns = 5;

    /// <summary>
    /// Begins the silo with its first steps done, by nobody and with nothing lost: the preset's
    /// (<see cref="Preset.SiloSteps"/>), for a play test of what comes after them. The silo is then as untouched as one with
    /// none: it is not saved (<see cref="SiloWorthSaving"/>), a save is taken over it (<see cref="TryTakeSiloSave"/>), and a
    /// silo that is forgotten begins so again (<see cref="ForgetSilo"/>). Called before anybody works it; half a step is done over.
    /// </summary>
    /// <param name="steps">How many, 0 to one less than there are: the lift is always left.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is below 0 or all of them.</exception>
    /// <exception cref="InvalidOperationException">There are steps but no <see cref="Silo"/>, or something is done in it already (<see cref="SiloWorthSaving"/>).</exception>
    public void BeginSiloAt(int steps)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(steps, Gametest.Logic.Work.Silo.Steps.Count);
        if ((steps > 0 && !Silo) || SiloWorthSaving)
        {
            throw new InvalidOperationException("a silo begins with steps done only where there is one, and before anything is done in it");
        }

        siloBegunAt = steps;
        BeginSilo();
    }

    // The silo's job as it begins: none is made while there is nothing to mark in it.
    private void BeginSilo()
    {
        siloJob = null;
        if (siloBegunAt > 0)
        {
            silo.Restore([.. Enumerable.Range(0, siloBegunAt)]);
        }
    }

    /// <summary>
    /// Forgets the silo and the lock's repair: every piece of their state goes back to a new cell's (the jobs, with the steps
    /// it began with done, <see cref="BeginSiloAt"/>, the ore,
    /// the lock, the ore the hands hold, a saved silo taken, the safe run, the watches and the alarms). The members
    /// stay, but those working the silo lose their hands. The booked ore ledgers are not touched. What each member was
    /// last sent is kept, so the next counting <see cref="Work"/> tells a member still here the fresh silo. The lists of
    /// the last <see cref="Work"/> (<see cref="Finished"/>, <see cref="Disturbed"/>, <see cref="Taken"/> and the rest)
    /// are left as they are on purpose: the host has logged and booked them before it forgets.
    /// </summary>
    public void ForgetSilo()
    {
        BeginSilo();
        repairJob = null;
        safelyOn = null;
        safelyHand = 0;
        safelyAsks.Clear();
        lockBroke = false;
        SiloLock = LockRepair.Whole;
        SiloLockLowered = 0;
        SiloOre = Gametest.Logic.Work.Silo.Ore;
        siloHeld++;
        carried.Clear();
        takesToBookAgain.Clear();
        siloTaken = false;
        SiloTakeDidOver = false;
        SiloAlarmIsForgotten();
        foreach (var member in members.Values)
        {
            member.AlarmUntil = 0;
            member.SafelyWhy = default;
            member.WorkingStep = null;
            member.JobState = default;
        }
    }

    /// <summary>The ore the player took from the silo in this cell (<see cref="TakesOre"/>), whatever became of it since (<see cref="OreOf"/>); 0 for none.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The ore, 0 or more.</returns>
    public int OreCarried(int playerId) => carried.TryGetValue(playerId, out var hold) ? hold.Ore : 0;

    /// <summary>
    /// The work of <paramref name="turn"/>, counted once however often the turn comes; without <see cref="Silo"/>
    /// nothing. The cell holds the silo's job step by step (<see cref="SiloJob"/>), with <see cref="SideBySide"/> in the
    /// silo's order (<see cref="Gametest.Logic.Work.Silo.Before"/>: the lock and the vessel side by side after the casing,
    /// the lift after both), else each step after the one before; each step worked by one hand at a time, but with
    /// <see cref="TwoHands"/> a step that needs two (<see cref="SiloStep.Needs"/>: the lift) by two together.
    /// First each member is looked at: it is heard when its last state was taken within <see cref="WorkHeardTurns"/> of
    /// <see cref="Turn"/>; it wishes to work when it is heard and its last taken state wanted to work; it holds the silo
    /// when it wishes, stands within the silo's reach (<see cref="Gametest.Logic.Work.Silo.InReach"/>), is not
    /// downed and has not just come back (<see cref="IsJustBack(int)"/>); and it could work when it holds, its pace is still, it is not swapping tools (a swap under way before the
    /// turn it ends; a single move into or out of a hand does not stop the work) and the job is not done.
    /// Then the safe run is decided (<see cref="Safely"/>), each member seen with its step, the one the silo would give
    /// it (<see cref="SiloJob.StepFor"/>, the members that hold deciding the others' keeps): at the silo when heard,
    /// within reach and not downed; holding F when it wishes; another hand keeps the silo when another member runs it,
    /// or no step has room for it; a clock runs when any step's disturbance is counting or any member's alarm sounds;
    /// someone hears when another member stands within the hearing of its step (<see cref="Safely.Hears"/>; with no
    /// step of its own, the lowest available; no one once the job is done); the job done, the whole silo; and a second
    /// hand is needed when that step needs two and no other member that could work would keep it beside the member,
    /// were the member holding too (<see cref="SafelyReason.NeedsTwo"/>). A run
    /// goes on unless <see cref="Safely.Stop"/> gives a reason, pressed when the hand's last ask was to stop; a hand
    /// that is no longer a member stops it as not at the silo. A stop ends the run, the reason becomes the hand's
    /// <see cref="JobNow.SafelyWhy"/>, and it is listed in <see cref="SafelyChanged"/>, with the run's step (the one the
    /// silo would give the hand, else the lowest it waits for; each step after the one before, the steps done + 1).
    /// Then each ask to start, in ascending player id, from any member but the one running: with no
    /// <see cref="Safely.Refusal"/> the run is that member's and its reason is cleared, else the reason becomes its own;
    /// either is listed, with the asker's step as for a stop. An ask to stop from anyone
    /// but the running hand does nothing; the asks are then cleared. Nothing restarts a run but an ask.
    /// Then the steps are given out (<see cref="SiloJob.Assign"/>): the member that runs it all safely first, then each
    /// member that holds keeps the lowest available step it is hand of that has room (a step with no hand yet is its
    /// before-step's hand's, so the hand that finished a step goes on with the next), and then each that could work and
    /// has no step takes the lowest available step with room, in ascending id.
    /// Each kept step, in ascending order, whose keeper could work (the member that runs it all safely always could) is
    /// worked by its keeper: the keeper takes the step's hand (<see cref="SiloJob.TakeHand"/>: another hand's half step
    /// is done over); a change from an earlier hand goes in <see cref="HandsChanged"/>. A step that needs two is worked
    /// only when two of its keepers could work: the pair takes its hands (<see cref="SiloJob.TakeHands"/>: done over only
    /// when neither was one of them), every change from an earlier hand listed, and both work it, the first (the lower
    /// id) as its keeper below; a lone keeper that could work takes the step's hand only when it has none
    /// (<see cref="SiloJob.TakeHands"/>), and the step counts nothing. The step takes the keeper's
    /// wanted way, the safe way for the member that runs it all safely, when that is a way and differs
    /// (<see cref="JobProgress.ChooseWay"/>, the share of the step kept; a byte that is not a way is ignored), and one
    /// turn of it is counted, which is what the keeper gives off until the next call. A keeper that does not run it all
    /// safely has its reason cleared. A step finished takes its price in the way it was finished in from
    /// <see cref="SiloOre"/>, at most what is left, once, under the keeper's id, is listed in <see cref="Finished"/>, and
    /// its watch starts fresh. With <see cref="TakesOre"/>, a step whose finish leaves the silo done hands the ore left
    /// in it to the keepers that worked it, in ascending id, split by <see cref="Gametest.Logic.Work.Silo.Split"/>, each as
    /// much of its share as fits in its backpack, and
    /// on one anchor point when the step says so in its way (<see cref="JobStep.OneAnchor"/>); <see cref="SiloOre"/>
    /// falls by what they took, and each that took 1 or more has it kept for it and is listed in <see cref="Taken"/>. Each available
    /// step not worked this turn takes the way its hand wants, when the hand is a
    /// member.
    /// With <see cref="Disturbs"/>, each available step's watch then looks once at the step's disturbance in the step's
    /// way (<see cref="DisturbanceWatch.See"/>, in the step's own turns, so whatever pauses the step pauses the
    /// countdown). A change is the step's worker's, else its hand's when that is a member; else it is listed under the
    /// hand and no alarm sounds. The lock's countdown going off sounds that member's alarm for
    /// <see cref="Disturbances.AlarmSeconds"/> from this turn, and the casing binding unanswered starts the step over
    /// (<see cref="JobProgress.StartStepOver"/>), with no alarm, no ore and no booking. Every change goes in
    /// <see cref="Disturbed"/>.
    /// With <see cref="Repairs"/>, a breaching step finished in a way that breaks (<see cref="JobStep.Breaks"/>, judged at
    /// the finish) breaks the lock once (<see cref="SiloLock"/>, <see cref="LockBrokenBy"/>), and once the silo is done
    /// the call works the lock's repair instead (<see cref="LockRepair"/>: three steps in order, one hand, each a
    /// checkpoint; the job is taken once at the call's start and every list of the call is of it, <see cref="WorkedJob"/>):
    /// its disturbance is <see cref="Disturbances.InLockRepair"/>, a fast step adds <see cref="JobStep.MaxLost"/> to
    /// <see cref="SiloLockLowered"/>, no ore is lost or taken, and its last step mends the lock (<see cref="LockMended"/>).
    /// A safe run carries the job it started on and stops as <see cref="SafelyReason.Done"/> when that job is done.
    /// A step that another has begun is taken over only by a new press (<c>Cell.NewPress.cs</c>).
    /// Each member is told why held work pauses: out of reach before just back before not still before hands busy before another hand
    /// (<see cref="JobPause.OtherHand"/>, or <see cref="JobPause.PressAgain"/>, one that could work but keeps no step) before a second hand
    /// (<see cref="JobPause.SecondHand"/>, the lone keeper of a step that needs two, able to work). A <see cref="JobNow"/>
    /// (<see cref="JobOf(int)"/>) goes to each member whose message differs from the one last sent it in anything but the
    /// turns (none sent counts as nothing done, not working, no pause, safe, the full silo), which a step's end always
    /// does. The working it is told is whether it worked a step, and false once the last step is done.
    /// </summary>
    /// <param name="turn">The server turn.</param>
    /// <returns>Each member's message; empty on a second call in the same turn.</returns>
    public IReadOnlyList<(int PlayerId, JobNow Message)> Work(uint turn)
    {
        if (!Silo || workedAt == turn)
        {
            Finished = [];
            Disturbed = [];
            HandsChanged = [];
            SafelyChanged = [];
            Taken = [];
            LockBrokenBy = 0;
            LockMended = null;
            return [];
        }

        workedAt = turn;
        var current = CurrentJob;
        var breaching = ReferenceEquals(current, silo);
        WorkedJob = JobKindOf(current);
        var brokenBy = 0;
        Durability? mended = null;
        List<(int PlayerId, JobNow Message)> sent = [];
        List<(int PlayerId, int Step, WorkWay Way, int OreLost)> finished = [];
        List<(int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change)> disturbed = [];
        List<HandChange> hands = [];
        List<(int PlayerId, int Ore, bool OneAnchor)> taken = [];

        // Who is heard, wishes, holds and could work this turn.
        Dictionary<int, WorkLook> looks = [];
        foreach (var (playerId, member) in members)
        {
            var heard = IsHeard(member);
            var wishes = member.Working && heard;
            var inReach = Gametest.Logic.Work.Silo.InReach(member.State.XCm, member.State.ZCm);
            var still = PaceOf(member) == Pace.Still;
            // A swap ends in its own turn's FinishMoves, after this call: from that turn on the hands are free, so a swap
            // pauses exactly its own turns.
            var swapping = member.Gear.Moving is { IsSwap: true } swap && swap.DoneAt > turn;
            var downed = member.Condition.Body == BodyState.Downed;
            var holds = wishes && inReach && !downed && !IsJustBack(member, turn);
            var could = holds && still && !swapping && !current.Done;
            looks[playerId] = new(wishes, heard && inReach && !downed, inReach, still, swapping, holds, could, member.PressTakes);
        }

        var safely = DecideSafely(turn, looks, current);

        // Each member keeps or takes at most one step: the run's hand first, then by step and player id, whatever the
        // order of the looks.
        List<int> holding = [.. looks.Where(l => l.Value.Holds).Select(l => l.Key)];
        List<int> couldWork = [.. looks.Where(l => l.Value.Could).Select(l => l.Key)];
        var kept = current.Assign(holding, couldWork, safelyHand, id => TakesOver(id, looks));
        SpendPresses(current, looks);
        foreach (var member in members.Values)
        {
            member.WorkingStep = null;
        }

        // Each step worked this turn and its worker (a step of two hands, its first); the members that worked a step;
        // and the lone keepers of a step that needs two, which wait for a second hand.
        Dictionary<int, int> workers = [];
        HashSet<int> working = [];
        HashSet<int> waitingForTwo = [];
        foreach (var step in current.Steps)
        {
            var index = step.Index;
            List<int> able = [.. step.Keepers.Where(id => id == safelyHand || looks[id].Could)];
            if (able.Count == 0)
            {
                continue;
            }

            if (step.Needs == 2)
            {
                if (able.Count == 1)
                {
                    // A lone keeper takes the step's hand only when it has none, and counts nothing.
                    hands.AddRange(current.TakeHands(index, able[0]).Where(c => c.From >= 1));
                    waitingForTwo.Add(able[0]);
                    continue;
                }

                hands.AddRange(current.TakeHands(index, able[0], able[1]).Where(c => c.From >= 1));
            }
            else if (current.TakeHand(index, able[0]) is { From: >= 1 } change)
            {
                LosesItsStep(change);
                hands.Add(change);
            }

            var keeperId = able[0];
            var member = members[keeperId];
            var job = step.Progress;
            if (keeperId == safelyHand)
            {
                if (job.Way != WorkWay.Safe)
                {
                    job.ChooseWay(WorkWay.Safe, ServerTurnsPerSecond);
                }
            }
            else if (WorkWays.IsWay(member.WantedWay) && (WorkWay)member.WantedWay != job.Way)
            {
                job.ChooseWay((WorkWay)member.WantedWay, ServerTurnsPerSecond);
            }

            foreach (var workerId in able)
            {
                // A turn worked by hand clears the reason of a refused or stopped run.
                if (workerId != safelyHand)
                {
                    members[workerId].SafelyWhy = SafelyReason.None;
                }

                members[workerId].WorkingStep = job.Current;
                working.Add(workerId);
            }

            workers[index] = keeperId;
            if (job.WorkOneTurn(ServerTurnsPerSecond) is not null)
            {
                var lost = 0;
                if (breaching)
                {
                    var price = step.Step.OreLost(job.Way);
                    lost = Math.Min(price, SiloOre);
                    SiloOre -= lost;
                    if (Repairs && !lockBroke && step.Step.Breaks(job.Way))
                    {
                        SiloLock = SiloLock.Break();
                        lockBroke = true;
                        brokenBy = keeperId;
                    }
                }
                else
                {
                    SiloLockLowered += step.Step.MaxLost(job.Way);
                    if (current.Done)
                    {
                        SiloLock = LockRepair.Mended(SiloLockLowered);
                        mended = SiloLock;
                    }
                }

                finished.Add((keeperId, index + 1, job.Way, lost));
                step.Watch.NextStep();
                if (TakesOre && breaching && current.Done)
                {
                    // The hands that worked the last step take what the silo holds, the lower id first: each as much of
                    // its share as fits in its backpack, and the rest stays.
                    List<int> lifters = [.. able.Take(step.Needs).Order()];
                    var shares = Gametest.Logic.Work.Silo.Split(SiloOre, lifters.Count);
                    var oneAnchor = step.Step.OneAnchor(job.Way);
                    for (var i = 0; i < lifters.Count; i++)
                    {
                        var takes = Math.Min(shares[i], RoomForOreOf(lifters[i]));
                        if (takes >= 1)
                        {
                            SiloOre -= takes;
                            carried[lifters[i]] = (OreCarried(lifters[i]) + takes, oneAnchor);
                            members[lifters[i]].Ore += takes;
                            members[lifters[i]].HoldingsAt = turn;
                            taken.Add((lifters[i], takes, oneAnchor));
                        }
                    }
                }
            }
        }

        // A step not worked this turn takes the way its hand wants, when the hand is a member.
        foreach (var step in current.Steps)
        {
            if (current.Available(step.Index)
                && !workers.ContainsKey(step.Index)
                && members.TryGetValue(step.Hand, out var handMember)
                && WorkWays.IsWay(handMember.WantedWay)
                && (WorkWay)handMember.WantedWay != step.Progress.Way)
            {
                step.Progress.ChooseWay((WorkWay)handMember.WantedWay, ServerTurnsPerSecond);
            }
        }

        if (Disturbs)
        {
            foreach (var step in current.Steps)
            {
                if (!current.Available(step.Index))
                {
                    continue;
                }

                var job = step.Progress;
                var watch = step.Watch;
                var seen = watch.Kind;
                var change = watch.See(
                    breaching ? Disturbances.In(step.Index, job.Way, SiloNumbers) : Disturbances.InLockRepair(step.Index, job.Way, SiloNumbers),
                    job.TurnsIntoStep,
                    step.Step.In(job.Way).Seconds,
                    ServerTurnsPerSecond);
                // The change is the step's worker's, else its hand's; a hand that is not a member hears no alarm.
                var whose = workers.TryGetValue(step.Index, out var stepWorker) ? stepWorker : step.Hand;
                if (change == DisturbanceChange.WentOff && watch.Kind == DisturbanceKind.LockCountdown)
                {
                    var until = turn + (uint)(Disturbances.AlarmSeconds * ServerTurnsPerSecond);
                    SiloAlarmGoesOff(turn, until);
                    if (members.TryGetValue(whose, out var alarmed))
                    {
                        alarmed.AlarmUntil = until;
                    }
                }
                else if (change == DisturbanceChange.WentOff && watch.Kind == DisturbanceKind.CasingBinds)
                {
                    job.StartStepOver();
                }

                if (change != DisturbanceChange.None)
                {
                    // A countdown that is gone has left the watch; the log names the one it was.
                    disturbed.Add((whose, step.Index + 1, job.Way, change == DisturbanceChange.Gone ? seen : watch.Kind, change));
                }
            }
        }

        var keepers = kept.Select(k => k.PlayerId).ToHashSet();
        foreach (var (playerId, member) in members)
        {
            var look = looks[playerId];
            var pause = !look.Wishes ? JobPause.None
                : !look.InReach ? JobPause.OutOfReach
                : IsJustBack(member, turn) ? JobPause.JustBack
                : !look.Still ? JobPause.NotStill
                : look.Swapping ? JobPause.HandsBusy
                : look.Could && !keepers.Contains(playerId) ? WhyNoStep(current, look)
                : look.Could && waitingForTwo.Contains(playerId) ? JobPause.SecondHand
                : JobPause.None;
            member.JobState = (working.Contains(playerId) && !current.Done, pause);
            var now = JobOf(playerId, member);
            if (now with { TurnsIntoStep = 0 } != member.JobSent with { TurnsIntoStep = 0 })
            {
                member.JobSent = now;
                sent.Add((playerId, now));
            }
        }

        LockBrokenBy = brokenBy;
        LockMended = mended;
        Finished = finished;
        Disturbed = disturbed;
        HandsChanged = hands;
        SafelyChanged = safely;
        unbookedLosses = (turn, [.. finished.Where(f => f.OreLost >= 1).Select(f => (f.Step, f.OreLost))]);
        Taken = taken;
        unbookedTakes = (turn, taken);
        return sent;
    }

    // The safe run of a counting turn: a run that goes is checked for a stop, then the asks to start are taken in
    // ascending player id, and the asks are cleared. Returns the changes, in that order.
    private List<SafelyChange> DecideSafely(uint turn, Dictionary<int, WorkLook> looks, SiloJob job)
    {
        List<SafelyChange> changes = [];
        if (safelyHand != 0)
        {
            var running = members.GetValueOrDefault(safelyHand);
            // A run carries the job it started on.
            var runJob = safelyOn ?? job;
            var step = RunStepOf(safelyHand, looks, runJob) + 1;
            var reason = running is null
                ? SafelyReason.NotAtSilo
                : Safely.Stop(SafelyLookOf(safelyHand, turn, looks, runJob), safelyAsks.TryGetValue(safelyHand, out var on) && !on);
            if (reason != SafelyReason.None)
            {
                if (running is not null)
                {
                    running.SafelyWhy = reason;
                }

                changes.Add(new(safelyHand, SafelyChangeKind.Stopped, step, reason));
                safelyHand = 0;
            }
        }

        foreach (var (playerId, on) in safelyAsks)
        {
            if (!on || playerId == safelyHand || !members.TryGetValue(playerId, out var asker))
            {
                continue;
            }

            var reason = Safely.Refusal(SafelyLookOf(playerId, turn, looks, job));
            var step = RunStepOf(playerId, looks, job) + 1;
            asker.SafelyWhy = reason;
            if (reason == SafelyReason.None)
            {
                safelyHand = playerId;
                safelyTakes = SiloJob.EveryStep;
                safelyOn = job;
                changes.Add(new(playerId, SafelyChangeKind.Started, step, reason));
            }
            else
            {
                changes.Add(new(playerId, SafelyChangeKind.Refused, step, reason));
            }
        }

        safelyAsks.Clear();
        return changes;
    }

    // What a member sees of the silo and the others for a safe run, this turn: its step is the one the silo would give
    // it (SiloJob.StepFor), and another hand keeps the silo when another member runs it or no step has room.
    private SafelyLook SafelyLookOf(int playerId, uint turn, Dictionary<int, WorkLook> looks, SiloJob job)
    {
        var look = looks[playerId];
        var step = job.StepFor(playerId, [.. looks.Where(l => l.Value.Holds).Select(l => l.Key)], RunTakesOver(playerId));
        var otherHandKeeps = step < 0 || members.Keys.Any(id => id != playerId && id == safelyHand);
        var clock = job.Steps.Any(s => s.Watch.Phase == DisturbancePhase.Counting) || members.Values.Any(m => turn < m.AlarmUntil);
        var heard = RunStepAt(step, job);
        var someoneHears = !job.Done && members.Any(m => m.Key != playerId
            && Safely.Hears(job.Steps[heard].Step, m.Value.State.XCm, m.Value.State.ZCm));
        var needsTwo = !job.Done && job.Steps[heard].Needs == 2 && !SecondKeeper(playerId, heard, looks, job);
        var pressAgain = step < 0 && (job.LeftHalfDone & ~RunTakesOver(playerId)) != 0;
        return new(look.AtSilo, look.Wishes, otherHandKeeps, clock, someoneHears, job.Done, needsTwo, pressAgain);
    }

    // Whether another member that could work would keep the step beside the player, were the player holding too.
    private static bool SecondKeeper(int playerId, int step, Dictionary<int, WorkLook> looks, SiloJob job)
    {
        List<int> holding = [.. looks.Where(l => l.Value.Holds).Select(l => l.Key).Append(playerId).Distinct()];
        return looks.Any(l => l.Key != playerId && l.Value.Could && job.StepFor(l.Key, holding, l.Value.Takes) == step);
    }

    // The step a safe run of the player is on, as an index: the one the silo would give it (SiloJob.StepFor, the members
    // that hold deciding the others' keeps); with no step of its own, the lowest step it waits for; the steps' count once
    // the silo is done. Each step after the one before, this is always the steps done.
    private int RunStepOf(int playerId, Dictionary<int, WorkLook> looks, SiloJob job)
    {
        return RunStepAt(job.StepFor(playerId, [.. looks.Where(l => l.Value.Holds).Select(l => l.Key)], RunTakesOver(playerId)), job);
    }

    // The run's step when the silo would give the player this step (-1 for none): that step, else the lowest step waited for.
    private static int RunStepAt(int step, SiloJob job) =>
        step >= 0 ? step : job.Steps.First(s => job.Available(s.Index)).Index;

    // What Work sees of a member: heard and wishing to work, at the silo for a safe run (heard, within reach, not downed),
    // within reach, still, swapping tools, holding the silo, able to work, and the steps its press may take over (Cell.NewPress.cs).
    private readonly record struct WorkLook(bool Wishes, bool AtSilo, bool InReach, bool Still, bool Swapping, bool Holds, bool Could, int Takes);

    /// <summary>
    /// The ore bookings of <paramref name="turn"/>: when the last counting <see cref="Work"/> call was of that turn, one
    /// <see cref="ThingBookings.LoseOre"/> for each step it finished that cost ore, in order. Each is on its way until
    /// <see cref="SettleOre"/>. None for another turn, nor twice for one.
    /// </summary>
    public IReadOnlyList<BookRequest> OreLosses(uint turn)
    {
        if (unbookedLosses is not { } unbooked || unbooked.Turn != turn)
        {
            return [];
        }

        unbookedLosses = null;
        List<BookRequest> booked = [];
        foreach (var (step, ore) in unbooked.Losses)
        {
            var booking = ThingBookings.LoseOre(step, ore);
            oreLosses[booking.Key] = ore;
            booked.Add(booking);
        }

        return booked;
    }

    /// <summary>
    /// The ledger's answer to a loss of ore: the ore when <paramref name="key"/> is a loss on its way, which then leaves
    /// flight; null otherwise, also for a loss already settled. A Booked answer, or a Duplicate, which is this loss
    /// booked before (its key names only the silo and the step), adds the ore to <see cref="OreLostBooked"/>; any other adds
    /// one to <see cref="OreLossesRefused"/>. The silo's ore is not given back either way (Ruling 8).
    /// </summary>
    public int? SettleOre(string key, BookOutcome outcome)
    {
        if (key is null || !oreLosses.Remove(key, out var ore))
        {
            return null;
        }

        siloOreAt = Turn;
        lostBefore |= outcome == BookOutcome.Duplicate;
        if (outcome is BookOutcome.Booked or BookOutcome.Duplicate)
        {
            OreLostBooked += ore;
        }
        else
        {
            OreLossesRefused++;
        }

        return ore;
    }

    /// <summary>
    /// The bookings of the ore taken: first each take of a silo saved by another server (<see cref="TryTakeSiloSave"/>),
    /// which that server may have fallen before it booked; then, when the last counting <see cref="Work"/> call was of
    /// <paramref name="turn"/>, one <see cref="ThingBookings.TakeOre"/> for each of its <see cref="Taken"/>, in order. Each
    /// is on its way until <see cref="SettleTake"/>. None of the turn's for another turn, and nothing twice.
    /// </summary>
    public IReadOnlyList<BookRequest> OreTakes(uint turn)
    {
        List<(int PlayerId, int Ore)> takes = [.. takesToBookAgain];
        takesToBookAgain.Clear();
        if (unbookedTakes is { } unbooked && unbooked.Turn == turn)
        {
            unbookedTakes = null;
            takes.AddRange(unbooked.Takes.Select(t => (t.PlayerId, t.Ore)));
        }

        List<BookRequest> booked = [];
        foreach (var (playerId, ore) in takes)
        {
            var booking = ThingBookings.TakeOre(playerId, ore);
            oreTakes[booking.Key] = (playerId, ore);
            booked.Add(booking);
        }

        return booked;
    }

    /// <summary>
    /// The ledger's answer to a take of ore: the ore when <paramref name="key"/> is a take on its way, which then
    /// leaves flight; null otherwise, also for a take already settled. A Booked answer, or a Duplicate, which is this take
    /// booked before (its key names only the silo and the player), adds the ore to <see cref="OreTakenBooked"/>; any other
    /// adds one to <see cref="OreTakesRefused"/>. What the hands hold is not taken back here (Ruling 4): the ledger's next
    /// answer to what each holds sets it right (<see cref="TakeThings"/>).
    /// </summary>
    public int? SettleTake(string key, BookOutcome outcome)
    {
        if (key is null || !oreTakes.Remove(key, out var take))
        {
            return null;
        }

        var ore = take.Ore;
        siloOreAt = Turn;
        if (members.TryGetValue(take.PlayerId, out var member))
        {
            member.HoldingsAt = Turn;
        }

        if (outcome is BookOutcome.Booked or BookOutcome.Duplicate)
        {
            OreTakenBooked += ore;
        }
        else
        {
            OreTakesRefused++;
        }

        return ore;
    }

    /// <summary>
    /// A member's job as of the last <see cref="Work"/> call; null for a player that is not a member. The steps done and
    /// the ore are the silo's; the turns and the disturbance are of the member's step (<see cref="SiloJob.ShownStep"/>,
    /// the last once the silo is done); the way is the step's for its hand, and for anyone else the way it wants, when
    /// that is a way. <see cref="JobNow.OtherHand"/> says when the member's step has another hand's turns.
    /// With <see cref="SideBySide"/>, <see cref="JobNow.Step"/> is the member's step (4 once the silo is done),
    /// <see cref="JobNow.DoneSteps"/> the steps done, <see cref="JobNow.OthersOn"/> the steps another member keeps, and a
    /// member whose own step's disturbance is ahead is shown the lowest other step's that is not, with
    /// <see cref="JobNow.DisturbanceElsewhere"/>; without it the four keep their defaults.
    /// <see cref="JobNow.Safely"/> says when the member runs it all safely, and <see cref="JobNow.SafelyWhy"/> why its
    /// last ask was refused or its run stopped, until its next accepted ask or turn worked by hand.
    /// With <see cref="TakesOre"/>, <see cref="JobNow.Carried"/> is the ore the member carries (<see cref="OreOf"/>)
    /// and <see cref="JobNow.OneAnchor"/> whether it lies on one anchor point; without it the two keep their defaults.
    /// With <see cref="Repairs"/>, <see cref="JobNow.Job"/> is the job now (the repair once it has opened), whose steps,
    /// turns, way, disturbance and steps done are the ones told, and <see cref="JobNow.LockNow"/>,
    /// <see cref="JobNow.LockMax"/> and <see cref="JobNow.LockLowered"/> are the lock's; without it the four keep their defaults.
    /// </summary>
    public JobNow? JobOf(int playerId) => members.TryGetValue(playerId, out var member) ? JobOf(playerId, member) : null;

    // The alarm is read against the last work turn here and against Turn in Decide; under the host's Work-then-Tick
    // order the two are the same turn, so both agree.
    private JobNow JobOf(int playerId, Member member)
    {
        // The job now: the repair once it has opened. The member's step; once the job is done, its last.
        var cur = CurrentJob;
        var on = cur.ShownStep(playerId);
        var shown = Math.Min(on, cur.Steps.Count - 1);
        var step = cur.Steps[shown];
        var job = step.Progress;
        // A cell without the silo has no job to want a way for; a lift's second hand is shown the lift's way.
        var way = Silo && playerId != step.Hand && !(step.SecondHand != 0 && playerId == step.SecondHand) && WorkWays.IsWay(member.WantedWay) ? (WorkWay)member.WantedWay : job.Way;
        // Side by side, a member whose own step shows no disturbance is shown the lowest other step's that is not ahead.
        var watch = step.Watch;
        var elsewhere = false;
        if (SideBySide && watch.Phase == DisturbancePhase.Ahead
            && cur.Steps.FirstOrDefault(s => s.Index != shown && s.Watch.Phase != DisturbancePhase.Ahead) is { } other)
        {
            watch = other.Watch;
            elsewhere = true;
        }

        var othersOn = cur.Steps.Where(s => !s.Done && s.Keepers.Any(k => k != playerId)).Sum(s => 1 << s.Index);
        return new(
            (byte)cur.StepsDone,
            job.TurnsIntoStep,
            member.JobState.Working,
            (byte)member.JobState.Pause,
            (byte)way,
            SiloOre,
            (byte)watch.Kind,
            (byte)watch.Phase,
            (workedAt ?? 0) < member.AlarmUntil,
            cur.InOtherHands(shown, playerId),
            playerId == safelyHand,
            (byte)member.SafelyWhy,
            SideBySide ? (byte)on : null,
            SideBySide ? cur.DoneSteps : null,
            SideBySide ? (byte)othersOn : (byte)0,
            elsewhere,
            TakesOre ? member.Ore : null,
            TakesOre && carried.TryGetValue(playerId, out var hold) && hold.OneAnchor,
            (byte)JobKindOf(cur),
            Repairs ? SiloLock.Now : null,
            Repairs ? SiloLock.Max : 0,
            Repairs ? SiloLockLowered : 0,
            (byte)Math.Min(inTheSilo.Count, byte.MaxValue));
    }

    /// <summary>Every <see cref="ThingsEveryTurns"/>th turn each member is sent the crates near it.</summary>
    public const uint ThingsEveryTurns = 10;

    /// <summary>
    /// The most crates one <see cref="ThingsNear"/> holds (the nearest): its widest encoding stays within
    /// <see cref="Sending.Outbox.MaxPacketBytes"/>.
    /// </summary>
    public const int MaxThingsSent = 24;

    private bool dayIsSet;

    /// <summary>A member picks up a crate whose centre is within this many centimetres of its feet, on the ground plane.</summary>
    public const int PickUpReachCm = 200;

    /// <summary>A member hands a crate to another member of this cell within this many centimetres.</summary>
    public const int GiveReachCm = 300;

    /// <summary>
    /// A member that is to leave while a booking of its things is on its way waits at most this many turns from the
    /// first turn it was kept (<see cref="WaitsForThings"/>); then it leaves all the same.
    /// </summary>
    public const uint ThingsWaitTurns = 40;

    /// <summary>Every <see cref="ThingsAskEveryTurns"/>th turn the cell server asks the ledger where the things are (<see cref="AsksThings"/>).</summary>
    public const uint ThingsAskEveryTurns = 20;

    private IReadOnlyList<(int Id, int XCm, int ZCm, CrateRecipe Recipe)> groundThings = [];

    // Every crate this cell has been told of, by id, with its recipe: all cells share the preset's list.
    private readonly Dictionary<int, CrateRecipe> recipes = [];

    // The things whose booking is on its way to the ledger, by thing: no new action is taken on them until it is answered.
    private readonly Dictionary<int, PendingThing> pending = [];

    // Whether this cell's ground changed since the crates were last sent: they go to every member on the next turn.
    private bool groundChanged;

    // Whether a things answer has been taken: with crates, nothing is sent before it, so a fresh or replacing cell
    // shows no crate from the preset that the ledger has moved meanwhile.
    private bool thingsTaken;

    // The members kept from leaving for a pending booking, with the first turn each was kept.
    private readonly Dictionary<int, uint> waitingForThings = [];

    // The turn of this cell's last own change of each thing: a booked action, or a hand-over that brought it.
    private readonly Dictionary<int, uint> changedAt = [];

    /// <summary>
    /// The crates lying on the ground in this cell server, by id; set as a whole. Each crate set here is also remembered
    /// with its recipe, so a carried crate's recipe is known by its id (<see cref="BackpackOf"/>); the cell server sets
    /// the preset's crates at start, and every cell server has the same.
    /// </summary>
    public IReadOnlyList<(int Id, int XCm, int ZCm, CrateRecipe Recipe)> GroundThings
    {
        get => groundThings;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            groundThings = value;
            foreach (var thing in value)
            {
                recipes[thing.Id] = thing.Recipe;
            }
        }
    }

    /// <summary>Whether the cell server asks the ledger where the things are after <paramref name="turn"/>: every <see cref="ThingsAskEveryTurns"/>th turn, when the cell knows of a crate, has the outpost, or takes ore, whose count is the ledger's.</summary>
    public bool AsksThings(uint turn) => (recipes.Count > 0 || AsksHoldings) && turn % ThingsAskEveryTurns == 0;

    /// <summary>The ids of the crates a member carries, in the order it took them; none for a player that is not a member.</summary>
    public IReadOnlyList<int> CarriedBy(int playerId) => members.TryGetValue(playerId, out var member) ? [.. member.Carried] : [];

    /// <summary>The weight, in grams, of the crates a member carries whose recipe is known, and of its ore; 0 for a player that is not a member.</summary>
    public int CarriedG(int playerId) =>
        Backpack.WeightG([.. CarriedBy(playerId).Where(recipes.ContainsKey).Select(id => CrateMeasures.Of(recipes[id]))])
        + Gametest.Logic.Outposts.Ore.WeightG(OreOf(playerId));

    /// <summary>
    /// Whether the player acts in, or receives by, a booking on its way to the ledger, or carries a cell with a lump on
    /// its way (<see cref="Lumps"/>), or has a deal, a take or a fetch of ore on its way.
    /// </summary>
    public bool HasPendingThings(int playerId) =>
        IsBooking(playerId)
        || (members.TryGetValue(playerId, out var member) && member.Carried.Any(id => id >= 1 && cellCharges.InFlightOf(id) > 0));

    /// <summary>
    /// Whether a member that is to leave at <paramref name="turn"/> waits instead, because a booking of its things is on
    /// its way (<see cref="HasPendingThings"/>): so the hand-over carries what the ledger booked. It waits at most
    /// <see cref="ThingsWaitTurns"/> turns from the first turn it was kept; then, or once nothing is pending, it leaves.
    /// A member taken up from a save carrying something also waits until it has been told its backpack with a things
    /// answer (Ruling 11), for at most <see cref="TellWaitTurns"/> turns from its take-up; and one whose saved row has been
    /// asked for until it has on it what it wore, for at most <see cref="WearWaitTurns"/>.
    /// </summary>
    public bool WaitsForThings(int playerId, uint turn)
    {
        if (WaitsToBeTold(playerId, turn) || (members.TryGetValue(playerId, out var member) && member.IsHeldToWear(turn)))
        {
            return true;
        }

        if (!HasPendingThings(playerId))
        {
            waitingForThings.Remove(playerId);
            return false;
        }

        if (!waitingForThings.TryGetValue(playerId, out var since))
        {
            waitingForThings[playerId] = turn;
            return true;
        }

        return turn - since < ThingsWaitTurns;
    }

    // Whether a member taken up carrying something, which only a save gives (from it, or added to a bridge), has not
    // yet been told its backpack, and was taken up less than TellWaitTurns turns before the turn.
    private bool WaitsToBeTold(int playerId, uint turn) =>
        toldWithNextAnswer.TryGetValue(playerId, out var takenUpAt)
        && members.TryGetValue(playerId, out var member)
        && member.Carried.Count > 0
        && (turn <= takenUpAt || turn - takenUpAt < TellWaitTurns);

    /// <summary>Whether the booking with this key is one of this cell's things on its way.</summary>
    public bool IsPendingKey(string key) => pending.Values.Any(p => p.Key == key);

    /// <summary>Whether a booking of the thing is on its way to the ledger.</summary>
    public bool IsPending(int thingId) => pending.ContainsKey(thingId);

    /// <summary>
    /// The charge in Wh of each cell thing, by id, as the preset lists it; the cell server sets the preset's, and every
    /// cell server has the same. Setting it seeds this cell's own copy of each charge (<see cref="ChargeOf"/>).
    /// </summary>
    public IReadOnlyList<(int Id, int ChargeWh)> Charges
    {
        get => charges;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            charges = value;
            foreach (var (id, chargeWh) in value)
            {
                cellCharges.Set(id, chargeWh);
            }
        }
    }

    private readonly IReadOnlyList<(int Id, int ChargeWh)> charges = [];

    // This cell's own copy of each cell's charge: booked, less drawn, less in flight to the ledger.
    private readonly CellCharges cellCharges = new();

    // The lumps on their way to the ledger, by key: the cell and its watt-hours.
    private readonly Dictionary<string, (int Thing, int Wh)> lumps = [];

    // The last turn the lamps drew in, and the last turn lumps were taken in, so a turn that comes twice does neither twice.
    private uint? drewAt;
    private uint? lumpedAt;

    /// <summary>The charge of a thing in Wh as this cell sees it now (booked, less drawn, less in flight); 0 for a crate or an unknown id.</summary>
    public int ChargeOf(int thingId) => thingId >= 1 ? cellCharges.ChargeOf(thingId) : 0;

    /// <summary>
    /// A lit lamp draws <see cref="Lamp.WhPerSecond"/> on every turn divisible by this: once a second. The AI's first
    /// figure of 20 December 2026; the owner changes it by playing.
    /// </summary>
    public const uint LampDrawEveryTurns = 10;

    /// <summary>
    /// What the lamps drew is booked as burned on every turn divisible by this, one lump per cell: every five seconds.
    /// The AI's first figure of 20 December 2026; the owner changes it by playing.
    /// </summary>
    public const uint LumpEveryTurns = 50;

    /// <summary>
    /// The members are saved every this many turns: every five seconds. The AI's first figure of 20 December 2026; the
    /// owner changes it by playing.
    /// </summary>
    public const uint SaveEveryTurns = 50;

    /// <summary>
    /// The turn within <see cref="SaveEveryTurns"/> on which the members are saved: half way between the lumps of
    /// <see cref="LumpEveryTurns"/>. The AI's first figure of 20 December 2026.
    /// </summary>
    public const uint SaveAtTurn = 25;

    /// <summary>Whether the members are saved in <paramref name="turn"/>.</summary>
    public static bool SavesAt(uint turn) => turn % SaveEveryTurns == SaveAtTurn;

    /// <summary>
    /// A cell given a fallen server's cells holds the take-up of its expected players for at most this many turns, a
    /// second, for the load answer (<see cref="AwaitSave"/>). The AI's first figure of 20 December 2026.
    /// </summary>
    public const uint SaveWaitTurns = 10;

    /// <summary>
    /// A loaded save lasts this many turns, ten seconds, after it was taken (<see cref="TakeSave"/>); a player not taken
    /// up by then is taken up as if there were none. The AI's first figure of 20 December 2026.
    /// </summary>
    public const uint SavedLifetimeTurns = 100;

    // The saves taken for players that are not members, by id, each with the turn it was taken in.
    private readonly Dictionary<int, (SavedPlayer Saved, uint TakenAt)> savedPlayers = [];

    // The members taken up from a save, by id, with the server turns from the save to the take-up.
    private readonly Dictionary<int, uint> savedAges = [];

    // The take-up of expected players waits for a save until the tick passes this turn; null when it does not wait.
    private uint? awaitSaveUntil;

    /// <summary>
    /// A member taken up from a save that carries something and has not yet been told its backpack with a things answer
    /// is not handed on for at most this many turns, three seconds, from its take-up (<see cref="WaitsForThings"/>);
    /// then it is handed on all the same, and the telling is dropped. The AI's first figure of 20 December 2026.
    /// </summary>
    public const uint TellWaitTurns = 30;

    // The members taken up that are told their backpack with the next things answer (Ruling 11), each with the turn it
    // was taken up in.
    private readonly Dictionary<int, uint> toldWithNextAnswer = [];

    // The backpacks of members taken up in a cell that knows no thing, and of those whose window is back, told at once
    // (TakeUpBackpacks).
    private readonly List<(int PlayerId, BackpackNow Message)> takeUpBackpacks = [];

    /// <summary>
    /// Holds the take-up of expected players until the tick passes <paramref name="untilTurn"/>, or until
    /// <see cref="TakeSave"/>: meanwhile an expected player's state is <see cref="UpdateResult.Ignored"/>, unless a save
    /// is kept for it.
    /// </summary>
    public void AwaitSave(uint untilTurn) => awaitSaveUntil = untilTurn;

    /// <summary>
    /// Takes the saves a load answered, and ends the wait of <see cref="AwaitSave"/>. Each saved player that is not a
    /// member here is kept, with the turn it was taken in, for <see cref="SavedLifetimeTurns"/> turns or until it
    /// becomes a member; a later save of the same player replaces an earlier one only when its turn is at least the
    /// earlier's. Returns how many were kept.
    /// </summary>
    public int TakeSave(IReadOnlyList<SavedPlayer> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        awaitSaveUntil = null;
        var kept = 0;
        foreach (var player in saved)
        {
            var id = player.Player.PlayerId;
            if (members.ContainsKey(id)
                || (savedPlayers.TryGetValue(id, out var earlier) && earlier.Saved.Turn > player.Turn))
            {
                continue;
            }

            savedPlayers[id] = (player, Turn);
            kept++;
        }

        return kept;
    }

    /// <summary>
    /// For a member taken up from its save, the server turns from the save to the take-up; null for any other player.
    /// </summary>
    public uint? SavedAgeOf(int playerId) => savedAges.TryGetValue(playerId, out var age) ? age : null;

    /// <summary>
    /// The backpacks of the members taken up in a cell that knows no thing, which has no things answer to tell them
    /// with, and of those with a new window (<see cref="WindowBack"/>), which knows nothing of what they carry; each is
    /// returned once.
    /// </summary>
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> TakeUpBackpacks()
    {
        List<(int PlayerId, BackpackNow Message)> told = [.. takeUpBackpacks];
        takeUpBackpacks.Clear();
        return told;
    }

    // Forgets a member's take-up: its save's age and its telling.
    private void Forget(int playerId)
    {
        savedAges.Remove(playerId);
        toldWithNextAnswer.Remove(playerId);
        takeUpBackpacks.RemoveAll(t => t.PlayerId == playerId);
    }

    // The save kept for a player, while it lasts.
    private SavedPlayer? KeptSaveOf(int playerId) =>
        savedPlayers.TryGetValue(playerId, out var kept) && (Turn <= kept.TakenAt || Turn - kept.TakenAt <= SavedLifetimeTurns)
            ? kept.Saved
            : null;

    /// <summary>
    /// A lamp draws only for a member whose last state was taken within this many turns of the turn: a server woken
    /// after a freeze does not draw for the players it has lost. The AI's first figure of 20 December 2026.
    /// </summary>
    public const uint LampHeardTurns = 10;

    /// <summary>Lumps settled as booked (a resent Duplicate counts as booked).</summary>
    public int LumpsBooked { get; private set; }

    /// <summary>The watt-hours of the lumps settled as booked.</summary>
    public long BurnedWh { get; private set; }

    /// <summary>Lumps settled with a refusal.</summary>
    public int LumpsRefused { get; private set; }

    /// <summary>
    /// The carried cell a member's lamp draws from now (<see cref="Lamp.DrawFrom"/>): when its last taken state wanted
    /// the lamp, it was heard within <see cref="LampHeardTurns"/> of <see cref="Turn"/> or its window is known to be gone
    /// (<see cref="WindowLeft"/>), and it is not downed. What is on its way out of the bag is passed over, so
    /// that its charge stands still. 0 when the lamp is off or out, and for a player that is not a member.
    /// </summary>
    public int LampOf(int playerId) => members.TryGetValue(playerId, out var member) ? LampOf(member) : 0;

    private int LampOf(Member member)
    {
        if (!member.Lamp
            || member.Condition.Body == BodyState.Downed
            || (!member.Away && Turn > member.HeardAt && Turn - member.HeardAt > LampHeardTurns))
        {
            return 0;
        }

        return Lamp.DrawFrom([.. member.Carried.Where(id => !IsOnItsWayOut(id)).Select(id => (id, KindOf(id), ChargeOf(id)))]);
    }

    // A thing's kind by its recipe; a crate when the recipe is not known.
    private ThingKind KindOf(int thingId) =>
        recipes.TryGetValue(thingId, out var recipe) ? CellThings.KindOf(recipe) : ThingKind.Crate;

    /// <summary>
    /// The lamps of <paramref name="turn"/>: on a turn divisible by <see cref="LampDrawEveryTurns"/>, each member whose
    /// lamp draws (<see cref="LampOf(int)"/>) takes <see cref="Lamp.WhPerSecond"/> from that cell, once however often the
    /// turn comes. On every turn, a <see cref="BackpackNow"/> goes to each member whose lamp or carried charges differ
    /// from what this method last sent it; a member's first call differs only when its lamp draws.
    /// </summary>
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> DrawLamps(uint turn)
    {
        if (turn % LampDrawEveryTurns == 0 && drewAt != turn)
        {
            drewAt = turn;
            foreach (var member in members.Values)
            {
                if (LampOf(member) is var from and not 0)
                {
                    cellCharges.Draw(from, Lamp.WhPerSecond);
                }
            }
        }

        List<(int PlayerId, BackpackNow Message)> sent = [];
        foreach (var (playerId, member) in members)
        {
            var now = BackpackOf(playerId)!;
            var differs = member.LampSent is { } last
                ? last.Lamp != now.LampThingId || !last.ChargesWh.SequenceEqual(now.ChargesWh!)
                : now.LampThingId != 0;
            if (differs)
            {
                member.LampSent = (now.LampThingId, now.ChargesWh!);
                sent.Add((playerId, now));
            }
        }

        return sent;
    }

    /// <summary>
    /// The burn bookings of <paramref name="turn"/>: on a turn divisible by <see cref="LumpEveryTurns"/>, one
    /// <see cref="ThingBookings.Burn"/> for each cell that drew 1 Wh or more, lowest id first, at most
    /// <paramref name="room"/>; the rest stay drawn for the next lump turn. Each is on its way until
    /// <see cref="SettleLump"/>. None on other turns, nor twice in one turn.
    /// </summary>
    public IReadOnlyList<BookRequest> Lumps(uint turn, int server, long fence, int room)
    {
        if (turn % LumpEveryTurns != 0 || lumpedAt == turn)
        {
            return [];
        }

        lumpedAt = turn;
        List<BookRequest> booked = [];
        foreach (var (thing, wh) in cellCharges.TakeLumps(Math.Max(room, 0)))
        {
            var booking = ThingBookings.Burn(thing, wh, server, fence, turn);
            lumps[booking.Key] = (thing, wh);
            booked.Add(booking);
        }

        return booked;
    }

    /// <summary>
    /// The ledger's answer to a lump: true when <paramref name="key"/> is a lump on its way, which then leaves flight
    /// (the charge shown does not move, whatever the answer); false otherwise, also for a lump already settled. A
    /// Booked answer, or a Duplicate of a <paramref name="resent"/> key, counts as booked; any other as refused.
    /// </summary>
    public bool SettleLump(string key, BookOutcome outcome, bool resent = false)
    {
        if (key is null || !lumps.Remove(key, out var lump))
        {
            return false;
        }

        cellCharges.Settle(lump.Thing, lump.Wh);
        changedAt[lump.Thing] = Turn;
        if (outcome == BookOutcome.Booked || (outcome == BookOutcome.Duplicate && resent))
        {
            LumpsBooked++;
            BurnedWh += lump.Wh;
        }
        else
        {
            LumpsRefused++;
        }

        return true;
    }

    /// <summary>
    /// What a member carries, each crate with its recipe (an id without a known recipe is left out), and a refusal;
    /// null for a player that is not a member.
    /// </summary>
    public BackpackNow? BackpackOf(int playerId, ThingRefusal refusal = ThingRefusal.None) =>
        members.TryGetValue(playerId, out var member) ? BackpackWith(member.Carried, refusal, LampOf(member), member.Gear) with { Ore = member.Ore, CellsWh = member.CellsWh } : null;

    /// <summary>
    /// A <see cref="BackpackNow"/> of these crate ids, such as a held hand-over's, with no lamp; an id without a known
    /// recipe is left out.
    /// </summary>
    public BackpackNow BackpackWith(IEnumerable<int> carried, ThingRefusal refusal) => BackpackWith(carried, refusal, 0, null);

    // With a member's gear, each known id's place and the move under way, its turns left counted from Turn.
    private BackpackNow BackpackWith(IEnumerable<int> carried, ThingRefusal refusal, int lampThingId, Gear? gear)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var known = carried.Where(recipes.ContainsKey).ToList();
        var moving = gear?.Moving;
        return new BackpackNow(
            [.. known.Select(id => new ThingSeen(id, 0, 0, CrateRecipeWire.Of(recipes[id])))],
            (byte)refusal,
            [.. known.Select(ChargeOf)],
            lampThingId,
            gear is null ? null : [.. known.Select(id => (byte)PlaceIn(gear, id))],
            moving?.Thing ?? 0,
            (byte)(moving?.To ?? GearPlace.None),
            moving is { } move ? TurnsLeft(move) : 0);
    }

    // A move's turns left counted from Turn, never more than the whole move (a swap's own seconds for a swap): on the
    // live server a request is handled before its turn's tick, so Turn is still one behind the turn the move started in.
    private int TurnsLeft(GearMove move) =>
        move.DoneAt > Turn
            ? (int)Math.Min(move.DoneAt - Turn, (uint)(GearPlaces.SecondsOf(move) * ServerTurnsPerSecond))
            : 0;

    // A carried thing's place in a gear; none for an id below 1.
    private static GearPlace PlaceIn(Gear gear, int thingId) => thingId >= 1 ? gear.PlaceOf(thingId) : GearPlace.None;

    /// <summary>
    /// Where a member's tool of a kind is (<see cref="ToolPacking.Where"/>): its carried things with their kinds and
    /// places, and the kind of the thing a swap or a move is bringing into the tool hand. A thing swapped out is still in
    /// the hand until the swap ends. <see cref="ToolWhere.NotPacked"/> for a player that is not a member.
    /// </summary>
    public ToolWhere ToolWhereOf(int playerId, ThingKind tool)
    {
        if (!members.TryGetValue(playerId, out var member))
        {
            return ToolWhere.NotPacked;
        }

        var coming = member.Gear.Moving is { To: GearPlace.Tool } move ? KindOf(move.Thing) : (ThingKind?)null;
        return ToolPacking.Where(tool, [.. member.Carried.Select(id => (KindOf(id), PlaceIn(member.Gear, id)))], coming);
    }

    /// <summary>The place a member has a thing in; none for a thing in no place, and for a player that is not a member.</summary>
    public GearPlace PlaceOf(int playerId, int thingId) =>
        members.TryGetValue(playerId, out var member) ? PlaceIn(member.Gear, thingId) : GearPlace.None;

    /// <summary>
    /// A member asks to put the thing <paramref name="thingId"/> it carries in <paramref name="place"/> (0: back into
    /// the backpack); with thing 0, the first carried thing in no place, not pending and not moving, whose kind goes
    /// there. Returns <see cref="ThingRefusal.None"/> when the move started, or the thing is already there; else the
    /// refusal, in this order: a place above 17 does not go there; thing 0 while a move is under way is busy; thing 0
    /// with place 0, or with nothing that goes there, is nothing goes there; a thing not carried is not yours; a pending one is not free; into a backpack it does not
    /// fit is too heavy or has no slot; then the move's own refusals (<see cref="Gear.Start"/>). A thing in the backpack
    /// asked into a hand place another thing holds swaps with it in one move (<see cref="Gear.StartSwap"/>), so thing 0
    /// into a held tool hand swaps in the first tool in the backpack: the outgoing thing must fit the backpack with the
    /// incoming one gone (too heavy or no slot) and must not be pending (not free). Null for a player that is not a
    /// member (ignored). Never throws on a client's values.
    /// </summary>
    public ThingRefusal? TryPlace(int playerId, int thingId, byte place, uint turn)
    {
        Stays(playerId);
        if (!members.TryGetValue(playerId, out var member) || LiesDown(playerId, out _))
        {
            return null;
        }

        if (place > GearPlaces.Count)
        {
            return ThingRefusal.DoesNotGoThere;
        }

        var to = (GearPlace)place;
        if (thingId == 0)
        {
            if (member.Gear.Moving is not null)
            {
                return ThingRefusal.Busy;
            }

            var first = to == GearPlace.None
                ? 0
                : member.Carried.FirstOrDefault(id => id >= 1
                    && member.Gear.PlaceOf(id) == GearPlace.None
                    && !pending.ContainsKey(id)
                    && member.Gear.Moving?.Thing != id
                    && GearPlaces.Goes(KindOf(id), to));
            if (first == 0)
            {
                return ThingRefusal.NothingGoesThere;
            }

            thingId = first;
        }

        if (thingId < 1 || !member.Carried.Contains(thingId))
        {
            return ThingRefusal.NotYours;
        }

        if (pending.ContainsKey(thingId))
        {
            return ThingRefusal.NotFree;
        }

        if (to == GearPlace.None
            && member.Gear.PlaceOf(thingId) != GearPlace.None
            && recipes.TryGetValue(thingId, out var recipe)
            && FitFor(playerId, recipe, thingId) is { } full)
        {
            return full;
        }

        var started = member.Gear.Start(thingId, KindOf(thingId), to, turn, ServerTurnsPerSecond);
        if (started == GearRefusal.PlaceTaken
            && GearPlaces.GroupOf(to) == GearGroup.Hands
            && member.Gear.PlaceOf(thingId) == GearPlace.None)
        {
            var outgoing = member.Gear.In(to);
            if (recipes.TryGetValue(outgoing, out var outRecipe) && FitFor(playerId, outRecipe, thingId) is { } swapFull)
            {
                return swapFull;
            }

            if (pending.ContainsKey(outgoing))
            {
                return ThingRefusal.NotFree;
            }

            started = member.Gear.StartSwap(thingId, KindOf(thingId), to, turn, ServerTurnsPerSecond);
        }

        return started switch
        {
            GearRefusal.DoesNotGoThere => ThingRefusal.DoesNotGoThere,
            GearRefusal.PlaceTaken => ThingRefusal.PlaceTaken,
            GearRefusal.Busy => ThingRefusal.Busy,
            _ => ThingRefusal.None,
        };
    }

    /// <summary>
    /// A member presses the ability in <paramref name="slot"/> of the thing <paramref name="thingId"/>, which must be in
    /// its tool hand. Returns the tool's kind and the ability (<see cref="ToolAbilities.InSlot"/>) with
    /// <see cref="ThingRefusal.None"/>; else the refusal, in this order: a slot not 1 or 2 is no such ability; a thing
    /// not carried is not yours; a pending one is not free; one not in the tool hand (as <see cref="PlaceOf"/>: a thing
    /// moving out of the hand is still in it, one moving in is not yet) is not in hand. Null for a player that is not a
    /// member, or lies down where one gets up again. A heard press while a step's disturbance is counting answers, when the
    /// member, whoever works the step, stands within the silo's reach, the lowest counting step that the ability answers
    /// (<see cref="DisturbanceWatch.Answer"/>, which then ends it), and names that kind in
    /// <see cref="AbilityPress.Counting"/>; else it names the lowest counting step's kind. A refused press never answers. Never throws on a client's values.
    /// </summary>
    public AbilityPress? TryUseAbility(int playerId, int thingId, byte slot)
    {
        Stays(playerId);
        if (!members.TryGetValue(playerId, out var member) || LiesDown(playerId, out _))
        {
            return null;
        }

        var refusal = slot is < 1 or > ToolAbilities.PerTool ? ThingRefusal.NoSuchAbility
            : thingId < 1 || !member.Carried.Contains(thingId) ? ThingRefusal.NotYours
            : pending.ContainsKey(thingId) ? ThingRefusal.NotFree
            : PlaceIn(member.Gear, thingId) != GearPlace.Tool ? ThingRefusal.NotInHand
            : ThingRefusal.None;
        if (refusal != ThingRefusal.None)
        {
            return new AbilityPress(refusal, ThingKind.Crate, ToolAbility.None);
        }

        var kind = KindOf(thingId);
        var ability = ToolAbilities.InSlot(kind, slot);
        if (ability == ToolAbility.None)
        {
            return new AbilityPress(ThingRefusal.NoSuchAbility, ThingKind.Crate, ToolAbility.None);
        }

        List<SiloStep> counting = [.. CurrentJob.Steps.Where(s => s.Watch.Phase == DisturbancePhase.Counting)];
        if (counting.Count == 0)
        {
            return new AbilityPress(ThingRefusal.None, kind, ability);
        }

        // The lowest counting step the ability answers is answered; the press names that kind, else the lowest's.
        var answered = Gametest.Logic.Work.Silo.InReach(member.State.XCm, member.State.ZCm)
            ? counting.FirstOrDefault(s => s.Watch.Answer(ability))
            : null;
        var named = (answered ?? counting[0]).Watch.Kind;
        return new AbilityPress(ThingRefusal.None, kind, ability, named, answered is not null);
    }

    /// <summary>The moves that end in <paramref name="turn"/>, as <see cref="FinishMoves(uint, out IReadOnlyList{ValueTuple{int, GearMove}})"/>.</summary>
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> FinishMoves(uint turn) => FinishMoves(turn, out _);

    /// <summary>
    /// Ends each member's move whose turn has come (<see cref="Gear.Finish"/>): the thing is in its new place. Returns
    /// each such member's <see cref="BackpackNow"/>, and in <paramref name="ended"/> each ended move.
    /// </summary>
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> FinishMoves(uint turn, out IReadOnlyList<(int PlayerId, GearMove Move)> ended)
    {
        List<(int PlayerId, BackpackNow Message)> sent = [];
        List<(int PlayerId, GearMove Move)> moves = [];
        foreach (var (playerId, member) in members)
        {
            if (member.Gear.Finish(turn) is { } move)
            {
                moves.Add((playerId, move));
                sent.Add((playerId, BackpackOf(playerId)!));
            }
        }

        ended = moves;
        return sent;
    }

    /// <summary>
    /// A member asks to pick up the crate <paramref name="thingId"/>, or with 0 the nearest free crate, lying within
    /// <see cref="PickUpReachCm"/> of its feet. Returns the booking to send, and the crate is pending until
    /// <see cref="Settle"/>; or the refusal: out of reach, not free (pending, or carried by a member, or the ledger has yet to
    /// say what one who joined holds), too many
    /// already (<see cref="Gametest.Logic.Outposts.Locker.MostAlong"/>), too heavy or no
    /// slot for it beside what it carries and has on its way. A player that is not a member is ignored (no booking, no refusal).
    /// </summary>
    public ThingAction TryPickUp(int playerId, int thingId, uint turn)
    {
        Stays(playerId);
        if (!members.TryGetValue(playerId, out var member) || LiesDown(playerId, out _))
        {
            return ThingAction.Ignored;
        }

        var inReach = groundThings
            .Where(t => DistanceCm(member.State, t.XCm, t.ZCm) <= PickUpReachCm)
            .OrderBy(t => DistanceCm(member.State, t.XCm, t.ZCm)).ThenBy(t => t.Id)
            .ToList();
        int index;
        if (thingId > 0)
        {
            if (pending.ContainsKey(thingId) || members.Values.Any(m => m.Carried.Contains(thingId)))
            {
                return ThingAction.Refused(ThingRefusal.NotFree);
            }

            index = inReach.FindIndex(t => t.Id == thingId);
        }
        else
        {
            if (inReach.Count == 0)
            {
                return ThingAction.Refused(ThingRefusal.OutOfReach);
            }

            index = inReach.FindIndex(t => !pending.ContainsKey(t.Id));
            if (index < 0)
            {
                return ThingAction.Refused(ThingRefusal.NotFree);
            }
        }

        if (index < 0)
        {
            // A known crate that is neither on this ground nor carried here is held on another cell: not free.
            var elsewhere = recipes.ContainsKey(thingId) && !groundThings.Any(t => t.Id == thingId);
            return ThingAction.Refused(elsewhere ? ThingRefusal.NotFree : ThingRefusal.OutOfReach);
        }

        if (member.IsUnheard)
        {
            return ThingAction.Refused(ThingRefusal.NotFree);
        }

        var thing = inReach[index];
        if ((TooManyAlong(playerId, thing.Id) ?? FitFor(playerId, thing.Recipe)) is { } full)
        {
            return ThingAction.Refused(full);
        }

        var booking = ThingBookings.PickUp(thing.Id, playerId, turn);
        pending[thing.Id] = new PendingThing(booking.Key, ThingMove.PickUp, playerId, playerId, 0, 0);
        return new ThingAction(booking, ThingRefusal.None);
    }

    /// <summary>
    /// A member asks to put down the crate <paramref name="thingId"/> it carries, or with 0 its first free one, at its
    /// feet. Returns the booking, or the refusal: not free (pending) or not yours (not carried by it).
    /// </summary>
    public ThingAction TryPutDown(int playerId, int thingId, uint turn)
    {
        Stays(playerId);
        if (!members.TryGetValue(playerId, out var member) || LiesDown(playerId, out _))
        {
            return ThingAction.Ignored;
        }

        if (CarriedOne(member, thingId) is { } refusal)
        {
            return ThingAction.Refused(refusal);
        }

        var id = thingId > 0 ? thingId : member.Carried.First(c => !pending.ContainsKey(c));
        var booking = ThingBookings.PutDown(id, playerId, turn, member.State.XCm, member.State.ZCm);
        pending[id] = new PendingThing(booking.Key, ThingMove.PutDown, playerId, playerId, member.State.XCm, member.State.ZCm);
        return new ThingAction(booking, ThingRefusal.None);
    }

    /// <summary>
    /// A member asks to hand the crate <paramref name="thingId"/> it carries, or with 0 its first free one, to
    /// <paramref name="toPlayer"/>, another member of this cell within <see cref="GiveReachCm"/>. Returns the booking, or
    /// the refusal: not free, not yours, no one to give to (not a member here, itself, the one who keeps <see cref="Watch"/>, or
    /// out of reach), not free while the ledger has yet to say what a receiver who joined holds, or too heavy or no slot for it at
    /// the receiver.
    /// </summary>
    public ThingAction TryGive(int playerId, int thingId, int toPlayer, uint turn)
    {
        Stays(playerId);
        if (!members.TryGetValue(playerId, out var member) || LiesDown(playerId, out _))
        {
            return ThingAction.Ignored;
        }

        if (CarriedOne(member, thingId) is { } refusal)
        {
            return ThingAction.Refused(refusal);
        }

        if (toPlayer == playerId || IsWatch(toPlayer) || !members.TryGetValue(toPlayer, out var receiver) || LiesDown(toPlayer, out _) || DistanceCm(member.State, receiver.State) > GiveReachCm)
        {
            return ThingAction.Refused(ThingRefusal.NoOneToGive);
        }

        if (receiver.IsUnheard)
        {
            return ThingAction.Refused(ThingRefusal.NotFree);
        }

        var id = thingId > 0 ? thingId : member.Carried.First(c => !pending.ContainsKey(c));
        if ((TooManyAlong(toPlayer, id) ?? (recipes.TryGetValue(id, out var recipe) ? FitFor(toPlayer, recipe) : null)) is { } full)
        {
            return ThingAction.Refused(full);
        }

        var booking = ThingBookings.Give(id, playerId, toPlayer, turn);
        pending[id] = new PendingThing(booking.Key, ThingMove.Give, playerId, toPlayer, 0, 0);
        return new ThingAction(booking, ThingRefusal.None);
    }

    /// <summary>
    /// The ledger's answer to the booking with <paramref name="key"/>, in <paramref name="turn"/>. Booked applies it:
    /// ground to backpack, backpack to ground at the place, backpack to backpack, or out of the world; a member no longer here is left
    /// out. Any other answer changes nothing: Lacking on a put-down or a hand-over is not yours, the rest not free. The
    /// thing is no longer pending either way. A Duplicate for a key that was <paramref name="resent"/> is its own
    /// earlier send, booked with its reply lost, and is applied as Booked. Returns a <see cref="BackpackNow"/> for each
    /// member concerned; a key that is not pending, such as a crate's placing, gives none.
    /// </summary>
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> Settle(string key, BookOutcome outcome, uint turn, bool resent = false)
    {
        if (outcome == BookOutcome.Duplicate && resent)
        {
            outcome = BookOutcome.Booked;
        }

        var (thing, move) = pending.FirstOrDefault(p => p.Value.Key == key);
        if (move is null)
        {
            return [];
        }

        pending.Remove(thing);
        List<(int PlayerId, BackpackNow Message)> sent = [];
        if (outcome != BookOutcome.Booked)
        {
            var refusal = outcome == BookOutcome.Lacking && move.Move is not (ThingMove.PickUp or ThingMove.FromBox) ? ThingRefusal.NotYours : ThingRefusal.NotFree;
            if (BackpackOf(move.Actor, refusal) is { } refused)
            {
                sent.Add((move.Actor, refused));
            }

            return sent;
        }

        changedAt[thing] = turn;
        SettleLocker(thing, move);
        SettleBank(thing, move);
        SettleBeside(thing, move);
        SettleAway(thing, move);
        if (move.Gives && members.TryGetValue(move.Actor, out var giver))
        {
            giver.Carried.Remove(thing);
            if (thing >= 1)
            {
                giver.Gear.Forget(thing);
            }
        }

        if (move.Gains && members.TryGetValue(move.Receiver, out var taker) && !taker.Carried.Contains(thing))
        {
            taker.Carried.Add(thing);
        }

        var ground = groundThings.Where(t => t.Id != thing).ToList();
        if (move.Move == ThingMove.PutDown && recipes.TryGetValue(thing, out var recipe))
        {
            ground.Add((thing, move.XCm, move.ZCm, recipe));
        }

        groundChanged |= ground.Count != groundThings.Count || move.Move == ThingMove.PutDown;
        groundThings = ground;
        foreach (var playerId in new[] { move.Actor, move.Receiver }.Distinct())
        {
            if (BackpackOf(playerId) is { } now)
            {
                sent.Add((playerId, now));
            }
        }

        return sent;
    }

    /// <summary>
    /// Takes the ledger's answer to the things request sent in <paramref name="askedTurn"/>: the crates it gives to the
    /// ground lie here at their places, and each member carries the crates it gives to <c>player:&lt;id&gt;</c>; a crate
    /// a player who is not a member here holds is neither on this ground nor carried here. A thing this cell changed in
    /// or after that turn, or has pending, keeps this cell's state, as does a thing the ledger does not list (not yet
    /// placed); one without a known recipe is skipped. Returns a <see cref="BackpackNow"/> for each member whose
    /// carried crates or charges changed, for each member taken up since the last answer, changed or not (Ruling 11), and for
    /// each that has on it again what it wore (<see cref="WearAgain(int, HandOver?)"/>).
    /// </summary>
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> TakeThings(ThingsReply reply, uint askedTurn)
    {
        ArgumentNullException.ThrowIfNull(reply);
        TakeHoldings(reply.Holdings, askedTurn);
        HearOfThoseWhoJoined(askedTurn);
        TakeBackpacks(reply, askedTurn);
        bool Kept(int id) => pending.ContainsKey(id) || (changedAt.TryGetValue(id, out var at) && at >= askedTurn);

        var ledger = new SortedDictionary<int, ThingOwner>();
        foreach (var owner in reply.Things)
        {
            if (owner is not null && CrateIdOf(owner.Asset) is { } id && Knows(id) && !Kept(id))
            {
                ledger[id] = owner;
            }
        }

        TakeLockers(ledger);
        TakeVault(ledger);
        TakeSilo(ledger);

        // The charges as each member was last shown them, so a member whose charges change is told.
        var chargesBefore = members.ToDictionary(m => m.Key, m => BackpackOf(m.Key)!.ChargesWh!);

        // A cell's charge is the ledger's only while this cell has nothing drawn and nothing in flight (Ruling 6).
        foreach (var (id, owner) in ledger)
        {
            if (owner.ChargeWh is { } chargeWh && CellThings.IsCell(KindOf(id)) && !cellCharges.IsBusy(id))
            {
                cellCharges.Set(id, (int)Math.Clamp(chargeWh, 0, int.MaxValue));
            }
        }

        var ground = groundThings.Where(t => !ledger.ContainsKey(t.Id)).ToList();
        ground.AddRange(ledger.Where(l => l.Value.Owner == LedgerAccount.Ground).Select(l => (l.Key, l.Value.XCm, l.Value.ZCm, recipes[l.Key])));
        IReadOnlyList<(int Id, int XCm, int ZCm, CrateRecipe Recipe)> taken = [.. ground.OrderBy(t => t.Id)];
        groundChanged |= !thingsTaken || !taken.SequenceEqual(groundThings);
        thingsTaken = true;
        groundThings = taken;

        List<(int PlayerId, BackpackNow Message)> sent = [];
        foreach (var (playerId, member) in members)
        {
            var account = LedgerAccount.Player(playerId);
            List<int> now = [.. member.Carried.Where(id => !ledger.TryGetValue(id, out var owner) || owner.Owner == account)];
            if (!(Distress && askedTurn < member.LedgerFrom))
            {
                // One that fell and was handed over here has nothing of what an older answer says.
                now.AddRange(ledger.Where(l => l.Value.Owner == account && !now.Contains(l.Key)).Select(l => l.Key));
            }

            var carriedChanged = !now.SequenceEqual(member.Carried);
            if (carriedChanged)
            {
                foreach (var gone in member.Carried.Where(id => id >= 1 && !now.Contains(id)))
                {
                    member.Gear.Forget(gone);
                }

                member.Carried.Clear();
                member.Carried.AddRange(now);
            }

            var worn = WearAgain(member, askedTurn);
            var backpack = BackpackOf(playerId)!;
            var toldNow = toldWithNextAnswer.Remove(playerId);
            if (toldNow || carriedChanged || worn || !backpack.ChargesWh!.SequenceEqual(chargesBefore[playerId]))
            {
                sent.Add((playerId, backpack));
            }
        }

        return sent;
    }

    // The refusal for an action on a crate the member carries: not free when pending, not yours when not carried;
    // with 0 its first crate that is not pending. Null when it may go on.
    private ThingRefusal? CarriedOne(Member member, int thingId)
    {
        if (thingId <= 0)
        {
            return member.Carried.Count == 0 ? ThingRefusal.NotYours
                : member.Carried.All(pending.ContainsKey) ? ThingRefusal.NotFree
                : null;
        }

        return pending.ContainsKey(thingId) ? ThingRefusal.NotFree
            : !member.Carried.Contains(thingId) ? ThingRefusal.NotYours
            : null;
    }

    // What a backpack holds: the carried things in no place, the one moving into it (Ruling 6) and the one a swap takes out
    // of a hand (with the incoming one, still in no place).
    private static IEnumerable<int> InBackpack(Member member) => member.Carried.Where(id =>
        PlaceIn(member.Gear, id) == GearPlace.None
        || (member.Gear.Moving is { To: GearPlace.None } into && into.Thing == id)
        || (member.Gear.Moving is { IsSwap: true } swap && swap.Out == id));

    // The things a player's backpack holds (InBackpack) and has on its way to it, off the ground, from another's hand or
    // out of a backpack that lies there, but not the thing that is to go in (except).
    private Packed[] PackedOf(int playerId, int except = 0)
    {
        var incoming = pending.Where(p => p.Value.Gains && p.Value.Receiver == playerId).Select(p => p.Key);
        var inBackpack = members.TryGetValue(playerId, out var member) ? InBackpack(member) : [];
        return [.. inBackpack.Concat(incoming).Concat(OutOfABackpack(playerId).Things).Distinct().Where(id => id != except && recipes.ContainsKey(id)).Select(id => Packed.Of(recipes[id]))];
    }

    // The ore a player's backpack holds, and has on its way to it.
    private int OrePackedOf(int playerId) => OreOf(playerId) + OutOfABackpack(playerId).Ore;

    // Too heavy or no slot when the crate is added to what the player's backpack holds and has on its way to it (PackedOf);
    // null when it fits.
    private ThingRefusal? FitFor(int playerId, CrateRecipe recipe, int except = 0) =>
        Backpack.Fits(PackedOf(playerId, except), Packed.Of(recipe), OrePackedOf(playerId)) switch
        {
            BackpackFit.TooHeavy => ThingRefusal.TooHeavy,
            BackpackFit.NoSlot => ThingRefusal.NoSlot,
            _ => null,
        };

    // How much more ore fits beside what the player's backpack holds and has on its way to it.
    private int RoomForOreOf(int playerId) => Backpack.RoomForOre(PackedOf(playerId), OrePackedOf(playerId));

    private static int? CrateIdOf(string asset) =>
        LedgerAssets.IsThing(asset) && int.TryParse(asset.AsSpan(asset.IndexOf('-', StringComparison.Ordinal) + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    /// <summary>
    /// The crates to send after <see cref="Tick"/> of <paramref name="turn"/>: on every <see cref="ThingsEveryTurns"/>th
    /// turn, and on the first turn after this cell's ground changed, each member is sent the crates within
    /// <see cref="Sending.Outbox.RangeCm"/> of it, the nearest <see cref="MaxThingsSent"/>, also when there are none, so
    /// the client clears what is gone. Other turns send nothing. A cell that knows of crates sends nothing until it has
    /// taken its first things answer (<see cref="TakeThings"/>); a cell without crates sends as it always did.
    /// </summary>
    /// <param name="turn">The turn just ticked.</param>
    /// <returns>Each member's message.</returns>
    public IReadOnlyList<(int PlayerId, ThingsNear Message)> ThingsToSend(uint turn)
    {
        if ((recipes.Count > 0 && !thingsTaken) || (turn % ThingsEveryTurns != 0 && !groundChanged))
        {
            return [];
        }

        groundChanged = false;
        return [.. members.Select(m => (m.Key, new ThingsNear(
                turn,
                [.. LyingAbout
                    .Select(t => (Thing: t, Distance: DistanceCm(m.Value.State, t.XCm, t.ZCm)))
                    .Where(t => t.Distance <= Sending.Outbox.RangeCm)
                    .OrderBy(t => t.Distance).ThenBy(t => t.Thing.Id)
                    .Take(MaxThingsSent)
                    .Select(t => new ThingSeen(t.Thing.Id, t.Thing.XCm, t.Thing.ZCm, CrateRecipeWire.Of(t.Thing.Recipe)))])))];
    }

    /// <summary>
    /// Forgets the waits (<see cref="WaitsForThings"/>) of every member that is not among <paramref name="leavers"/> this
    /// turn, so a member that turned back and leaves again later starts a fresh wait.
    /// </summary>
    public void KeepWaitsOf(IEnumerable<int> leavers)
    {
        ArgumentNullException.ThrowIfNull(leavers);
        var leaving = leavers.ToHashSet();
        foreach (var playerId in waitingForThings.Keys.Where(id => !leaving.Contains(id)).ToList())
        {
            waitingForThings.Remove(playerId);
        }
    }

    /// <summary>Gets the footsteps this cell's members have laid; they live in this server's memory only.</summary>
    public TraceField Traces { get; } = new();

    /// <summary>Whether a member at a pace on a ground lays a trace: a runner does, on any ground but water.</summary>
    /// <param name="pace">The member's pace.</param>
    /// <param name="kind">The ground under it.</param>
    /// <returns>True when it lays one.</returns>
    public static bool LaysATrace(Pace pace, GroundKind kind) => pace == Pace.Run && kind != GroundKind.Water;

    /// <summary>
    /// The traces to send after <see cref="Tick"/> of <paramref name="turn"/>: on every <see cref="TracesEveryTurns"/>th
    /// turn each member is sent the traces within <see cref="TraceField.ReadRangeCm"/> of it, at most
    /// <see cref="TraceField.MaxSent"/>, also when there are none, so the client clears marks that faded. Other turns
    /// send nothing.
    /// </summary>
    /// <param name="turn">The turn just ticked.</param>
    /// <returns>Each member's message.</returns>
    public IReadOnlyList<(int PlayerId, TracesNear Message)> TracesToSend(uint turn) =>
        turn % TracesEveryTurns != 0
            ? []
            : [.. members.Select(m => (m.Key, new TracesNear(
                turn,
                [.. Traces.Near(m.Value.State.XCm, m.Value.State.ZCm, TraceField.ReadRangeCm, TraceField.MaxSent)
                    .Select(t => new TraceMark(t.Trace.XCm, t.Trace.ZCm, t.Trace.HeadingCentiDegrees, (byte)t.FreshPercent))])))];

    /// <summary>
    /// The coarse markers to send after <see cref="Tick"/> of <paramref name="turn"/>: on every
    /// <see cref="CoarseMarker.EveryTurns"/>th turn each member is sent a marker for each work site beyond
    /// <see cref="Outbox.RangeCm"/> whose strengths its senses reach (<see cref="Perceiving.Perceives(ChannelStrengths, int, bool, ChannelPercents)"/>,
    /// through the sightline and the conditions), also when there are none, so the client clears a marker that went
    /// quiet. Without <see cref="WorkSites"/> every message is empty; on other turns nothing is sent.
    /// </summary>
    /// <param name="turn">The turn just ticked.</param>
    /// <returns>Each member's message.</returns>
    public IReadOnlyList<(int PlayerId, CoarseMarks Message)> CoarseToSend(uint turn)
    {
        if (turn % CoarseMarker.EveryTurns != 0)
        {
            return [];
        }

        var conditions = CurrentConditions();
        return [.. members.Select(m => (m.Key, new CoarseMarks(turn, [.. CoarseMarksOf(m.Value.State, conditions)])))];
    }

    private IEnumerable<CoarseMark> CoarseMarksOf(State at, ChannelPercents conditions)
    {
        if (!WorkSites)
        {
            yield break;
        }

        foreach (var site in WorkSite.InWorld)
        {
            var distanceCm = DistanceCm(at, site.XCm, site.ZCm);
            if (distanceCm <= Outbox.RangeCm)
            {
                continue;
            }

            var clear = (ground is null || Sightline.Clear(ground, at.XCm, at.ZCm, site.XCm, site.ZCm)) && !Behind(at, site.XCm, site.ZCm);
            var noticed = Perceiving.Perceives(site.Strengths, distanceCm, clear, conditions);
            if (noticed != Channels.None)
            {
                yield return new CoarseMark(
                    (short)CoarseMarker.BearingCentiDegrees(site.XCm - at.XCm, site.ZCm - at.ZCm),
                    (ushort)CoarseMarker.RoughDistanceMetres(distanceCm),
                    (byte)noticed);
            }
        }
    }

    /// <summary>
    /// Sets the time of day by the world's <paramref name="clock"/> at <paramref name="nowUnixMs"/>. The cell server
    /// calls it before each tick and join.
    /// </summary>
    public void SetDay(WorldClock clock, long nowUnixMs)
    {
        DayMs = clock.At(nowUnixMs);
        DayFixed = clock.Fixed || clock.Waits;
        Weather = clock.WeatherAt(nowUnixMs);
        dayIsSet = true;
    }

    /// <summary>Each own player and its latest state, by id, with the one who keeps <see cref="Watch"/>; without him they are <see cref="Steered"/>.</summary>
    public IReadOnlyList<(int PlayerId, State State)> Members => [.. members.Select(m => (m.Key, m.Value.State))];

    /// <summary>
    /// Each own player as a read copy for a neighbour: its latest state (in a <see cref="Fight"/> facing as <see cref="RunsAhead"/> has it), its place number, its helmet, the lock it
    /// holds, if any, as it stands after the last tick: the target's id and the quality in tenths, its condition, the
    /// server turn of its last shot, and a shot it fired since the last tick at a player on another cell, if any.
    /// </summary>
    public IReadOnlyList<Other> Copies => [.. members.Select(m => Copy(m.Key, m.Value))];

    /// <summary>
    /// The <see cref="Copies"/> for the neighbour <paramref name="server"/>: a shot since the last tick stays on a copy
    /// only when its target's shadow came from that server, so no other server can take it. A target that has moved
    /// on meanwhile is not hit at all, and never twice.
    /// </summary>
    public IReadOnlyList<Other> CopiesFor(int server) =>
        [.. members.Select(m => m.Value.Outgoing?.Server == server ? Copy(m.Key, m.Value) : Copy(m.Key, m.Value) with { ShotTarget = 0, ShotDamage = 0 })];

    /// <summary>
    /// Adds a new player at the place the world module gave it, with the place's number in the preset, counted from 1
    /// (0 when it is not known), and its helmet, which the welcome tells it. One who has been here before comes back with the
    /// <paramref name="condition"/> it left in, and when it left lying down, with the turn it called for help in
    /// (<paramref name="calledAt"/>, 0 for none); without a condition it is fresh. When it is <paramref name="unheard"/>, the ledger
    /// is asked what it holds and has not said it yet: until then nothing more goes into its backpack (Cell.Unheard.cs). With
    /// <see cref="LogOut"/> one that <paramref name="returns"/> after its body went is just back (<see cref="IsJustBack(int)"/>) for
    /// <see cref="Gametest.Logic.Outposts.LogOut.BackSeconds"/>, and stands in the outpost if nobody can stand at the place any more.
    /// That time counts from <paramref name="turn"/>, the turn it comes in, which the cell's own is not before its first
    /// <see cref="Tick"/>; 0 for the cell's own. In a <see cref="Fight"/> it is cold, and <paramref name="bodyTenths"/> is what its body
    /// had left when it left (<see cref="LastSeen.BodyTenths"/>); null when only the condition is known.
    /// </summary>
    public Welcome Join(int playerId, State place, string serverCommit, byte placeNumber = 0, HelmetKind helmet = HelmetKind.Simple, Condition? condition = null, uint calledAt = 0, bool unheard = false, bool returns = false, uint turn = 0, int? bodyTenths = null)
    {
        var isBack = LogOut && returns;
        place = isBack ? PlaceOfReturn(playerId, place) : place;
        Add(playerId, new Member(place, null, placeNumber, helmet, condition ?? Condition.Fresh, 0, new TurnCredit(Turn)) { OrderToTell = Outpost, CalledAt = calledAt == 0 ? null : calledAt, IsUnheard = unheard, ReadyAt = isBack ? Math.Max(Turn, turn) + BackTurns : 0 }, Cold(condition ?? Condition.Fresh, bodyTenths));
        return WelcomeOf(playerId, serverCommit)!;
    }

    /// <summary>
    /// Expects a player whose cells came to this server from a fallen one: its next state makes it a member
    /// (see <see cref="Update"/>). Expecting a member, or a player already expected, changes nothing.
    /// </summary>
    public void Expect(int playerId)
    {
        if (!members.ContainsKey(playerId))
        {
            expected.Add(playerId);
        }
    }

    /// <summary>
    /// Takes a player's state; older turns are ignored. An unknown player that is expected is taken up: it becomes
    /// a member with this state and turn, and no one is welcomed; it keeps the place number, the helmet, the condition
    /// and the last shot its bridge had, if any, else its save's (<see cref="TakeSave"/>), and else 0, simple, fresh
    /// and none. While the cell waits for a save (<see cref="AwaitSave"/>) and none is kept for it, its states are
    /// ignored.
    /// Other unknown players, and a downed member's states, are ignored: a downed player stays where it fell. So are those of
    /// one whose window is gone (<see cref="WindowLeft"/>).
    /// </summary>
    public UpdateResult Update(int playerId, PlayerState message) => Update(playerId, message, out _);

    /// <summary>
    /// As <see cref="Update(int, PlayerState)"/>, and when the cell has a ground and a member's step is refused,
    /// <paramref name="refusal"/> says why, whether the player is to be put back now (at most once every
    /// <see cref="PutBackEveryTurns"/> turns), and whether to log it. A refused state is never applied. One whom a shot has slowed is
    /// held to a walk from <see cref="WalksFromTurns"/> turns after it, and put back at most once in three seconds for a step that was
    /// none. A member's
    /// first state is a step from the place it joined at, or the state it was handed over with, over as many client
    /// turns as a step may take, so it is never refused for lack of an earlier state. A state again at the last turn,
    /// at the last place, is a duplicate and is ignored; at another place it is stale and refused. Of one who has stood up
    /// at its start in a trial (<see cref="Trial"/>) every state is refused until one is at the start, or a step from it, and with no
    /// put-back until it is told that it is up (<see cref="RisenToTell"/>); on a server
    /// that took it over meanwhile the first a step from it is ignored, for it may be where the player lay.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="message">The state it sent.</param>
    /// <param name="refusal">The refusal, or null.</param>
    /// <returns>What was made of the state.</returns>
    public UpdateResult Update(int playerId, PlayerState message, out StepRefusal? refusal)
    {
        ArgumentNullException.ThrowIfNull(message);
        refusal = null;
        if (!members.TryGetValue(playerId, out var member))
        {
            return expected.Contains(playerId) && !expectedAway.ContainsKey(playerId) ? TakeUp(playerId, message, out refusal) : UpdateResult.Ignored;
        }

        if (!member.Away)
        {
            member.HeardTurn = Math.Max(member.HeardTurn ?? 0, message.Turn);
        }

        if (member.Away || (member.LastTurn is { } last && message.Turn < last) || member.Condition.Body == BodyState.Downed)
        {
            member.SaysItLiesAt = member.Condition.Body == BodyState.Downed ? message.State : null;
            return UpdateResult.Ignored;
        }

        // One who has just stood up at its start is there from its first state near it: a first step from a place, as after a join.
        var wait = ground is null ? null : member.Wait;
        var heard = wait is null ? UpdateResult.Updated : Heard(member.State, wait, message.State);
        if (heard == UpdateResult.Ignored)
        {
            return heard;
        }

        var onlyWalks = IsHeldToAWalk(playerId, member);
        var putBack = Lately(member.PutBackToWalk);
        if (message.Turn <= putBack?.HeardTurn)
        {
            return UpdateResult.Ignored;
        }

        var verdict = JudgeAtItsPace(member.State, member.LastTurn, wait is not null, heard == UpdateResult.Refused, message, member.Credit, CarriedG(playerId), onlyWalks, ref putBack, out var credited);
        if (verdict is { } refusedStep)
        {
            (refusal, member.PutBackToWalk) = refusedStep == StepVerdict.TooFast && (onlyWalks || putBack is not null)
                ? RefuseAsNoWalk(member.Refusals, playerId, member.State, member.LastTurn, putBack, message.Turn)
                : (member.Refusals.Refuse(refusedStep, Turn, playerId, BackTo(member.State, member.LastTurn, wait, message.Turn)), member.PutBackToWalk);
            return UpdateResult.Refused;
        }

        member.PutBackToWalk = putBack is { } answered ? answered with { HeardTurn = message.Turn } : null;

        if (member.Wait is not null)
        {
            member.Wait = null;
            heardFromStart.Add(playerId);
        }

        var hasWorked = HoldsTheWork(member);
        member.Take(message.State, message.Turn, credited);
        member.Hear(message.Lamp, message.Working, message.Way, message.Strolls, Turn);
        if (HoldsTheWork(member))
        {
            HasPutItsHandsTo(playerId, member, anew: !hasWorked);
        }

        member.HearPress(message.Press);
        StaysIfItMoves(member);
        return UpdateResult.Updated;
    }

    // The take-up of an expected player from its first state. While the cell waits for a save and none is kept for the
    // player, the state is ignored. A bridge from the fallen server's shadows is newer than any save, so the state is a
    // step from it, and a save kept for the player adds what it carries (Ruling 10). Else a save kept for it is judged
    // from (TakeUpFromSave). Else there is nothing to judge it against, and it is taken as it is, if it stands on ground
    // a body can stand on; else it is refused, with no state to put the player back to, and the next one is waited for.
    private UpdateResult TakeUp(int playerId, PlayerState message, out StepRefusal? refusal)
    {
        refusal = null;
        var save = KeptSaveOf(playerId);
        if (save is null && awaitSaveUntil is { } until && Turn <= until)
        {
            return UpdateResult.Ignored;
        }

        var hasBridge = bridges.TryGetValue(playerId, out var bridge);
        if (!hasBridge && save is not null)
        {
            return TakeUpFromSave(playerId, message, save, out refusal);
        }

        if (hasBridge && bridge.LastTurn is { } bridgeTurn && message.Turn < bridgeTurn)
        {
            return UpdateResult.Ignored;
        }

        // One who has stood up, and whose client may not know it yet, is taken up where it stands, and waited for there.
        var wait = hasBridge
            ? WaitFor(bridge.State, bridge.Place, bridge.Condition.Body, FallOf(playerId, save?.Player.DownedAt ?? 0), bridge.LastTurn ?? save?.Player.LastTurn, message.Turn)
            : null;
        var waits = wait is not null && Heard(bridge.State, wait, message.State) != UpdateResult.Updated;
        var verdict = waits ? null
            : hasBridge ? Judge(bridge.State, bridge.LastTurn, message, bridge.Credit, 0, out _, wentRound: true)
            : Stands(message.State);
        if (verdict is { } refused)
        {
            refusal = hasBridge
                ? Refusals(playerId).Refuse(refused, Turn, playerId, new PutBack(bridge.LastTurn ?? 0, bridge.State))
                : Refusals(playerId).Refuse(refused, Turn, playerId, null);
            return UpdateResult.Refused;
        }

        var takenUp = hasBridge
            ? new Member(waits ? bridge.State : message.State, message.Turn, bridge.Place, bridge.Helmet, bridge.Condition, bridge.ShotTurn, bridge.Credit) { Wait = waits ? wait : null }
            : new Member(message.State, message.Turn, 0, HelmetKind.Simple, Condition.Fresh, 0, new TurnCredit(Turn));
        takenUp.Hear(message.Lamp, message.Working, message.Way, message.Strolls, Turn);
        takenUp.SetPress(message.Press, spent: true);
        AddTakenUp(playerId, takenUp, save, isShown: hasBridge);
        SaysIfHeard(playerId, wait, waits);
        return UpdateResult.TakenUp;
    }

    // Where a refused state is put back to. One who is waited for at its start is not put back before it is told that it stands there
    // (RisenToTell), and after that by the turn of the state it sent: its last good one is from before its fall.
    private static PutBack? BackTo(State state, uint? lastTurn, Wait? wait, uint turn) =>
        wait is null ? new PutBack(lastTurn ?? 0, state) : wait.IsTold ? new PutBack(turn, state) : null;

    // Taken up from its start by the very state that shows it there: the save before that does not know it (HeardFromTheirStart).
    private void SaysIfHeard(int playerId, Wait? wait, bool waits)
    {
        if (wait is not null && !waits)
        {
            heardFromStart.Add(playerId);
        }
    }

    // The take-up from a save. A state no newer than the saved last turn is ignored. A downed player is taken up where
    // it fell, at the saved state and last turn; in a trial at this turn, so that no put-back it is told as it stands up is older
    // than one its client took since the save. So is one who has stood up there and is waited for (Heard). Else the state is a
    // step from the saved state, with the load of the saved carried things, credited with the client turns since the saved last
    // turn, no more than the server's clock gave since the save (with the slack of ClockSlackClientTurns), and at most
    // StepCheck.LongestTakeUpClientTurns (Ruling 8). A refused one puts the player back to the saved state.
    private UpdateResult TakeUpFromSave(int playerId, PlayerState message, SavedPlayer save, out StepRefusal? refusal)
    {
        refusal = null;
        var saved = save.Player;
        if (saved.LastTurn is { } savedTurn && message.Turn <= savedTurn)
        {
            return UpdateResult.Ignored;
        }

        var downed = (BodyState)saved.Body == BodyState.Downed;
        var wait = WaitFor(saved.State, saved.Place, (BodyState)saved.Body, FallOf(playerId, saved.DownedAt), saved.LastTurn, message.Turn);
        var waits = wait is not null && Heard(saved.State, wait, message.State) != UpdateResult.Updated;
        var carried = Known(saved.Carried);
        if (!downed && !waits && ground is not null)
        {
            var elapsed = saved.LastTurn is { } t ? message.Turn - t : StepCheck.MaxStepClientTurns;
            var sinceSave = Turn > save.Turn ? (ulong)(Turn - save.Turn) : 0;
            var byClock = (sinceSave * Protocol.Protocol.ClientTurnsPerSecond / ServerTurnsPerSecond) + ClockSlackClientTurns;
            var credited = (uint)Math.Min(Math.Min(elapsed, byClock), StepCheck.LongestTakeUpClientTurns);
            var carriedG = Backpack.WeightG([.. carried.Select(id => CrateMeasures.Of(recipes[id]))]) + Gametest.Logic.Outposts.Ore.WeightG(saved.Ore);
            var verdict = StepCheck.Check(
                ground,
                saved.State.XCm,
                saved.State.ZCm,
                message.State.XCm,
                message.State.ZCm,
                credited,
                Protocol.Protocol.ClientTurnsPerSecond,
                CarriedLoad.SpeedCmPerSecond(FootSpeeds.RunCmPerSecond, carriedG),
                [],
                StepCheck.LongestTakeUpClientTurns);
            verdict = verdict == StepVerdict.Taken && EndsInSolid(saved.State, message.State) ? StepVerdict.Blocked : verdict;
            if (verdict != StepVerdict.Taken)
            {
                refusal = Refusals(playerId).Refuse(verdict, Turn, playerId, new PutBack(saved.LastTurn ?? 0, saved.State));
                return UpdateResult.Refused;
            }
        }

        var takenUp = new Member(
            downed || waits ? saved.State : message.State,
            downed && Trial is null ? saved.LastTurn : message.Turn,
            saved.Place,
            (HelmetKind)saved.Helmet,
            ConditionOf(save),
            saved.ShotTurn,
            new TurnCredit(Turn))
        {
            Wait = waits ? wait : null,
            SaysItLiesAt = downed ? message.State : null,
        };
        takenUp.Hear(!downed && message.Lamp, !downed && message.Working, message.Way, message.Strolls, Turn);
        takenUp.SetPress(message.Press, spent: true);
        var age = Turn > save.Turn ? Turn - save.Turn : 0;
        AddTakenUp(playerId, takenUp, save, isShown: false);
        SaysIfHeard(playerId, wait, waits);
        savedAges[playerId] = age;
        return UpdateResult.TakenUp;
    }

    // The distinct ids among these whose recipe this cell knows.
    private List<int> Known(IEnumerable<int> ids) => [.. ids.Distinct().Where(Knows)];

    // Makes a taken-up player a member carrying the saved copy of its things, in their saved places with no move under
    // way (Ruling 8), taken off this ground but not marked as changed here, so the ledger's next things answer corrects them; it is told its backpack with that answer, or at
    // once in a cell that knows no thing (Ruling 11). When it isShown, its condition is what a bridge had, and newer than the save.
    private void AddTakenUp(int playerId, Member member, SavedPlayer? save, bool isShown)
    {
        var saved = save?.Player;
        if (saved is not null)
        {
            member.Carried.AddRange(Known(saved.Carried));
            SetPlaces(member, saved);
            member.Ore = saved.Ore;
            member.CellsWh = saved.CellsWh;
            member.SetFall(saved);
        }

        member.DownedAt = FallOf(playerId, member.DownedAt ?? 0) is > 0 and var fell ? fell : null;
        TakeUpLeaving(playerId, member, saved);
        TakeUpLiftedOre(playerId, member);
        var he = FighterIn(save, member, isShown);
        Add(playerId, member, he);
        if (he is not null)
        {
            locksBeginAnew.Add(playerId);
            GoesOnFrom(playerId, member, saved?.Fight, letsAimGo: true);
        }

        var before = groundThings.Count;
        groundThings = [.. groundThings.Where(t => !member.Carried.Contains(t.Id))];
        groundChanged |= groundThings.Count != before;
        if (recipes.Count == 0)
        {
            takeUpBackpacks.Add((playerId, BackpackOf(playerId)!));
        }
        else
        {
            toldWithNextAnswer[playerId] = Turn;
        }
    }

    // The verdict on a state as a step from the last good one, or null when it is taken. A state at the last turn and the
    // last place is a duplicate, or a turn of heading only, and is taken. Without a ground every state is taken. A step
    // from a last good state with a turn is credited with no more client turns than the credit holds, and a taken one
    // spends them; the first step from a place, with no turn, is credited the most a step may take and spends none. The
    // top speed is the run, or the pace that a member is held to (IsHeldToAWalk), slowed by what the mover carries (a released bridge
    // carries nothing). One who may have gone round
    // what is solid, while no server heard it, is asked only where it ends (EndsInSolid). Over how many client turns the step was judged
    // is told too.
    private StepVerdict? Judge(State from, uint? fromTurn, PlayerState message, TurnCredit credit, int carriedG, out uint over, bool wentRound = false, Pace pace = Pace.Run)
    {
        var elapsed = fromTurn is { } t ? message.Turn - t : StepCheck.MaxStepClientTurns;
        over = elapsed;
        if (ground is null)
        {
            return null;
        }

        var credited = fromTurn is null ? elapsed : Math.Min(elapsed, credit.Available(Turn));
        over = Math.Min(credited, StepCheck.MaxStepClientTurns);
        var verdict = StepCheck.Check(
            ground,
            from.XCm,
            from.ZCm,
            message.State.XCm,
            message.State.ZCm,
            credited,
            Protocol.Protocol.ClientTurnsPerSecond,
            CarriedLoad.SpeedCmPerSecond(FootSpeeds.Of(pace), carriedG),
            wentRound ? [] : Solids.Obstacles);
        verdict = wentRound && verdict == StepVerdict.Taken && EndsInSolid(from, message.State) ? StepVerdict.Blocked : verdict;
        if (verdict == StepVerdict.Stale && message.State.XCm == from.XCm && message.State.ZCm == from.ZCm)
        {
            return null;
        }

        if (verdict == StepVerdict.Taken)
        {
            if (fromTurn is not null)
            {
                credit.Spend(credited);
            }

            return null;
        }

        // Turns that passed but are not credited: the client's clock ran ahead of the server's.
        return verdict == StepVerdict.Stale && elapsed > 0 ? StepVerdict.TooFast : verdict;
    }

    // The verdict on a first state with nothing to judge it from: refused only when it stands where no body can.
    private StepVerdict? Stands(State state) =>
        ground is null || ground.Passable(state.XCm, state.ZCm) ? null : StepVerdict.Impassable;

    // The refusals of a player that is not a member: a released one with a bridge, or an expected one.
    private RefusalLog Refusals(int playerId)
    {
        if (!bridgeRefusals.TryGetValue(playerId, out var log))
        {
            log = new RefusalLog();
            bridgeRefusals[playerId] = log;
        }

        return log;
    }

    /// <summary>
    /// Removes a player, or forgets an expected one, and returns the leave message for each remaining player. Every
    /// remaining player forgets it at once: a player that comes back is perceived only by what it gives off then.
    /// </summary>
    public IReadOnlyList<(int PlayerId, PlayerLeft Message)> Leave(int playerId)
    {
        expected.Remove(playerId);
        expectedAway.Remove(playerId);
        EndsFighting(playerId);
        waitingForThings.Remove(playerId);
        Forget(playerId);
        if (!members.Remove(playerId))
        {
            return [];
        }

        // Gone for good, unlike a hand-over, whose bridge keeps it: no one holds a memory of it.
        foreach (var member in members.Values)
        {
            member.Forget(playerId);
        }

        var message = new PlayerLeft(playerId);
        return [.. members.Keys.Select(id => (id, message))];
    }

    /// <summary>
    /// The members that <paramref name="server"/> is to hand over at <paramref name="turn"/>, each with the cell
    /// server that owns its place by <paramref name="partition"/>, with the inertia band, in order. A member whose
    /// owner is silent (<see cref="Hears"/>) stays: a hand-over sent to a frozen server waits in its inbox, and if the
    /// server is replaced meanwhile the player is owned by no one, and stays so, as its route never switched. Kept
    /// here, it is still owned, and leaves once the owner is heard again or its cells have gone to another server.
    /// This narrows the loss and does not cure it: a hand-over already released, or held for an accepted report
    /// (through Stale verdicts too), when its target freezes is still sent and still lost the same way. The cure is
    /// for the gateway to re-home a hand-over in flight to a server it moves away from at a replacement.
    /// The one who keeps <see cref="Watch"/> is never among them: he stays with the server that owns his first post.
    /// </summary>
    public IReadOnlyList<(int PlayerId, int Owner)> Leavers(Partition partition, int server, uint turn) =>
        [.. Outside(partition, server).Where(l => Hears(l.Owner, turn))];

    /// <summary>
    /// The members kept back at <paramref name="turn"/>: each stands in the cells of a silent server, by
    /// <paramref name="partition"/> with the inertia band, and is not handed over (<see cref="Leavers"/>). Never the one who keeps
    /// <see cref="Watch"/>.
    /// </summary>
    public IReadOnlyList<(int PlayerId, int Owner)> KeptBack(Partition partition, int server, uint turn) =>
        [.. Outside(partition, server).Where(l => !Hears(l.Owner, turn))];

    private IEnumerable<(int PlayerId, int Owner)> Outside(Partition partition, int server)
    {
        ArgumentNullException.ThrowIfNull(partition);
        return members
            .Where(m => !IsWatch(m.Key))
            .Select(m => (PlayerId: m.Key, Owner: partition.OwnerWithInertia(server, m.Value.State.XCm, m.Value.State.ZCm)))
            .Where(l => l.Owner != server);
    }

    /// <summary>
    /// Whether <paramref name="server"/>'s shadows have come within <see cref="SilentAfterTurns"/> turns of
    /// <paramref name="turn"/>.
    /// </summary>
    public bool Hears(int server, uint turn) =>
        shadows.TryGetValue(server, out var last) && (turn <= last.Turn || turn - last.Turn <= SilentAfterTurns);

    /// <summary>
    /// Removes a player that another cell server takes over, without telling anyone it left, and returns its
    /// whole state; null for an unknown player. The others keep seeing it at its last state (a bridge) until a
    /// neighbour's shadows list it, or for <see cref="BridgeLifetimeTurns"/> turns. Its lock, if it had one, is
    /// dropped: a lock does not go with a hand-over. So is a shot it fired since the last tick at a player on another
    /// cell: that hit is lost, never doubled. Its condition, its last shot and the crates it carries go with it. In a
    /// <see cref="Fight"/> its mark and its lock go too, with all else of the fighter (<see cref="HandOver.Fight"/>), an aim among it, and a hit it
    /// made on another cell is not lost: it goes along from here as before (<see cref="ShotsFor"/>). What it has been told of the last
    /// turns' shots goes with it too (<see cref="HandOver.Shots"/>).
    /// </summary>
    public HandOver? Release(int playerId)
    {
        if (!members.Remove(playerId, out var member))
        {
            return null;
        }

        var fight = FightOf(playerId, member, isHandedOver: true);
        EndsFighting(playerId);
        waitingForThings.Remove(playerId);
        Forget(playerId);
        bridgeRefusals[playerId] = member.Refusals;

        var hands = Copy(playerId, member).Hands;
        bridges[playerId] = (member.State, Turn, member.LastTurn, member.State, member.Place, HowMoves(member), member.Helmet, member.Condition, member.ShotTurn, member.Credit, hands, member.Strolls, member.LeavesAt != 0, member.Wait, BridgeFight.Of(fight));

        // Each carried cell's charge and its unsent draw go with it; its lumps already sent stay here until answered.
        var released = member.Carried.Select(id => CellThings.IsCell(KindOf(id)) ? cellCharges.Release(id) : (ChargeWh: 0, DrawnWh: 0)).ToList();
        return new HandOver(
            playerId,
            member.State,
            member.LastTurn,
            Place: member.Place,
            Helmet: (byte)member.Helmet,
            Suit: (byte)member.Condition.Suit,
            Body: (byte)member.Condition.Body,
            ShotTurn: member.ShotTurn,
            Carried: [.. member.Carried],
            ChargesWh: [.. released.Select(r => r.ChargeWh)],
            DrawnWh: [.. released.Select(r => r.DrawnWh)],
            Places: PlacesOf(member),
            Ore: member.Ore,
            CellsWh: member.CellsWh,
            Press: member.Press,
            PressSpent: member.PressSpent,
            DownedAt: member.DownedAt ?? 0,
            CalledAt: member.CalledAt ?? 0,
            Strolls: member.Strolls,
            Sees: member.Sees(),
            LeavesAt: member.LeavesAt,
            Away: member.Away,
            ReadyAt: member.ReadyAt,
            Lamp: member.Lamp,
            Fight: fight,
            Shots: ShotsThatGoWith(member));
    }

    // Each carried thing's place, in carried order; a move under way is not carried, so the thing is where it was (Ruling 8).
    private static byte[] PlacesOf(Member member) => [.. member.Carried.Select(id => (byte)PlaceIn(member.Gear, id))];

    // Puts each carried thing of a hand-over or a save in its place, the kind told from the recipe (Ruling 13); a thing
    // whose place does not fit, or is taken, stays in no place. A place list of another length than the carried is none.
    private void SetPlaces(Member member, HandOver from)
    {
        member.Gear.Cancel();
        if (from.Places.Length != from.Carried.Length)
        {
            return;
        }

        for (var i = 0; i < from.Carried.Length; i++)
        {
            var id = from.Carried[i];
            var place = from.Places[i];
            if (id >= 1 && GearPlaces.IsPlace(place) && member.Carried.Contains(id))
            {
                member.Gear.Set(id, KindOf(id), (GearPlace)place);
            }
        }
    }

    /// <summary>
    /// Every member, in id order, as <see cref="Release"/> would hand it over, but changing nothing: no charge is released
    /// and no bridge is made. The carried ids are a copy; <see cref="HandOver.ChargesWh"/> and
    /// <see cref="HandOver.DrawnWh"/> are empty, for the charge is the ledger's. The one who keeps <see cref="Watch"/> is not saved.
    /// </summary>
    public IReadOnlyList<HandOver> Saves() => [.. members.Where(m => !IsWatch(m.Key)).Select(m => SaveOf(m.Key, m.Value))];

    /// <summary>One member as <see cref="Saves"/> has it; null for one that is not a member, or not saved.</summary>
    public HandOver? SaveOf(int playerId) => !IsWatch(playerId) && members.TryGetValue(playerId, out var member) ? SaveOf(playerId, member) : null;

    private HandOver SaveOf(int playerId, Member member) =>
        new(
            playerId,
            member.State,
            member.LastTurn,
            Place: member.Place,
            Helmet: (byte)member.Helmet,
            Suit: (byte)member.Condition.Suit,
            Body: (byte)member.Condition.Body,
            ShotTurn: member.ShotTurn,
            Carried: [.. member.Carried],
            Places: PlacesOf(member),
            Ore: member.Ore,
            CellsWh: member.CellsWh,
            Press: member.Press,
            PressSpent: member.PressSpent,
            DownedAt: member.DownedAt ?? 0,
            CalledAt: member.CalledAt ?? 0,
            Strolls: member.Strolls,
            LeavesAt: member.LeavesAt,
            Away: member.Away,
            ReadyAt: member.ReadyAt,
            Lamp: member.Lamp,
            Fight: FightOf(playerId, member, isHandedOver: false));

    /// <summary>
    /// Moves a released player's bridge to a state its client sent after the release, which the cell server also
    /// forwards to the new owner; older turns, and players without a bridge, are ignored. The bridge's lifetime
    /// still counts from the release.
    /// </summary>
    public UpdateResult UpdateBridge(int playerId, PlayerState message) => UpdateBridge(playerId, message, out _);

    /// <summary>
    /// As <see cref="UpdateBridge(int, PlayerState)"/>, and the state is judged as a step from the bridge's own last good
    /// state and turn, like a member's (<see cref="Update(int, PlayerState, out StepRefusal?)"/>). A refused state is not
    /// taken, so it is not handed over and not to be forwarded; <paramref name="refusal"/> says why and whether the player
    /// is to be put back. Older turns, and players without a bridge, are <see cref="UpdateResult.Ignored"/>. One whom a shot has slowed is
    /// held to a walk here as at its server. Once its hand-over is sent (<see cref="Latest"/>) a step of such a one that is too fast is
    /// ignored too, and to be forwarded: the server that has the player then judges it, so that one of the two puts it back, and once.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="message">The state it sent.</param>
    /// <param name="refusal">The refusal, or null.</param>
    /// <returns>Updated, Ignored or Refused.</returns>
    public UpdateResult UpdateBridge(int playerId, PlayerState message, out StepRefusal? refusal)
    {
        ArgumentNullException.ThrowIfNull(message);
        refusal = null;
        if (!bridges.TryGetValue(playerId, out var bridge) || (bridge.LastTurn is { } last && message.Turn < last))
        {
            return UpdateResult.Ignored;
        }

        var wait = ground is null ? null : bridge.Wait;
        var heard = wait is null ? UpdateResult.Updated : Heard(bridge.State, wait, message.State);
        if (heard == UpdateResult.Ignored)
        {
            return heard;
        }

        var fight = bridge.Fight;
        var onlyWalks = IsHeldToAWalk(fight.Slowed);
        var putBack = Lately(fight.PutBack);
        if (message.Turn <= putBack?.HeardTurn)
        {
            return UpdateResult.Ignored;
        }

        if (JudgeAtItsPace(bridge.State, bridge.LastTurn, wait is not null, heard == UpdateResult.Refused, message, bridge.Credit, 0, onlyWalks, ref putBack, out _) is { } verdict)
        {
            if (verdict != StepVerdict.TooFast || !(onlyWalks || putBack is not null || fight.IsSentSlowed(Turn)))
            {
                refusal = Refusals(playerId).Refuse(verdict, Turn, playerId, BackTo(bridge.State, bridge.LastTurn, wait, message.Turn));
                return UpdateResult.Refused;
            }

            if (fight.IsSent)
            {
                return UpdateResult.Ignored;
            }

            (refusal, var put) = RefuseAsNoWalk(Refusals(playerId), playerId, bridge.State, bridge.LastTurn, putBack, message.Turn);
            bridges[playerId] = bridge with { Fight = fight with { PutBack = put } };
            return UpdateResult.Refused;
        }

        bridges[playerId] = bridge with
        {
            State = message.State,
            LastTurn = message.Turn,
            Wait = null,
            Fight = fight with { PutBack = putBack is { } answered ? answered with { HeardTurn = message.Turn } : null, HasWorked = fight.HasWorked || WorksAt(message.Working, message.State) },
        };
        return UpdateResult.Updated;
    }

    /// <summary>
    /// Keeps a released player's bridge while its hand-over waits to be sent: its lifetime counts again from
    /// <paramref name="turn"/>. A player without a bridge is ignored.
    /// </summary>
    public void KeepBridge(int playerId, uint turn)
    {
        if (bridges.TryGetValue(playerId, out var bridge))
        {
            bridges[playerId] = bridge with { Turn = turn };
        }
    }

    /// <summary>
    /// A held hand-over as it stands when it is sent: with the bridge's latest state and client turn, which become
    /// the state the player was handed over with, and with where it was put back to meanwhile for a step that was no walk. From then on it
    /// is the other server's to put back for such a step. Without a bridge it is returned unchanged.
    /// </summary>
    public HandOver Latest(HandOver handOver)
    {
        ArgumentNullException.ThrowIfNull(handOver);
        if (!bridges.TryGetValue(handOver.PlayerId, out var bridge))
        {
            return handOver;
        }

        bridges[handOver.PlayerId] = bridge with { HandedOver = bridge.State, Fight = bridge.Fight with { IsSent = true } };
        return handOver with { State = bridge.State, LastTurn = bridge.LastTurn, Fight = handOver.Fight is { } fight ? fight with { PutBack = bridge.Fight.PutBack, HasWorked = bridge.Fight.HasWorked } : null };
    }

    /// <summary>
    /// Takes over a player from another cell server, with the state, last turn, place number, helmet, condition, last
    /// shot and carried crates it had there, and in a <see cref="Fight"/> as the same fighter, who is told here of the last turns' shots
    /// that it has not been told of there.
    /// </summary>
    /// <param name="handOver">The player.</param>
    /// <param name="again">Whether it was sent again, or is taken back, because the server it went to fell, or was held too long before it was sent. Nobody saw the turns between, so whom it had marked it has marked still, but for the one who keeps <see cref="Watch"/>, and its lock begins anew in the next run. An aim is let go of, at no cost.</param>
    public void Adopt(HandOver handOver, bool again = false)
    {
        ArgumentNullException.ThrowIfNull(handOver);
        var member = new Member(
            handOver.State,
            handOver.LastTurn,
            handOver.Place,
            (HelmetKind)handOver.Helmet,
            new Condition(handOver.Suit, (BodyState)handOver.Body),
            handOver.ShotTurn,
            new TurnCredit(Turn))
        {
            Ore = handOver.Ore,
            CellsWh = handOver.CellsWh,
            HoldingsAt = Turn,
            Strolls = handOver.Strolls,
            Lamp = handOver.Lamp,
            Wait = StandsAtItsStart(handOver.State, handOver.Place, (BodyState)handOver.Body) ? new Wait { StoodUp = handOver.DownedAt != 0 } : null,
        };
        member.SetPress(handOver.Press, handOver.PressSpent);
        member.SetFall(handOver);
        member.TakeSees(handOver.Sees);
        member.SetLeaving(handOver);
        var he = handOver.Fight?.ToFighterSaved() is { } fighter ? WithoutAnOldMark(fighter, fighter.Reckoned, again) : null;
        Add(handOver.PlayerId, member, again && he is not null ? he with { Lock = 0 } : he);
        if (again && he is not null)
        {
            locksBeginAnew.Add(handOver.PlayerId);
        }

        GoesOnFrom(handOver.PlayerId, member, handOver.Fight, letsAimGo: again);

        // The crates it carries are its own here at once, and off this ground: an older things answer does not undo it.
        member.Carried.AddRange(handOver.Carried.Distinct());
        foreach (var id in member.Carried)
        {
            _ = Knows(id);
        }

        SetPlaces(member, handOver);
        TakeUpShots(member, handOver.Shots);

        // Each carried cell's charge, and its draw not yet booked, which this server books (none from an older sender).
        if (handOver.ChargesWh.Length == handOver.Carried.Length && handOver.DrawnWh.Length == handOver.Carried.Length)
        {
            HashSet<int> adopted = [];
            for (var i = 0; i < handOver.Carried.Length; i++)
            {
                var id = handOver.Carried[i];
                if (id >= 1 && CellThings.IsCell(KindOf(id)) && adopted.Add(id))
                {
                    cellCharges.Adopt(id, handOver.ChargesWh[i], handOver.DrawnWh[i]);
                }
            }
        }

        var before = groundThings.Count;
        groundThings = [.. groundThings.Where(t => !member.Carried.Contains(t.Id))];
        groundChanged |= groundThings.Count != before;
        foreach (var id in member.Carried)
        {
            changedAt[id] = Turn;
        }

        // Its signature now has the load it arrived with.
        Decide(handOver.PlayerId, member);
    }

    /// <summary>
    /// Replaces the shadows from <paramref name="fromServer"/>, received at <paramref name="turn"/>. A shadow ends
    /// the player's bridge, unless the bridge has moved since the hand-over and the shadow still shows the state
    /// the player was handed over with: the new owner has not yet had a newer state, and the bridge has. Each
    /// shadow's state is also taken for its movement (<see cref="ShadowSpeedSpanTurns"/>); a second copy of a player
    /// in the same turn is not.
    /// <para>
    /// A shadow that carries a shot at one of this cell's own players hits it (see <see cref="Fire"/>), once: the same
    /// shot again, or a shot from <see cref="ShadowLifetimeTurns"/> or more turns before the last tick, is not taken; nor
    /// any in a world with a <see cref="Fight"/>: there they come by <see cref="TakeShots"/>.
    /// Returns the shots taken.
    /// </para>
    /// </summary>
    public IReadOnlyList<Shot> SetShadows(int fromServer, Other[] players, uint turn)
    {
        ArgumentNullException.ThrowIfNull(players);
        shadows[fromServer] = ([.. players], turn);
        var taken = new List<Shot>();
        foreach (var player in players)
        {
            if (Fight is null
                && player is { ShotTarget: > 0, ShotDamage: > 0, ShotTurn: > 0 }
                && members.TryGetValue(player.ShotTarget, out var hit)
                && (long)Turn < (long)player.ShotTurn + ShadowLifetimeTurns
                && !InTown(hit.State)
                && takenShots.Add((player.PlayerId, player.ShotTurn)))
            {
                taken.Add(new Shot(player.PlayerId, player.ShotTarget, player.ShotDamage, Hit(player.ShotTarget, hit, player.PlayerId, player.ShotDamage)));
            }

            if (!tracks.TryGetValue(player.PlayerId, out var track))
            {
                // A player handed over from here goes on as it moved, not still, while its first second of shadows comes.
                track = new ShadowTrack(bridges.TryGetValue(player.PlayerId, out var released) ? released.Movement : Movement.Still);
                tracks[player.PlayerId] = track;
            }

            track.Take(player.State, turn);
            if (bridges.TryGetValue(player.PlayerId, out var bridge)
                && bridge.State != bridge.HandedOver
                && player.State == bridge.HandedOver)
            {
                continue;
            }

            bridges.Remove(player.PlayerId);
            bridgeRefusals.Remove(player.PlayerId);
        }

        return taken;
    }

    /// <summary>
    /// Drops the shadows from a server that was replaced. Each of its players that is not a member here stays at
    /// its last state as a bridge for <see cref="BridgeLifetimeTurns"/> turns, so a player whose cells came here is
    /// not gone for a turn before its next state takes it up; a player that left meanwhile goes then.
    /// </summary>
    public void DropShadowsOf(int server)
    {
        if (!shadows.Remove(server, out var dropped))
        {
            return;
        }

        foreach (var player in dropped.Players.Where(p => !members.ContainsKey(p.PlayerId) && !bridges.ContainsKey(p.PlayerId)))
        {
            bridges[player.PlayerId] = (
                player.State,
                Turn,
                null,
                player.State,
                player.Place,
                tracks[player.PlayerId].Movement,
                (HelmetKind)player.Helmet,
                new Condition(player.Suit, (BodyState)player.Body),
                player.ShotTurn,
                new TurnCredit(Turn),
                player.Hands,
                player.Strolls,
                player.Leaves,
                null,
                default);
        }
    }

    /// <summary>
    /// Sets the turn the host gives, drops shadows more than <see cref="ShadowLifetimeTurns"/> turns old and bridges
    /// more than <see cref="BridgeLifetimeTurns"/> turns old, steps each lock once at the target's helmet's rate
    /// (<see cref="SensorLock.Step(int, Movement, int, HelmetKind)"/>), and returns, for each own player, the other own
    /// players, the bridges and the live shadows. Each id is listed once: an own player before a bridge, a bridge
    /// before a shadow. Each other carries its place number, how it takes in the receiver: by the receiver's movement
    /// (<see cref="MovementOf"/>) and the distance between them (<see cref="Signature.Perceive"/>), when the receiver
    /// has marked it, that it is marked and the receiver's lock in whole percent, and, when it holds a lock on the
    /// receiver that has reached the receiver's helmet's threshold (<see cref="Helmet.Warns"/>), that lock in whole
    /// percent as the warning. A shadow's lock is as its own cell last sent it.
    /// <para>
    /// Each own player is sent only the others it perceives (<see cref="Perceiving.Perceives"/>): by its verdict at the
    /// last decision turn (every <see cref="Buoy.DecideEveryTurns"/> turns, and when a player is added), held by its
    /// memory of each other (<see cref="SenseMemory"/>), or within <see cref="Perceiving.NearCm"/> now; and always the
    /// other it holds a mark on and an other whose lock on it warns it. Where one who is down gets up again, by the distress
    /// signal (<see cref="HasDistress"/>) or in a trial (<see cref="Trial"/>), whoever it was sent as they went down is sent
    /// for <see cref="Gametest.Logic.Outposts.DistressSignal.SeenToFallSeconds"/> more, and nobody's sight of one who gets up
    /// goes along to the place it stands in then.
    /// </para>
    /// A lock whose target is gone or beyond <see cref="SensorLock.MarkRangeCm"/> is dropped for good; where one who is
    /// down gets up again also one whose target is down, on whichever cell server it fell. In a trial those who have lain their
    /// time stand up before anything is sent, and when the last fall is long enough ago all are whole. What is made for one who keeps
    /// <see cref="Watch"/> is not returned: it is in <see cref="WatchSees"/>.
    /// </summary>
    public IReadOnlyList<(int PlayerId, WorldState Message)> Tick(uint turn)
    {
        Turn = turn;
        KeepLeaving();
        foreach (var server in shadows.Where(s => turn > s.Value.Turn && turn - s.Value.Turn > ShadowLifetimeTurns).Select(s => s.Key).ToList())
        {
            shadows.Remove(server);
        }

        foreach (var id in savedPlayers.Where(s => turn > s.Value.TakenAt && turn - s.Value.TakenAt > SavedLifetimeTurns).Select(s => s.Key).ToList())
        {
            savedPlayers.Remove(id);
        }

        foreach (var id in bridges.Where(b => turn > b.Value.Turn && turn - b.Value.Turn > BridgeLifetimeTurns).Select(b => b.Key).ToList())
        {
            bridges.Remove(id);
            bridgeRefusals.Remove(id);
        }

        var shadowed = shadows.Values.SelectMany(s => s.Players).Select(p => p.PlayerId).ToHashSet();
        foreach (var id in tracks.Keys.Where(id => !shadowed.Contains(id)).ToList())
        {
            tracks.Remove(id);
        }

        takenShots.RemoveWhere(s => (long)s.ShotTurn + ShadowLifetimeTurns <= turn);
        KeepTrial();
        ForgetTheWoken();

        if (turn % Buoy.DecideEveryTurns == 0)
        {
            foreach (var (playerId, member) in members)
            {
                Decide(playerId, member);
            }

            DecidePerceiving();
        }

        Traces.Advance(Weather);
        if (turn % TraceField.LayEveryTurns == 0)
        {
            LayTraces();
        }

        StepLocks(Seen());

        // Seen again after the step, so an own locker's lock on a receiver is the one just stepped.
        var seen = Seen();
        var inShot = AskWhoIsSeen(seen);
        IReadOnlyList<(int PlayerId, WorldState Message)> states =
            [.. members.Select(m => (m.Key, new WorldState(turn, [.. Perceived(m.Key, m.Value, seen, inShot)], YouOf(m.Key, m.Value), DayMs, (byte)Weather)))];
        RememberWhoIsUp(states);
        RememberWhoLies(seen);
        locksCutByHit.Clear();
        foreach (var member in members.Values)
        {
            member.HitDamage = 0;
            member.Outgoing = null;
        }

        ForgetWhoIsHidden();
        return KeepsWhatHeSees(states);
    }

    /// <summary>
    /// Fires an aimed shot from a member at the target it has marked, as the shot of the coming turn (the last tick's
    /// turn and one). It is fired only by <see cref="AimedShot.CanFire"/>: a mark, the target within
    /// <see cref="AimedShot.RangeCm"/>, <see cref="AimedShot.CooldownTurns"/> turns since the last shot's turn, and a
    /// shooter that is not downed; and only at a target that is a member or a shadow, not one on its way between two
    /// cells (a bridge). A shot that is not fired changes nothing and returns null.
    /// <para>
    /// The damage is <see cref="AimedShot.Damage"/> of the shooter's lock. A target that is a member is hit at once:
    /// its condition takes the damage (<see cref="Condition.Hit"/>), it sees the damage in its next world state, its own
    /// lock on the shooter falls by <see cref="AimedShot.LockLossOnHit"/>, and when it is downed its lock is gone. A
    /// target that is a shadow is hit by its own cell: the shot goes on the shooter's next copy, to the server the
    /// shadow came from (<see cref="CopiesFor"/>), and the returned shot has no condition. A hit of 0 changes nothing.
    /// For <see cref="AimedShot.ShowsForTurns"/> turns from the shot's turn the shooter counts as running, to the others'
    /// perception and to locks on it.
    /// </para>
    /// A shot at a target behind something solid is fired and hits that: its damage is 0.
    /// In a world with the outpost no shot is fired by, or at, anyone in town (<see cref="BarredFromShooting"/>), and in
    /// one with the distress signal (<see cref="HasDistress"/>) or a trial (<see cref="Trial"/>) none at anyone who
    /// is down. Nor by one who has just come back (<see cref="IsJustBack(int)"/>), nor from hands that are at work
    /// (<see cref="HandsAreBusy"/>). In a world with a <see cref="Fight"/> none at
    /// all: there one presses (<see cref="Press"/>).
    /// </summary>
    public Shot? Fire(int shooterId)
    {
        if (Fight is not null)
        {
            return null;
        }

        Stays(shooterId);
        if (BarredFromShooting(shooterId) || HandsAreBusy(shooterId))
        {
            return null;
        }

        if (!members.TryGetValue(shooterId, out var shooter) || !locks.TryGetValue(shooterId, out var held) || IsJustBack(shooter, Turn + 1))
        {
            return null;
        }

        var shotTurn = Turn + 1;
        var target = Seen().FirstOrDefault(o => o.PlayerId == held.Target);
        var inTransit = !members.ContainsKey(held.Target) && bridges.ContainsKey(held.Target);
        if (target is null
            || inTransit
            || IsOutOfAim(target)
            || !AimedShot.CanFire(true, DistanceCm(shooter.State, target.State), TurnsSince(shooter.ShotTurn, shotTurn), shooter.Condition.Body))
        {
            return null;
        }

        shooter.ShotTurn = shotTurn;
        ShotIsLoud(shooterId, shooter.State, shotTurn);
        var damage = Behind(shooter.State, target.State.XCm, target.State.ZCm) ? 0 : AimedShot.Damage(held.Quality);
        if (members.TryGetValue(held.Target, out var hit))
        {
            return new Shot(shooterId, held.Target, damage, Hit(held.Target, hit, shooterId, damage));
        }

        if (damage > 0)
        {
            var server = shadows.First(s => s.Value.Players.Any(p => p.PlayerId == held.Target)).Key;
            shooter.Outgoing = (held.Target, damage, server);
        }

        return new Shot(shooterId, held.Target, damage, null);
    }

    // A hit of this damage on a member from a shooter: its condition, the flash, its lock on the shooter, and its lock
    // gone when it is downed. A hit of 0, or on a downed member, changes nothing. Returns the condition after it.
    private Condition Hit(int targetId, Member target, int shooterId, int damage)
    {
        if (damage == 0 || target.Condition.Body == BodyState.Downed)
        {
            return target.Condition;
        }

        target.Condition = target.Condition.Hit(damage);
        target.HitDamage += damage;
        target.HitAt = Turn;
        if (locks.TryGetValue(targetId, out var held) && held.Target == shooterId)
        {
            locks[targetId] = held with { Quality = AimedShot.LockAfterHit(held.Quality) };
            locksCutByHit.Add(targetId);
        }

        if (target.Condition.Body == BodyState.Downed)
        {
            locks.Remove(targetId);
            if (Trial is not null)
            {
                // Who shot is told only if they were among those that it was sent in the last turn.
                var by = target.SawUp.Contains(shooterId) ? Seen().FirstOrDefault(o => o.PlayerId == shooterId)?.Place ?? 0 : (byte)0;
                FallsInTrial(targetId, target, Turn, TrialHit.AimedShot, by);
            }
        }

        return target.Condition;
    }

    // The turns from a shot's turn to a later turn, for AimedShot: int.MaxValue for no shot (0), 0 before the shot's turn.
    private static int TurnsSince(uint shotTurn, uint turn) =>
        shotTurn == 0 ? int.MaxValue
        : turn <= shotTurn ? 0
        : (int)Math.Min(turn - shotTurn, int.MaxValue);

    private You YouOf(int playerId, Member member) =>
        new(
            (byte)member.Condition.Suit, (byte)member.Condition.Body, (byte)Math.Min(member.HitDamage, byte.MaxValue), member.Sensors, member.Signature,
            ZoneOf(member.State), OnlyWalksTurnsOf(playerId));

    // A runner's footstep: at its place and heading, with the heat and vibration of its signature as of this turn's
    // decision (a downed member is still, so it lays none).
    private void LayTraces()
    {
        foreach (var member in members.Values)
        {
            if (member.Signature is { } own && LaysATrace((Pace)own.Pace, (GroundKind)own.Ground))
            {
                Traces.Lay(
                    member.State.XCm,
                    member.State.ZCm,
                    member.State.HeadingCentiDegrees,
                    (byte)Math.Clamp(own.Heat, 0, byte.MaxValue),
                    (byte)Math.Clamp(own.Vibration, 0, byte.MaxValue));
            }
        }
    }

    // What each sensor of the world notices of a member, as it stands now: the pace from the measured speed, the ground
    // under the member (firm when the cell has no ground), the load it carries, and the distance on the ground
    // plane. Every sensor is listed, noticed or not, so the client can tell "not noticed" from "no news".
    // The pace, ground and strengths behind them are kept as the member's own signature, which it is told.
    private void Decide(int playerId, Member member)
    {
        var pace = PaceOf(member);
        var kind = ground?.KindAt(member.State.XCm, member.State.ZCm) ?? GroundKind.Firm;
        var strengths = WorkSignature.With(
            FootSignature.Of(pace, kind, CarriedLoad.Kilograms(CarriedG(playerId))),
            member.WorkingStep,
            Turn < member.AlarmUntil ? Disturbances.AlarmSound : 0); // agrees with JobOf under Work-then-Tick
        member.Signature = new OwnSignature((byte)pace, (byte)kind, strengths.Heat, strengths.Sound, strengths.Vibration, strengths.Light);
        member.Sensors = [.. (BuoyLine ? Gametest.Logic.Outposts.BuoyLine.WithWorld : Buoy.InWorld).Select(s => new SensorNotice(s.Id, (byte)member.MemoryOf(s.Id).Decide(Turn, Notices(s, strengths, member))))];
    }

    // How far each channel carries now: the night and the weather, through the one table.
    // A cell whose day was never set (no clock, as in most tests) is a clear day, not the midnight its 0 would say.
    private ChannelPercents CurrentConditions() => Gametest.Logic.Conditions.Of(dayIsSet && DayClock.IsNight(DayMs), Weather);

    // What the sensor notices of the member right now: the line from the sensor over the coarse ground (always clear in
    // a cell without ground) and the distance on the ground plane.
    private Channels Notices(Sensor sensor, ChannelStrengths strengths, Member member)
    {
        var distanceCm = DistanceCm(member.State, sensor.XCm, sensor.ZCm);

        // A blocked line never notices more than a clear one, so what a clear line misses needs no sightline.
        if (Sensing.Notices(sensor, strengths, distanceCm, true, CurrentConditions()) == Channels.None)
        {
            return Channels.None;
        }

        var clear = (ground is null || Sightline.Clear(ground, sensor.XCm, sensor.ZCm, member.State.XCm, member.State.ZCm))
            && !Behind(member.State, sensor.XCm, sensor.ZCm);
        return Sensing.Notices(sensor, strengths, distanceCm, clear, CurrentConditions());
    }

    /// <summary>
    /// Marks, for a member, the nearest other within <see cref="SensorLock.MarkRangeCm"/>: an own player, a bridge or
    /// a shadow, the lowest id when two are as near, and starts a lock on it at 0. Returns the target's id; null, and
    /// nothing changes, for a member that already has a lock or is downed, a player that is not a member, or no one
    /// within range that the marker perceives (without a signature there is nothing to mark). In a world with the distress
    /// signal (<see cref="HasDistress"/>), and in a trial (<see cref="Trial"/>), whoever is down is passed over; in one with a
    /// <see cref="Fight"/> whoever is down or in town.
    /// With <paramref name="whom"/> it is that player or nobody, under the same conditions, but that whoever is shown to the
    /// marker counts as perceived, also one who is shown only for aiming at it; it takes the place of another
    /// that the member has a lock on, and the one it has a lock on already keeps it.
    /// </summary>
    /// <param name="markerId">Who marks.</param>
    /// <param name="turn">The turn it is asked in. In a fight the lock is 0 in that turn and grows from the next, however long ago the last turn was.</param>
    /// <param name="whom">Whom; 0 for the nearest.</param>
    /// <returns>The target's id, or null when nothing changed.</returns>
    public int? Mark(int markerId, uint turn, int whom = 0)
    {
        if (!members.TryGetValue(markerId, out var marker) || marker.Condition.Body == BodyState.Downed)
        {
            return null;
        }

        if (locks.TryGetValue(markerId, out var held) && (whom == 0 || whom == held.Target))
        {
            return null;
        }

        var inRange = Seen()
            .Where(o => o.PlayerId != markerId && !IsOutOfAim(o) && !IsOutOfTheFight(o))
            .Where(o => whom == 0 || o.PlayerId == whom)
            .Where(o => SensorLock.InMarkRange(DistanceCm(marker.State, o.State)))
            .Where(o => whom == 0 ? IsNear(marker.State, o.State) || marker.Perceives(o.PlayerId) : Perceived(markerId, marker, [o], inShot: null).Any())
            .Select(o => (o.PlayerId, Distance: DistanceCm(marker.State, o.State)))
            .ToList();
        if (inRange.Count == 0)
        {
            return null;
        }

        var target = inRange.MinBy(o => (o.Distance, o.PlayerId)).PlayerId;
        if (fighters.TryGetValue(markerId, out var he))
        {
            he.Mark(target, turn);
            Mirror(markerId, marker);
        }
        else
        {
            locks[markerId] = (target, 0);
        }

        return target;
    }

    /// <summary>Lets go of a player's mark: its lock is gone at once. Returns whether there was one.</summary>
    public bool ClearMark(int markerId) => Unmark(markerId);

    /// <summary>
    /// How a member moves, from its speed between its last two states: a member with one state is still, and so is
    /// one that jumped (<see cref="Signature.MovementFromSpeed"/>) or is downed. This is the measured movement, before
    /// a shot shows it as running.
    /// </summary>
    public Movement MovementOf(int playerId) =>
        members.TryGetValue(playerId, out var member) ? HowMoves(member) : throw new KeyNotFoundException($"Player {playerId} is not in the cell.");

    /// <summary>
    /// The speed in centimetres per second, rounded, of a body that went from <paramref name="from"/> to
    /// <paramref name="to"/> in <paramref name="turns"/> client turns (more than 0), at
    /// <see cref="Protocol.Protocol.ClientTurnsPerSecond"/>. A speed past <see cref="int.MaxValue"/> is
    /// <see cref="int.MaxValue"/>.
    /// </summary>
    public static int SpeedCmPerSecond(State from, State to, uint turns) =>
        Speed(from, to, turns, Protocol.Protocol.ClientTurnsPerSecond);

    // The same for one whose places are known by the server's turns.
    internal static int SpeedOverTurns(State from, State to, uint turns) => Speed(from, to, turns, ServerTurnsPerSecond);

    // Where one has been: the newest place that is a span of turns old, and all that are newer, the oldest first. This one is the newest.
    internal static void AddToWay(List<(State At, uint Turn)> way, State at, uint turn, uint spanTurns)
    {
        way.Add((at, turn));
        while (way.Count > 1 && turn - way[1].Turn >= spanTurns)
        {
            way.RemoveAt(0);
        }
    }

    private static int Speed(State from, State to, uint turns, int turnsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfZero(turns);
        var speed = Math.Round(Distance(from, to) * turnsPerSecond / turns);
        return speed >= int.MaxValue ? int.MaxValue : (int)speed;
    }

    /// <summary>The distance on the ground plane in centimetres, rounded; past <see cref="int.MaxValue"/> it is <see cref="int.MaxValue"/>.</summary>
    public static int DistanceCm(State a, State b) => DistanceCm(a, b.XCm, b.ZCm);

    private static int DistanceCm(State a, int xCm, int zCm)
    {
        var distance = Math.Round(Distance(a, xCm, zCm));
        return distance >= int.MaxValue ? int.MaxValue : (int)distance;
    }

    private static double Distance(State a, State b) => Distance(a, b.XCm, b.ZCm);

    private static double Distance(State a, int xCm, int zCm)
    {
        double dx = (long)a.XCm - xCm;
        double dz = (long)a.ZCm - zCm;
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    private static Movement HowMoves(Member member) =>
        member.Condition.Body != BodyState.Downed && member.Previous is { } previous && member.LastTurn is { } last
            ? Signature.MovementFromSpeed(SpeedCmPerSecond(previous.State, member.State, last - previous.Turn))
            : Movement.Still;

    // The pace from the same measured speed as HowMoves, and the same rule for a downed member: still. Whoever says that it
    // strolls is a stroller where the speed alone would say a creep, which gives off more; nothing said makes anyone quieter.
    private static Pace PaceOf(Member member) =>
        member.Condition.Body != BodyState.Downed && member.Previous is { } previous && member.LastTurn is { } last
            ? Paces.Of(SpeedCmPerSecond(previous.State, member.State, last - previous.Turn), member.Strolls)
            : Pace.Still;

    // The others the receiver perceives, as it is to be told of them: by the last verdict, or within
    // Perceiving.NearCm now; always the other it holds a mark on, an other whose lock on it warns it and one whose heavy shot is
    // about to hit it; and one it saw go down a moment ago. Of those that a shot is about (AskWhoIsSeen) it is noted whether it sees
    // them, and does not only hear them or have them marked.
    private IEnumerable<Other> Perceived(int playerId, Member receiver, Other[] seen, int[]? inShot)
    {
        var movement = AimedShot.Shown(HowMoves(receiver), TurnsSince(receiver.ShotTurn, Turn));
        var held = locks.TryGetValue(playerId, out var mark) ? mark : ((int Target, int Quality)?)null;
        for (var i = 0; i < seen.Length; i++)
        {
            var o = seen[i];
            if (o.PlayerId == playerId)
            {
                continue;
            }

            var distanceCm = DistanceCm(receiver.State, o.State);
            var shown = o with
            {
                NoticesYou = (byte)Signature.Perceive(movement, distanceCm),
                YourLock = o.PlayerId == held?.Target ? (byte)(held.Value.Quality / 10) : (byte)0,
                Marked = o.PlayerId == held?.Target,
                AimsAtYou = o.AimGoesAt != 0 && o.LockTarget == playerId,
                WarnPercent = o.LockTarget == playerId && Helmet.Warns(receiver.Helmet, o.LockQuality) ? (byte)(o.LockQuality / 10) : (byte)0,
                Helmet = 0,
                LockTarget = 0,
                LockQuality = 0,
                ShotTurn = 0,
                ShotTarget = 0,
                ShotDamage = 0,
                Pace = 0,
                Ground = 0,
                LoadKg = 0,
                HeardBy = 0,
            };
            var isSeen = SeesFallen(receiver, o);
            var isAimedAt = !isSeen && IsAimedAt(receiver, shown);
            if (!isSeen)
            {
                if (!isAimedAt && !shown.Marked && shown.WarnPercent == 0 && !IsNear(receiver.State, o.State) && !receiver.Perceives(o.PlayerId))
                {
                    continue;
                }

                isSeen = IsInSight(receiver, o, distanceCm);
            }

            if (isSeen && inShot is not null && inShot[i] >= 0)
            {
                receiver.SeesOneInShot(inShot[i]);
            }

            yield return isSeen ? shown
                : isAimedAt ? NotSeen(shown) with { AimGoesAt = shown.AimGoesAt, AimsAtYou = true }
                : NotSeen(shown);
        }
    }

    // Each member's verdict on each other it can be sent (in Seen, within Outbox.RangeCm): what it notices of the other
    // now, through its memory of that other. A memory of an other that is no longer in reach is dropped.
    private void DecidePerceiving()
    {
        var seen = Seen();
        foreach (var (playerId, receiver) in members)
        {
            var inReach = new HashSet<int>();
            var perceived = new HashSet<int>();
            foreach (var other in seen.Where(o => o.PlayerId != playerId))
            {
                var distanceCm = DistanceCm(receiver.State, other.State);
                if (distanceCm > Sending.Outbox.RangeCm)
                {
                    continue;
                }

                inReach.Add(other.PlayerId);
                if (receiver.MemoryOfOther(other.PlayerId).Decide(Turn, Perceives(receiver, other, distanceCm)) != Channels.None)
                {
                    perceived.Add(other.PlayerId);
                }
            }

            receiver.Forget(inReach);
            receiver.Perceive(perceived);
        }
    }

    // What the receiver notices of the other right now: the line over the coarse ground (always clear in a cell without
    // ground, or when either end is outside the small world), skipped when a clear line would notice nothing, as for
    // the buoys. In a fight whoever is not hidden is seen over the ground too: it is in the same answer (IsHidden).
    private Channels Perceives(Member receiver, Other other, int distanceCm)
    {
        var strengths = StrengthsOf(other);
        var overOpen = Perceiving.Perceives(strengths, distanceCm, true, CurrentConditions());
        if (overOpen == Channels.None)
        {
            return Channels.None;
        }

        if (IsHidden(receiver.State, other.State))
        {
            return Perceiving.Heard(strengths, distanceCm, CurrentConditions());
        }

        return Fight is not null || IsOverLand(receiver.State, other.State) ? overOpen : Perceiving.Perceives(strengths, distanceCm, false, CurrentConditions());
    }

    // Whether the coarse ground leaves the line between two places clear; it does where it is not known.
    private bool IsOverLand(State from, State to) =>
        ground is null || !InWorld(from) || !InWorld(to) || Sightline.Clear(ground, from.XCm, from.ZCm, to.XCm, to.ZCm);

    // An other's strengths, with the load it carries (other.LoadKg): an own member and a shadow by the pace and ground
    // they carry (an own member's from its signature, see Copy); a bridge, a player on its way between two cells, still on the ground at its place
    // (firm outside the small world). Within AimedShot.ShowsForTurns turns of its last shot any of them runs, so a
    // shooter is never hidden by its pace.
    private ChannelStrengths StrengthsOf(Other other)
    {
        var bridge = !members.ContainsKey(other.PlayerId) && bridges.ContainsKey(other.PlayerId);
        var kind = !bridge ? (GroundKind)other.Ground
            : ground is not null && InWorld(other.State) ? ground.KindAt(other.State.XCm, other.State.ZCm)
            : GroundKind.Firm;
        var pace = TurnsSince(other.ShotTurn, Turn) < AimedShot.ShowsForTurns ? Pace.Run
            : bridge ? Pace.Still
            : (Pace)other.Pace;
        return FootSignature.Of(pace, kind, other.LoadKg);
    }

    // Whether a place lies within the small world, where the ground can be asked about it.
    private static bool InWorld(State state) => CoarseMap.Reaches(state.XCm, state.ZCm);

    // Where the others are told that a member is: as it sent, but in a fight whoever runs faces the way it runs (RunsAhead).
    private State ToldOf(Member member) =>
        Fight is not null && member.Condition.Body != BodyState.Downed && member.Previous is { } previous && member.LastTurn is { } last
            ? member.State with { HeadingCentiDegrees = (short)RunsAhead.Heading(previous.State, member.State, last - previous.Turn) }
            : member.State;

    private Other Copy(int playerId, Member member)
    {
        var (target, quality) = locks.TryGetValue(playerId, out var held) ? held : (0, 0);
        var copy = new Other(
            playerId,
            ToldOf(member),
            Place: member.Place,
            Helmet: (byte)member.Helmet,
            LockTarget: target,
            LockQuality: quality,
            Suit: (byte)member.Condition.Suit,
            Body: (byte)member.Condition.Body,
            ShotTurn: member.ShotTurn,
            ShotTarget: member.Outgoing?.Target ?? 0,
            ShotDamage: member.Outgoing?.Damage ?? 0,
            Pace: member.Signature?.Pace ?? 0,
            Ground: member.Signature?.Ground ?? 0,
            LoadKg: (byte)Math.Clamp(CarriedLoad.Kilograms(CarriedG(playerId)), 0, byte.MaxValue),
            HeardBy: HeardBy(member),
            Strolls: member.Strolls,
            Leaves: member.LeavesAt != 0,
            AimGoesAt: fighters.TryGetValue(playerId, out var he) ? he.GoesAt : 0);
        return WithDoing(copy, member);
    }

    // The other own players, the bridges and the shadows, each id once: an own player before a bridge, a bridge
    // before a shadow. A bridge faces as it sent, also at a run: it has no state before it to tell its way by (ToldOf).
    private Other[] Seen()
    {
        Other[] seen =
        [
            .. Copies,
            .. bridges.Select(b => new Other(
                b.Key,
                b.Value.State,
                Place: b.Value.Place,
                Helmet: (byte)b.Value.Helmet,
                Suit: (byte)b.Value.Condition.Suit,
                Body: (byte)b.Value.Condition.Body,
                ShotTurn: b.Value.ShotTurn,
                Hands: b.Value.Hands,
                Strolls: b.Value.Strolls,
                Leaves: b.Value.Leaves,
                LockTarget: b.Value.Fight.Marked,
                AimGoesAt: b.Value.Fight.AimGoesAt)),
            .. shadows.Values.SelectMany(s => s.Players),
        ];
        return [.. seen.DistinctBy(o => o.PlayerId)];
    }

    // Steps each lock once against its target as seen now; drops one whose target is gone, out of range or out of the aim. Every
    // marker is a member: a lock goes when its marker leaves or is released. In a fight the locks are the fighters', and grow there.
    private void StepLocks(Other[] seen)
    {
        if (Fight is not null)
        {
            return;
        }

        var byId = seen.ToDictionary(o => o.PlayerId);
        foreach (var (markerId, (targetId, quality)) in locks.ToList())
        {
            if (!byId.TryGetValue(targetId, out var target) || IsOutOfAim(target))
            {
                locks.Remove(markerId);
                continue;
            }

            var distance = DistanceCm(members[markerId].State, target.State);
            if (!SensorLock.InMarkRange(distance))
            {
                locks.Remove(markerId);
                continue;
            }

            if (locksCutByHit.Contains(markerId) || Behind(members[markerId].State, target.State.XCm, target.State.ZCm))
            {
                continue;
            }

            var movement = AimedShot.Shown(MovementOfOther(targetId), TurnsSince(target.ShotTurn, Turn));
            locks[markerId] = (targetId, SensorLock.Step(quality, movement, distance, (HelmetKind)target.Helmet));
        }
    }

    // How another player moves, as measured: a member by its client turns, a bridge as it moved when released, a shadow
    // by its track. A lock on it also counts its last shot (AimedShot.Shown).
    private Movement MovementOfOther(int playerId) =>
        members.TryGetValue(playerId, out var member) ? HowMoves(member)
        : bridges.TryGetValue(playerId, out var bridge) ? bridge.Movement
        : tracks[playerId].Movement;

    // In a fight he is the fighter that is said, else one who is cold and as hurt as his condition says.
    private void Add(int playerId, Member member, FighterSaved? he = null)
    {
        if (!members.TryAdd(playerId, member))
        {
            throw new InvalidOperationException($"Player {playerId} is already in the cell.");
        }

        // What was asked in the turn before it came may be from before its fall was booked, by the server it came from.
        member.LedgerFrom = Turn + 1;
        BeginsToFight(playerId, member, he ?? Cold(member.Condition));
        Decide(playerId, member);
        bridges.Remove(playerId);
        bridgeRefusals.Remove(playerId);
        expected.Remove(playerId);
        savedPlayers.Remove(playerId);
        DecidePerceiving();
    }

    /// <summary>A shadowed player's states as they came, a server turn each, and the movement they show.</summary>
    private sealed class ShadowTrack(Movement movement)
    {
        // The states from the newest that is at least ShadowSpeedSpanTurns old up to the latest, oldest first.
        private readonly List<(State State, uint Turn)> samples = [];

        /// <summary>How it moves; until a second of it has come, the movement it started with.</summary>
        public Movement Movement { get; private set; } = movement;

        /// <summary>Takes a state that came at a server turn; one at the same turn as the last, or older, is ignored.</summary>
        public void Take(State state, uint turn)
        {
            if (samples.Count > 0 && turn <= samples[^1].Turn)
            {
                return;
            }

            AddToWay(samples, state, turn, ShadowSpeedSpanTurns);
            var (oldest, since) = samples[0];
            if (turn - since >= ShadowSpeedSpanTurns)
            {
                Movement = Signature.MovementFromSpeed(SpeedOverTurns(oldest, state, turn - since));
            }
        }
    }

    /// <summary>
    /// The client turns a player's steps may still be credited with, kept in client turns times
    /// <see cref="ServerTurnsPerSecond"/> so it stays whole: it grows by <see cref="Protocol.Protocol.ClientTurnsPerSecond"/>
    /// such units a server turn, up to <see cref="StepCheck.MaxStepClientTurns"/> and <see cref="ClockSlackClientTurns"/>
    /// client turns, and starts full at the server turn it is made at.
    /// </summary>
    private sealed class TurnCredit(uint turn)
    {
        private const uint UnitsPerClientTurn = ServerTurnsPerSecond;
        private const uint Full = (StepCheck.MaxStepClientTurns + ClockSlackClientTurns) * UnitsPerClientTurn;

        private uint units = Full;
        private uint filledAt = turn;

        /// <summary>The whole client turns there is credit for at the server <paramref name="serverTurn"/>.</summary>
        public uint Available(uint serverTurn)
        {
            if (serverTurn > filledAt)
            {
                var grown = ((ulong)(serverTurn - filledAt) * Protocol.Protocol.ClientTurnsPerSecond) + units;
                units = (uint)Math.Min(grown, Full);
                filledAt = serverTurn;
            }

            return units / UnitsPerClientTurn;
        }

        /// <summary>Spends credit for <paramref name="clientTurns"/> turns, no more than <see cref="Available"/> gave.</summary>
        public void Spend(uint clientTurns) => units -= Math.Min(units, clientTurns * UnitsPerClientTurn);
    }

    /// <summary>One player's refusals: the put-back and log rates.</summary>
    private sealed class RefusalLog
    {
        // The server turns of the refusals within the log window, oldest first, the turn of the last put-back, and of the
        // last log line.
        private readonly Queue<uint> refusedAt = [];
        private uint? putBackAt;
        private uint? loggedAt;

        /// <summary>
        /// Counts a refusal at the server <paramref name="turn"/>: whether to put the player back now to the last good
        /// state, <paramref name="good"/> (none when there is no good state), and whether the refusal is to be logged,
        /// which is at the third within <see cref="RefusalWindowTurns"/> turns and then at most once in that many turns.
        /// </summary>
        public StepRefusal Refuse(StepVerdict verdict, uint turn, int playerId, PutBack? good)
        {
            while (refusedAt.TryPeek(out var oldest) && turn - oldest >= RefusalWindowTurns)
            {
                refusedAt.Dequeue();
            }

            refusedAt.Enqueue(turn);
            PutBack? putBack = null;
            if (good is not null && (putBackAt is not { } sent || turn - sent >= PutBackEveryTurns))
            {
                putBackAt = turn;
                putBack = good;
            }

            int? logCount = null;
            if (refusedAt.Count >= RefusalsBeforeLog && (loggedAt is not { } logged || turn - logged >= RefusalWindowTurns))
            {
                loggedAt = turn;
                logCount = refusedAt.Count;
            }

            return new StepRefusal(playerId, verdict, putBack, logCount);
        }
    }

    private sealed partial class Member(State state, uint? lastTurn, byte place, HelmetKind helmet, Condition condition, uint shotTurn, TurnCredit credit)
    {
        private readonly Dictionary<byte, SenseMemory> memories = [];
        private readonly Dictionary<int, SenseMemory> others = [];
        private HashSet<int> perceived = [];

        /// <summary>The client turns this member's steps may still be credited with.</summary>
        public TurnCredit Credit { get; } = credit;

        /// <summary>The suit and the body. In a world with a fight a copy of what its fighter says, which <see cref="Mirror"/> alone writes.</summary>
        public Condition Condition { get; set; } = condition;

        /// <summary>The server turn of the last shot fired, 0 for none.</summary>
        public uint ShotTurn { get; set; } = shotTurn;

        /// <summary>What each sensor of the world noticed at the last verdict; never null once the member is added.</summary>
        public SensorNotice[] Sensors { get; set; } = [];

        /// <summary>The member's own pace, ground and channel strengths at the last verdict; null only before the member is added.</summary>
        public OwnSignature? Signature { get; set; }

        /// <summary>The memory this member has of one sensor; empty until the sensor first decides on it, and gone with the member.</summary>
        public SenseMemory MemoryOf(byte sensorId)
        {
            if (!memories.TryGetValue(sensorId, out var memory))
            {
                memory = new SenseMemory();
                memories[sensorId] = memory;
            }

            return memory;
        }

        /// <summary>Whether this member perceived the other at the last verdict.</summary>
        public bool Perceives(int otherId) => perceived.Contains(otherId);

        /// <summary>Takes the others this member perceives at a verdict, by id; they hold until the next.</summary>
        public void Perceive(HashSet<int> otherIds) => perceived = otherIds;

        /// <summary>The memory this member has of one other; empty until it first decides on it, and gone with the member.</summary>
        public SenseMemory MemoryOfOther(int otherId)
        {
            if (!others.TryGetValue(otherId, out var memory))
            {
                memory = new SenseMemory();
                others[otherId] = memory;
            }

            return memory;
        }

        /// <summary>Drops the memory of one other and its place in the last verdict, at once.</summary>
        public void Forget(int otherId)
        {
            others.Remove(otherId);
            perceived.Remove(otherId);
        }

        /// <summary>Drops the memory of every other that is not among <paramref name="inReach"/>.</summary>
        public void Forget(HashSet<int> inReach)
        {
            foreach (var id in others.Keys.Where(id => !inReach.Contains(id)).ToList())
            {
                others.Remove(id);
            }
        }

        /// <summary>The damage of the hits that landed since the last tick.</summary>
        public int HitDamage { get; set; }

        /// <summary>A shot fired since the last tick at a shadow: the target, the damage and the server it came from.</summary>
        public (int Target, int Damage, int Server)? Outgoing { get; set; }

        public State State { get; private set; } = state;

        public uint? LastTurn { get; private set; } = lastTurn;

        /// <summary>The preset place number, counted from 1; 0 when it is not known.</summary>
        public byte Place { get; } = place;

        /// <summary>The helmet the player wears.</summary>
        public HelmetKind Helmet { get; } = helmet;

        /// <summary>The ids of the crates it carries, in the order it took them.</summary>
        public List<int> Carried { get; } = [];

        /// <summary>The ore it carries: this cell's copy of the ledger's.</summary>
        public int Ore { get; set; }

        /// <summary>Its cells in Wh: this cell's copy of the ledger's.</summary>
        public long CellsWh { get; set; }

        /// <summary>The turn this cell last changed that copy itself, or took it from another cell; null before the first.</summary>
        public uint? HoldingsAt { get; set; }

        /// <summary>The ore and the cells it was last told; none before the first.</summary>
        public (int Ore, long CellsWh) HoldingsTold { get; set; }

        /// <summary>The ids in its locker it was last told while in town; null when it is not in town, or before the first.</summary>
        public int[]? LockerTold { get; set; }

        /// <summary>The outpost it was last told while in town; null when it is not in town, or before the first.</summary>
        public OutpostNow? OutpostTold { get; set; }

        /// <summary>Whether it has just come into the world, and is to be told of the order if that is outside town.</summary>
        public bool OrderToTell { get; set; }

        /// <summary>The turn it was last told that no shot is fired in town; null before the first.</summary>
        public uint? BarredToldAt { get; set; }

        /// <summary>What it has in the seventeen places, and its one move under way.</summary>
        public Gear Gear { get; } = new();

        /// <summary>Whether its last taken state wanted the lamp on, here or on the server it came from.</summary>
        public bool Lamp { get; set; }

        /// <summary>The server turn its last state was taken in.</summary>
        public uint HeardAt { get; private set; }

        /// <summary>The lamp and the charges <see cref="DrawLamps"/> last sent it; null before the first.</summary>
        public (int Lamp, int[] ChargesWh)? LampSent { get; set; }

        /// <summary>Whether its last taken state wanted to work.</summary>
        public bool Working { get; private set; }

        /// <summary>The way its last taken state wanted, as a byte, which may not be a way; safe (0) before the first.</summary>
        public byte WantedWay { get; private set; }

        /// <summary>The step it worked in the last counted turn; null when it did not work.</summary>
        public WorkStep? WorkingStep { get; set; }

        /// <summary>Whether it worked, and why held work paused, at the last counted turn.</summary>
        public (bool Working, JobPause Pause) JobState { get; set; }

        /// <summary>
        /// The job <see cref="Cell.Work"/> last sent it; nothing done, not working, no pause, safe, the full silo before the first.
        /// </summary>
        public JobNow JobSent { get; set; } = new(0, 0, false, (byte)JobPause.None, (byte)WorkWay.Safe, Gametest.Logic.Work.Silo.Ore);

        /// <summary>The turn its alarm falls silent; it sounds while the turn is before this; 0, none, when it joins (Ruling 8).</summary>
        public uint AlarmUntil { get; set; }

        /// <summary>Why its last ask to do it all safely was refused or its run stopped; none after an accepted ask or a turn worked by hand.</summary>
        public SafelyReason SafelyWhy { get; set; }

        /// <summary>Whether its last taken state said that it strolls when it walks (<see cref="PlayerState.Strolls"/>).</summary>
        public bool Strolls { get; set; }

        /// <summary>Takes the lamp, the wish to work, the wanted way and the word of the stroll of a state taken in a server turn.</summary>
        public void Hear(bool lamp, bool working, byte way, bool strolls, uint turn)
        {
            Strolls = strolls;
            Lamp = lamp;
            Working = working;
            WantedWay = way;
            HeardAt = turn;
        }

        /// <summary>The refusals of this member's steps.</summary>
        public RefusalLog Refusals { get; } = new();

        /// <summary>The state before <see cref="State"/>, from an earlier client turn; null until there is one.</summary>
        public (State State, uint Turn)? Previous { get; private set; }

        /// <summary>
        /// The most it moved between two states that came one after the other, of all that have come since the last run of the fight; null
        /// when none has. So a step that is followed by a stop in the same turn is seen, which <see cref="Previous"/> does not show.
        /// Whoever is farther than <see cref="AimHoldsWithinCm"/> from <see cref="AimBeganAt"/> has moved, however small his ways were.
        /// </summary>
        public Movement? MostMoved { get; private set; }

        /// <summary>Where it stood when the aim it takes began; null without one.</summary>
        public State? AimBeganAt { get; set; }

        /// <summary>Whether it has come here with an aim, and the fight has not been run since.</summary>
        public bool HasBroughtAim { get; set; }

        /// <summary>It has come here with an aim that began on another server. A step it took on its way is one of the turn that comes.</summary>
        public void BringsAim(State began)
        {
            HasBroughtAim = true;
            AimBeganAt = began;
            if (DistanceCm(began, State) > AimHoldsWithinCm)
            {
                MostMoved = Movement.Walking;
            }
        }

        /// <summary>Whether two states of it tell here how it moves. Of one that has just come, or stood up, they do not yet.</summary>
        public bool ShowsHowItMoves => Previous is not null;

        /// <summary>The turn's fight has asked how it moved: what comes from now on is the next turn's.</summary>
        public void ForgetMostMoved() => MostMoved = null;

        /// <summary>
        /// Takes a state at a client turn no older than <see cref="LastTurn"/>. The current state becomes the previous
        /// one when the turn is newer; a state again at the same turn only replaces the current one.
        /// </summary>
        /// <param name="state">The state.</param>
        /// <param name="turn">The client turn it is from.</param>
        /// <param name="over">
        /// How many client turns the step to it was judged to take (<see cref="Judge"/>), for <see cref="MostMoved"/>. A step in no time
        /// at all took one.
        /// </param>
        public void Take(State state, uint turn, uint over)
        {
            var moved = Logic.Signature.MovementFromSpeed(SpeedCmPerSecond(State, state, Math.Max(over, 1)));
            if (moved == Movement.Still && AimBeganAt is { } began && DistanceCm(began, state) > AimHoldsWithinCm)
            {
                moved = Movement.Walking;
            }

            MostMoved = MostMoved is { } most && most > moved ? most : moved;
            if (LastTurn is { } last && turn > last)
            {
                Previous = (State, last);
            }

            LastTurn = turn;
            State = state;
        }
    }
}

/// <summary>
/// An aimed shot that was fired (<see cref="Cell.Fire"/>) or taken from a shooter's copy
/// (<see cref="Cell.SetShadows"/>): the shooter, the target, the damage, and the target's condition after the hit;
/// null when the target is on another cell, which applies it.
/// </summary>
public sealed record Shot(int Shooter, int Target, int Damage, Condition? Condition);

/// <summary>
/// What <see cref="Cell.TryUseAbility"/> made of a press: the refusal, or <see cref="ThingRefusal.None"/> with the
/// kind of the tool in hand and the ability pressed (a refusal names a crate and no ability). A heard press names the
/// silo's disturbance that was counting as it came (<paramref name="Counting"/>, none when none was) and whether the
/// press answered it (<paramref name="Answered"/>).
/// </summary>
public readonly record struct AbilityPress(
    ThingRefusal Refusal,
    ThingKind Tool,
    ToolAbility Ability,
    DisturbanceKind Counting = DisturbanceKind.None,
    bool Answered = false);

/// <summary>What <see cref="Cell.Update"/> made of a player's state.</summary>
public enum UpdateResult
{
    /// <summary>A member's state was taken.</summary>
    Updated,

    /// <summary>An older turn, or a player that is neither a member nor expected.</summary>
    Ignored,

    /// <summary>An expected player became a member with this state.</summary>
    TakenUp,

    /// <summary>A member's step was refused by the ground: its state is not applied.</summary>
    Refused,
}

/// <summary>
/// A refused step: the player, the verdict, the <see cref="PutBack"/> to send now (null when one went in the last
/// turn), and how many refusals the last 100 turns hold when this one is to be logged (null when it is not).
/// </summary>
public sealed record StepRefusal(int PlayerId, StepVerdict Verdict, PutBack? PutBack, int? LogCount);

/// <summary>
/// What a cell made of a member's <see cref="PickUp"/>, <see cref="PutDown"/> or <see cref="GiveThing"/>: the booking
/// to send to the ledger, or why it is refused. Both empty: the player is not a member, and nothing is answered.
/// </summary>
public readonly record struct ThingAction(BookRequest? Booking, ThingRefusal Refusal)
{
    /// <summary>Nothing to book and nothing to answer.</summary>
    public static ThingAction Ignored => default;

    /// <summary>A refusal.</summary>
    public static ThingAction Refused(ThingRefusal refusal) => new(null, refusal);
}

internal enum ThingMove
{
    PickUp,
    PutDown,
    Give,
    ToLocker,
    FromLocker,
    Deposit,
    Withdraw,
    ToBox,
    FromBox,
    Away,
}

// A booking on its way: its key, the move, who acts, who gets it (the actor for a pick-up) and where it goes down.
internal sealed record PendingThing(string Key, ThingMove Move, int Actor, int Receiver, int XCm, int ZCm)
{
    // Whether the actor gives the thing away, and whether the receiver gets it into its hands.
    public bool Gives => Move is ThingMove.PutDown or ThingMove.Give or ThingMove.ToLocker or ThingMove.Deposit or ThingMove.ToBox or ThingMove.Away;

    public bool Gains => Move is ThingMove.PickUp or ThingMove.Give or ThingMove.FromLocker or ThingMove.Withdraw or ThingMove.FromBox;

    // Whether it changes what is on the actor's account too.
    public bool AtBank => Move is ThingMove.Deposit or ThingMove.Withdraw;
}
