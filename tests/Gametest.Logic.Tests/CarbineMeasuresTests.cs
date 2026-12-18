using Gametest.Logic;
using Xunit;

namespace Gametest.Logic.Tests;

public class CarbineMeasuresTests
{
    /*
     * The middle carbine: B 360, d 21 (210 tenths), R 260, H 65, S 240, theta 17.5 deg, M 180, h 50.
     *
     * Length: S + R + B = 240 + 260 + 360 = 860.
     * Weight, in grams, rounded once at the end:
     *   barrel   pi/4 * (21^2 - 8.4^2) * 360 = pi/4 * 370.44 * 360 = 104 739.5 mm3 = 104.7395 cm3; x 7.85 = 822.20
     *   receiver 260 * 65 * 30 = 507 000 mm3 = 507 cm3; x 0.35 = 177.45; x 7.85 = 1 392.98
     *   stock    240 * 110 * 40 = 1 056 000 mm3 = 1 056 cm3; x 0.30 = 316.8; x 1.2 = 380.16
     *   grip     60
     *   magazine 180 * 70 * 25 = 315 000 mm3 = 315 cm3; x 0.35 = 110.25; x 1.2 = 132.30
     *   sight    120 + 2 * 50 = 220
     *   sum      822.20 + 1 392.98 + 380.16 + 60 + 132.30 + 220 = 3 007.65 -> 3008.
     * Butt: (-240, 0).
     * Grip hand: x = 0.25 * 260 - 60 * sin 17.5 deg = 65 - 60 * 0.30071 = 46.96 -> 47;
     *            y = -65 / 2 - 60 * cos 17.5 deg = -32.5 - 60 * 0.95372 = -89.72 -> -90.
     * Support hand: x = 260 + 0.3 * 360 = 368; y = -21 / 2 - 20 = -30.5 -> -31 (half away from zero).
     * Sight line: x = 0.5 * 260 = 130; y = 65 / 2 + 50 = 82.5 -> 83.
     */
    [Fact]
    public void TheMiddleCarbine()
    {
        var m = CarbineMeasures.Of(new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, 50, 0));
        Assert.Equal(860, m.OverallLengthMm);
        Assert.Equal(3008, m.WeightG);
        Assert.Equal(new Point2(-240, 0), m.Butt);
        Assert.Equal(new Point2(47, -90), m.GripHand);
        Assert.Equal(new Point2(368, -31), m.SupportHand);
        Assert.Equal(new Point2(130, 83), m.SightLine);
    }

    /*
     * The smallest of every number: B 280, d 16, R 220, H 50, S 200, theta 10 deg, M 120, h 30.
     * Length: 200 + 220 + 280 = 700.
     * Weight: barrel pi/4 * (256 - 40.96) * 280 = 47 288 mm3 -> 371.22 g; receiver 220*50*30 = 330 cm3 x .35 x 7.85
     * = 906.68; stock 200*110*40 = 880 cm3 x .3 x 1.2 = 316.8; grip 60; magazine 120*70*25 = 210 cm3 x .35 x 1.2
     * = 88.2; sight 120 + 60 = 180; sum 1 922.90 -> 1923.
     * Butt (-200, 0). Grip hand: x = 55 - 60 sin 10 deg = 55 - 10.42 = 44.58 -> 45; y = -25 - 60 cos 10 deg
     * = -25 - 59.09 = -84.09 -> -84. Support hand: x = 220 + 84 = 304; y = -8 - 20 = -28. Sight line: x = 110;
     * y = 25 + 30 = 55.
     */
    [Fact]
    public void TheSmallestCarbine()
    {
        var m = CarbineMeasures.Of(new CarbineRecipe(280, 160, 220, 50, 200, 100, 120, 30, 0));
        Assert.Equal(700, m.OverallLengthMm);
        Assert.Equal(1923, m.WeightG);
        Assert.Equal(new Point2(-200, 0), m.Butt);
        Assert.Equal(new Point2(45, -84), m.GripHand);
        Assert.Equal(new Point2(304, -28), m.SupportHand);
        Assert.Equal(new Point2(110, 55), m.SightLine);
    }

    /*
     * The largest of every number: B 440, d 26, R 300, H 80, S 280, theta 25 deg, M 240, h 70.
     * Length: 280 + 300 + 440 = 1020.
     * Weight: barrel pi/4 * (676 - 108.16) * 440 = 196 223 mm3 -> 1 540.42 g; receiver 300*80*30 = 720 cm3 x .35
     * x 7.85 = 1 978.20; stock 280*110*40 = 1 232 cm3 x .3 x 1.2 = 443.52; grip 60; magazine 240*70*25 = 420 cm3
     * x .35 x 1.2 = 176.4; sight 120 + 140 = 260; sum 4 458.54 -> 4459.
     * Butt (-280, 0). Grip hand: x = 75 - 60 sin 25 deg = 75 - 25.36 = 49.64 -> 50; y = -40 - 60 cos 25 deg
     * = -40 - 54.38 = -94.38 -> -94. Support hand: x = 300 + 132 = 432; y = -13 - 20 = -33. Sight line: x = 150;
     * y = 40 + 70 = 110.
     */
    [Fact]
    public void TheLargestCarbine()
    {
        var m = CarbineMeasures.Of(new CarbineRecipe(440, 260, 300, 80, 280, 250, 240, 70, 0));
        Assert.Equal(1020, m.OverallLengthMm);
        Assert.Equal(4459, m.WeightG);
        Assert.Equal(new Point2(-280, 0), m.Butt);
        Assert.Equal(new Point2(50, -94), m.GripHand);
        Assert.Equal(new Point2(432, -33), m.SupportHand);
        Assert.Equal(new Point2(150, 110), m.SightLine);
    }

    [Fact]
    public void TheShortestAndLongestLengthsOverAllRanges()
    {
        Assert.Equal(700, CarbineMeasures.Of(new CarbineRecipe(280, 210, 220, 65, 200, 175, 180, 50, 0)).OverallLengthMm);
        Assert.Equal(1020, CarbineMeasures.Of(new CarbineRecipe(440, 210, 300, 65, 280, 175, 180, 50, 0)).OverallLengthMm);
    }

    [Fact]
    public void TheSeedChangesNoMeasure()
    {
        var a = CarbineMeasures.Of(new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, 50, 0));
        var b = CarbineMeasures.Of(new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, 50, 99));
        Assert.Equal(a, b);
    }

    [Fact]
    public void TheLineIsTabSeparatedInTheOrderOfTheColumns()
    {
        var m = CarbineMeasures.Of(new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, 50, 0));
        Assert.Equal("middle\t860\t3008\t-240\t0\t47\t-90\t368\t-31\t130\t83", m.ToLine("middle"));
    }

    [Fact]
    public void ALineOfDifferentMeasuresReadsDifferently()
    {
        var m = CarbineMeasures.Of(new CarbineRecipe(440, 260, 300, 80, 280, 250, 240, 70, 0));
        Assert.Equal("x\t1020\t4459\t-280\t0\t50\t-94\t432\t-33\t150\t110", m.ToLine("x"));
    }
}
