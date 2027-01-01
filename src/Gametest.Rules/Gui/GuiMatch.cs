using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// The quiet screen in the match: what the client knows made into what the screen needs. What the client is not told is
/// left out and never guessed: how far a comrade has come with their step, in which way, and how long their countdown
/// has left.
/// </summary>
public static partial class GuiMatch
{
    /// <summary>How long new abilities stand unfolded, and how long a touch of X is answered, in milliseconds.</summary>
    public const int ChangedForMs = 2000;

    /// <summary>
    /// How near another player is that one sees without being told: closer than this no line says that they see one. It
    /// is the game's own word for near, where everybody is always noticed, twice over.
    /// </summary>
    public const int BesideCm = 2 * Perceiving.NearCm;

    /// <summary>The keys that no card names.</summary>
    public static IReadOnlyList<(string Key, string Does)> OtherKeys { get; } = [("Mouse", "Left: look round. Right: turn. Click: aim or choose"), ("B", "Backpack"), ("L", "Lamp on or off"), ("Tab", "Aim at the nearest"), (GuiNow.PaceKey, "Jog or walk"), ("R", "Give the next thing"), ("H", "Take out the next tool"), ("T", "Ask your comrade to come along, or to stay"), ("V", "Look over the shoulder; hold for the other"), ("F3", "The old screen")];

    /// <summary>What the screen needs, from what the client knows.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <returns>The state for <see cref="GuiNow.Of"/>.</returns>
    public static GuiState StateOf(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (sees.Word is { Kind: WordKind.Connecting or WordKind.MakingGround or WordKind.Lost } waits)
        {
            return Outside(sees, waits);
        }

        // A server that is silent tells of no one: who saw or aimed a while ago may not any longer. One who is down can do
        // nothing here.
        var lies = Lies(sees);
        var state = lies ? Lying(sees, Own(sees)) : sees.Suit?.Body == BodyState.Downed ? JustUp(sees, Own(sees)) : WithWhatToDo(sees, Own(sees));
        if (lies)
        {
            // The server tells of the fall, of the logout and of the box that it shuts in messages of their own.
            state = state with { Leaving = null, Beside = null, HeldSlot = null, ThrowsAway = null };
        }

        if (state.Distress is not null || state.Trial is not null)
        {
            // Nobody who lies there can follow an advice, and nothing more can happen to them: what notices or aims at them, and
            // what they have in the hands, is not told. What they hear is.
            return sees.Word?.Kind == WordKind.Silent ? state : state with { Heard = HeardOf(sees) };
        }

        state = sees.Word?.Kind == WordKind.Silent ? state : state with { Notice = NoticeOf(sees), Heard = HeardOf(sees), Unnoticed = UnnoticedOf(sees), AimedAt = AimedAtOf(sees), Target = TargetOf(sees) };
        var answers = GuiNow.OneAnswers(state);
        state = state with { OneIsBurst = !lies && !answers && IsBurst(sees, state.Target) };
        return state with { InHand = InHandOf(sees, state.OneIsBurst, answers ? null : state.Target) };
    }

    // What the player can do where they stand, and what counts down there.
    private static GuiState WithWhatToDo(ClientSees sees, GuiState own) => own with
    {
        Town = TownOf(sees),
        Goal = GoalOf(sees),
        NobodyBuys = NobodyBuys(sees),
        Thing = ThingNear(sees)?.Recipe,
        Backpack = BackpackOf(sees),
        OwnBackpack = OwnBackpackOf(sees),
        Silo = SiloOf(sees),
        Comrade = ToGive(sees) is { } gives ? new(gives.To.Place, CellThings.KindOf(gives.Thing.Recipe)) : null,
        Countdown = CountdownOf(sees),
    };

