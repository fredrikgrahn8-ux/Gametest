using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// Two cell servers that are turned as the host turns them: what has come from the other, what the windows do, the fight, the
/// hand-overs, the copies, the tick. What one sends reaches the other in its next turn, which is this one when it is turned later.
/// </summary>
internal sealed class TwoServers
{
    public const int West = 1;
    public const int East = 2;
    public const uint Start = 1_000;
    public const ulong Seed = 0x9E37_79B9_7F4A_7C15;

    private readonly Partition sides;
    private readonly int suitTenths;
    private readonly Cell[] cells;
    private readonly List<(uint Comes, byte[] Data)>[] inboxes = [[], []];
    private readonly List<(int From, HandOver HandOver, uint SentIn)> held = [];
    private readonly HashSet<int> going = [];
    private readonly List<(int Player, PlayerState State)> said = [];
    private readonly List<(uint Comes, int Server, int Player, PlayerState State)> sentOn = [];
    private readonly HashSet<(int Server, int Player)> sentFrom = [];
    private readonly Dictionary<int, (int Server, uint Since, int Before)> routes = [];
    private readonly IReadOnlyList<(int PlayerId, WorldState Message)>[] states = [[], []];

    /// <param name="figures">The figures of the fight.</param>
    /// <param name="make">What makes each cell; null for one with nothing but the fight.</param>
    /// <param name="lineXCm">The x of the line between the two.</param>
    public TwoServers(FightFigures figures, Func<Cell>? make = null, int lineXCm = 0)
    {
        sides = Partition.SplitAtX(lineXCm, West, East);
        suitTenths = figures.SuitTenths;
        make ??= () => new Cell { Fight = new(figures, Seed, "{}") };
        cells = [make(), make()];
        foreach (var server in new[] { West, East })
        {
            this[server].NeighboursNear = at => Near(server, at);
            this[server].Tick(Start);
        }
    }

    public uint Turn { get; private set; } = Start;

    /// <summary>The servers in the order they are turned. One that is not named stands still.</summary>
    public int[] Order { get; set; } = [West, East];

    /// <summary>How many turns a hand-over is held before it is sent.</summary>
    public uint HeldFor { get; set; }

    /// <summary>Whether everybody is near enough to the other server to be sent to it, wherever the place that is tried lies in the world.</summary>
    public bool AllAreNear { get; init; }

    /// <summary>Whether whoever is over the line is handed over.</summary>
    public bool Walks { get; init; }

    public bool LosesHandOvers { get; set; }

    /// <summary>For how many turns after his hand-over was sent what a player says still comes to the server he left.</summary>
    public uint RouteTurns { get; set; } = 1;

    /// <summary>Every put-back for a state that a player said (<see cref="Says"/>), by the server it came from.</summary>
    public List<(uint Turn, int Server, int Player, PutBack Back)> PutBacks { get; } = [];

    /// <summary>Every answer to a press or an aim, in the turn it was given.</summary>
    public List<(uint Turn, int Player, PressAnswer Answer)> Answers { get; } = [];

    /// <summary>Whether the copies that a server sends now arrive.</summary>
    public Func<int, bool> Arrives { get; set; } = _ => true;

    /// <summary>Whether what a server sends now is too late for this turn also when the other is turned later, as when both run at once.</summary>
    public Func<int, bool> IsLate { get; set; } = _ => false;

    /// <summary>Whether a player is handed over in this turn.</summary>
    public Func<int, bool> Goes { get; set; } = _ => false;

    /// <summary>What comes from the windows in a server's turn.</summary>
    public Action<int>? Acts { get; set; }

    /// <summary>Every shot that went, by the server it was fired on.</summary>
    public List<(int Server, FightShot Shot)> Told { get; } = [];

    /// <summary>Those of them whose target stood on the same server.</summary>
    public HashSet<FightShot> OwnTargets { get; } = [];

    /// <summary>Every shot from the other server that was felt on one.</summary>
    public List<(int Server, FightShot Shot)> Felt { get; } = [];

    /// <summary>Every shot that does harm, in every list of copies. The others go along only to be seen.</summary>
    public List<(uint Turn, int From, FightShot Shot)> Sent { get; } = [];

