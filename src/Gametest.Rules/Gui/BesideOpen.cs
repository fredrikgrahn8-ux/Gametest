using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// What a window keeps of what it has asked to have open beside its bag: the press that opens it and the one that shuts it, the
/// newest that the server has told, and in which square each thing there lies. A thing keeps its square for as long as it is open.
/// Not thread-safe.
/// </summary>
public sealed class BesideOpen
{
    /// <summary>
    /// For how long the bag waits to be shown for what is to stand beside it, in milliseconds: the answer comes within a turn or two,
    /// and else the bag would first be drawn alone and at once again with the other beside it.
    /// </summary>
    public const long WaitsMs = 400;

    private BesideKind asked;
    private long askedAtMs;
    private BagSlots slots = new();
    private bool wasOpen;

    /// <summary>The newest that the server has told; null for nothing since it was asked for, and when it is shut.</summary>
    public BesideNow? Told { get; private set; }

    /// <summary>When that came.</summary>
    public long ToldAtMs { get; private set; }

    /// <summary>What lies in which of the things' own squares (<see cref="ClientSees.BesideSlots"/>).</summary>
    public IReadOnlyList<BagSlot> Slots { get; private set; } = [];

    /// <summary>The bag opens: what stands within reach is asked to open beside it.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="nowMs">The time.</param>
    /// <returns>What is sent; null where nothing stands.</returns>
    public BesidePress? Opens(ClientSees sees, long nowMs)
    {
        if (GuiMatch.StandsBeside(sees) is var kind && kind == BesideKind.None)
        {
            return null;
        }

        (asked, askedAtMs) = (kind, nowMs);
        return new((byte)BesideDo.Open, (byte)kind);
    }

    /// <summary>What is open beside the bag is shut, with the bag or alone, and nothing is known of it any more.</summary>
    /// <returns>What is sent, once; null when nothing was asked for.</returns>
    public BesidePress? Shuts()
    {
        var was = asked;
        (asked, Told, Slots, slots) = (BesideKind.None, null, [], new());
        return was == BesideKind.None ? null : new((byte)BesideDo.Close, (byte)was);
    }

    /// <summary>The server tells what lies there, or that it is shut. What comes after it was shut here is of before that, and is not taken.</summary>
    /// <param name="told">What it tells.</param>
    /// <param name="nowMs">The time.</param>
    public void Take(BesideNow told, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(told);
        if (asked == BesideKind.None)
        {
            return;
        }

        if (told.Kind == (byte)BesideKind.None)
        {
            (Told, Slots, slots) = (null, [], new());
            return;
        }

        (Told, ToldAtMs, Slots) = (told, nowMs, slots.Look(GuiMatch.ThingsBeside(told), 0));
    }

    /// <summary>Whether the hands are in what is open beside the bag: for as long as the screen shows it (<see cref="GuiMatch.IsBesideOpen"/>), by the same question.</summary>
    /// <param name="nowMs">The time.</param>
    public bool IsOpen(long nowMs) => GuiMatch.IsTold(Told, ToldAtMs, nowMs);

    /// <summary>Whether it has opened or shut since this was asked last: every square is then another.</summary>
    /// <param name="sees">What the client knows now.</param>
    public bool HasTurned(ClientSees sees)
    {
        var isOpen = GuiMatch.IsBesideOpen(sees);
        var turned = isOpen != wasOpen;
        wasOpen = isOpen;
        return turned;
    }

    /// <summary>Whether the open bag waits to be shown, since what is to stand beside it was asked for just now and is not told yet.</summary>
    /// <param name="nowMs">The time.</param>
    public bool Waits(long nowMs) => asked != BesideKind.None && Told is null && nowMs - askedAtMs < WaitsMs;
}
