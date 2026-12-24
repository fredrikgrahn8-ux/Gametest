using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The buoys' calls in the cell: a buoy that begins to notice someone is heard by those near it, on either side of a border
// between two cell servers, since what notices a player goes with its shadow.
public sealed partial class Cell
{
    /// <summary>A buoy's call is heard this far from it, in centimetres: 300 m. The AI's first figure of 23 December 2026.</summary>
    public const int CallHeardCm = 30_000;

    // The buoy that noticed each player at the last look, for those that one did.
    private Dictionary<int, byte> heardBefore = [];

    /// <summary>
    /// Whether the line of buoys stands across the valley (<see cref="Gametest.Logic.Outposts.BuoyLine"/>) beside the
    /// world's own; every <see cref="Welcome"/> says so. The cell server sets it from the preset's <c>"buoyLine"</c>.
    /// </summary>
    public bool BuoyLine { get; init; }

    /// <summary>
    /// The calls to tell after a tick: for each player here or shadowed here that a buoy notices now and none did at the
    /// last look, each other member within <see cref="CallHeardCm"/> of that buoy. A player that goes from one buoy's hearing
    /// into another's without a pause is called once. Nothing in a world without the outpost.
    /// </summary>
    /// <returns>Each such member's message.</returns>
    public IReadOnlyList<(int PlayerId, BuoyCalls Message)> CallsToTell()
    {
        if (!Outpost)
        {
            return [];
        }

        var heard = Seen().Where(o => o.HeardBy != 0).ToDictionary(o => o.PlayerId, o => o.HeardBy);
        List<(int PlayerId, BuoyCalls Message)> calls = [];
        foreach (var (whom, buoyId) in heard.Where(h => !heardBefore.ContainsKey(h.Key)))
        {
            if (Gametest.Logic.Outposts.BuoyLine.WithWorld.FirstOrDefault(b => b.Id == buoyId) is { } buoy)
            {
                calls.AddRange(members
                    .Where(m => m.Key != whom && DistanceCm(m.Value.State, buoy.XCm, buoy.ZCm) <= CallHeardCm)
                    .Select(m => (m.Key, new BuoyCalls(buoyId, whom))));
            }
        }

        heardBefore = heard;
        return calls;
    }

    private static byte HeardBy(Member member) => NearestThatNotices(member.Sensors, member.State)?.SensorId ?? 0;

    /// <summary>The nearest of the buoys that notice a player, which is the one that is named; null when none does.</summary>
    /// <param name="notices">What each buoy notices of the player.</param>
    /// <param name="at">Where the player is.</param>
    /// <returns>Its notice, or null.</returns>
    public static SensorNotice? NearestThatNotices(IReadOnlyList<SensorNotice> notices, State at)
    {
        ArgumentNullException.ThrowIfNull(notices);
        SensorNotice? nearest = null;
        var nearestCm = long.MaxValue;
        foreach (var notice in notices.Where(n => n.Channels != 0))
        {
            if (Gametest.Logic.Outposts.BuoyLine.WithWorld.FirstOrDefault(b => b.Id == notice.SensorId) is { } buoy && DistanceCm(at, buoy.XCm, buoy.ZCm) is var cm && cm < nearestCm)
            {
                (nearest, nearestCm) = (notice, cm);
            }
        }

        return nearest;
    }
}