    // What is the player's own wherever they are.
    private static GuiState Own(ClientSees sees)
    {
        var slots = SlotsOf(sees);
        var isEmpty = slots.Count == 0 && BoxOf(sees).Count == 0;
        ThingCarried[] things = [.. InBag(sees)];
        var inBag = BagSlotHere.Of(slots, things, sees.LampThingId);
        return new GuiState
        {
            InHandChanged = sees.NowMs - sees.InHandChangedAtMs < ChangedForMs,
            Carried = [.. sees.Carried.Select(c => new Carried(c.Recipe, c.Place, c.ChargeWh))],
            Slots = inBag,
            ChosenSlot = sees.BagOpen && !isEmpty ? Choose(sees, null) : null,
            Beside = BesideOf(sees),
            HeldSlot = sees.BagOpen && sees.HeldSpot is { } held && LiesAt(sees, held) is not null ? held : null,
            ThrowsAway = sees.BagOpen && sees.AskedSpot is { } asked && GoesAway(sees, asked) is { } goes ? BagSlotHere.Of([goes], things)[0] : null,
            Coming = ComingOf(sees),
            BagOpen = sees.BagOpen || TownOf(sees) is { Open: true },
            Ore = sees.Ore,
            CellsWh = sees.CellsWh,
            Zone = sees.Zone,
            Evening = sees.Evening,
            Clock = sees.Clock,
            ComradeSays = sees.ComradeSays,
            AlarmSounds = sees.Job?.Alarm ?? false,
            Marked = sees.Marked,
            MarkedIsInReach = IsInReach(sees, sees.Marked),
            Conditions = Conditions.Of(sees.Night, sees.Weather),
            Word = sees.Word,
            KeysElsewhere = sees.KeysElsewhere,
            IsHeard = sees.IsHeard,
            E = sees.E,
            CanHandOver = sees.CanHandOver,
            Suit = sees.Suit is { } suit && sees.Fight is not null ? suit with { Cover = sees.OwnCover } : sees.Suit,
            InFight = sees.Fight is not null,
            Leaving = sees.Leaving,
            Lamp = LampOf(sees),
            Walks = sees.Pace?.Walks,
            PaceChanged = sees.NowMs - sees.Pace?.ChangedAtMs < ChangedForMs,
            OtherKeys = OtherKeys,
        };
    }

    /// <summary>The marked thing within reach of a hand, else the nearest, or null; a backpack that somebody left is no thing to pick up (<see cref="BackpackOf"/>).</summary>
    /// <param name="sees">What the client knows.</param>
    public static (int Id, CrateRecipe Recipe)? ThingNear(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var id = NearestThing(sees);
        return id == 0 || Backpacks.Is(id) ? null : RecipeOf(sees.Things.First(t => t.Id == id).Recipe) is { } recipe ? (id, recipe) : null;
    }

    private static int NearestThing(ClientSees sees) => MarkedThing(sees) ?? ThingPick.NearestCrate(sees.Things, sees.XCm, sees.ZCm, Cell.PickUpReachCm, [.. sees.Carried.Select(c => c.Id)]);

