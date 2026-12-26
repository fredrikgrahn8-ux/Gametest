using Gametest.Logic.Fights;

namespace Gametest.Logic.Tests.Fights;

public class FightTurnOrderTests
{
    private const int Turns = 200;
    private const int Each = 4;

    private static readonly FightFigures Varied = FightTestFigures.Ours with { HarmVariesPerMille = 350 };

    // Two servers may take people and presses in any order; only each one's own presses keep theirs.
    [Fact]
    public void TheOrderChangesNothing()
    {
        var asItIs = new Battle(peopleBackwards: false, pressesBackwards: false);
        var people = new Battle(peopleBackwards: true, pressesBackwards: false);
        var presses = new Battle(peopleBackwards: false, pressesBackwards: true);
        var kinds = new HashSet<FightEventKind>();
        for (var turn = 101u; turn <= 100 + Turns; turn++)
        {
            var told = asItIs.Run(turn);
            Assert.Equal(told, people.Run(turn));
            Assert.Equal(told, presses.Run(turn));
            Assert.Equal(asItIs.State(), people.State());
            Assert.Equal(asItIs.State(), presses.State());
            kinds.UnionWith(told.Select(e => e.Kind));
        }

        // The fight had everything in it, or it would have shown nothing.
        Assert.Equal(Enum.GetValues<FightEventKind>(), kinds.Order());
        Assert.Contains(asItIs.State(), he => he.Body == 0);
        Assert.Contains(asItIs.State(), he => he.Body != 0);
    }

    private sealed record Standing(
        int Id,
        int Suit,
        int Body,
        int Heat,
        int Lock,
        int? Marked,
        (FightAbility? Aims, uint From, uint GoesAt) Aim,
        (uint Acts, uint Replies, uint Shows, uint Reckoned) Clocks,
        (uint Burst, uint Fire, uint Pulse) Ready,
        uint Told);

    // Four against four, 1 to 4 and 5 to 8. Everything they do is by a fixed table.
    private sealed class Battle : IFightGround
    {
        private readonly FightTurn _fight = new(Varied, 20_261_226);
        private readonly Dictionary<int, Fighter> _people = [];
        private readonly bool _pressesBackwards;
        private uint _turn;

        public Battle(bool peopleBackwards, bool pressesBackwards)
        {
            _pressesBackwards = pressesBackwards;
            for (var i = 1; i <= 2 * Each; i++)
            {
                var id = peopleBackwards ? (2 * Each) + 1 - i : i;
                _people.Add(id, new Fighter(id, Varied, 100));
            }
        }

        public List<FightEvent> Run(uint turn)
        {
            _turn = turn;
            var presses = new List<FightPress>();
            for (var i = 1; i <= 2 * Each; i++)
            {
                var id = _pressesBackwards ? (2 * Each) + 1 - i : i;
                var he = _people[id];
                var row = (turn * 7) + ((uint)id * 13);
                he.Movement = row % 11 == 0 ? Movement.Walking : Movement.Still;
                if (!he.IsDown && he.Marked is null)
                {
                    he.Mark(Opponent(id));
                }

                // Two tables, so that he sometimes presses twice. By the second alone a burst is always in the way of the heavy.
                Press(presses, id, ((turn * 3) + ((uint)id * 5)) % 7);
                Press(presses, id, row % 5);
            }

            var events = new List<FightEvent>();
            _fight.Run(turn, _people, presses.ToArray(), this, events);
            return [.. events.OrderBy(e => e.Who).ThenBy(e => e.Number)];
        }

        public List<Standing> State() =>
        [
            .. _people.Values.OrderBy(he => he.Id).Select(he => new Standing(
                he.Id,
                he.SuitTenths,
                he.BodyTenths,
                he.Heat,
                he.Lock,
                he.Marked,
                (he.Aims, he.AimsFrom, he.GoesAt),
                (he.ActsFrom, he.RepliesFrom, he.ShowsUntil, he.Reckoned),
                (he.ReadyFrom(FightAbility.ControlledBurst), he.ReadyFrom(FightAbility.CoveringFire), he.ReadyFrom(FightAbility.CoolingPulse)),
                he.Told)),
        ];

        public FightSight Sight(int from, int at) => (((_turn * 3) + ((uint)from * 5) + (uint)at) % 17) switch
        {
            0 => FightSight.Gone,
            < 4 => FightSight.Still,
            _ => FightSight.Clear,
        };

        public int GetsThere(int from, int at) => ((_turn + ((uint)from * 3) + ((uint)at * 7)) % 3) switch
        {
            0 => 0,
            1 => 433,
            _ => 1000,
        };

        private static void Press(List<FightPress> presses, int id, uint pick)
        {
            FightAbility? ability = pick switch
            {
                0 => FightAbility.ControlledBurst,
                1 => FightAbility.CoveringFire,
                2 => FightAbility.CoolingPulse,
                _ => null,
            };
            if (ability is { } pressed)
            {
                presses.Add(new(id, pressed));
            }
        }

        // The first of the other side who stands, so that several shoot at one.
        private int? Opponent(int id)
        {
            var first = id <= Each ? Each + 1 : 1;
            for (var other = first; other < first + Each; other++)
            {
                if (!_people[other].IsDown)
                {
                    return other;
                }
            }

            return null;
        }
    }
}
