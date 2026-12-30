using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class SheetLayoutTests
{
    [Theory]
    [InlineData(0, 200f, 150f)]
    [InlineData(4, 1800f, 150f)]
    [InlineData(5, 200f, 450f)]
    [InlineData(19, 1800f, 1050f)]
    public void CellsRunLeftToRightThenTopToBottom(int index, float x, float y)
    {
        var (cx, cy) = SheetLayout.CellCentre(index);
        Assert.Equal(x, cx, 1e-3f);
        Assert.Equal(y, cy, 1e-3f);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(20)]
    public void AnIndexOutsideTheSheetIsRefused(int index) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SheetLayout.CellCentre(index));

    [Fact]
    public void TheSheetIsFiveCellsBy4()
    {
        Assert.Equal(2000, SheetLayout.Width);
        Assert.Equal(1200, SheetLayout.Height);
        Assert.Equal(380f, SheetLayout.PixelsPerMetre);
    }

    [Fact]
    public void TheMeasuresFileHasTheHeaderTheLinesInOrderAndAFinalNewline()
    {
        var a = CarbineRecipeLine.Parse("barrel-short\t28\t21\t26\t6.5\t24\t17.5\t18\t5\t1");
        var b = CarbineRecipeLine.Parse("barrel-long\t44\t21\t26\t6.5\t24\t17.5\t18\t5\t2");
        var text = SheetLayout.MeasuresFile([a, b]);

        var expected =
            "name\tlength_mm\tweight_g\tbutt_x\tbutt_y\tgrip_x\tgrip_y\tsupport_x\tsupport_y\tsight_x\tsight_y\n"
            + CarbineMeasures.Of(a.Recipe).ToLine("barrel-short") + "\n"
            + CarbineMeasures.Of(b.Recipe).ToLine("barrel-long") + "\n";
        Assert.Equal(expected, text);
        Assert.DoesNotContain('\r', text);
    }

    [Fact]
    public void AnEmptyListIsTheHeaderAlone() =>
        Assert.Equal(
            "name\tlength_mm\tweight_g\tbutt_x\tbutt_y\tgrip_x\tgrip_y\tsupport_x\tsupport_y\tsight_x\tsight_y\n",
            SheetLayout.MeasuresFile([]));

    [Fact]
    public void TheLongestWeaponFitsItsCell()
    {
        Assert.Equal(290f, SheetLayout.WeaponPixelsPerMetre);
        Assert.Equal(15, WeaponListTests.Listed.Count);
        Assert.All(WeaponListTests.Listed, row =>
        {
            var box = WeaponMeasures.Of(row.Line.Mix, row.Line.Recipe).Box;
            Assert.InRange((box.Front - box.Rear) * 0.29, 1, 390);
            Assert.InRange((box.High - box.Low) * 0.29, 1, 290);
            Assert.True(SheetLayout.Holds(box), row.Name);
        });
    }

    [Theory]
    [InlineData(1344, 999, true)]
    [InlineData(1346, 100, false)]
    [InlineData(100, 1001, false)]
    public void AWeaponThatWouldBeCutIsNotHeld(double length, double height, bool holds) =>
        Assert.Equal(holds, SheetLayout.Holds(new(-300, length - 300, -200, height - 200, -30, 30)));

    [Fact]
    public void NullIsRefused() => Assert.Throws<ArgumentNullException>(() => SheetLayout.MeasuresFile(null!));
}
