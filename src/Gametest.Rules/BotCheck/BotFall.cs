using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// The two bots of the bot check that try the distress signal: one is welcomed out in the free land looking east, and shoots
/// the one beside it down, which looks west. That one calls for help and wakes in the outpost, and the shooter empties the
/// backpack it left. Both stand still all the while, so a cell server that falls meanwhile has a downed player in its save.
/// </summary>
public sealed class BotFall
{
    /// <summary>When the shooter marks the other, counted from its first <c>Welcome</c>.</summary>
    public static readonly TimeSpan MarkAt = TimeSpan.FromSeconds(4);

    /// <summary>When it begins to shoot: the lock is near its best then.</summary>
    public static readonly TimeSpan FireFrom = TimeSpan.FromSeconds(8);

    private const int East = 9_000;
    private const int West = -9_000;
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(0.5);

    private readonly bool shoots;
    private readonly bool falls;
    private TimeSpan next = MarkAt;
    private DistressState told;
    private int backpack;
    private bool marked;
    private bool called;

    /// <summary>What a bot welcomed at a place in a town's world does.</summary>
    /// <param name="place">Its place.</param>
    public BotFall(State place)
    {
        var outside = Outpost.ZoneAt(place.XCm, place.ZCm) != Zone.Town;
        shoots = outside && place.HeadingCentiDegrees == East;
        falls = outside && place.HeadingCentiDegrees == West;
    }

    private BotFall() => falls = true;

    /// <summary>One that is shot at and is back in a new window, wherever that is: it may fall yet, or lie there, and calls for help then.</summary>
    /// <returns>What it does.</returns>
    public static BotFall Back() => new();

    /// <summary>Whether the bot is one of the two, and stands still.</summary>
    public bool Stands => shoots || falls;

    /// <summary>Whether it is the one that shoots.</summary>
    public bool Shoots => shoots;

    /// <summary>Whether it is the one that is shot down.</summary>
    public bool IsShotAt => falls;

    /// <summary>Whether it has fallen and woken again.</summary>
    public bool Woke { get; private set; }

    /// <summary>Takes what the server told; anything else than the distress signal's changes nothing.</summary>
    /// <param name="message">The message.</param>
    public void Take(IMessage message)
    {
        switch (message)
        {
            case DistressNow now:
                Woke |= told != DistressState.Up && now.State == (byte)DistressState.Up;
                told = (DistressState)now.State;
                break;
            case BackpackNear near:
                backpack = near.Backpack;
                break;
        }
    }

    /// <summary>What it asks at <paramref name="since"/>, at most twice a second; null for nothing.</summary>
    /// <param name="since">The time since the bot's first <c>Welcome</c>.</param>
    /// <returns>The message to send reliably.</returns>
    public IMessage? Ask(TimeSpan since)
    {
        if (!Stands || since < next)
        {
            return null;
        }

        next = since + Every;
        if (falls)
        {
            var calls = told == DistressState.Down && !called;
            called |= calls;
            return calls ? new CallForHelp() : null;
        }

        if (backpack != 0)
        {
            return new EmptyBackpack(backpack);
        }

        if (!marked)
        {
            marked = true;
            return new Mark();
        }

        return since < FireFrom ? null : new Fire();
    }
}
