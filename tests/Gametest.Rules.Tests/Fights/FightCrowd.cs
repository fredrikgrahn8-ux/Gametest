using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;
using Wire = Gametest.Rules.Protocol.Protocol;

namespace Gametest.Rules.Tests.Fights;

/// <summary>How a crowd stands.</summary>
internal enum FightSpread
{
    /// <summary>All within 40 m, half of them against the other half.</summary>
    OneHeap,

    /// <summary>Two against two, 20 m apart, the groups in a square over the box where the load measurement's bots walk.</summary>
    GroupsOfFour,
}

/// <summary>
/// People who walk, take aim and press, by the turn's number alone: no chance and no clock. It is its own ground, with twelve
/// low walls that are asked about one and all at each question: a load of the right size, and no rule of cover. All are within
/// the one deepest cell of <see cref="BotCheck.WalkPattern.Load"/>.
/// </summary>
internal sealed class FightCrowd : IFightGround
{
    private const int WalkCm = 1000;
    private const int ReplyEveryTurns = 60;
    private const int ActionsForAHeavy = 6;
    private const int Walls = 12;
    private const int BehindAWall = 370;

    private readonly FightFigures _figures;
    private readonly (int XCm, int ZCm)[] _from; // each one's place at the west end of his walk; his number less one is his place in the row
    private readonly int[] _aimsAt;
    private readonly long[] _walked; // each client turn's speed added up: centimetres times the client's turns in a second
    private readonly State[] _at;
    private readonly Solid[] _walls;
    private readonly FightPress[] _presses;
    private int _pressed;

