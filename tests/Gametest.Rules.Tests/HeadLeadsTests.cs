using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>Whoever stands and turns has his head there first, and his body after it.</summary>
public class HeadLeadsTests
{
    private const int Pictures = 60;
    private const double Step = 1.0 / Pictures;

    /// <summary>What is drawn from picture to picture of a heading that is told; the first is from before anything has happened. Seconds go to a picture as <see cref="At"/> has it.</summary>
    private static List<Drawn> Run(double seconds, Func<double, double> heading, Func<double, bool>? stands = null, Func<double, bool>? weaponUp = null, int pictures = Pictures)
    {
        var leads = new HeadLeads();
        List<Drawn> drawn = [Of(heading(-1), leads.Next(heading(-1), true, false, 1.0 / pictures))];
        for (var i = 1; i <= Math.Round(seconds * pictures); i++)
        {
            // A picture shows what has been told at its beginning.
            var at = (double)(i - 1) / pictures;
            drawn.Add(Of(heading(at), leads.Next(heading(at), stands?.Invoke(at) ?? true, weaponUp?.Invoke(at) ?? false, 1.0 / pictures)));
        }

        return drawn;

        static Drawn Of(double told, HeadTurn turn) => new(told, turn, told - turn.BodyBehind, told - turn.BodyBehind + turn.HeadAhead);
    }

    private static int At(double seconds, int pictures = Pictures) => (int)Math.Round(seconds * pictures);

    private static double AtOnce(double t, double degrees) => t < 0 ? 0 : degrees;

    private static double MostStep(IReadOnlyList<Drawn> drawn, Func<Drawn, double> of) => drawn.Zip(drawn.Skip(1), (one, next) => Math.Abs(Math.IEEERemainder(of(next) - of(one), 360))).Max();

    [Theory]
    [InlineData(60, 60)]
    [InlineData(-60, 60)]
    [InlineData(60, 30)]
    [InlineData(60, 144)]
    public void TheHeadIsThereBeforeTheBody(double degrees, int pictures)
    {
        var seen = Run(1, t => AtOnce(t, degrees), pictures: pictures)[At(0.2, pictures)];

        Assert.InRange(seen.Head, degrees - 5, degrees + 5);
        Assert.InRange(seen.Body, -5, 5);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(-60)]
    public void SoonTheyLookTheSameWay(double degrees)
    {
        var seen = Run(1, t => AtOnce(t, degrees))[At(0.8)];

        Assert.InRange(seen.Head, degrees - 2, degrees + 2);
        Assert.InRange(seen.Body, degrees - 2, degrees + 2);
        Assert.Equal(0, seen.Turn.HeadAhead);
    }

    [Theory]
    [InlineData(180, 1)]
    [InlineData(-180, -1)]
    [InlineData(120, 1)]
    [InlineData(-120, -1)]
    [InlineData(200, -1)]
    [InlineData(-270, 1)]
    public void ItNeverTwistsFartherThanSeventy(double degrees, int side)
    {
        var drawn = Run(1.5, t => AtOnce(t, degrees));

        Assert.All(drawn, d => Assert.InRange(side * d.Turn.HeadAhead, 0, 70));
        Assert.All(drawn, d => Assert.InRange(side * d.Turn.BodyBehind, 0, 180));
        Assert.InRange(drawn.Max(d => side * d.Turn.HeadAhead), 60, 70);
        Assert.Equal(default, drawn[^1].Turn);
    }

    [Theory]
    [InlineData(-120, 35, 50)]
    [InlineData(120, 35, 70)]
    [InlineData(120, -35, 50)]
    [InlineData(-120, 3, 70)]
    public void TheNeckIsTurnedNoFartherThanANeckGoes(double degrees, double chestTurned, double most)
    {
        // Whoever has the weapon let down has the chest turned under the head already.
        var leads = new HeadLeads { ChestTurned = chestTurned };
        leads.Next(0, true, false, Step);

        var ahead = Enumerable.Range(0, At(0.5)).Select(_ => Math.Abs(leads.Next(degrees, true, false, Step).HeadAhead)).ToList();

        Assert.InRange(ahead.Max(), most - 1, most);
        Assert.All(ahead, a => Assert.InRange(Math.Abs((Math.Sign(degrees) * a) - chestTurned), 0, HeadLeads.MostFromChest));
    }