    /// <summary>Every shot that a player is told of as one it sees, with the turn it was fired in.</summary>
    public List<(uint Turn, int Player, ToldShot Shot, uint FiredIn)> SeenBy { get; } = [];

    /// <summary>Whom a player sees in a turn, by what else he is told: one he only hears, or has marked, is told without what he has in his hands.</summary>
    public Dictionary<(uint Turn, int Player), HashSet<int>> InSightOf { get; } = [];

    /// <summary>Every sound that a player is told of.</summary>
    public List<(uint Turn, int Player, HeardSound Sound)> HeardBy { get; } = [];

    public List<int> Fell { get; } = [];

    public List<(uint Turn, int Player)> HandOvers { get; } = [];

    public Cell this[int server] => cells[server - 1];

    public int ServerOf(int player) => new[] { West, East }.SingleOrDefault(s => Has(s, player));

    public IEnumerable<FightShot> TakenBy(int player) => OwnTargets.Concat(Felt.Select(f => f.Shot)).Where(s => s.At == player);

    public WorldState StateOf(int player) => states[ServerOf(player) - 1].Single(s => s.PlayerId == player).Message;

    /// <summary>Whom a player is shown to have marked, and how full the lock is; 0 for nobody.</summary>
    public (int Whom, int Percent) ShownMarked(int player) =>
        StateOf(player).Others.Where(o => o.Marked).Select(o => (o.PlayerId, (int)o.YourLock)).SingleOrDefault();

    /// <summary>The player is handed over in the turn that is run next, after the fight.</summary>
    public void HandsOver(int player) => going.Add(player);

    /// <summary>
    /// What a player's window sends, with the next turn: to the server its route leads to. One that has handed the player over has a look
    /// at it and sends it on, once the hand-over is sent.
    /// </summary>
    public void Says(int player, PlayerState state) => said.Add((player, state));

    public void Run(int turns)
    {
        for (var turn = 0; turn < turns; turn++)
        {
            Turn++;
            Array.ForEach(Order, RunOne);
        }
    }

