using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Fights;

// The word for what somebody is behind: when it changes, and against whom it is asked. The figures are the tests' own, and places are in centimetres from the car's middle.
public class CoverWordTests
{
    private const int Him = 2;
    private const int Third = 3;
    private static readonly FightFigures Ours = FightFile.Parse(OurFight.Json); // near is 1.3 m
    private static readonly SolidWorld Car = SolidWorld.Of(false, false, true);

    // Behind the plate W1 and behind the brake shoe against one in the east, and in the open.
    private static readonly (int X, int Z) East = (600, -100);
    private static readonly (int X, int Z) BehindThePlate = (-1_370, -100);
    private static readonly (int X, int Z) BehindTheShoe = (-120, 0);
    private static readonly (int X, int Z) Open = (-1_500, -100);

    [Fact]
    public void AWordStandsAMomentBeforeItChanges()
    {
        const long At = 5_000;
        var word = new CoverWord();
        Assert.Equal(Covered.Open, word.Look(Covered.Open, Him, 0));
        for (var ms = At; ms < At + 200; ms += 50)
        {
            Assert.Equal(Covered.Open, word.Look(Covered.Thin, Him, ms));
        }

        Assert.Equal(Covered.Open, word.Look(Covered.Thin, Him, At + 199));
        Assert.Equal(Covered.Thin, word.Look(Covered.Thin, Him, At + 200));

        // There and back within 150 ms is never shown, however often, and the time does not add up.
        for (var ms = At + 1_000; ms < At + 3_000; ms += 200)
        {
            Assert.Equal(Covered.Thin, word.Look(Covered.Open, Him, ms));
            Assert.Equal(Covered.Thin, word.Look(Covered.Open, Him, ms + 149));
            Assert.Equal(Covered.Thin, word.Look(Covered.Thin, Him, ms + 150));
        }

        // Another answer on the way there begins its own time.
        Assert.Equal(Covered.Thin, word.Look(Covered.Solid, Him, At + 4_000));
        Assert.Equal(Covered.Thin, word.Look(Covered.Hidden, Him, At + 4_150));
        Assert.Equal(Covered.Thin, word.Look(Covered.Hidden, Him, At + 4_349));
        Assert.Equal(Covered.Hidden, word.Look(Covered.Hidden, Him, At + 4_350));
    }

    [Fact]
    public void AnotherMarkIsSaidAtOnce()
    {
        var word = new CoverWord();
        Assert.Equal(Covered.Thin, word.Look(Covered.Thin, Him, 0));
        Assert.Equal(Covered.Thin, word.Look(Covered.Solid, Him, 10));
        Assert.Equal(Covered.Hidden, word.Look(Covered.Hidden, Third, 20));

        // What was on its way about the one before says nothing of this one.
        Assert.Equal(Covered.Hidden, word.Look(Covered.Solid, Third, 215));
        Assert.Equal(Covered.Open, word.Look(Covered.Open, 0, 220));
        Assert.Equal(Covered.Solid, word.Look(Covered.Solid, Him, 230));
    }

    // From the east he stands behind the plate and I in the open; from the west it is the other way round.
    [Fact]
    public void WhatHeIsBehindAndWhatIAmBehindAreTwoAnswers()
    {
        Assert.Equal((Covered.Thin, Covered.Open), Said(East, marked: Him, (Him, BehindThePlate)));
        Assert.Equal((Covered.Open, Covered.Thin), Said(BehindThePlate, marked: Him, (Him, East)));
        Assert.Equal((Covered.Solid, Covered.Open), Said((1_800, 0), marked: Him, (Him, BehindTheShoe)));
        Assert.Equal((Covered.Hidden, Covered.Hidden), Said((-500, 2_600), marked: Him, (Him, (-500, 1_130))));
    }

