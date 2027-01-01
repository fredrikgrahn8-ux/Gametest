namespace Gametest.Logic.Fights;

/// <summary>
/// One person in a fight, and what he may press now. What he waits for is kept as the turn it ends, never as a countdown, since
/// turn numbers may skip or repeat. Only the turn of the fight changes him, but for his mark, how he moves, when he
/// lets go of his aim (<see cref="LetAimGo"/>) and when he is made whole.
/// </summary>
public sealed class Fighter
{
    // By the number of the ability: the turn from which it is ready.
    private readonly uint[] _readyFrom = new uint[(int)Enum.GetValues<FightAbility>()[^1] + 1];
    private readonly int _wholeBody;

    /// <summary>One who is whole and cold, has marked nobody and has everything ready.</summary>
    /// <param name="id">His number, the one others mark him by.</param>
    /// <param name="figures">The figures of the fight.</param>
    /// <param name="turn">The turn he comes in: his heat and lock are reckoned from it.</param>
    public Fighter(int id, FightFigures figures, uint turn)
    {
        Id = id;
        SuitTenths = figures.SuitTenths;
        BodyTenths = _wholeBody = figures.BodyTenths;
        Reckoned = turn;
    }

    /// <summary>His number, the one others mark him by.</summary>
    public int Id { get; }

    /// <summary>What his suit has left, in tenths of a point.</summary>
    public int SuitTenths { get; internal set; }

    /// <summary>What his body has left, in tenths of a point.</summary>
    public int BodyTenths { get; internal set; }

    /// <summary>The heat of his suit, in hundredths of a point, 0 to 10 000.</summary>
    public int Heat { get; internal set; }

    /// <summary>His lock on the one he has marked, in hundredths of a percent, 0 to 10 000; 0 with nobody marked.</summary>
    public int Lock { get; internal set; }

    /// <summary>The one he has marked, or null. What he fires goes at him.</summary>
    public int? Marked { get; private set; }

    /// <summary>The turn he marked that one in, if it was said: no turn from before it is time for his lock. It need not be saved: once a turn is run it says nothing.</summary>
    internal uint MarkedIn { get; private set; }

    /// <summary>
    /// The turn since which the one he has marked is hidden from him; 0 while that one is seen. From it is counted how long his lock
    /// stands still before it is lost (<see cref="FightLock.Hidden"/>).
    /// </summary>
    public uint HiddenSince { get; internal set; }

    /// <summary>The heavy he takes aim for, or null.</summary>
    public FightAbility? Aims { get; private set; }

    /// <summary>The turn in which he began to take aim; 0 when he takes none.</summary>
    public uint AimsFrom { get; private set; }

    /// <summary>The turn in which his aim is done and the shot goes; 0 when he takes none.</summary>
    public uint GoesAt { get; private set; }

    /// <summary>
    /// The number of the one he began his aim at; 0 when he takes none, and from the first turn that is run while he has marked nobody:
    /// whomever he marks after that has been told that it is over, also when it is the same one.
    /// </summary>
    public int AimsAt { get; private set; }

    /// <summary>The turn from which an action goes again.</summary>
    public uint ActsFrom { get; internal set; }

    /// <summary>The turn from which a reply goes again.</summary>
    public uint RepliesFrom { get; internal set; }

    /// <summary>A shot shows him before this turn.</summary>
    public uint ShowsUntil { get; internal set; }

    /// <summary>
    /// Before this turn he can only walk; 0 when he was not slowed since he was last whole. It stands as it was when it is over, since
    /// how long he is let be after it is counted from it.
    /// </summary>
    public uint OnlyWalksUntil { get; internal set; }

    /// <summary>The turn his heat and his lock are reckoned to.</summary>
    public uint Reckoned { get; internal set; }

    /// <summary>How many events he has caused: the number of the last one.</summary>
    public uint Told { get; internal set; }

    /// <summary>
    /// All that heats and cools him in the turn that runs, in hundredths of a point. It is added to his heat when the turn ends, and is
    /// from then until the next how much his heat was changed by it: without it one has the heat that the turn's shots were judged by.
    /// </summary>
    internal int HeatAdded { get; set; }

    /// <summary>How he moves this turn. The caller sets it before each turn.</summary>
    public Movement Movement { get; set; }

    /// <summary>
    /// Whether he stands on another server, and is here only for those who have marked him. Nothing is done to him here, and he presses
    /// nothing. Of what he has left it is known only whether he is down.
    /// </summary>
    public bool IsElsewhere { get; private init; }

    /// <summary>Whether he is down: he has no body left.</summary>
    public bool IsDown => BodyTenths <= 0;

    /// <summary>One who stands on another server and has been marked here. Until he is seen as something else he stands and does not show.</summary>
    /// <param name="id">His number.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static Fighter Elsewhere(int id, FightFigures figures) => new(id, figures, turn: 0) { IsElsewhere = true };