    private void RunOne(int server)
    {
        var (cell, other) = (this[server], 3 - server);
        foreach (var (_, data) in inboxes[server - 1].Where(m => m.Comes <= Turn))
        {
            if (Codec.TryDecodeInternal<HandOver>(data) is { } handOver)
            {
                cell.Adopt(handOver);
                sentFrom.Remove((server, handOver.PlayerId));
            }
            else
            {
                var copies = Codec.DecodeInternal<ShadowCopies>(data);
                cell.SetShadows(copies.FromServer, copies.Players, Turn);
                cell.HearFrom(copies.FromServer, copies.Loud, Turn);
                cell.TakeShots(copies.Shots, Turn);
            }
        }

        inboxes[server - 1].RemoveAll(m => m.Comes <= Turn);
        Acts?.Invoke(server);
        foreach (var (player, state) in said.Where(s => RouteOf(s.Player) == server).ToList())
        {
            Hears(cell, server, player, state);
        }

        said.RemoveAll(s => RouteOf(s.Player) == server);
        foreach (var (_, _, player, state) in sentOn.Where(s => s.Server == server && s.Comes <= Turn).ToList())
        {
            Hears(cell, server, player, state);
        }

        sentOn.RemoveAll(s => s.Server == server && s.Comes <= Turn);
        var went = new List<FightShot>();
        foreach (var e in cell.RunFight(Turn))
        {
            if (e.Kind == FightEventKind.Fell)
            {
                Fell.Add(e.Who);
            }
            else if (e is { Kind: FightEventKind.Went, At: { } at })
            {
                went.Add(new FightShot(e.Who, e.Number, e.Turn, at, e.HarmTenths, (byte)e.Ability!, (byte)e.Heft));
            }
        }

        // What took of it is what the server says itself to the other: 0 where the other is not near enough to be told, so where things stand all are to be near (AllAreNear).
        var sends = cell.ShotsFor(other);
        foreach (var shot in went.Select(w => w with { By = sends.FirstOrDefault(s => (s.Who, s.Number, s.Turn) == (w.Who, w.Number, w.Turn)).By }))
        {
            Told.Add((server, shot));
            if (Has(server, shot.At) && shot.HarmTenths > 0)
            {
                OwnTargets.Add(shot);
            }
        }

        Answers.AddRange(cell.AnswersToTell().Select(a => (Turn, a.PlayerId, a.Answer)));
        Felt.AddRange(cell.ShotsFelt().Select(s => (server, s)));
        IsMirrored(cell);
        var leavers = Walks ? cell.Leavers(sides, server, Turn).Select(l => l.PlayerId) : cell.Members.Select(m => m.PlayerId).Where(id => going.Remove(id) || (Goes(id) && !HandOvers.Contains((Turn, id))));
        foreach (var id in leavers.ToList())
        {
            held.Add((server, cell.Release(id)!, Turn + HeldFor));
            HandOvers.Add((Turn, id));
        }

        var comes = IsLate(server) ? Turn + 1 : Turn;
        foreach (var one in held.Where(h => h.From == server).ToList())
        {
            cell.KeepBridge(one.HandOver.PlayerId, Turn);
            if (one.SentIn <= Turn)
            {
                held.Remove(one);
                sentFrom.Add((server, one.HandOver.PlayerId));
                routes[one.HandOver.PlayerId] = (other, Turn + RouteTurns, server);
                if (!LosesHandOvers)
                {
                    inboxes[other - 1].Add((comes, Codec.EncodeInternal(cell.Latest(one.HandOver))));
                }
            }
        }

        FightShot[] shots = [.. cell.ShotsFor(other)];
        Assert.Empty(cell.ShotsFor(server).Concat(cell.ShotsFor(3)));
        Sent.AddRange(shots.Where(s => s.HarmTenths > 0).Select(s => (Turn, server, s)));
        if (Arrives(server))
        {
            inboxes[other - 1].Add((comes, Codec.EncodeInternal(new ShadowCopies(server, [.. cell.CopiesFor(other).Where(p => Near(server, p.State).Contains(other))], Loud: [.. cell.LoudHere], Shots: shots.Length == 0 ? null : shots))));
        }

        states[server - 1] = cell.Tick(Turn);
        IsMirrored(cell);
        HeardBy.AddRange(cell.HeardToSend(Turn).SelectMany(h => h.Message.Sounds.Select(s => (Turn, h.PlayerId, s))));
        foreach (var (player, state) in states[server - 1])
        {
            InSightOf[(Turn, player)] = [.. state.Others.Where(o => o.Hands != (byte)HandsHold.NotTold).Select(o => o.PlayerId)];
        }

        SeenBy.AddRange(cell.ShotsToTell().SelectMany(t => t.Message.Shots.Select(s => (Turn, t.PlayerId, s, t.Message.Turn - s.Ago))));
    }

    // Also of one who is in no save.
    private bool Has(int server, int player) => this[server].Members.Any(m => m.PlayerId == player);

    private int RouteOf(int player)
    {
        if (!routes.TryGetValue(player, out var route))
        {
            routes[player] = route = (ServerOf(player), 0, 0);
        }

        return Turn > route.Since || route.Before == 0 ? route.Server : route.Before;
    }

    // As the cell server does with a state that comes in.
    private void Hears(Cell cell, int server, int player, PlayerState state)
    {
        var isSentOn = sentFrom.Contains((server, player));
        StepRefusal? refusal = null;
        var result = isSentOn ? UpdateResult.Ignored : cell.Update(player, state, out refusal);
        if (result == UpdateResult.Ignored)
        {
            result = cell.UpdateBridge(player, state, out refusal);
        }

        if (refusal?.PutBack is { } back)
        {
            PutBacks.Add((Turn, server, player, back));
        }
        else if (isSentOn && result != UpdateResult.Refused)
        {
            sentOn.Add((IsLate(server) ? Turn + 1 : Turn, 3 - server, player, state));
        }
    }

    private IReadOnlySet<int> Near(int server, State at) => AllAreNear ? new HashSet<int> { 3 - server } : sides.NeighboursWithin(server, at.XCm, at.ZCm, Partition.ShadowRangeCm);

    private void IsMirrored(Cell cell)
    {
        foreach (var copy in cell.Copies)
        {
            var he = cell.FighterOf(copy.PlayerId)!;
            Assert.Equal((he.Marked ?? 0, he.Lock / 10), (copy.LockTarget, copy.LockQuality));
            Assert.Equal((int)Math.Ceiling(100m * he.SuitTenths / suitTenths), copy.Suit);
        }
    }
}
