namespace Gametest.Logic.Fights;

/// <summary>
/// One person in a fight, and what he may press now. What he waits for is kept as the turn it ends, never as a countdown, since
/// turn numbers may skip or repeat. Only the turn of the fight changes him, but for his mark and how he moves.
/// </summary>
public sealed class Fighter
{
    // By the number of the ability: the turn from which it is ready.
    private readonly uint[] _readyFrom = new uint[(int)Enum.GetValues<FightAbility>()[^1] + 1];

    /// <summary>One who is whole and cold, has marked nobody and has everything ready.</summary>
    /// <param name="id">His number, the one others mark him by.</param>
    /// <param name="figures">The figures of the fight.</param>
    /// <param name="turn">The turn he comes in: his heat and lock are reckoned from it.</param>
    public Fighter(int id, FightFigures figures, uint turn)
    {
        Id = id;
        SuitTenths = figures.SuitTenths;
        BodyTenths = figures.BodyTenths;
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

    /// <summary>The heavy he takes aim for, or null.</summary>
    public FightAbility? Aims { get; private set; }

    /// <summary>The turn in which he began to take aim; 0 when he takes none.</summary>
    public uint AimsFrom { get; private set; }

    /// <summary>The turn in which his aim is done and the shot goes; 0 when he takes none.</summary>
    public uint GoesAt { get; private set; }

    /// <summary>The turn from which an action goes again.</summary>
    public uint ActsFrom { get; internal set; }

    /// <summary>The turn from which a reply goes again.</summary>
    public uint RepliesFrom { get; internal set; }

    /// <summary>A shot shows him before this turn.</summary>
    public uint ShowsUntil { get; internal set; }

    /// <summary>The turn his heat and his lock are reckoned to.</summary>
    public uint Reckoned { get; internal set; }

    /// <summary>How many events he has caused: the number of the last one.</summary>
    public uint Told { get; internal set; }

    /// <summary>All that heats and cools him in the turn that runs, in hundredths of a point. It is added to his heat when the turn ends.</summary>
    internal int HeatAdded { get; set; }

    /// <summary>How he moves this turn. The caller sets it before each turn.</summary>
    public Movement Movement { get; set; }

    /// <summary>Whether he is down: he has no body left.</summary>
    public bool IsDown => BodyTenths <= 0;

    /// <summary>The turn from which an ability is ready.</summary>
    /// <param name="ability">The ability.</param>
    /// <exception cref="ArgumentOutOfRangeException">There is no such ability.</exception>
    public uint ReadyFrom(FightAbility ability) => _readyFrom[Known(ability)];

    /// <summary>Whether he shows in a turn: he moves, or has fired lately. A lock grows faster on one who does.</summary>
    /// <param name="turn">The turn.</param>
    public bool Shows(uint turn) => Movement != Movement.Still || turn < ShowsUntil;

    /// <summary>Marks somebody, or nobody. The lock on another than before starts at nothing; the same one again changes nothing.</summary>
    /// <param name="whom">The number of the one to mark, or null for nobody.</param>
    /// <exception cref="ArgumentException">It is himself.</exception>
    public void Mark(int? whom)
    {
        if (whom == Id)
        {
            throw new ArgumentException("nobody marks himself", nameof(whom));
        }

        if (whom != Marked)
        {
            Marked = whom;
            Lock = 0;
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
    internal void TakeAim(FightAbility heavy, uint from, uint goesAt) => (Aims, AimsFrom, GoesAt) = (heavy, from, goesAt);

    /// <summary>He takes aim no more, whether the shot went or not.</summary>
    internal void EndAim() => (Aims, AimsFrom, GoesAt) = (null, 0, 0);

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
