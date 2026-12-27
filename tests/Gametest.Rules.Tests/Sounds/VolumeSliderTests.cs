using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class VolumeSliderTests
{
    // A bus's volume comes after its limiter, so what a slider adds goes over the ceiling.
    [Theory]
    [InlineData(6, 0)]
    [InlineData(0.5, 0)]
    [InlineData(0, 0)]
    [InlineData(-12, -12)]
    [InlineData(-40, -40)]
    [InlineData(-90, -40)]
    public void WhatWasKeptOverTheTopIsReadAsTheTop(double kept, double read) => Assert.Equal(read, VolumeSlider.Kept(kept));
}
