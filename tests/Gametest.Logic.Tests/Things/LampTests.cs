using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class LampTests
{
    [Fact]
    public void TheFiguresAreThirtySixHundredWattsAndOneWattHourPerSecond()
    {
        Assert.Equal(3600, Lamp.DrawW);
        Assert.Equal(1, Lamp.WhPerSecond);
        Assert.Equal(Lamp.WhPerSecond, Lamp.DrawW / 3600);
    }

    [Fact]
    public void NothingCarriedDrawsFromNothing() =>
        Assert.Equal(0, Lamp.DrawFrom([]));

    [Fact]
    public void ACrateIsSkippedAndAPackWithChargeIsChosen() =>
        Assert.Equal(2, Lamp.DrawFrom([(1, ThingKind.Crate, 0), (2, ThingKind.Pack, 30)]));

    [Fact]
    public void AnEmptyPackIsSkippedAndACassetteWithChargeIsChosen() =>
        Assert.Equal(3, Lamp.DrawFrom([(2, ThingKind.Pack, 0), (3, ThingKind.Cassette, 10_000)]));

    [Fact]
    public void EmptyCellsDrawFromNothing() =>
        Assert.Equal(0, Lamp.DrawFrom([(2, ThingKind.Pack, 0), (4, ThingKind.Pack, 0)]));

    [Fact]
    public void TheFirstCarriedWinsNotTheFuller() =>
        Assert.Equal(3, Lamp.DrawFrom([(3, ThingKind.Cassette, 1), (2, ThingKind.Pack, 30)]));

    [Fact]
    public void ACrateNeverLightsALamp() =>
        Assert.Equal(0, Lamp.DrawFrom([(5, ThingKind.Crate, 99)]));

    [Fact]
    public void ANullListIsRefused() =>
        Assert.Throws<ArgumentNullException>(() => Lamp.DrawFrom(null!));

    [Fact]
    public void ALampNeverDrawsFromAToolOrASuit()
    {
        Assert.Equal(3, Lamp.DrawFrom([(1, ThingKind.Tool, 5), (2, ThingKind.Suit, 5), (3, ThingKind.Pack, 30)]));
        Assert.Equal(0, Lamp.DrawFrom([(1, ThingKind.Tool, 5)]));
    }

    [Fact]
    public void ALampNeverDrawsFromATorch() =>
        Assert.Equal(2, Lamp.DrawFrom([(1, ThingKind.Torch, 5), (2, ThingKind.Pack, 30)]));
}
