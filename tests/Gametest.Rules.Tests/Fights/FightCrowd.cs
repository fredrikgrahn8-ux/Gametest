using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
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

    /// <summary>Within 30 m of the middle of the fallen car (<see cref="TheCar"/>), half of them to and fro close beside its things. At most a hundred.</summary>
    AtTheCar,
}

/// <summary>
/// People who walk, take aim and press, by the turn's number alone: no chance and no clock. It is its own ground, with twelve
/// low walls that are asked about one and all at each question: a load of the right size, and no rule of cover. All are within
/// the one deepest cell of <see cref="BotCheck.WalkPattern.Load"/>. A crowd <see cref="FightSpread.AtTheCar"/> is there instead, and
/// its walls are the car's things.
/// </summary>
internal sealed class FightCrowd : IFightGround
{
    private const int WalkCm = 1000;
    private const int ReplyEveryTurns = 60;
    private const int ActionsForAHeavy = 6;
    private const int Walls = 12;
    private const int BehindAWall = 370;
    private const int MostAtTheCar = 100;
    private const int BesideWalkCm = 300;

    private readonly FightFigures _figures;
    private readonly (int XCm, int ZCm)[] _from; // each one's place at the west end of his walk; his number less one is his place in the row
    private readonly int[] _walkCm; // how far it is to the east end of it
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
        _walkCm = [.. Enumerable.Repeat(WalkCm, count)];
        _aimsAt = new int[count];
        _walked = new long[count];
        _at = new State[count];
        _presses = new FightPress[2 * count];
        OnlyWalks = (id, turn) => People[id].OnlyWalks(turn);
        _walls = spread switch
        {
            FightSpread.OneHeap => Heap(),
            FightSpread.AtTheCar => AtTheCar(),
            _ => Groups(),
        };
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

    // To and fro along x, over ten metres or, beside a thing, three. Nobody turns at the same time as the one beside him.
    private State Place(int i)
    {
        var walked = (int)(((_walked[i] / Wire.ClientTurnsPerSecond) + (i * 370)) % (2 * _walkCm[i]));
        var (fromX, z) = _from[i];
        return walked < _walkCm[i]
            ? new State(fromX + walked, z, Heading.Normalise(9000))
            : new State(fromX + (2 * _walkCm[i]) - walked, z, Heading.Normalise(-9000));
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

    // One half goes three metres to and fro along the north and south sides of the things, close to them. The other half goes ten
    // metres where nothing is in the way, evenly spread over the place. Each marks one of the other half, and is marked by him.
    private Solid[] AtTheCar()
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_from.Length, MostAtTheCar);
        var place = TheCar.Place;
        Solid[] things = [.. place.Things.Select(t => t.Solid)];
        var half = _from.Length / 2;
        (int XCm, int ZCm)[] beside =
        [
            // Round all of them on the south side, then on the north, and then the same 60 cm farther out.
            .. Enumerable.Range(0, 4 * things.Length).Select(n =>
            {
                var (on, round, gap) = (things[n % things.Length].On, n / things.Length, n < 2 * things.Length ? 60 : 120);
                return ((on.MinXCm + on.MaxXCm - BesideWalkCm) / 2, round % 2 == 0 ? on.MinZCm - gap : on.MaxZCm + gap);
            }),
        ];
        (int XCm, int ZCm)[] open =
        [
            .. Enumerable.Range(-10, 21).SelectMany(row => Enumerable.Range(-10, 21).Select(column => (place.XCm + (column * 300) - (WalkCm / 2), place.ZCm + (row * 300))))
                .Where(from => IsAtThePlace(from) && things.All(t => t.On.Crossed(from.Item1, from.Item2, from.Item1 + WalkCm, from.Item2, 60) is null)),
        ];
        for (var i = 0; i < half; i++)
        {
            _from[i] = beside[i];
            _walkCm[i] = BesideWalkCm;
            _from[i + half] = open[i * open.Length / half];
            _aimsAt[i] = i + half + 1;
            _aimsAt[i + half] = i + 1;
        }

        return things;

        // Both ends of the walk are within thirty metres of the middle.
        bool IsAtThePlace((int XCm, int ZCm) from) =>
            new[] { from.XCm, from.XCm + WalkCm }.All(x => Cell.DistanceCm(new State(x, from.ZCm, 0), new State(place.XCm, place.ZCm, 0)) < 3000);
    }

    private static Solid Wall(int xCm, int zCm) => new(new Obstacle(xCm, zCm, xCm + 300, zCm + 100), 180);
}