    [Fact]
    public void WithNobodyMarkedItIsAgainstWhoAims()
    {
        // The plate is between me and the third, and nothing between me and the one I mark.
        ((int, (int, int)) Marked, (int, (int, int)) Aims) two = ((Him, (-1_370, 600)), (Third, East));
        Assert.Equal(Covered.Thin, Said(BehindThePlate, 0, s => Aiming(s, Third, 60), two.Marked, two.Aims).Own);
        Assert.Equal(Covered.Open, Said(BehindThePlate, Him, s => Aiming(s, Third, 60), two.Marked, two.Aims).Own);
        Assert.Equal((Covered.Open, Covered.Open), Said(BehindThePlate, 0, two.Marked, two.Aims));

        // Of two who aim it is the one that the screen tells of, and he who takes aim comes before them all.
        Assert.Equal(Covered.Open, Said(BehindThePlate, 0, s => Aiming(Aiming(s, Third, 60), Him, 80), two.Marked, two.Aims).Own);
        Assert.Equal(Covered.Thin, Said(BehindThePlate, 0, s => Takes(Aiming(Aiming(s, Third, 60), Him, 80), Third), two.Marked, two.Aims).Own);

        // It is said for as long as he aims, also when the warning has gone.
        Assert.Equal(Covered.Thin, Said(BehindThePlate, 0, s => Aiming(s, Third, 60) with { AimWarningStands = false }, two.Marked, two.Aims).Own);
    }

    [Fact]
    public void WhoLiesThereIsBehindNothing()
    {
        ClientSees HeLies(ClientSees s) => s with { Others = [.. s.Others.Select(o => o with { LiesDown = true })] };
        Assert.Equal((Covered.Open, Covered.Open), Said(East, Him, HeLies, (Him, BehindThePlate)));
        Assert.Equal((Covered.Open, Covered.Open), Said(BehindThePlate, Him, HeLies, (Him, East)));
        Assert.Equal((Covered.Open, Covered.Open), Said(BehindThePlate, 0, s => HeLies(Aiming(s, Him, 60)), (Him, East)));
        Assert.Equal((Covered.Open, Covered.Open), Said(East, Him, s => s with { Suit = new(0, BodyState.Downed) }, (Him, BehindThePlate)));
    }

    [Fact]
    public void OutsideAFightNothingIsReckoned()
    {
        Assert.Equal((Covered.Open, Covered.Open), Said(East, Him, s => s with { Fight = null }, (Him, BehindThePlate)));
        Assert.Equal((Covered.Open, Covered.Open), Said(BehindThePlate, Him, s => Aiming(s, Him, 60) with { Fight = null }, (Him, East)));

        // Nor of what a silent server told a while ago, nor of one who is not drawn.
        Assert.Equal((Covered.Open, Covered.Open), Said(East, Him, s => s with { Word = new(WordKind.Silent, 12) }, (Him, BehindThePlate)));
        Assert.Equal((Covered.Open, Covered.Open), Said(East, Third, (Him, BehindThePlate)));
    }

    // He is where he is drawn, a little behind what the server told last: the word is of what one sees.
    [Fact]
    public void HisPlaceIsTheDrawnOne()
    {
        var sees = Knows(East, (Him, BehindThePlate));
        var said = new CoverWords().Look(sees, Him, Car, Ground.SmallWorld, _ => InWorld(Open));
        Assert.Equal(Covered.Open, said.TargetCover);
    }

    // Outside the small world nobody knows the ground, and what is solid alone is asked.
    [Fact]
    public void OutsideTheSmallWorldTheGroundIsNotAsked()
    {
        var sees = Knows((CoarseMap.HalfSizeCm - TheCar.Place.XCm, 0), (Him, (0, 0)));
        var said = new CoverWords().Look(sees, Him, Car, Ground.SmallWorld, _ => (CoarseMap.HalfSizeCm + 300, TheCar.Place.ZCm));
        Assert.Equal((Covered.Open, Covered.Open), (said.TargetCover, said.OwnCover));
    }

    // Each has a time of its own, and one who is marked anew is spoken of at once.
    [Fact]
    public void TheWordsWaitEachForItself()
    {
        var words = new CoverWords();
        var at = BehindThePlate;
        (Covered, Covered) Look(long ms, int marked = Him) => words.Look(Knows(East, (Him, at), (Third, BehindTheShoe)) with { NowMs = ms }, marked, Car, Ground.SmallWorld, id => InWorld(id == Him ? at : BehindTheShoe))
            is var s ? (s.TargetCover, s.OwnCover) : default;
        Assert.Equal((Covered.Thin, Covered.Open), Look(0));
        at = Open;
        Assert.Equal((Covered.Thin, Covered.Open), Look(100));
        Assert.Equal((Covered.Thin, Covered.Open), Look(299));
        Assert.Equal((Covered.Open, Covered.Open), Look(300));
        Assert.Equal((Covered.Solid, Covered.Open), Look(301, Third));
    }

