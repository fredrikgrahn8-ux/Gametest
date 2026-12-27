using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class HeadAlongSightTests
{
    private const float Near = 1e-5f;
    private static readonly Vector3 Aim = Vector3.Normalize(new Vector3(0.2f, -0.1f, 1));
    private static readonly Vector3 Foremost = new(0.1f, 1.6f, 0.3f);

    /// <summary>So far back on the line, and a little beside it.</summary>
    private static Vector3 At(float back) => Foremost - (back * Aim) + new Vector3(0.001f, 0.002f, 0);

    private static float Back(Vector3 head) => Vector3.Dot(Foremost - head, Aim);

    [Fact]
    public void TheFirstTimeItIsWhereItIsAsked()
    {
        var head = new HeadAlongSight();

        Assert.InRange(Vector3.Distance(At(0.1f), head.Go(At(0.1f), Foremost, Aim, 1.0 / 60)), 0, Near);
    }

    // 4 cm in one picture, as where the line comes into the neck's reach.
    [Fact]
    public void ALeapBecomesAGlide()
    {
        var head = new HeadAlongSight();
        var before = Back(head.Go(At(0.12f), Foremost, Aim, 1.0 / 60));
        for (var i = 0; i < 60; i++)
        {
            var now = Back(head.Go(At(0.08f), Foremost, Aim, 1.0 / 60));
            Assert.InRange(before - now, 0, 0.01f);
            before = now;
        }

        Assert.InRange(before, 0.08f - 1e-3f, 0.08f + 1e-3f);
    }

    // The eye is on the sight's line, and must stay there: whatever is beside the line is as it was asked.
    [Fact]
    public void ItIsMovedAlongTheLineOnly()
    {
        var head = new HeadAlongSight();
        head.Go(At(0.12f), Foremost, Aim, 1.0 / 60);
        var moved = head.Go(At(0.08f), Foremost, Aim, 1.0 / 60) - At(0.08f);

        Assert.True(moved.Length() > 0.02f);
        Assert.InRange(Vector3.Cross(moved, Aim).Length(), 0, Near);
    }

    // The weapon itself goes, and the head with it: that is no way along the line.
    [Fact]
    public void ItGoesWithTheLine()
    {
        var head = new HeadAlongSight();
        head.Go(At(0.1f), Foremost, Aim, 1.0 / 60);
        var gone = new Vector3(0.05f, 0.1f, -0.2f);

        Assert.InRange(Vector3.Distance(At(0.1f) + gone, head.Go(At(0.1f) + gone, Foremost + gone, Aim, 1.0 / 60)), 0, Near);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(144)]
    [InlineData(1200)]
    public void ItGoesAsFastWithMorePictures(int pictures)
    {
        static float After(int pictures)
        {
            var head = new HeadAlongSight();
            head.Go(At(0.12f), Foremost, Aim, 1.0 / pictures);
            var at = 0f;
            for (var i = 0; i < pictures / 3; i++)
            {
                at = Back(head.Go(At(0.08f), Foremost, Aim, 1.0 / pictures));
            }

            return at;
        }

        Assert.InRange(After(60), 0.08f + 1e-4f, 0.081f);
        Assert.Equal(After(60), After(pictures), 1e-5f);
    }

    // A picture that took long, and one that took no time.
    [Fact]
    public void ItNeverGoesPastWhereItIsAsked()
    {
        var head = new HeadAlongSight();
        head.Go(At(0.12f), Foremost, Aim, 1.0 / 60);

        Assert.Equal(0.12f, Back(head.Go(At(0.08f), Foremost, Aim, 0)), Near);
        Assert.InRange(Back(head.Go(At(0.08f), Foremost, Aim, 5)), 0.08f - 0.001f, 0.12f);
    }

    [Fact]
    public void WhoHasHadTheWeaponDownBeginsAnew()
    {
        var head = new HeadAlongSight();
        head.Go(At(0.12f), Foremost, Aim, 1.0 / 60);
        head.LetGo();

        Assert.InRange(Vector3.Distance(At(0.08f), head.Go(At(0.08f), Foremost, Aim, 1.0 / 60)), 0, Near);
    }

    // It is asked in every picture of everybody who aims.
    [Fact]
    public void ItLeavesNoGarbage()
    {
        var head = new HeadAlongSight();
        head.Go(At(0.12f), Foremost, Aim, 1.0 / 60);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            head.Go(At(0.08f + (i * 1e-5f)), Foremost, Aim, 1.0 / 60);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