    /// <summary>A crowd in its places before the first turn, everybody whole, with one on the other side marked.</summary>
    public FightCrowd(int count, FightSpread spread, FightFigures figures)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(count % 4, 0);
        _figures = figures;
        _from = new (int, int)[count];
        _aimsAt = new int[count];
        _walked = new long[count];
        _at = new State[count];
        _presses = new FightPress[2 * count];
        OnlyWalks = (id, turn) => People[id].OnlyWalks(turn);
        _walls = spread == FightSpread.OneHeap ? Heap() : Groups();
        for (var i = 0; i < count; i++)
        {
            _at[i] = Place(i);
            StandUp(i + 1, 0);
        }
    }

    /// <summary>
    /// Whether one can only walk in a turn, since a shot slowed him. As the crowd's own fighters have it, until a server that judges the
    /// shots itself says it of him.
    /// </summary>
    public Func<int, uint, bool> OnlyWalks { get; set; }

    /// <summary>Everybody by his number, from 1.</summary>
    public Dictionary<int, Fighter> People { get; } = [];

    /// <summary>What they press this turn.</summary>
    public ReadOnlySpan<FightPress> Presses => _presses.AsSpan(0, _pressed);

    /// <summary>The client's turn at a turn of the server: it counts three to the server's two.</summary>
    public static uint ClientTurn(uint turn) => turn * Wire.ClientTurnsPerSecond * TurnClock.TurnMilliseconds / 1000;

    /// <summary>Where one stands.</summary>
    public State At(int id) => _at[id - 1];

    /// <summary>The feet and the presses of a turn, one after the last. Whoever fell stands up whole, with the same one marked.</summary>
    public void Step(uint turn)
    {
        _pressed = 0;
        var round = (uint)(ActionsForAHeavy * _figures.PauseTurns);
        for (var i = 0; i < _at.Length; i++)
        {
            var id = i + 1;
            if (People[id].IsDown)
            {
                StandUp(id, turn);
            }

            // Each one's actions come one a pause: a heavy, nothing while he aims, and then four quick ones. For the heavy he stands, from
            // the turn he presses in to the one that the shot goes in: only so does it go. He stands a turn more, for of one who was just made
            // whole the server sees a turn later that he stands, and begins his aim then. At all other times he is on his feet, and whoever
            // is slowed goes no faster than he may, as a player's window has him do: a step that is refused costs the server less.
            var since = (turn + (uint)id) % round;
            var aims = since <= _figures.Of(FightAbility.CoveringFire)!.AimTurns + 1;
            if (!aims)
            {
                _walked[i] += (ClientTurn(turn) - ClientTurn(turn - 1)) * (OnlyWalks(id, turn) ? FootSpeeds.StrollCmPerSecond : FootSpeeds.WalkCmPerSecond);
                _at[i] = Place(i);
            }

            People[id].Movement = aims ? Movement.Still : Movement.Walking;
            if (since % _figures.PauseTurns == 0 && since != _figures.PauseTurns)
            {
                _presses[_pressed++] = new(id, since == 0 ? FightAbility.CoveringFire : FightAbility.ControlledBurst);
            }

            if ((turn + (7 * (uint)id)) % ReplyEveryTurns == 0)
            {
                _presses[_pressed++] = new(id, FightAbility.CoolingPulse);
            }
        }
    }

    /// <inheritdoc />
    public FightSight Sight(int from, int at) => IsBehindAWall(from, at) ? FightSight.Still : FightSight.Clear;

    /// <inheritdoc />
    public int GetsThere(int from, int at) => IsBehindAWall(from, at) ? BehindAWall : 1000;

    // Every wall is asked, also when one has already answered.
    private bool IsBehindAWall(int from, int at)
    {
        var (shooter, target) = (At(from), At(at));
        var behind = false;
        foreach (var wall in _walls)
        {
            behind |= !Sightline.Passes(Ground.SmallWorld, shooter.XCm, shooter.ZCm, target.XCm, target.ZCm, wall.On, wall.HeightCm);
        }

        return behind;
    }

    private void StandUp(int id, uint turn)
    {
        var he = new Fighter(id, _figures, turn);
        he.Mark(_aimsAt[id - 1]);
        People[id] = he;
    }

    // To and fro over ten metres along x. Nobody turns at the same time as the one beside him.
    private State Place(int i)
    {
        var walked = (int)(((_walked[i] / Wire.ClientTurnsPerSecond) + (i * 370)) % (2 * WalkCm));
        var (fromX, z) = _from[i];
        return walked < WalkCm
            ? new State(fromX + walked, z, Heading.Normalise(9000))
            : new State(fromX + (2 * WalkCm) - walked, z, Heading.Normalise(-9000));
    }

    // Forty metres square, each half in rows of its own, and each marks the one as far in on the other side, 22 m away.
    private Solid[] Heap()
    {
        const int west = -12_000;
        const int south = 8000;
        const int across = 4000;
        const int deep = 1800;
        var half = _from.Length / 2;
        var columns = (int)Math.Ceiling(Math.Sqrt(half * (across - WalkCm) / (double)deep));
        var rows = (half + columns - 1) / columns;
        for (var i = 0; i < half; i++)
        {
            var x = west + (i % columns * (across - WalkCm) / columns);
            var z = south + (i / columns * deep / rows);
            _from[i] = (x, z);
            _from[i + half] = (x, z + across - deep);
            _aimsAt[i] = i + half + 1;
            _aimsAt[i + half] = i + 1;
        }

        return [.. Enumerable.Range(0, Walls).Select(w => Wall(west + 200 + (w % 4 * 1000) + (w / 4 * 200), south + (((w / 4) + 1) * 1000)))];
    }

    // Two by two with twenty metres between, and a wall half way between them in some of the groups.
    private Solid[] Groups()
    {
        const int west = -18_000;
        const int south = 2000;
        const int between = 2000;
        const int nextX = 1700;
        const int nextZ = 2500;
        var groups = _from.Length / 4;
        var side = (int)Math.Ceiling(Math.Sqrt(groups));
        for (var i = 0; i < _from.Length; i++)
        {
            var (group, isFar, isSecond) = (i / 4, i % 4 / 2, i % 2);
            _from[i] = (west + (group % side * nextX) + (isSecond * 200), south + (group / side * nextZ) + (isFar * between));
            _aimsAt[i] = (isFar == 0 ? i + 2 : i - 2) + 1;
        }

        return
        [
            .. Enumerable.Range(0, Walls).Select(w =>
            {
                var (x, z) = _from[w * groups / Walls * 4];
                return Wall(x + 200 + (w % 2 * 400), z + (between / 2) - 50);
            }),
        ];
    }

    private static Solid Wall(int xCm, int zCm) => new(new Obstacle(xCm, zCm, xCm + 300, zCm + 100), 180);
}