    // With nobody marked it is my cover that is spoken of, against whoever aims: another one of them is no other subject.
    [Fact]
    public void MyOwnWordWaitsAlsoWhenAnotherAims()
    {
        var words = new CoverWords();
        ((int Id, (int X, int Z) At) Open, (int Id, (int X, int Z) At) PastThePlate) = ((Him, (-1_370, 600)), (Third, East));
        Covered Look(long ms, int who, int marked = 0) => words.Look(
            (who == 0 ? Knows(BehindThePlate, Open, PastThePlate) : Aiming(Knows(BehindThePlate, Open, PastThePlate), who, 60)) with { NowMs = ms },
            marked, Car, Ground.SmallWorld, id => InWorld(id == Him ? Open.At : PastThePlate.At)).OwnCover;

        // That one begins to aim is said at once, and that nobody does any more.
        Assert.Equal(Covered.Open, Look(0, 0));
        Assert.Equal(Covered.Thin, Look(50, Third));
        Assert.Equal(Covered.Open, Look(100, 0));
        Assert.Equal(Covered.Thin, Look(150, Third));

        // Two who aim with near the same percent, first the one and then the other: it does not flicker.
        for (var ms = 200; ms < 2_000; ms += 100)
        {
            Assert.Equal(Covered.Thin, Look(ms, Him));
            Assert.Equal(Covered.Thin, Look(ms + 50, Third));
        }

        Assert.Equal(Covered.Thin, Look(2_000, Him));
        Assert.Equal(Covered.Thin, Look(2_199, Him));
        Assert.Equal(Covered.Open, Look(2_200, Him));

        // Whom I mark is another subject.
        Assert.Equal(Covered.Thin, Look(2_250, Him, marked: Third));
        Assert.Equal(Covered.Open, Look(2_300, Him));
    }

    // Against the same one all the time, who walks out from behind the plate between us and back.
    [Fact]
    public void MyOwnWordWaitsAsHisDoes()
    {
        var words = new CoverWords();
        Covered Look(long ms, (int X, int Z) his) => words.Look(Knows(BehindThePlate, (Him, his)) with { NowMs = ms }, Him, Car, Ground.SmallWorld, _ => InWorld(his)).OwnCover;
        Assert.Equal(Covered.Thin, Look(0, East));
        Assert.Equal(Covered.Thin, Look(100, (-1_370, 600)));
        Assert.Equal(Covered.Thin, Look(200, East));
        Assert.Equal(Covered.Thin, Look(300, (-1_370, 600)));
        Assert.Equal(Covered.Thin, Look(499, (-1_370, 600)));
        Assert.Equal(Covered.Open, Look(500, (-1_370, 600)));
    }

    private static (Covered His, Covered Own) Said((int X, int Z) me, int marked, params (int Id, (int X, int Z) At)[] others) => Said(me, marked, s => s, others);

    private static (Covered His, Covered Own) Said((int X, int Z) me, int marked, Func<ClientSees, ClientSees> with, params (int Id, (int X, int Z) At)[] others)
    {
        var said = new CoverWords().Look(
            with(Knows(me, others)), marked, Car, Ground.SmallWorld, id => others.Any(o => o.Id == id) ? InWorld(others.First(o => o.Id == id).At) : null);
        return (said.TargetCover, said.OwnCover);
    }

    private static ClientSees Knows((int X, int Z) me, params (int Id, (int X, int Z) At)[] others) => new()
    {
        NowMs = 10_000,
        WorldAtMs = 10_000,
        E = EHeld.No,
        Fight = new(Ours),
        Suit = new(100, BodyState.Healthy),
        XCm = InWorld(me).X,
        ZCm = InWorld(me).Z,
        Others = [.. others.Select(o => new OtherSeen(o.Id, (byte)o.Id, InWorld(o.At).X, InWorld(o.At).Z))],
    };

    private static ClientSees Aiming(ClientSees sees, int id, int percent) => sees with { Others = [.. sees.Others.Select(o => o.Id == id ? o with { AimPercent = percent } : o)] };

    private static ClientSees Takes(ClientSees sees, int id) => sees with { Others = [.. sees.Others.Select(o => o.Id == id ? o with { TakesAimSeconds = 0.5 } : o)] };

    private static (int X, int Z) InWorld((int X, int Z) at) => (TheCar.Place.XCm + at.X, TheCar.Place.ZCm + at.Z);
}
