using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class VolumeSliderTests
{
    // The master's volume comes after its limiter, so what its slider adds goes over the ceiling.
    [Theory]
    [InlineData(6, 0)]
    [InlineData(0.5, 0)]
    [InlineData(0, 0)]
    [InlineData(-12, -12)]
    [InlineData(-40, -40)]
    [InlineData(-90, -40)]
    public void WhatWasKeptOverTheTopIsReadAsTheTop(double kept, double read) => Assert.Equal(read, VolumeSlider.Kept(kept));

    // Whoever sets the volumes, the page or what was kept, neither is held outside its slider.
    [Theory]
    [InlineData(6, 3, 0, 0)]
    [InlineData(-12, 0.5, -12, 0)]
    [InlineData(-90, -6, -40, -6)]
    public void NoVolumeIsHeldOutsideItsSlider(double all, double wind, double allHeld, double windHeld)
    {
        var held = new Volumes(all, wind);

        Assert.Equal((allHeld, windHeld), (held.AllDb, held.WindDb));
    }
}
