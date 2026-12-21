namespace Gametest.Logic.Work;

/// <summary>One step of a job in its three ways; the three share a name.</summary>
/// <param name="Fast">The fast way.</param>
/// <param name="Quiet">The quiet way.</param>
/// <param name="Safe">The safe way.</param>
/// <param name="FastOre">The ore the fast way loses, 0 or more; the quiet and the safe way lose none.</param>
/// <param name="Hands">The hands the step needs, 1 or 2.</param>
/// <param name="FastOneAnchor">Whether the fast way holds on one anchor point only.</param>
/// <param name="FastBreaks">Whether the fast way breaks what it works on.</param>
/// <param name="FastMaxLoss">How much the fast way lowers the maximum of what it works on, 0 or more.</param>
public sealed record JobStep(WorkStep Fast, WorkStep Quiet, WorkStep Safe, int FastOre = 0, int Hands = 1, bool FastOneAnchor = false, bool FastBreaks = false, int FastMaxLoss = 0)
{
    /// <summary>How much the fast way lowers the maximum of what it works on.</summary>
    public int FastMaxLoss { get; } = FastMaxLoss >= 0 ? FastMaxLoss : throw new ArgumentOutOfRangeException(nameof(FastMaxLoss), FastMaxLoss, "a price is not negative");

    /// <summary>The ore the fast way loses.</summary>
    public int FastOre { get; } = FastOre >= 0 ? FastOre : throw new ArgumentOutOfRangeException(nameof(FastOre), FastOre, "a price is not negative");

    /// <summary>The hands the step needs, 1 or 2.</summary>
    public int Hands { get; } = Hands is 1 or 2 ? Hands : throw new ArgumentOutOfRangeException(nameof(Hands), Hands, "a step needs one hand or two");

    /// <summary>The fast way.</summary>
    public WorkStep Fast { get; } = Fast ?? throw new ArgumentNullException(nameof(Fast));

    /// <summary>The quiet way.</summary>
    public WorkStep Quiet { get; } = Quiet ?? throw new ArgumentNullException(nameof(Quiet));

    /// <summary>The safe way; the three names must be the same.</summary>
    public WorkStep Safe { get; } = Safe is null
        ? throw new ArgumentNullException(nameof(Safe))
        : Fast is not null && Quiet is not null && (Fast.Name != Quiet.Name || Fast.Name != Safe.Name)
            ? throw new ArgumentException("the three ways of a step share a name", nameof(Safe))
            : Safe;

    /// <summary>The step's name, shared by its ways.</summary>
    public string Name => Fast.Name;

    /// <summary>The step in one way.</summary>
    /// <param name="way">The way.</param>
    /// <returns>That way's step.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public WorkStep In(WorkWay way) => way switch
    {
        WorkWay.Fast => Fast,
        WorkWay.Quiet => Quiet,
        WorkWay.Safe => Safe,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "not a way"),
    };

    /// <summary>The ore the step loses in one way.</summary>
    /// <param name="way">The way.</param>
    /// <returns><see cref="FastOre"/> for fast, 0 for quiet and safe.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public int OreLost(WorkWay way) => way switch
    {
        WorkWay.Fast => FastOre,
        WorkWay.Quiet or WorkWay.Safe => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "not a way"),
    };

    /// <summary>Whether the step in one way holds on one anchor point only.</summary>
    /// <param name="way">The way.</param>
    /// <returns>True only for fast, and only when <see cref="FastOneAnchor"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public bool OneAnchor(WorkWay way) => way switch
    {
        WorkWay.Fast => FastOneAnchor,
        WorkWay.Quiet or WorkWay.Safe => false,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "not a way"),
    };

    /// <summary>Whether the step in one way breaks what it works on.</summary>
    /// <param name="way">The way.</param>
    /// <returns>True only for fast, and only when <see cref="FastBreaks"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public bool Breaks(WorkWay way) => way switch
    {
        WorkWay.Fast => FastBreaks,
        WorkWay.Quiet or WorkWay.Safe => false,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "not a way"),
    };

    /// <summary>How much the step in one way lowers the maximum of what it works on.</summary>
    /// <param name="way">The way.</param>
    /// <returns><see cref="FastMaxLoss"/> for fast, 0 for quiet and safe.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public int MaxLost(WorkWay way) => way switch
    {
        WorkWay.Fast => FastMaxLoss,
        WorkWay.Quiet or WorkWay.Safe => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "not a way"),
    };
}