    [Fact]
    public void WhoWalksTurnsAsToday()
    {
        var drawn = Run(1, t => AtOnce(t, 120), stands: _ => false);

        Assert.All(drawn, d => Assert.Equal(default, d.Turn));
    }

    [Theory]
    [InlineData(60, 0.1)]
    [InlineData(120, 0.2)]
    [InlineData(180, 0.05)]
    [InlineData(180, 0.3)]
    [InlineData(-180, 0.45)]
    public void ARaisedWeaponIsWhereItPoints(double degrees, double raisedAt)
    {
        var drawn = Run(1, t => AtOnce(t, degrees), weaponUp: t => t >= raisedAt - 1e-9)[At(raisedAt)..];

        Assert.NotEqual(0, drawn[0].Turn.BodyBehind);
        Assert.All(drawn[At(0.2)..], d => Assert.Equal(default, d.Turn));
        Assert.InRange(MostStep(drawn, d => d.Body), 0, 15 + 1e-9);
        Assert.InRange(MostStep(drawn, d => d.Head), 0, 15 + 1e-9);
    }

    [Theory]
    [InlineData(60, 0.1)]
    [InlineData(180, 0.3)]
    public void WhoWalksOffInTheMiddleOfATurnIsSoonWhereHeGoes(double degrees, double goesAt)
    {
        var drawn = Run(1, t => AtOnce(t, degrees), stands: t => t < goesAt - 1e-9)[At(goesAt)..];

        Assert.NotEqual(0, drawn[0].Turn.BodyBehind);
        Assert.All(drawn[At(0.2)..], d => Assert.Equal(default, d.Turn));
        Assert.InRange(MostStep(drawn, d => d.Body), 0, 15 + 1e-9);
    }

    [Fact]
    public void ATurnThatComesInSmallPiecesIsATurn()
    {
        var drawn = Run(1.5, t => Math.Clamp((t + Step) / 0.6, 0, 1) * 180);

        Assert.Contains(drawn[..At(0.4)], d => d.Turn.HeadAhead >= 30);
        Assert.All(drawn, d => Assert.InRange(d.Turn.HeadAhead, 0, 70));
        // The body has come half a second after the turn was over, and has not leapt after it.
        Assert.All(drawn[At(1.1)..], d => Assert.Equal(default, d.Turn));
        Assert.InRange(MostStep(drawn, d => d.Body), 0, 9.5);
    }

    [Fact]
    public void ASmallTurnIsTheWholeBodys()
    {
        Assert.All(Run(1, t => AtOnce(t, 15)), d => Assert.Equal(default, d.Turn));
        Assert.All(Run(3, t => t < 0 ? 0 : 14 * Math.Sin(5 * t)), d => Assert.Equal(default, d.Turn));
        // Where he stands is where he has come to: a small turn and, after a while, another are two small ones.
        Assert.All(Run(3, t => t < 0 ? 0 : t < 1 ? 14 : 28), d => Assert.Equal(default, d.Turn));
        // A step of a picture is never fifteen here, but the turn is.
        Assert.Contains(Run(1, t => Math.Max(t, 0) * 120), d => d.Turn.HeadAhead > 5);
    }

    [Fact]
    public void ATurnBeginsWhereTheBodyWasAndNothingGoesBack()
    {
        foreach (var drawn in new[] { Run(1.5, t => AtOnce(t, 60)), Run(1.5, t => AtOnce(t, 180)), Run(1.5, t => Math.Clamp((t + Step) / 0.6, 0, 1) * 180), Run(2, t => Math.Clamp(t, 0, 1.2) * 60) })
        {
            // Neither the body nor the head goes the other way, nor past where it is told.
            Assert.All(drawn.Zip(drawn.Skip(1)), pair => Assert.True(pair.Second.Body >= pair.First.Body - 1e-6 && pair.Second.Head >= pair.First.Head - 0.05, $"{pair.First} then {pair.Second}"));
            Assert.All(drawn, d => Assert.True(d.Body <= d.Told + 1e-6 && d.Head <= d.Told + 0.05, $"{d}"));
        }
    }

