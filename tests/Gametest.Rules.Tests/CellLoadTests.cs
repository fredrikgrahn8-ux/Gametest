using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// What a member carries: the cell hears it (sound, shadows), judges by it (the step check) and tells it on (LoadKg).
public class CellLoadTests
{
    private const int StartX = -117_000;

    private const int Crate = 1;

    // A cell on the small world with player 1 at startX, a crate of the recipe lying at its feet, and the pick-up booked.
    private static Cell Carrying(int startX, CrateRecipe? recipe)
    {
        var cell = new Cell(Ground.SmallWorld) { GroundThings = recipe is null ? [] : [(Crate, startX, 0, recipe)] };
        cell.Join(1, new State(startX, 0, 0), "abc");
        if (recipe is not null)
        {
            Pick(cell);
        }

        return cell;
    }

    private static void Pick(Cell cell)
    {
        var booking = cell.TryPickUp(1, Crate, 1).Booking!;
        cell.Settle(booking.Key, BookOutcome.Booked, 2);
    }

    // Walks player 1 east 30 cm a client turn, 450 cm/s, from turn 1 to 5, one client turn per server turn.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> Walk(Cell cell, int startX)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> tick = [];
        for (var turn = 1u; turn <= 5; turn++)
        {
            cell.Update(1, new PlayerState(turn, new State(startX + ((int)turn * 30), 0, 0)));
            tick = cell.Tick(turn);
        }

        return tick;
    }

    private static You YouOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick) => tick.Single(t => t.PlayerId == 1).Message.You!;

    private static byte Sensor1(IReadOnlyList<(int PlayerId, WorldState Message)> tick) =>
        YouOf(tick).Sensors!.Single(n => n.SensorId == 1).Channels;

    [Fact]
    public void ALoadedWalkerOnSoftGroundIsHeardBySensorOneAndAnEmptyOneIsNot()
    {
        Assert.Equal(GroundKind.Soft, Ground.SmallWorld.KindAt(StartX + 150, 0));
        var loaded = Walk(Carrying(StartX, CrateRecipe.Heavy), StartX);
        var empty = Walk(Carrying(StartX, null), StartX);

        Assert.Equal((byte)Channels.Sound, Sensor1(loaded));
        Assert.Equal(37, YouOf(loaded).Signature!.Value.Sound);
        Assert.Equal(0, Sensor1(empty));
        Assert.Equal(24, YouOf(empty).Signature!.Value.Sound);
    }

    [Fact]
    public void CarriedGoesByTheRecipesOfWhatIsCarried()
    {
        Assert.Equal(27_475, Carrying(StartX, CrateRecipe.Heavy).CarriedG(1));
        Assert.Equal(5803, Carrying(StartX, CrateRecipe.First).CarriedG(1));
        Assert.Equal(0, Carrying(StartX, null).CarriedG(1));
        Assert.Equal(0, Carrying(StartX, CrateRecipe.Heavy).CarriedG(99));
    }

    private static UpdateResult StepOf(Cell cell, int cm)
    {
        cell.Update(1, new PlayerState(1, new State(StartX, 0, 0)));
        return cell.Update(1, new PlayerState(16, new State(StartX + cm, 0, 0)));
    }

    [Fact]
    public void ALoadedMemberIsHeldToTheSlowedRunAndAnEmptyOneToTheFullRun()
    {
        Assert.Equal(UpdateResult.Refused, StepOf(Carrying(StartX, CrateRecipe.Heavy), 866));
        Assert.Equal(UpdateResult.Updated, StepOf(Carrying(StartX, CrateRecipe.Heavy), 865));
        Assert.Equal(UpdateResult.Updated, StepOf(Carrying(StartX, null), 1000));
    }

    [Fact]
    public void ALoadedStepIsRefusedAsTooFast()
    {
        var cell = Carrying(StartX, CrateRecipe.Heavy);
        cell.Update(1, new PlayerState(1, new State(StartX, 0, 0)));

        cell.Update(1, new PlayerState(16, new State(StartX + 866, 0, 0)), out var refusal);

        Assert.Equal(StepVerdict.TooFast, refusal!.Verdict);
    }

    [Fact]
    public void ARunnerWhosePickUpIsBookedKeepsBeingUpdated()
    {
        var cell = new Cell(Ground.SmallWorld) { GroundThings = [(Crate, StartX, 0, CrateRecipe.Heavy)] };
        cell.Join(1, new State(StartX, 0, 0), "abc");
        cell.Update(1, new PlayerState(1, new State(StartX, 0, 0)));
        Pick(cell);

        // 53 cm a client turn is 795 cm/s: the empty run, and within the loaded limit (692 cm/s with the margin).
        var results = new List<UpdateResult>();
        for (var turn = 2u; turn <= 8; turn++)
        {
            results.Add(cell.Update(1, new PlayerState(turn, new State(StartX + ((int)(turn - 1) * 53), 0, 0))));
        }

        Assert.All(results, r => Assert.Equal(UpdateResult.Updated, r));
    }

    [Fact]
    public void AfterThePutDownTheSoundIsTheEmptyOneAgain()
    {
        var cell = Carrying(StartX, CrateRecipe.Heavy);
        var down = cell.TryPutDown(1, Crate, 3).Booking!;
        cell.Settle(down.Key, BookOutcome.Booked, 4);

        Assert.Equal(0, cell.CarriedG(1));
        Assert.Equal(24, YouOf(Walk(cell, StartX)).Signature!.Value.Sound);
    }

    [Fact]
    public void AfterAGiveTheTakerCarriesIt()
    {
        var cell = new Cell(Ground.SmallWorld) { GroundThings = [(Crate, StartX, 0, CrateRecipe.Heavy)] };
        cell.Join(1, new State(StartX, 0, 0), "abc");
        cell.Join(2, new State(StartX + 100, 0, 0), "abc");
        Pick(cell);
        var give = cell.TryGive(1, Crate, 2, 3).Booking!;
        cell.Settle(give.Key, BookOutcome.Booked, 4);

        Assert.Equal(0, cell.CarriedG(1));
        Assert.Equal(27_475, cell.CarriedG(2));
    }

    [Fact]
    public void AnAdoptedMemberWithTheHeavyCrateHasTheLoadedSoundAndSendsItsLoadOn()
    {
        var cell = new Cell(Ground.SmallWorld) { GroundThings = [(Crate, StartX, 0, CrateRecipe.Heavy)] };
        cell.Adopt(new HandOver(1, new State(StartX, 0, 0), null, Carried: [Crate]));

        Assert.Equal(37, YouOf(Walk(cell, StartX)).Signature!.Value.Sound);
        Assert.Equal(27, cell.Copies.Single(o => o.PlayerId == 1).LoadKg);
    }

    [Fact]
    public void AShadowThatCarriesIsHeardFartherThanOneThatDoesNot()
    {
        // Walking on soft ground: heat 25 reaches 100 m for a person, sound 24 reaches 72 m, sound 37 reaches 111 m.
        static bool Heard(byte loadKg)
        {
            var cell = new Cell();
            cell.SetShadows(2, [new Other(7, new State(10_500, 0, 0), Pace: (byte)Pace.Walk, Ground: (byte)GroundKind.Soft, LoadKg: loadKg)], 1);
            cell.Join(1, new State(0, 0, 0), "abc");
            for (var turn = 2u; turn <= 12; turn++)
            {
                cell.Tick(turn);
            }

            return cell.Tick(13).Single(t => t.PlayerId == 1).Message.Others.Any(o => o.PlayerId == 7);
        }

        Assert.True(Heard(27));
        Assert.False(Heard(0));
    }
}
