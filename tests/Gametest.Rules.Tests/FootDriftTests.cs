using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class FootDriftTests
{
    private const double Tolerance = 1e-9;

    private static void Near(double expected, double actual) =>
        Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

    /// <summary>A flat foot at (x, z), heel and toe on the ground.</summary>
    private static FootSample Flat(double x, double z) => new(x, z, Heel: 0.08, Toe: 0.02);

    /// <summary>A foot in the air: both heel and toe well above their lowest.</summary>
    private static FootSample Up(double x, double z) => new(x, z, Heel: 0.30, Toe: 0.20);

    [Fact]
    public void AFootThatStaysPutDoesNotDrift()
    {
        var drift = FootDrift.Measure([Up(0, 0), Flat(1, 2), Flat(1, 2), Flat(1, 2), Up(0, 0)]);
        Near(0, drift.Metres);
        Assert.Equal(1, drift.Spans);
    }

    [Fact]
    public void TheDriftIsTheFarthestTheFootGetsFromWhereItWasPlanted()
    {
        var drift = FootDrift.Measure([Up(0, 0), Flat(0, 0), Flat(0.03, 0.04), Flat(0.01, 0), Up(0, 0)]);
        Near(0.05, drift.Metres);
    }

    [Fact]
    public void TheWorstSpanCounts()
    {
        var drift = FootDrift.Measure(
            [
                Flat(0, 0), Flat(0, 0.01), Flat(0, 0), Up(0, 0),
                Flat(5, 5), Flat(5, 5.02), Flat(5, 5), Up(0, 0),
                Flat(9, 9), Flat(9, 9), Flat(9, 9),
            ]);
        Near(0.02, drift.Metres);
        Assert.Equal(3, drift.Spans);
    }

    [Fact]
    public void AHeelThatIsLowWhileTheToesAreUpIsNotPlanted()
    {
        // Heel strike: the heel is down but the toes are still high and the foot still swings forward.
        var drift = FootDrift.Measure(
            [new FootSample(0, 0, 0.08, 0.09), new FootSample(0, 0.2, 0.08, 0.09), Flat(0, 0.3), Flat(0, 0.3), Flat(0, 0.3)]);
        Near(0, drift.Metres);
        Assert.Equal(1, drift.Spans);
    }

    [Fact]
    public void ThePlantedBandIsMeasuredFromEachPointsOwnLowest()
    {
        // The heel's lowest is 0.10 and the toe's 0.05; a sample 0.029 above both is planted, 0.031 is not.
        var drift = FootDrift.Measure(
        [
            new FootSample(0, 0, 0.10, 0.05),
            new FootSample(0, 0.01, 0.129, 0.079),
            new FootSample(0, 0.005, 0.11, 0.06),
            new FootSample(0, 0.5, 0.131, 0.05),
        ]);
        Near(0.01, drift.Metres);
        Assert.Equal(1, drift.Spans);
    }

    [Fact]
    public void ASpanOfFewerThanThreeSamplesIsNotCounted()
    {
        // A foot that brushes the ground for two samples on its way through was not planted; its slide is not counted.
        var drift = FootDrift.Measure(
            [Up(0, 0), Flat(0, 0), Flat(0, 0.5), Up(0, 0), Flat(1, 1), Flat(1, 1.01), Flat(1, 1.02), Up(0, 0)]);
        Near(0.02, drift.Metres);
        Assert.Equal(1, drift.Spans);
    }

    [Fact]
    public void NoSamplesGiveNoSpans()
    {
        var drift = FootDrift.Measure([]);
        Near(0, drift.Metres);
        Assert.Equal(0, drift.Spans);
    }

    [Theory]
    [InlineData(0.0299, true)]
    [InlineData(0.03, false)]
    [InlineData(0.05, false)]
    public void HoldsOnlyUnderThreeCentimetres(double metres, bool holds) =>
        Assert.Equal(holds, new DriftMeasured(metres, 2).Holds);

    [Fact]
    public void AFootNeverPlantedTwiceDoesNotHold() =>
        Assert.False(new DriftMeasured(0, 1).Holds);
}