    /// <summary>
    /// One who was saved. Everything is held within the figures, and no wait is longer than they can give, since the file may have
    /// been changed or the turns begun anew. His heat and lock stay as saved, reckoned to the turn of then: the next turn of the fight
    /// gives them the time that has passed. An aim goes on, and takes as long as any here from the turn it began in; one for something
    /// that is no heavy here is none. Whoever is down takes no aim and is not slowed.
    /// </summary>
    /// <param name="id">His number.</param>
    /// <param name="saved">What was saved. An ability it does not name is ready.</param>
    /// <param name="figures">The figures of the fight.</param>
    /// <param name="turn">The turn he is read back in.</param>
    public static Fighter From(int id, FighterSaved saved, FightFigures figures, uint turn)
    {
        ArgumentNullException.ThrowIfNull(saved);
        var aim = saved is { BodyTenths: > 0, Aims: { } aims } && figures.Of(aims) is { Kind: FightKind.Heavy } heavy ? heavy.AimTurns : 0;
        var he = new Fighter(id, figures, Math.Min(saved.Reckoned, turn))
        {
            SuitTenths = Math.Clamp(saved.SuitTenths, 0, figures.SuitTenths),
            BodyTenths = Math.Clamp(saved.BodyTenths, 0, figures.BodyTenths),
            Heat = Math.Clamp(saved.Heat, 0, FightHeat.Full),
            ActsFrom = Held(saved.ActsFrom, figures.Abilities.Values.Max(a => a.AimTurns) + figures.PauseTurns),
            RepliesFrom = Held(saved.RepliesFrom, figures.BetweenRepliesTurns),
            ShowsUntil = Held(saved.ShowsUntil, figures.ShowsTurns),
            OnlyWalksUntil = saved.BodyTenths > 0 ? Held(saved.OnlyWalksUntil, figures.Abilities.Values.Max(a => a.OnlyWalksTurns)) : 0,
            Told = saved.Told,
        };
        if (aim > 0)
        {
            var from = Math.Min(saved.AimsFrom, turn);
            he.TakeAim(saved.Aims!.Value, from, from + (uint)aim, saved.AimsAt);
        }

        for (var i = 1; i < he._readyFrom.Length && i <= saved.ReadyFrom.Count; i++)
        {
            he._readyFrom[i] = Held(saved.ReadyFrom[i - 1], figures.Of((FightAbility)i)!.RecoveryTurns);
        }

        if (saved.Marked != 0 && saved.Marked != id)
        {
            he.Mark(saved.Marked);
            he.Lock = Math.Clamp(saved.Lock, 0, FightLock.Full);
            he.HiddenSince = Math.Min(saved.HiddenSince, turn);
        }

        return he;

        uint Held(uint until, int most) => Math.Min(until, turn + (uint)most);
    }

    /// <summary>All of him that goes along to another server or into a save, an aim too.</summary>
    /// <exception cref="InvalidOperationException">He stands on another server: that one saves him.</exception>
    public FighterSaved Save() => IsElsewhere
        ? throw new InvalidOperationException($"{Id} stands on another server and is saved there")
        : new(
            SuitTenths, BodyTenths, Heat, Reckoned, ActsFrom, RepliesFrom, ShowsUntil, Told, _readyFrom[1..], Marked ?? 0, Lock,
            Aims, AimsFrom, GoesAt, OnlyWalksUntil, AimsAt, HiddenSince);

    /// <summary>Makes his suit and his body whole: one who is down stands up. All else is as before, his heat and his waits too.</summary>
    /// <param name="figures">The figures of the fight.</param>
    public void Mend(FightFigures figures) => (SuitTenths, BodyTenths) = (figures.SuitTenths, figures.BodyTenths);

    /// <summary>
    /// Makes him as one who is new to the fight: whole, cold, with no aim, not slowed and with everything ready. He keeps his mark, his
    /// lock, how long his last shot shows him, and the count of what was told of him.
    /// </summary>
    /// <param name="figures">The figures of the fight.</param>
    /// <param name="turn">The turn from which he may press everything.</param>
    public void MakeWhole(FightFigures figures, uint turn)
    {
        Mend(figures);
        (Heat, HeatAdded, OnlyWalksUntil) = (0, 0, 0);
        EndAim();
        (ActsFrom, RepliesFrom) = (turn, turn);
        Array.Fill(_readyFrom, turn);
    }

    /// <summary>Tells how one who stands on another server is seen from here. It is set anew before each turn.</summary>
    /// <param name="isDown">Whether he lies.</param>
    /// <param name="showsUntil">A shot shows him before this turn.</param>
    /// <exception cref="InvalidOperationException">He stands here: only the fight brings him down.</exception>
    public void SeenAs(bool isDown, uint showsUntil)
    {
        if (!IsElsewhere)
        {
            throw new InvalidOperationException($"{Id} stands here and is not told of from elsewhere");
        }

        (BodyTenths, ShowsUntil) = (isDown ? 0 : _wholeBody, showsUntil);
    }

