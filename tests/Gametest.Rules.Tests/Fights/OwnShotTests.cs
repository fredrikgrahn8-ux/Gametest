using Gametest.Rules.Fights;

namespace Gametest.Rules.Tests.Fights;

// One's own body stands between the camera and one's own muzzle, so the flash and the line come out beside it, while the camera is behind.
public class OwnShotTests
{
    [Theory]
    [InlineData(0f)]
    [InlineData(6f)]
    [InlineData(-10.9f)]
    [InlineData(21.9f)]
    [InlineData(360f)]
    [InlineData(-345f)] // the same as 15
    public void FromBehindItComesOutPastTheOutline(float cameraAside) => Assert.Equal(0.21f, OwnShot.Beside(cameraAside));

    // Looked at on 29 December 2026. The outline on the left is about 0.13 m from the middle of the chest, and the muzzle is a metre
    // ahead of it, where that is 0.16: from there the body hides the half of the glow. At 0.33 it hung in the air beside the shoulder.
    [Fact]
    public void TheGlowIsHalfBehindTheOutline() => Assert.InRange(OwnShot.EdgeMetres, 0.17f, 0.24f);

    // From there on the camera sees the muzzle itself, or its glow beside the arm: a flash beside the body was then a second one. The butt is at the
    // right shoulder, so the muzzle comes out sooner on that side. There is nothing between the two: on the way the body hid both.
    [Theory]
    [InlineData(-11f)]
    [InlineData(22f)]
    [InlineData(-35f)]
    [InlineData(35f)]
    [InlineData(90f)]
    [InlineData(180f)]
    [InlineData(-170f)]
    [InlineData(346f)] // the same as -14
    public void FromTheSideItIsAsEverybodySeesIt(float cameraAside) => Assert.Null(OwnShot.Beside(cameraAside));

    // Its line holds on to the glow while there is one: loose from it nobody saw where it came from.
    [Theory]
    [InlineData(0, 4f)] // already in the picture of the press
    [InlineData(10, 4f)]
    [InlineData(40, 10f)]
    [InlineData(49, 12.25f)]
    public void TheLineBeginsAtTheGlow(long sinceMs, float to) => Assert.Equal((0f, to), OwnShot.Line(20, sinceMs));

    [Fact]
    public void ThenItGoesInWhereTheShotGoes()
    {
        var (young, old) = (OwnShot.Line(20, 60), OwnShot.Line(20, 70));
        Assert.True(young.From > 0 && old.From > young.From && old.To > young.To && old.From < old.To);
        Assert.Equal(20, OwnShot.Line(20, ShotsShown.FlightMs).From, 3);
        Assert.Equal((0f, 1.5f), OwnShot.Line(1.5f, 10)); // never past what stops it
    }

    // What strikes oneself is a fan of splinters (OwnSparks), and it comes out on the same side when the other stands ahead: the own shot is a round glow and a line, and has none.
    [Fact]
    public void ItHasNoSplinters()
    {
        var flash = MemberOf("    private void FlashOwn(");
        Assert.DoesNotContain("Streak(", flash, StringComparison.Ordinal);
        Assert.Contains("flashes.Add(", flash, StringComparison.Ordinal);
        Assert.Contains("OwnShot.Line(", MemberOf("    private void FlyOwn("), StringComparison.Ordinal);
    }

    // Wiring: only the own shot is drawn so, and only what is drawn: where the line ends, what the spark's way is reckoned from and the light on the ground are as for everybody.
    [Fact]
    public void OnlyWhatIsDrawnOfTheOwnShotIsMoved()
    {
        Assert.Contains("Vector3? beside = shot.Shooter == ownId && way.To is { } goes ? BesideOwn(stage.Chest(ownId), muzzle, goes) : null;", View, StringComparison.Ordinal);
        Assert.Contains("if (beside is { } own)\n            {\n                FlyOwn(own, way.To!.Value, since);\n            }\n            else if (tracer)\n            {\n                Fly(from, way.To!.Value, since);\n            }", View, StringComparison.Ordinal);
        Assert.Contains("if (beside is { } own)\n        {\n            FlashOwn(own, left);\n        }\n        else\n        {\n            flashes.Add(", View, StringComparison.Ordinal);
        Assert.Contains("OwnShot.Beside(Mathf.RadToDeg(looks.SignedAngleTo(goes, Vector3.Up)))", View, StringComparison.Ordinal);
        Assert.Contains("var at = middle + (looks.Dot(muzzle - middle) * looks) + (metres * Vector3.Up.Cross(looks));\n        return at with { Y = muzzle.Y };", View, StringComparison.Ordinal);
        Assert.Contains("place.Ways[ShotsShown.Rounds - 1].From ?? stage.Muzzle(shot.Shooter)", View, StringComparison.Ordinal);
        Assert.Contains("(true, muzzle + (0.12f * ahead), LightEnergy * left / eye)", View, StringComparison.Ordinal);
        Assert.Equal((3, 3, 3), (View.Split("BesideOwn(").Length, View.Split("FlashOwn(").Length, View.Split("FlyOwn(").Length)); // where each is, and its one call
    }

    private static string View { get; } = ClientProject.RepoFile("client", "ShotView.cs").ReplaceLineEndings("\n");

    private static string MemberOf(string head)
    {
        var at = View.IndexOf(head, StringComparison.Ordinal);
        Assert.True(at >= 0, $"there is no {head}");
        return View[at..View.IndexOf("\n    }\n", at, StringComparison.Ordinal)];
    }
}
