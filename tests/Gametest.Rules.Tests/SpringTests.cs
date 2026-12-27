using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>What goes from one place to another softly at both ends.</summary>
public class SpringTests
{
    [Fact]
    public void ItBeginsSoftlyComesToRestAndDoesNotGoPast()
    {
        var (at, rate, before) = (0.0, 0.0, 0.0);
        var steps = new List<double>();
        for (var i = 0; i < 60; i++)
        {
            (at, rate) = Spring.Toward((at, rate), 10, 20, 1.0 / 60);
            Assert.InRange(at, before, 10);
            steps.Add(at - before);
            before = at;
        }

        Assert.True(steps[0] < steps.Max() / 2, $"{steps[0]} of {steps.Max()}");
        Assert.Equal((10, 0), (Math.Round(at, 4), Math.Round(rate, 3)));
    }

    [Fact]
    public void ItIsTheSameWhateverThePicturesAre()
    {
        (double At, double Rate) After(int pictures)
        {
            var one = (At: 3.0, Rate: -4.0);
            for (var i = 0; i < pictures; i++)
            {
                one = Spring.Toward(one, -2, 16, 0.3 / pictures);
            }

            return one;
        }

        Assert.Equal(After(1).At, After(40).At, 1e-9);
        Assert.Equal(After(1).Rate, After(40).Rate, 1e-9);
    }

    [Fact]
    public void NoTimeChangesNothing() => Assert.Equal((3, -4), Spring.Toward((3, -4), 10, 16, 0));
}
