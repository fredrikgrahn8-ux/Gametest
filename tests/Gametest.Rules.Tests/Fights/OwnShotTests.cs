using System.Numerics;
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

    // The camera stands behind and a little above, the muzzle is ahead of the chest and to the right of it, and the marked one is ahead, to the left or to the right.
    [Theory]
    [InlineData(0.17f, 0f)]
    [InlineData(-19.83f, 45f)]
    [InlineData(20.17f, -45f)]
    public void TheAngleIsToTheChestOfTheMarkedOne(float markedX, float aside) =>
        Assert.Equal(aside, OwnShot.CameraAside(Camera, Chest, Muzzle, new Vector3(markedX, 1.3f, -21), null)!.Value, 0.01f);

    // Close to a cover nothing is left of the way that the round goes, and what is nothing has no direction: it is the whole way to the marked one that is asked, and the barrel is not.
    [Fact]
    public void WithTheMuzzleAtACoverItIsTheWayToTheMarkedOne()
    {
        var view = MemberOf("    private Vector3? BesideOwn(");
        Assert.Contains("OwnShot.CameraAside(", view, StringComparison.Ordinal);
        Assert.Contains("way.Chest", view, StringComparison.Ordinal);
        Assert.DoesNotContain("way.To", view, StringComparison.Ordinal);
        Assert.Equal(0, OwnShot.CameraAside(Camera, Chest, Muzzle, Muzzle + new Vector3(0, 0, -0.3f), Vector3.UnitX)!.Value, 0.01f);
    }

    // Pressed at once after a click on another, nobody is fired at yet: the barrel says where it goes, however it is raised.
    [Theory]
    [InlineData(0, 0, -1, 0)]
    [InlineData(-1, 1, -1, 45)]
    [InlineData(0, -0.2f, 1, 180)]
    public void WithoutAMarkedOneTheBarrelSays(float x, float y, float z, float aside) =>
        Assert.Equal(aside, Math.Abs(OwnShot.CameraAside(Camera, Chest, Muzzle, null, new Vector3(x, y, z))!.Value), 0.01f);

    [Fact]
    public void WhereNothingSaysItThereIsNoAngle()
    {
        Assert.Null(OwnShot.CameraAside(Camera, Chest, Muzzle, null, null));
        Assert.Null(OwnShot.CameraAside(Camera, Chest, Muzzle, null, Vector3.UnitY));
        Assert.Null(OwnShot.CameraAside(Chest + Vector3.UnitY, Chest, Muzzle, new Vector3(0, 1, -20), null));
        Assert.Equal(0, OwnShot.CameraAside(Camera, Chest, Muzzle, Muzzle + Vector3.UnitY, -Vector3.UnitZ)!.Value, 0.01f); // right over the muzzle: the barrel then
    }

    // The camera's angle goes to and fro over the edge with the steps: which of its two forms a shot has is settled with its first round, and another shot's is its own.
    [Theory]
    [InlineData(-10.9f, -11.1f, 0.21f)]
    [InlineData(-11.1f, -10.9f, null)]
    [InlineData(21.9f, 90f, 0.21f)]
    public void AShotKeepsTheFormItBeganWith(float first, float then, float? metres)
    {
        var form = new OwnShotForm();

        Assert.Null(form.Of(null, true)); // not known yet, and so not settled
        Assert.Equal(metres, form.Of(first, true));
        Assert.Equal(metres, form.Of(then, true));
        Assert.Equal(metres, form.Of(null, true));
        Assert.Equal(metres, form.Of(then, false)); // nor is it the barrel's to say when the marked one is gone
        form.Forget();
        Assert.Equal(OwnShot.Beside(then), form.Of(then, true));
    }

    // Pressed at once after a click from one to another, the barrel is still on the first. It says the form for so long, and no longer: the shot goes to the other.
    [Theory]
    [InlineData(0f, -60f, 0.21f, null)] // from one ahead to one at the right: the line would go from the left shoulder across the head
    [InlineData(-60f, 0f, null, 0.21f)] // and back: hidden behind the body
    public void TheBarrelSaysTheFormOnlyUntilTheMarkedOneIsKnown(float barrel, float marked, float? before, float? after)
    {
        var form = new OwnShotForm();

        Assert.Equal(before, form.Of(barrel, false));
        Assert.Equal(before, form.Of(marked, false)); // the barrel's first word stands, for the steps take it over the edge too
        Assert.Equal(after, form.Of(marked, true));
        Assert.Equal(after, form.Of(barrel, true));
    }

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
        Assert.Equal((0f, 0f), OwnShot.Line(0.3f, 10)); // and with the muzzle at a cover not across the body to it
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

    // Wiring: a round that has nowhere to go yet is asked for again in the next picture, and one that has is left as it is; and the form is one for the whole shot.
    [Fact]
    public void ARoundWithoutAnEndIsAskedForAgain()
    {
        Assert.Contains("if (place.Ways[round].To is null)\n            {\n                place.Ways[round] = WayOf(shot, stage, round);\n            }", View, StringComparison.Ordinal);
        Assert.Contains("place.Form.Of(OwnShot.CameraAside(", View, StringComparison.Ordinal);
        Assert.Contains("Num(way.Chest), Num(barrel)), way.Chest is not null)", View, StringComparison.Ordinal);
        Assert.Contains("Form.Forget();", MemberOf("        public void Clear()", "\n        }\n"), StringComparison.Ordinal);
        Assert.Contains("{ Barrel = id => NodeOf(id)?.BarrelNow }", ClientProject.RepoFile("client", "Match.Fight.cs"), StringComparison.Ordinal);
    }

    // Wiring: only the own shot is drawn so, and only what is drawn: where the line ends, what the spark's way is reckoned from and the light on the ground are as for everybody.
    [Fact]
    public void OnlyWhatIsDrawnOfTheOwnShotIsMoved()
    {
        Assert.Contains("var beside = shot.Shooter == ownId ? BesideOwn(place, stage.Chest(ownId), muzzle, way, stage.Barrel(ownId)) : null;", View, StringComparison.Ordinal);
        Assert.Contains("if (beside is { } own && way.To is { } end)\n            {\n                FlyOwn(own, end, since);\n            }\n            else if (tracer)\n            {\n                Fly(from, way.To!.Value, since);\n            }", View, StringComparison.Ordinal);
        Assert.Contains("if (beside is { } own)\n        {\n            FlashOwn(own, left);\n        }\n        else\n        {\n            flashes.Add(", View, StringComparison.Ordinal);
        Assert.Contains("var at = middle + (looks.Dot(muzzle - middle) * looks) + (metres * Vector3.Up.Cross(looks));\n        return at with { Y = muzzle.Y };", View, StringComparison.Ordinal);
        Assert.Contains("place.Ways[ShotsShown.Rounds - 1].From ?? stage.Muzzle(shot.Shooter)", View, StringComparison.Ordinal);
        Assert.Contains("(true, muzzle + (0.12f * ahead), LightEnergy * left / eye)", View, StringComparison.Ordinal);
        Assert.Equal((3, 3, 3), (View.Split("BesideOwn(").Length, View.Split("FlashOwn(").Length, View.Split("FlyOwn(").Length)); // where each is, and its one call
    }

    private static readonly Vector3 Camera = new(0, 2.6f, 4);
    private static readonly Vector3 Chest = new(0, 1.3f, 0);
    private static readonly Vector3 Muzzle = new(0.17f, 1.45f, -1);

    private static string View { get; } = ClientProject.RepoFile("client", "ShotView.cs").ReplaceLineEndings("\n");

    private static string MemberOf(string head, string end = "\n    }\n")
    {
        var at = View.IndexOf(head, StringComparison.Ordinal);
        Assert.True(at >= 0, $"there is no {head}");
        return View[at..View.IndexOf(end, at, StringComparison.Ordinal)];
    }
}
