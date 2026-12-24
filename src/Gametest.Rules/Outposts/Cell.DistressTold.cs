using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// What the distress signal tells: to the player alone how it is with it and where its own backpack lies.
public sealed partial class Cell
{
    /// <summary>
    /// How it is with each member's distress signal and where its backpack lies, to the member itself, when it came here and
    /// when anything but the turns changed. One who is up is told once the ledger has said where the backpacks are since it came,
    /// so that the way is not lost on the way from one cell server to the next. None in a world without the signal.
    /// </summary>
    /// <returns>Each such member's message.</returns>
    public IReadOnlyList<(int PlayerId, DistressNow Message)> DistressToTell()
    {
        List<(int PlayerId, DistressNow Message)> told = [];
        if (!HasDistress)
        {
            return told;
        }

        foreach (var (playerId, member) in members)
        {
            var now = DistressOf(playerId, member);
            if ((now.State == (byte)DistressState.Up && !(member.LedgerAt >= member.LedgerFrom))
                || (member.DistressTold is { } last && last with { TurnsLeft = now.TurnsLeft } == now))
            {
                continue;
            }

            member.DistressTold = now;
            told.Add((playerId, now));
        }

        return told;
    }

    private DistressNow DistressOf(int playerId, Member member)
    {
        var own = backpacks.LeftLastBy(playerId);
        var now = new DistressNow((byte)DistressState.Up, Backpack: own?.Id ?? 0, XCm: own?.XCm ?? 0, ZCm: own?.ZCm ?? 0);
        if (!LiesDown(playerId, out _))
        {
            return now;
        }

        var due = member.DownedAt is null ? Turn + AloneTurns : WakesAt(member);
        return now with
        {
            State = (byte)(member.CalledAt is null ? DistressState.Down : DistressState.Called),
            TurnsLeft = due > Turn ? (int)(due - Turn) : 0,
            TurnsWhole = (int)(member.CalledAt is null ? AloneTurns : HelpTurns),
        };
    }

    private sealed partial class Member
    {
        /// <summary>What it was last told of its distress signal; null before the first here.</summary>
        public DistressNow? DistressTold { get; set; }
    }
}
