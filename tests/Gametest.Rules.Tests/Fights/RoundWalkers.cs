using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Wire = Gametest.Rules.Protocol.Protocol;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// Some who walk one round at the calm walk, evenly along it and without a stop, by the turn's number alone. They are players, or each has the eyes
/// and the mind of one who keeps watch: a cell can have one of those, and what many cost is asked with these.
/// </summary>
internal sealed class RoundWalkers
{
    private readonly int _firstId;
    private readonly RoundSpot[] _spots;
    private readonly WatchEyes[] _eyes;
    private readonly OpponentMemory[] _memories;
    private readonly OpponentFigures _figures;
    private long _walked;

    /// <summary>So many round the middle of a crowd, with the numbers after the crowd's.</summary>
    public RoundWalkers(int count, FightCrowd crowd, OpponentFigures figures, bool keepWatch)
    {
        _figures = figures;
        _firstId = crowd.People.Count + 1;
        KeepWatch = keepWatch;
        Round = About(crowd);
        var way = Round.Corners.Select((from, i) => Length(from, Round.Corners[(i + 1) % Round.Corners.Count])).Sum();
        _spots = [.. Enumerable.Range(0, count).Select(i => RoundWalk.Step(Round, new(0, 0), i * way / count, back: false, stopsAtPosts: false))];
        _eyes = [.. Enumerable.Range(0, count).Select(_ => new WatchEyes(figures.SeesLateTurns))];
        _memories = [.. Enumerable.Range(0, count).Select(_ => OpponentMemory.Begins(0))];
        Ids = [.. Enumerable.Range(_firstId, count)];

        static int Length((int XCm, int ZCm) from, (int XCm, int ZCm) to) => (int)Math.Sqrt(Math.Pow(to.XCm - from.XCm, 2) + Math.Pow(to.ZCm - from.ZCm, 2));
    }

    /// <summary>Whether they keep watch, with nobody at a window; else they are players.</summary>
    public bool KeepWatch { get; }

    /// <summary>The round.</summary>
    public WatchRound Round { get; }

    /// <summary>Their numbers.</summary>
    public IReadOnlyList<int> Ids { get; }

    /// <summary>How many times one of them was told anything by the mind: that it stands, goes, looks or marks.</summary>
    public int Thoughts { get; private set; }

    /// <summary>The car's own round, moved to the middle of where a crowd stands.</summary>
    public static WatchRound About(FightCrowd crowd)
    {
        var at = crowd.People.Keys.Select(crowd.At).ToList();
        var (x, z) = ((at.Min(a => a.XCm) + at.Max(a => a.XCm)) / 2, (at.Min(a => a.ZCm) + at.Max(a => a.ZCm)) / 2);
        return new(x, z, [.. TheCar.Watch.Corners.Select(c => (c.XCm - TheCar.Watch.MiddleXCm + x, c.ZCm - TheCar.Watch.MiddleZCm + z))]);
    }

    /// <summary>Where one of them is, facing the way that it goes.</summary>
    public State At(int id)
    {
        var spot = _spots[id - _firstId];
        var (from, to) = (Round.Corners[spot.Leg], Round.Corners[(spot.Leg + 1) % Round.Corners.Count]);
        var (x, z) = RoundWalk.At(Round, spot);
        return new(x, z, (short)Math.Round(Math.Atan2(to.XCm - from.XCm, from.ZCm - to.ZCm) * 18_000 / Math.PI));
    }

    /// <summary>Whom one of them has marked: whoever of the crowd is nearest to it when that is asked.</summary>
    public int MarksOf(int id, FightCrowd crowd)
    {
        var at = At(id);
        return crowd.People.Keys.MinBy(other => Math.Pow(crowd.At(other).XCm - at.XCm, 2) + Math.Pow(crowd.At(other).ZCm - at.ZCm, 2));
    }

    /// <summary>The feet of a turn, one after the last.</summary>
    public void Step(uint turn)
    {
        var before = Way();
        _walked += FightCrowd.ClientTurn(turn) - FightCrowd.ClientTurn(turn - 1);
        for (var i = 0; i < _spots.Length; i++)
        {
            _spots[i] = RoundWalk.Step(Round, _spots[i], (int)(Way() - before), back: false, stopsAtPosts: false);
        }

        long Way() => _walked * FootSpeeds.StrollCmPerSecond / Wire.ClientTurnsPerSecond;
    }

    /// <summary>One of them is told what the tick has made for it, and of the shots of the same turn that it may know of.</summary>
    public void Sees(int id, WorldState told, ShotsTold? shots) => _eyes[id - _firstId].Take(told, shots);

    /// <summary>One of them is asked what it wants, as the cell asks the one it steers.</summary>
    public void Think(uint turn, int id, Fighter he)
    {
        var (i, at) = (id - _firstId, At(id));
        var self = new OpponentSelf(at.XCm, at.ZCm, at.HeadingCentiDegrees, IsDown: false, OnlyWalks: false, he.Lock / 100, he.Marked ?? 0, he.GoesAt, he.ActsFrom, he.ReadyFrom(FightAbility.CoveringFire));
        var (_, memory) = OpponentMind.Next(_eyes[i].Now(turn, self), _memories[i], Round, _figures);
        _memories[i] = memory;
        Thoughts += memory.Knows.Count > 0 ? 1 : 0;
    }
}