    /// <summary>The turn from which an ability is ready.</summary>
    /// <param name="ability">The ability.</param>
    /// <exception cref="ArgumentOutOfRangeException">There is no such ability.</exception>
    public uint ReadyFrom(FightAbility ability) => _readyFrom[Known(ability)];

    /// <summary>Whether he shows in a turn: he moves, or has fired lately. A lock grows faster on one who does.</summary>
    /// <param name="turn">The turn.</param>
    public bool Shows(uint turn) => Movement != Movement.Still || turn < ShowsUntil;

    /// <summary>Whether he can only walk in a turn, since a shot slowed him. What he presses goes as ever.</summary>
    /// <param name="turn">The turn.</param>
    public bool OnlyWalks(uint turn) => turn < OnlyWalksUntil;

    /// <summary>He lets go of his aim, if he takes any. It costs nothing, and what he waits for stands: the pause and the recovery run from when it began.</summary>
    public void LetAimGo() => EndAim();

    /// <summary>Marks somebody, or nobody. The lock on another than before starts at nothing; the same one again changes nothing.</summary>
    /// <param name="whom">The number of the one to mark, or null for nobody.</param>
    /// <param name="turn">
    /// The turn he marks in: the lock grows for the turns after it, and for none from before it, also when his lock was last reckoned
    /// long ago. Left out, it grows for every turn since that.
    /// </param>
    /// <exception cref="ArgumentException">It is himself.</exception>
    public void Mark(int? whom, uint turn = 0)
    {
        if (whom == Id)
        {
            throw new ArgumentException("nobody marks himself", nameof(whom));
        }

        if (whom != Marked)
        {
            Marked = whom;
            Lock = 0;
            HiddenSince = 0;
            MarkedIn = turn;
        }
    }

    /// <summary>Whether a press goes now, and if not, why: the first reason that holds, in the order of <see cref="FightRefusal"/>.</summary>
    /// <param name="ability">What he presses.</param>
    /// <param name="turn">The turn he presses it in.</param>
    /// <param name="figures">The figures of the fight.</param>
    public FightRefusal MayPress(FightAbility ability, uint turn, FightFigures figures)
    {
        if (figures.Of(ability) is not { } pressed)
        {
            return FightRefusal.NoSuchAbility;
        }

        if (IsDown)
        {
            return FightRefusal.Down;
        }

        var why = pressed.Kind == FightKind.Reply ? MayReply(pressed, turn, figures) : MayAct(turn);
        return why == FightRefusal.None && turn < ReadyFrom(ability) ? FightRefusal.Recovers : why;
    }

    /// <summary>Sets the turn from which an ability is ready.</summary>
    /// <param name="ability">The ability.</param>
    /// <param name="turn">The turn.</param>
    internal void SetReady(FightAbility ability, uint turn) => _readyFrom[Known(ability)] = turn;

    /// <summary>He begins to take aim.</summary>
    /// <param name="heavy">What for.</param>
    /// <param name="from">The turn he begins in.</param>
    /// <param name="goesAt">The turn in which the shot goes.</param>
    /// <param name="at">The number of the one he begins it at.</param>
    internal void TakeAim(FightAbility heavy, uint from, uint goesAt, int at) => (Aims, AimsFrom, GoesAt, AimsAt) = (heavy, from, goesAt, at);

    /// <summary>He goes on taking aim, at nobody: he has let go of the one it was at, who is told so.</summary>
    internal void AimAtNobody() => AimsAt = 0;

    /// <summary>He takes aim no more, whether the shot went or not.</summary>
    internal void EndAim() => (Aims, AimsFrom, GoesAt, AimsAt) = (null, 0, 0, 0);

    // The numbers run from 1 without a gap. Enum.IsDefined would allocate anew after each garbage collection.
    private int Known(FightAbility ability) => (int)ability >= 1 && (int)ability < _readyFrom.Length
        ? (int)ability
        : throw new ArgumentOutOfRangeException(nameof(ability), ability, "no such ability");

    private FightRefusal MayReply(FightAbilityFigures reply, uint turn, FightFigures figures)
    {
        if (!reply.GoesWhenOver && FightHeat.IsOver(Heat, figures))
        {
            return FightRefusal.Overheated;
        }

        return turn < RepliesFrom ? FightRefusal.Pause : FightRefusal.None;
    }

    // An action or a heavy. However hot he is, it goes: his heat costs him in what it does.
    private FightRefusal MayAct(uint turn)
    {
        if (Aims is not null)
        {
            return FightRefusal.Aims;
        }

        if (Movement == Movement.Running)
        {
            return FightRefusal.Runs;
        }

        if (Marked is null)
        {
            return FightRefusal.NobodyMarked;
        }

        return turn < ActsFrom ? FightRefusal.Pause : FightRefusal.None;
    }
}