    /// <summary>
    /// The player within reach whose step at the silo can need a tool that lies in the bag, and the tool; null when nobody would
    /// want one, and never him who keeps watch, who takes nothing. A tool that they are seen to have in the hands they need not. What lies in their bag no one tells: the tool is offered then too.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    public static (OtherSeen To, ThingCarried Thing)? ToGive(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var id = ThingPick.NearestPlayer(sees.Others.Where(o => o.Place is not (0 or Watch.Place)).Select(o => (o.Id, o.XCm, o.ZCm)), sees.XCm, sees.ZCm);
        return sees.Others.FirstOrDefault(o => o.Id == id) is { } to && Within(sees, to.XCm, to.ZCm, Cell.GiveReachCm)
            && WantedBy(to, sees.Job) is { } wanted && InBagOf(sees, wanted) is { } thing ? (to, thing) : null;
    }

    // The tool that answers what can happen in the step that a player is at, unless it is in their hands. In which way they
    // work is not told: it can happen in the fast way, if in any.
    private static ThingKind? WantedBy(OtherSeen other, JobNow? job)
    {
        if (other.AtStep is not { } step)
        {
            return null;
        }

        var comes = job?.Job == (byte)JobKind.Repair ? Disturbances.ForLockRepair(step, WorkWay.Fast) : Disturbances.ForSilo(step, WorkWay.Fast);
        var tool = comes is null ? (ThingKind?)null : ToolAbilities.ToolOf(DisturbanceText.Answer(comes.Kind, Silo.Numbers));
        return (tool, other.Hands) is (ThingKind.Tool, HandsHold.Tool) or (ThingKind.Torch, HandsHold.Torch) ? null : tool;
    }

    /// <summary>
    /// The thing chosen in the bag, which E puts in the hand or on: the first of the chosen slot, or of the first that is filled when nothing lies
    /// in that one. Null for an empty bag, where the slot has ore, and when what is chosen lies beside the bag.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    public static ThingCarried? ChosenIn(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return SlotsOf(sees).FirstOrDefault(s => s.Index == Choose(sees, null)) is { Ids: [var first, ..] } ? InBag(sees).First(c => c.Id == first) : null;
    }

    /// <summary>
    /// The square that is chosen when the pointer is somewhere, in the bag or beside it: the one under it when something lies there,
    /// else the choice stays. A choice whose square has been emptied goes to the first that is filled on the same side, and to the
    /// other side when none is; to be kept there it is asked for again, else what comes to lie in the old one takes it back.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="at">The square under the pointer, or null for none.</param>
    /// <returns>The square; where nothing lies the one before.</returns>
    public static int Choose(ClientSees sees, int? at)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var filled = FilledOf(sees);
        return at is { } pointed && filled.Contains(pointed) ? pointed
            : filled.Count == 0 || filled.Contains(sees.ChosenSlot) ? sees.ChosenSlot
            : filled.Where(f => Spots.IsInBag(f) == Spots.IsInBag(sees.ChosenSlot)).Append(filled[0]).First();
    }

    /// <summary>The filled square before or after the chosen one, which the wheel goes to: the bag's and then those beside it. The ends stay where they are.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="up">Whether the wheel was rolled up.</param>
    /// <returns>The slot; for an empty bag the one before.</returns>
    public static int ChooseNext(ClientSees sees, bool up)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var filled = FilledOf(sees);
        return filled.Count == 0 ? sees.ChosenSlot : filled[Math.Clamp(filled.IndexOf(Choose(sees, null)) + (up ? -1 : 1), 0, filled.Count - 1)];
    }

    /// <summary>The tool of a kind in the bag, or null.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="kind">The kind.</param>
    public static ThingCarried? InBagOf(ClientSees sees, ThingKind kind)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return InBag(sees).FirstOrDefault(c => CellThings.KindOf(c.Recipe) == kind);
    }

    /// <summary>The tool whose ability answers what counts now, else the one that the step at hand can need; null for neither.</summary>
    /// <param name="state">The screen's state.</param>
    public static ThingKind? ToolWanted(GuiState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var kind = state.Countdown?.Kind ?? (state.Silo is { Finished: false } silo ? silo.CanHappen?.Kind : null);
        return kind is DisturbanceKind.LockCountdown or DisturbanceKind.CasingBinds
            ? ToolAbilities.ToolOf(DisturbanceText.Answer(kind.Value, Silo.Numbers))
            : null;
    }

    /// <summary>The way the wheel goes to: up is faster and louder, down slower and quieter, and the ends stay.</summary>
    /// <param name="way">The way now.</param>
    /// <param name="up">Whether the wheel was rolled up.</param>
    public static WorkWay WheelTo(WorkWay way, bool up) => (way, up) switch
    {
        (WorkWay.Quiet, true) or (WorkWay.Fast, false) => WorkWay.Safe,
        (_, true) => WorkWay.Fast,
        _ => WorkWay.Quiet,
    };

    /// <summary>From which side a place is, as the player looks.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="xCm">The place's east position in centimetres.</param>
    /// <param name="zCm">The place's south position in centimetres.</param>
    public static GuiSide SideOf(ClientSees sees, int xCm, int zCm)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var (dx, dz) = ((double)xCm - sees.XCm, (double)zCm - sees.ZCm);
        var (sin, cos) = Math.SinCos(sees.LooksDegrees * Math.PI / 180.0);
        var (ahead, right) = ((dx * sin) - (dz * cos), (dx * cos) + (dz * sin));
        return Math.Abs(ahead) >= Math.Abs(right) ? (ahead >= 0 ? GuiSide.Ahead : GuiSide.Behind) : right > 0 ? GuiSide.Right : GuiSide.Left;
    }

    // In a fight the weapon is there also while nobody is marked, so that the key can say so; but a tool in hand has 1 then, and
    // a server that is silent hears of no shot.
    private static bool IsBurst(ClientSees sees, Target? target) =>
        sees.Fight is not null && sees.Word?.Kind != WordKind.Silent && (target is not null || sees.Carried.All(c => c.Place != GearPlace.Tool));

    // The tool's own, or the shot: in a fight the weapon's two, else the aimed shot while someone is marked and 1 answers nothing. Today neither needs a weapon.
    private static IReadOnlyList<AbilityNow> InHandOf(ClientSees sees, bool burst, Target? target)
    {
        if (burst)
        {
            var (fight, figures) = (sees.Fight!, sees.Fight!.Figures);
            var one = GuiWords.ControlledBurst(NotBefore(sees, Cools(FightAbility.ControlledBurst)), GuiWords.HarmOf(figures.Abilities[FightAbility.ControlledBurst], figures)) with { HandsBusy = sees.HandsBusy };
            return figures.Of(FightAbility.CoveringFire) is not { } cover ? [one]
                : [one, GuiWords.CoveringFire(NotBeforeBack(sees, Cools(FightAbility.CoveringFire)), cover.OnlyWalksTurns * TurnClock.TurnMilliseconds / 1_000.0, GuiWords.HarmOf(cover, figures)) with { HandsBusy = sees.HandsBusy }];

            int Cools(FightAbility ability) => (int)Math.Ceiling(fight.SecondsLeft(ability, sees.NowMs));
        }

        if (target is not null && sees.Fight is null)
        {
            var turns = (sees.NowMs - sees.ShotAtMs) / TurnClock.TurnMilliseconds;
            var cools = GearText.SecondsLeft((int)Math.Max(0, AimedShot.CooldownTurns - Math.Min(turns, AimedShot.CooldownTurns)), 0);
            return [GuiWords.AimedShot(NotBefore(sees, cools)) with { HandsBusy = sees.HandsBusy }];
        }

        return sees.Carried.FirstOrDefault(c => c.Place == GearPlace.Tool) is { } tool ? GuiWords.AbilitiesOf(CellThings.KindOf(tool.Recipe)) : [];
    }

    // Nor before one who has just come back may shoot.
    private static int NotBeforeBack(ClientSees sees, int cools) => Math.Max(cools, sees.Leaving?.ReadyInSeconds ?? 0);

    // Nor, for 1, just after it was pressed for a countdown.
    private static int NotBefore(ClientSees sees, int cools)
    {
        cools = NotBeforeBack(sees, cools);
        return sees.NowMs - sees.OneSpentAtMs < NumberKeys.AfterCountdownMs ? Math.Max(1, cools) : cools;
    }

    private static Target? TargetOf(ClientSees sees) =>
        sees.Others.FirstOrDefault(o => o.Id == sees.TargetId && o.Place != 0) is { } marked ? new(marked.Place, sees.AimPercent) { Cover = sees.Fight is null ? Covered.Open : sees.TargetCover } : null;

    private static Coming? ComingOf(ClientSees sees)
    {
        if (sees.MovingId == 0 || sees.Carried.FirstOrDefault(c => c.Id == sees.MovingId) is not { } moving)
        {
            return null;
        }

        // At least 1 s while it is under way: the count can reach 0 a moment before the server's last word on it.
        var left = Math.Max(1, GearText.SecondsLeft(sees.MovingTurnsLeft, Math.Max(0, sees.KnownToMs - sees.MovingAtMs)));
        return new Coming(CellThings.KindOf(moving.Recipe), left)
        {
            To = sees.MovingTo,
            Swaps = sees.MovingTo != GearPlace.None && sees.Carried.Any(c => c.Id != moving.Id && c.Place == sees.MovingTo),
        };
    }

    private static SiloHere? SiloOf(ClientSees sees)
    {
        if (!JobText.Shows(sees.HasSilo, sees.XCm, sees.ZCm))
        {
            return null;
        }

        var job = sees.Job ?? new JobNow(0, 0, false, 0, Step: 0, DoneSteps: 0);
        var kind = job.Job == (byte)JobKind.Repair ? JobKind.Repair : JobKind.Breaching;
        var steps = kind == JobKind.Repair ? LockRepair.Steps : Silo.Steps;
        var at = JobText.StepOf(job);

        // At work it is the server's way that counts; before it, the one the player has chosen.
        var way = job.Working && WorkWays.IsWay(job.Way) ? (WorkWay)job.Way : sees.WayWanted;
        var step = at < steps.Count ? steps[at] : null;
        return WithWork(sees, job, new SiloHere(at, way, job.Ore)
        {
            Job = kind,
            Numbers = NumbersOf(job, kind),
            SecondsDone = step is null ? 0 : SecondsDone(sees, job, step, way),
            BreaksLock = kind == JobKind.Breaching && job.LockNow is not null && (step?.Breaks(way) ?? false),
            NeedsTwo = job.Step is not null && step is { Hands: > 1 } && !job.Working,
            Party = PartyOf(sees, job),
            SomeoneHears = SomeoneHears(sees, step),
        });
    }

    private static bool SomeoneHears(ClientSees sees, JobStep? step) => step is not null && sees.Others.Any(o => Safely.Hears(step, o.XCm, o.ZCm));

    private static Party? PartyOf(ClientSees sees, JobNow job) =>
        job.Step is null ? null : new Party(JobText.DoneOf(job), job.OthersOn, sees.Others.Any(o => JobText.Shows(true, o.XCm, o.ZCm))) { InReach = sees.Others.Any(o => Silo.InReach(o.XCm, o.ZCm)) };

    // How the work stands: who holds it, what holds it up, and what it has brought.
    private static SiloHere WithWork(ClientSees sees, JobNow job, SiloHere silo) => silo with
    {
        Working = job.Working,
        Pause = Silo.InReach(sees.XCm, sees.ZCm) ? (JobPause)job.Pause : JobPause.OutOfReach,
        BegunByOther = job.OtherHand,
        Phase = job.DisturbanceElsewhere ? DisturbancePhase.Ahead : (DisturbancePhase)job.DisturbancePhase,
        ByItself = job.Safely,
        HeldForYou = sees.HoldsOn,
        Holds = job.Carried,
        Inside = job.Inside,
        Lock = job.LockNow is { } now && job.LockMax >= 1 ? new Durability(Math.Clamp(now, 0, job.LockMax), job.LockMax) : null,
    };

    // While the silo is opened its lock is as worn as the server says; the repair's countdown follows the silo's own
    // figure, however broken the lock is.
    private static SiloNumbers NumbersOf(JobNow job, JobKind kind) => kind == JobKind.Breaching && job is { LockNow: { } now, LockMax: >= 1 }
        ? new(100 - (Math.Clamp(now, 0, job.LockMax) * 100 / job.LockMax), Silo.Numbers.CasingWallMm)
        : Silo.Numbers;

    // The share that is done stays when the way is changed, as the server keeps it.
    private static int SecondsDone(ClientSees sees, JobNow job, JobStep step, WorkWay way)
    {
        var told = WorkWays.IsWay(job.Way) ? (WorkWay)job.Way : way;
        var (seconds, wanted) = (step.In(told).Seconds, step.In(way).Seconds);
        return JobText.SecondsDone(job.TurnsIntoStep, job.Working, Math.Max(0, sees.KnownToMs - sees.JobAtMs), seconds) * wanted / seconds;
    }

    // A step that someone else has begun counts in their way, which no one else is told, and so does any other step.
    private static Countdown? CountdownOf(ClientSees sees)
    {
        if (sees.Job is not { } job || job.DisturbancePhase != (byte)DisturbancePhase.Counting || !JobText.Shows(sees.HasSilo, sees.XCm, sees.ZCm))
        {
            return null;
        }

        var kind = (DisturbanceKind)job.Disturbance;
        if (job.DisturbanceElsewhere || job.OtherHand || !WorkWays.IsWay(job.Way))
        {
            return new Countdown(kind, null) { Comrades = true };
        }

        var (step, way) = (JobText.StepOf(job), (WorkWay)job.Way);
        var steps = job.Job == (byte)JobKind.Repair ? LockRepair.Steps : Silo.Steps;
        var comes = job.Job == (byte)JobKind.Repair ? Disturbances.ForLockRepair(step, way) : Disturbances.ForSilo(step, way);
        return comes is null ? null : new Countdown(kind, DisturbanceText.SecondsLeft(
            comes.EndTurn(steps[step].In(way).Seconds, 10), job.TurnsIntoStep, job.Working, Math.Max(0, sees.KnownToMs - sees.JobAtMs)));
    }

    // A player comes before a buoy, but not one who stands beside: that they see one is seen on them. Where there is an outpost
    // or a silo the others are there to work together, and that a comrade hears one is no danger: it is not said. The server
    // does not tell who belongs together, so this is as far as the client can know it. That somebody aims is always said.
    private static Notice? NoticeOf(ClientSees sees)
    {
        var player = sees.Others
            .Where(o => !(sees.HasOutpost || sees.HasSilo) && o.Place != 0 && o.Notices is Perception.Seen or Perception.Heard && !Within(sees, o.XCm, o.ZCm, BesideCm))
            .OrderByDescending(o => o.Notices)
            .ThenBy(o => o.Place)
            .FirstOrDefault();
        if (player is not null)
        {
            return new(NoticedBy.Player, player.Place, player.Notices == Perception.Seen ? Channels.Light : Channels.Sound, SideOf(sees, player.XCm, player.ZCm));
        }

        return SensorText.Nearest([.. sees.Buoys ?? []], sees.XCm, sees.ZCm, BuoyLine.WithWorld) is ({ } buoy, not Channels.None and var by)
            ? new(NoticedBy.Buoy, buoy.Id, by, SideOf(sees, buoy.XCm, buoy.ZCm))
            : null;
    }

    // The shot first, which is over in a moment.
    private static HeardHere? HeardOf(ClientSees sees)
    {
        if ((sees.ShotHeard ?? sees.AlarmHeard) is not { } heard)
        {
            return null;
        }

        const int Away = 100_000;
        var (east, north) = Math.SinCos(heard.BearingCentiDegrees * Math.PI / 18_000);
        return new(sees.ShotHeard is not null, SideOf(sees, sees.XCm + (int)(Away * east), sees.ZCm - (int)(Away * north)), heard.DistanceMetres);
    }

    // The nearest buoy of the line, as one passes it, when the server watches with it and it notices nothing.
    private static Unnoticed? UnnoticedOf(ClientSees sees)
    {
        var (buoy, _) = LineAhead.Nearest(sees.XCm, sees.ZCm);
        return sees.HasOutpost && Within(sees, buoy.XCm, buoy.ZCm, LineAhead.PassesWithinCm)
            && sees.Buoys is { } told && told.Any(b => b.SensorId == buoy.Id) && told.All(b => b.Channels == (byte)Channels.None)
                ? new(buoy.Id, SideOf(sees, buoy.XCm, buoy.ZCm), (int)Math.Round(Math.Sqrt(Squared(sees, buoy.XCm, buoy.ZCm)) / 100.0))
                : null;
    }

    // Nobody aims farther than a mark reaches: what is still told of somebody left behind far away is old.
    private static AimedAt? AimedAtOf(ClientSees sees)
    {
        var (takes, strongest) = (TakesAim(sees), WhoAims(sees));
        return strongest is null ? null
            : new(strongest.AimPercent, sees.Helmet != HelmetKind.Sensor ? null : (SideOf(sees, strongest.XCm, strongest.ZCm), (int)Math.Round(Math.Sqrt(Squared(sees, strongest.XCm, strongest.ZCm)) / 100.0)))
            {
                Rests = !sees.AimWarningStands,
                TakesAim = takes is { TakesAimSeconds: { } left } ? (takes.Place, left) : null,
            };
    }

    /// <summary>Whoever takes aim at the player for a heavy shot, and of several the one whose shot goes first; null for nobody. That is told of itself, and not by the helmet's warning.</summary>
    /// <param name="sees">What the client knows.</param>
    public static OtherSeen? TakesAim(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return sees.Others.Where(o => o is { TakesAimSeconds: not null, LiesDown: false }).OrderBy(o => o.TakesAimSeconds).ThenBy(o => o.Place).FirstOrDefault();
    }

    /// <summary>The one who is said to aim at the player: whoever takes aim for a heavy shot, else the one whose aim has come farthest; null for nobody.</summary>
    /// <param name="sees">What the client knows.</param>
    public static OtherSeen? WhoAims(ClientSees sees) =>
        TakesAim(sees) ?? Aiming(sees).OrderByDescending(o => o.AimPercent).ThenBy(o => o.Place).FirstOrDefault();

    /// <summary>Those who aim at the player now, as the helmet warns of them.</summary>
    /// <param name="sees">What the client knows.</param>
    public static IEnumerable<OtherSeen> Aiming(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return sees.Others.Where(o => o.AimPercent > 0 && Within(sees, o.XCm, o.ZCm, SensorLock.MarkRangeCm));
    }

    // As the old line has it: the cell that the server names shines; else a cell with charge is about to.
    private static LampNow? LampOf(ClientSees sees)
    {
        if (!sees.LampWanted)
        {
            return null;
        }

        var cells = sees.Carried.Where(c => CellThings.IsCell(CellThings.KindOf(c.Recipe))).ToList();
        return cells.FirstOrDefault(c => sees.LampThingId != 0 && c.Id == sees.LampThingId) is { } lit ? new(LampIs.On, lit.ChargeWh)
            : cells.Count == 0 ? new(LampIs.NoCell)
            : new(cells.Any(c => c.ChargeWh >= 1) ? LampIs.Lighting : LampIs.Empty);
    }

    private static IReadOnlyList<BagSlot> SlotsOf(ClientSees sees) => sees.Slots.Count > 0 ? sees.Slots : new BagSlots().Look([.. InBag(sees)], sees.Ore);

    // Every filled square, the bag's first and then those beside it.
    private static List<int> FilledOf(ClientSees sees) => [.. SlotsOf(sees).Concat(BoxOf(sees)).Select(s => s.Index)];

    private static IEnumerable<ThingCarried> InBag(ClientSees sees) => sees.Carried.Where(c => c.Place == GearPlace.None);

    private static bool Within(ClientSees sees, int xCm, int zCm, long reachCm) => Squared(sees, xCm, zCm) <= reachCm * reachCm;

    private static long Squared(ClientSees sees, int xCm, int zCm)
    {
        var (dx, dz) = ((long)xCm - sees.XCm, (long)zCm - sees.ZCm);
        return (dx * dx) + (dz * dz);
    }

    private static CrateRecipe? RecipeOf(CrateRecipeWire wire)
    {
        try
        {
            return wire.ToRecipe();
        }
        catch (ArgumentOutOfRangeException)
        {
            // A recipe out of range is not drawn either.
            return null;
        }
    }
}
