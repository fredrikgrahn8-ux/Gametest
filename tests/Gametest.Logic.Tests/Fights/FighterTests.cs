using Gametest.Logic.Fights;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FighterTests
{
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const FightAbility Fire = FightAbility.CoveringFire;
    private const FightAbility Pulse = FightAbility.CoolingPulse;

    private static readonly FightFigures F = FightTestFigures.Ours;

    // As ours, but the pulse does not go when one is overheated.
    private static readonly FightFigures Strict = F with
    {
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>(F.Abilities) { [Pulse] = F.Of(Pulse)! with { GoesWhenOver = false } },
    };

    [Fact]
    public void ANewOneIsWholeAndMayPressAll()
    {
        var he = new Fighter(1, F, 100);
        Assert.Equal((1, 2000, 500, 0, 0), (he.Id, he.SuitTenths, he.BodyTenths, he.Heat, he.Lock));
        Assert.Null(he.Marked);
        Assert.Null(he.Aims);
        Assert.False(he.IsDown);
        Assert.False(he.Shows(100));
        Assert.Equal((100u, 0u), (he.Reckoned, he.Told));

        he.Mark(2);
        Assert.Equal(2, he.Marked);
        Assert.All(Enum.GetValues<FightAbility>(), ability => Assert.Equal(FightRefusal.None, he.MayPress(ability, 100, F)));
    }

    // Him, with that one thing in the way.
    [Theory]
    [InlineData(FightRefusal.None, (FightAbility)99, 100, FightRefusal.NoSuchAbility)]
    [InlineData(FightRefusal.None, (FightAbility)0, 100, FightRefusal.NoSuchAbility)]
    [InlineData(FightRefusal.Down, Burst, 100, FightRefusal.Down)]
    [InlineData(FightRefusal.Down, Fire, 100, FightRefusal.Down)]
    [InlineData(FightRefusal.Down, Pulse, 100, FightRefusal.Down)]
    [InlineData(FightRefusal.Overheated, Pulse, 100, FightRefusal.Overheated)]
    [InlineData(FightRefusal.Aims, Burst, 100, FightRefusal.Aims)]
    [InlineData(FightRefusal.Aims, Fire, 100, FightRefusal.Aims)]
    [InlineData(FightRefusal.Runs, Burst, 100, FightRefusal.Runs)]
    [InlineData(FightRefusal.Runs, Fire, 100, FightRefusal.Runs)]
    [InlineData(FightRefusal.NobodyMarked, Burst, 100, FightRefusal.NobodyMarked)]
    [InlineData(FightRefusal.NobodyMarked, Fire, 100, FightRefusal.NobodyMarked)]
    [InlineData(FightRefusal.NobodyMarked, Pulse, 100, FightRefusal.None)]
    [InlineData(FightRefusal.Pause, Burst, 104, FightRefusal.Pause)]
    [InlineData(FightRefusal.Pause, Burst, 105, FightRefusal.None)]
    [InlineData(FightRefusal.Pause, Fire, 104, FightRefusal.Pause)]
    [InlineData(FightRefusal.Pause, Fire, 105, FightRefusal.None)]
    [InlineData(FightRefusal.Pause, Pulse, 104, FightRefusal.Pause)]
    [InlineData(FightRefusal.Pause, Pulse, 105, FightRefusal.None)]
    [InlineData(FightRefusal.Recovers, Burst, 109, FightRefusal.Recovers)]
    [InlineData(FightRefusal.Recovers, Burst, 110, FightRefusal.None)]
    [InlineData(FightRefusal.Recovers, Fire, 109, FightRefusal.Recovers)]
    [InlineData(FightRefusal.Recovers, Fire, 110, FightRefusal.None)]
    [InlineData(FightRefusal.Recovers, Pulse, 109, FightRefusal.Recovers)]
    [InlineData(FightRefusal.Recovers, Pulse, 110, FightRefusal.None)]
    public void EachRefusalHasItsReason(FightRefusal inTheWay, FightAbility ability, uint turn, FightRefusal answer)
    {
        var he = Him();
        Put(he, inTheWay, ability);
        Assert.Equal(answer, he.MayPress(ability, turn, Strict));
    }

    [Fact]
    public void AReplyMadeForItGoesWhenOverheated()
    {
        var he = Him();
        he.Heat = 6_000;
        Assert.Equal(FightRefusal.None, he.MayPress(Pulse, 100, F));
        he.Heat = 5_999;
        Assert.Equal(FightRefusal.None, he.MayPress(Pulse, 100, Strict));
    }

    [Fact]
    public void TheWeaponGoesHoweverHotHeIs()
    {
        var he = Him();
        he.Heat = 10_000;
        Assert.Equal(FightRefusal.None, he.MayPress(Burst, 100, F));
        Assert.Equal(FightRefusal.None, he.MayPress(Fire, 100, F));
    }

    [Fact]
    public void AReplyGoesInThePauseWhileAimingAndAtARun()
    {
        var he = Him();
        he.ActsFrom = 200;
        he.TakeAim(Fire, 100, 106);
        he.Movement = Movement.Running;
        Assert.Equal(FightRefusal.None, he.MayPress(Pulse, 100, F));
    }

    // One waits for each by itself: a reply gives no pause to the weapon, and what recovers is that ability alone.
    [Fact]
    public void AReplyAndARecoveryHoldNothingElseBack()
    {
        var he = Him();
        he.RepliesFrom = 200;
        he.SetReady(Pulse, 200);
        he.SetReady(Fire, 110);
        Assert.Equal(FightRefusal.None, he.MayPress(Burst, 100, F));
        Assert.Equal((0u, 110u, 200u), (he.ReadyFrom(Burst), he.ReadyFrom(Fire), he.ReadyFrom(Pulse)));
    }

    // Everything from that reason on is in the way at once; what would come before it is not.
    [Theory]
    [InlineData(Fire, FightRefusal.Down)]
    [InlineData(Fire, FightRefusal.Aims)]
    [InlineData(Fire, FightRefusal.Runs)]
    [InlineData(Fire, FightRefusal.NobodyMarked)]
    [InlineData(Fire, FightRefusal.Pause)]
    [InlineData(Pulse, FightRefusal.Down)]
    [InlineData(Pulse, FightRefusal.Overheated)]
    [InlineData(Pulse, FightRefusal.Pause)]
    public void TheFirstReasonIsTheAnswer(FightAbility ability, FightRefusal first)
    {
        var he = Him();
        for (var reason = first; reason <= FightRefusal.Recovers; reason++)
        {
            Put(he, reason, ability);
        }

        Assert.Equal(first, he.MayPress(ability, 100, Strict));
        Assert.Equal(FightRefusal.NoSuchAbility, he.MayPress((FightAbility)99, 100, Strict));
    }

    [Fact]
    public void AWalkHoldsNothingBack()
    {
        var he = Him();
        he.Movement = Movement.Walking;
        Assert.All(Enum.GetValues<FightAbility>(), ability => Assert.Equal(FightRefusal.None, he.MayPress(ability, 100, F)));
    }

    [Fact]
    public void HeShowsWhileHeMovesAndAfterAShot()
    {
        var he = Him();
        he.ShowsUntil = 100;
        Assert.True(he.Shows(99));
        Assert.False(he.Shows(100));
        he.Movement = Movement.Walking;
        Assert.True(he.Shows(100));
        he.Movement = Movement.Running;
        Assert.True(he.Shows(100));
    }

    // A body below nothing would be a mistake, but not one that lets him fight on.
    [Theory]
    [InlineData(1, false)]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    public void HeIsDownWithNoBodyLeft(int body, bool down)
    {
        var he = Him();
        he.BodyTenths = body;
        Assert.Equal(down, he.IsDown);
    }

    [Fact]
    public void AnAimBeginsAndEndsWhole()
    {
        var he = Him();
        he.TakeAim(Fire, 100, 106);
        Assert.Equal((Fire, 100u, 106u), (he.Aims, he.AimsFrom, he.GoesAt));
        he.EndAim();
        Assert.Equal((null, 0u, 0u), (he.Aims, he.AimsFrom, he.GoesAt));
    }

    [Fact]
    public void ANewMarkStartsAtNothing()
    {
        var he = Him();
        he.Lock = 5_000;
        he.Mark(3);
        Assert.Equal((3, 0), (he.Marked, he.Lock));

        he.Lock = 5_000;
        he.Mark(3);
        Assert.Equal((3, 5_000), (he.Marked, he.Lock));

        Named("whom", Assert.Throws<ArgumentException>(() => he.Mark(1)));
        Assert.Equal((3, 5_000), (he.Marked, he.Lock));

        he.Mark(null);
        Assert.Null(he.Marked);
        Assert.Equal(0, he.Lock);
    }

    // The one after the last is the nearest that nobody knows.
    [Fact]
    public void TheNumberAfterTheLastAbilityIsNone() => AnAbilityNobodyKnowsIsNeverReady((int)Enum.GetValues<FightAbility>()[^1] + 1);

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(99)]
    public void AnAbilityNobodyKnowsIsNeverReady(int ability)
    {
        Named("ability", Assert.Throws<ArgumentOutOfRangeException>(() => Him().ReadyFrom((FightAbility)ability)));
        Named("ability", Assert.Throws<ArgumentOutOfRangeException>(() => Him().SetReady((FightAbility)ability, 1)));
    }

    // Whether there is such an ability is told by its number alone: a gap would let an unknown one through.
    [Fact]
    public void TheNumbersOfTheAbilitiesHaveNoGap()
    {
        var numbers = Enum.GetValues<FightAbility>().Select(ability => (int)ability).ToArray();
        Assert.Equal(Enumerable.Range(1, numbers.Length), numbers);
    }

    // Asked for everybody in every turn. The first round is not counted: what is made once is made in it. The collections themselves are
    // not counted either: when .NET has collected in the background meanwhile, it adds the room this thread had left to what it has used.
    [Fact]
    public void AskingAllocatesNothing()
    {
        var he = Him();
        _ = AskAll(he);
        long bytes = 0;
        var goes = 0;
        for (var i = 0; i < 1000; i++)
        {
            if (i % 100 == 0)
            {
                GC.Collect(); // what .NET keeps only until the next collection is then built anew, and counted
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            goes += AskAll(he);
            bytes += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Assert.Equal(0, bytes);
        Assert.Equal(3000, goes);
    }

    private static int AskAll(Fighter he)
    {
        var goes = 0;
        for (var ability = Burst; ability <= Pulse; ability++)
        {
            if (!he.Shows(100) && he.ReadyFrom(ability) <= 100 && he.MayPress(ability, 100, F) == FightRefusal.None)
            {
                goes++;
            }
        }

        return goes;
    }

    private static Fighter Him()
    {
        var he = new Fighter(1, F, 100);
        he.Mark(2);
        return he;
    }

    private static void Put(Fighter he, FightRefusal inTheWay, FightAbility ability)
    {
        switch (inTheWay)
        {
            case FightRefusal.Down:
                he.BodyTenths = 0;
                break;
            case FightRefusal.Overheated:
                he.Heat = 6_000;
                break;
            case FightRefusal.Aims:
                he.TakeAim(Fire, 100, 106);
                break;
            case FightRefusal.Runs:
                he.Movement = Movement.Running;
                break;
            case FightRefusal.NobodyMarked:
                he.Mark(null);
                break;
            case FightRefusal.Pause when ability == Pulse:
                he.RepliesFrom = 105;
                break;
            case FightRefusal.Pause:
                he.ActsFrom = 105;
                break;
            case FightRefusal.Recovers:
                he.SetReady(ability, 110);
                break;
        }
    }
}
