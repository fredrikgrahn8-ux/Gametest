namespace Gametest.Generators;

/// <summary>How the silo's lock is.</summary>
public enum SiloLock
{
    /// <summary>The bar is in its keeper, and the yoke across the vessel.</summary>
    Shut,

    /// <summary>The lock is whole, its bar drawn out and swung up in front of the casing, and the yoke let down from the vessel.</summary>
    Open,

    /// <summary>The box is broken open with its cover standing out, the bar has been sheared off and fallen out, and the yoke hangs askew.</summary>
    Broken,
}

/// <summary>How the silo's vessel is.</summary>
public enum SiloVessel
{
    /// <summary>The clamps hold it to its rails, and the grille is over its lugs.</summary>
    Held,

    /// <summary>The clamps are up, it is turned out a hand's breadth on its rails and its lugs are bare.</summary>
    Free,

    /// <summary>It has been lifted away, and the cradle is empty.</summary>
    Gone,
}

/// <summary>
/// How far the job on a silo has come, as its form shows it. The casing comes first; the lock and the vessel after it, in either
/// order; and the vessel is lifted only when both are done.
/// </summary>
public sealed record SiloState
{
    /// <summary>Makes a state that the job can be in.</summary>
    /// <param name="isCut">Whether the casing's front plates are cut away.</param>
    /// <param name="lock">How the lock is.</param>
    /// <param name="vessel">How the vessel is.</param>
    /// <exception cref="ArgumentException">Something is done before what must come first.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The lock or the vessel is in no state there is.</exception>
    public SiloState(bool isCut, SiloLock @lock, SiloVessel vessel)
    {
        if (!Enum.IsDefined(@lock))
        {
            throw new ArgumentOutOfRangeException(nameof(@lock), @lock, "No lock is so.");
        }

        if (!Enum.IsDefined(vessel))
        {
            throw new ArgumentOutOfRangeException(nameof(vessel), vessel, "No vessel is so.");
        }

        if (!isCut && (@lock != SiloLock.Shut || vessel != SiloVessel.Held))
        {
            throw new ArgumentException("The lock and the vessel are behind the casing.", nameof(isCut));
        }

        if (vessel == SiloVessel.Gone && @lock == SiloLock.Shut)
        {
            throw new ArgumentException("The vessel cannot be lifted past a shut bar.", nameof(vessel));
        }

        (IsCut, Lock, Vessel) = (isCut, @lock, vessel);
    }

    /// <summary>Nothing is done.</summary>
    public static SiloState Closed { get; } = new(false, SiloLock.Shut, SiloVessel.Held);

    /// <summary>The front plates are cut away, and the lock is bare.</summary>
    public static SiloState CasingOpen { get; } = new(true, SiloLock.Shut, SiloVessel.Held);

    /// <summary>The bar is aside.</summary>
    public static SiloState LockOpen { get; } = new(true, SiloLock.Open, SiloVessel.Held);

    /// <summary>The same, done the fast way.</summary>
    public static SiloState LockBroken { get; } = new(true, SiloLock.Broken, SiloVessel.Held);

    /// <summary>The vessel is free, with its lugs bare.</summary>
    public static SiloState VesselFree { get; } = new(true, SiloLock.Open, SiloVessel.Free);

    /// <summary>The vessel is lifted away.</summary>
    public static SiloState VesselGone { get; } = new(true, SiloLock.Open, SiloVessel.Gone);

    /// <summary>The states above by name, in the job's order.</summary>
    public static IReadOnlyList<(string Name, SiloState State)> Named { get; } =
    [
        ("closed", Closed), ("casing-open", CasingOpen), ("lock-open", LockOpen), ("lock-broken", LockBroken), ("vessel-free", VesselFree), ("vessel-gone", VesselGone),
    ];

    /// <summary>The state that the match's job is in, as the server tells it.</summary>
    /// <param name="done">The steps that are done, a bit for each in their order: the casing, the lock, the vessel and the lift.</param>
    /// <param name="lockNow">What is left of the lock, 0 when it is broken; null when nothing is told of it.</param>
    /// <returns>The state; where something seems to be done before what must come first, what came first is taken as done or it as not.</returns>
    public static SiloState Of(int done, int? lockNow)
    {
        bool Has(int step) => (done & (1 << step)) != 0;
        if (!Has(0))
        {
            return Closed;
        }

        var vessel = Has(3) ? SiloVessel.Gone : Has(2) ? SiloVessel.Free : SiloVessel.Held;
        var isOpen = Has(1) || vessel == SiloVessel.Gone;
        return new SiloState(true, !isOpen ? SiloLock.Shut : lockNow == 0 ? SiloLock.Broken : SiloLock.Open, vessel);
    }

    /// <summary>Whether the casing's front plates are cut away.</summary>
    public bool IsCut { get; }

    /// <summary>How the lock is.</summary>
    public SiloLock Lock { get; }

    /// <summary>How the vessel is.</summary>
    public SiloVessel Vessel { get; }
}
