namespace Gametest.Rules.Tests;

public class FilmShotTests
{
    [Fact]
    public void AShortLineIsAShotWithTheMatchsOwnCamera()
    {
        var shot = FilmShot.Read("out 5 17:20 rain -1700,250.5 67");

        Assert.Equal(("out", (byte)2, true, false), (shot.Name, shot.Weather, shot.IsSeen, shot.FadesIn));
        Assert.Equal(DayClock.Parse("17:20"), shot.DayMs);
        Assert.Equal([5, -1700, 250.5, 67], new[] { shot.Seconds, shot.X, shot.Z, shot.Heading });
        Assert.Equal(Camera.CameraRig.DefaultPitchDegrees, shot.Pitch.At(0.3), 1e-9);
        Assert.Null(shot.Mate);
    }

    [Fact]
    public void EveryWordOfALineIsTaken()
    {
        var shot = FilmShot.Read("cut 7 18:00 fog 1,2 3 speed=1.4 mate=-2,1.5 pitch=10:30 distance=6 aside=-20:20 lens=50 then=clear@2.5 silo=closed work=1 shot=3 heard=4 nobody fade=both");

        Assert.Equal((-2, 1.5, 0), shot.Mate);
        Assert.Equal(new FilmGlide(10, 30), shot.Pitch);
        Assert.Equal(new FilmGlide(6, 6), shot.Distance);
        Assert.Equal(((byte)0, 2.5), shot.Then);
        Assert.Equal(("closed", 1, false, true, true), (shot.Silo, shot.Work, shot.IsSeen, shot.FadesIn, shot.FadesOut));
        Assert.Equal([1.4, 3, 4, 50], new[] { shot.Speed, shot.ShotAt!.Value, shot.HeardAt!.Value, shot.Lens.From });
    }

    [Fact]
    public void TwoWorkAndCarryEachTheirOwn()
    {
        var both = FilmShot.Read("lift 7 18:00 clear 1,2 3 work=3,2 load=12,20.5");
        var one = FilmShot.Read("lift 7 18:00 clear 1,2 3 work=3 load=12");

        Assert.Equal((3, 2, (12, 20.5)), (both.Work, both.MateWork, both.LoadKg));
        Assert.Equal((3, null, (12, 12)), (one.Work, one.MateWork, one.LoadKg));
    }

    [Fact]
    public void AGlideIsSlowAtBothEndsAndStaysThere()
    {
        var glide = new FilmGlide(10, 20);

        Assert.Equal([10, 10, 15, 20, 20], new[] { glide.At(-1), glide.At(0), glide.At(0.5), glide.At(1), glide.At(2) });
        Assert.InRange(glide.At(0.1), 10.01, 10.9);
    }

    [Fact]
    public void WhatIsForPeopleIsPassedOver() => Assert.Single(FilmShot.ReadAll(["# the evening", "", "  a 1 12:00 clear 0,0 0"]));

    [Theory]
    [InlineData("a 1 12:00 clear 0,0")]
    [InlineData("a 1 12:00 snow 0,0 0")]
    [InlineData("a 1 12:00 clear 0,0 0 sings")]
    [InlineData("a 1 12:00 clear 0,0,0 0")]
    [InlineData("a 1 12:00 clear 0,0 0 then=rain")]
    [InlineData("a one 12:00 clear 0,0 0")]
    public void ALineThatCannotBeUnderstoodIsRefusedWithItsWords(string line) =>
        Assert.Contains(line, Assert.Throws<FormatException>(() => FilmShot.Read(line)).Message, StringComparison.Ordinal);
}