    [Fact]
    public void WhoSpinsRoundAndRoundIsNotLeftBehind()
    {
        // Two whole turns a second, as fast as the mouse has one come about, and then still.
        var drawn = Run(3, t => Math.Clamp(t, 0, 1.5) * 720);

        Assert.All(drawn, d => Assert.InRange(d.Turn.BodyBehind, -1e-9, 180));
        Assert.All(drawn, d => Assert.InRange(d.Turn.HeadAhead, -1e-9, 70));
        Assert.InRange(MostStep(drawn, d => d.Body), 0, 12 + 1e-9);
        Assert.All(drawn[At(2.2)..], d => Assert.Equal(default, d.Turn));
    }

    [Fact]
    public void WhoIsPutSomewhereElseHasNotTurned()
    {
        var leads = new HeadLeads();
        leads.Next(0, true, false, Step);
        leads.Next(90, true, false, Step);

        leads.Put();

        Assert.Equal(default, leads.Next(150, true, false, Step));
        Assert.Equal(default, leads.Next(150, true, false, Step));
    }

    [Fact]
    public void WhoFallsInTheMiddleOfATurnKeepsHisHeadForAMoment()
    {
        var leads = new HeadLeads();
        leads.Next(0, true, false, Step);
        HeadTurn before = default;
        for (var i = 0; i < At(0.2); i++)
        {
            before = leads.Next(60, true, false, Step);
        }

        // Whoever draws the fall has the body from where it was: nothing of it is behind any more, and the head goes back to it softly.
        leads.LetTheBodyGo();
        var first = leads.Next(60, false, false, Step);

        Assert.Equal(0, first.BodyBehind);
        Assert.InRange(first.HeadAhead, before.HeadAhead - 6, before.HeadAhead);
        for (var i = 1; i < At(0.2); i++)
        {
            first = leads.Next(60, false, false, Step);
        }

        Assert.Equal(default, first);
    }

    /// <summary>One who walks until <paramref name="stopsAt"/>, as another window draws him: his place in whole centimetres, and his pace shown for a fifth of a second after he has stopped (<see cref="GaitTracker.StallMs"/>). In how many of the pictures he stands, before and after.</summary>
    private static List<bool> Walk(int pictures, double metresPerSecond, double stopsAt, double seconds)
    {
        var (leads, was) = (new HeadLeads(), 0.0);
        List<bool> stands = [];
        for (var i = 1; i <= At(seconds, pictures); i++)
        {
            var t = (double)i / pictures;
            var at = Math.Round(Math.Min(t, stopsAt) * metresPerSecond * 100) / 100;
            stands.Add(leads.Stands(t < stopsAt + 0.2 ? metresPerSecond : 0, at - was, 1.0 / pictures));
            was = at;
        }

        return stands;
    }

    [Theory]
    [InlineData(30, 1.7)]
    [InlineData(60, 1.7)]
    [InlineData(60, 5)]
    [InlineData(60, 0.8)]
    [InlineData(144, 1.5)]
    [InlineData(240, 1.7)]
    public void WhoStopsAndTurnsAtOnceStandsWhenHeTurns(int pictures, double metresPerSecond)
    {
        // Whoever hears somebody stops and turns in the same moment, and the turn is over before his pace is no longer shown.
        var stands = Walk(pictures, metresPerSecond, 1, 1.5);

        Assert.DoesNotContain(true, stands[..At(1, pictures)]);
        Assert.DoesNotContain(false, stands[At(1.034, pictures)..]);
    }

    [Fact]
    public void WhoHasNotMovedForLongStands() => Assert.True(new HeadLeads().Stands(0, 0, Step));

    private readonly record struct Drawn(double Told, HeadTurn Turn, double Body, double Head);
}
