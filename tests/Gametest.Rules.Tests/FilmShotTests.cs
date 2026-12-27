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
    public void TheCameraGoesAlongUnlessItIsToldToStand()
    {
        var along = FilmShot.Read("a 5 17:20 clear 0,0 90 speed=2");
        var stands = FilmShot.Read("a 5 17:20 clear 0,0 90 speed=2 stands=0.4");
        var still = FilmShot.Read("a 5 17:20 clear 0,0 90 speed=2 stands=0.4 gaze=0.5");

        Assert.Equal([0.1, 0.1], new[] { along.StandsAt(0.1), along.GazesAt(0.1) });
        Assert.Equal([0.4, 0.1, 0.4, 0.9], new[] { stands.StandsAt(0.1), stands.GazesAt(0.1), stands.StandsAt(0.9), stands.GazesAt(0.9) });
        Assert.Equal([0.4, 0.5, 0.4, 0.5], new[] { still.StandsAt(0.1), still.GazesAt(0.1), still.StandsAt(0.9), still.GazesAt(0.9) });
    }

    [Fact]
    public void AGlideIsSlowAtBothEndsAndStaysThere()
    {
        var glide = new FilmGlide(10, 20);

        Assert.Equal([10, 10, 15, 20, 20], new[] { glide.At(-1), glide.At(0), glide.At(0.5), glide.At(1), glide.At(2) });
        Assert.InRange(glide.At(0.1), 10.01, 10.9);
    }

    // Looking toward x all the time: one part ahead, one to the right, which is toward z, and one straight back.
    [Fact]
    public void TheyWalkOneWayAfterTheOtherAndLookTheSame()
    {
        var shot = FilmShot.Read("a 6 12:00 clear 10,20 90 speed=2 way=0,90,180");

        Assert.Equal([0, 0, 90, 90, 180, 180], new[] { shot.WayAt(-1), shot.WayAt(1.9), shot.WayAt(2.1), shot.WayAt(3.9), shot.WayAt(4.1), shot.WayAt(7) });
        foreach (var (at, x, z) in new[] { (0.0, 0.0, 0.0), (1, 2, 0), (2, 4, 0), (3, 4, 2), (4, 4, 4), (5, 2, 4), (6, 0, 4), (7, -2, 4) })
        {
            var walked = shot.WalkedAt(at);
            Assert.Equal(x, walked.X, 1e-9);
            Assert.Equal(z, walked.Z, 1e-9);
        }

        var ahead = FilmShot.Read("a 6 12:00 clear 10,20 90 speed=2").WalkedAt(5);
        Assert.Equal(10, ahead.X, 1e-9);
        Assert.Equal(0, ahead.Z, 1e-9);
    }

    [Fact]
    public void WhatIsForPeopleIsPassedOver() => Assert.Single(FilmShot.ReadAll(["# the evening", "", "  a 1 12:00 clear 0,0 0"]));

    [Theory]
    [InlineData("a 1 12:00 clear 0,0")]
    [InlineData("a 1 12:00 snow 0,0 0")]
    [InlineData("a 1 12:00 clear 0,0 0 sings")]
    [InlineData("a 1 12:00 clear 0,0,0 0")]
    [InlineData("a 1 12:00 clear 0,0 0 then=rain")]
    [InlineData("a 1 12:00 clear 0,0 0 stands=1.2")]
    [InlineData("a 1 12:00 clear 0,0 0 gaze=-0.1")]
    [InlineData("a one 12:00 clear 0,0 0")]
    public void ALineThatCannotBeUnderstoodIsRefusedWithItsWords(string line) =>
        Assert.Contains(line, Assert.Throws<FormatException>(() => FilmShot.Read(line)).Message, StringComparison.Ordinal);

    [Fact]
    public void TheySlowlyCreepAndDoNotAimUnlessItSaysSo()
    {
        var plain = FilmShot.Read("a 4 12:00 clear 0,0 0 speed=1.7");
        var said = FilmShot.Read("a 4 12:00 clear 0,0 0 speed=1.7 strolls aims");

        Assert.False(plain.Strolls || plain.Aims);
        Assert.True(said.Strolls && said.Aims);
    }

    // Straight to the side he goes in a circle about the mark, and looks at it all the way.
    [Theory]
    [InlineData(90)]
    [InlineData(-90)]
    public void WhoKeepsHisFaceToAMarkGoesRoundIt(int way)
    {
        var shot = FilmShot.Read(FormattableString.Invariant($"a 12 12:00 clear 5,5 0 speed=5 way={way} round=10"));
        for (var seconds = 0.0; seconds <= 12; seconds += 0.5)
        {
            var (x, z) = shot.WalkedAt(seconds);

            Assert.Equal(10, Math.Sqrt((x * x) + ((z + 10) * (z + 10))), 0.01);
            Assert.Equal(0, Math.IEEERemainder(shot.HeadingAt(seconds) - (-way / 90 * seconds * 5 / 10 * 180 / Math.PI), 360), 0.2);
        }
    }

    [Fact]
    public void WithoutAMarkHeLooksOneWay()
    {
        Assert.Equal(72, FilmShot.Read("a 4 12:00 clear 0,0 72 speed=5 way=90").HeadingAt(3));
        Assert.Throws<FormatException>(() => FilmShot.Read("a 4 12:00 clear 0,0 72 round=0"));
    }

    // Stands, goes and stands: a third of the shot each.
    [Fact]
    public void AShotCanStartAndStop()
    {
        var shot = FilmShot.Read("a 6 12:00 clear 0,0 90 speed=0,5,0 way=0,0,0");

        Assert.Equal([0, 5, 0], new[] { shot.SpeedAt(1), shot.SpeedAt(3), shot.SpeedAt(5) });
        Assert.Equal(0, shot.Speed);
        foreach (var (at, x) in new[] { (2.0, 0.0), (3, 5), (6, 10) })
        {
            var walked = shot.WalkedAt(at);
            Assert.Equal(x, walked.X, 1e-9);
            Assert.Equal(0, walked.Z, 1e-9);
        }
    }

    [Fact]
    public void WhoGoesRoundAMarkCanStartAndStopToo()
    {
        var shot = FilmShot.Read("a 6 12:00 clear 0,0 0 speed=0,5,0 way=90,90,90 round=10");

        Assert.Equal((0.0, 0.0), shot.WalkedAt(1.9));
        Assert.Equal(-5 * 2 / 10.0 * 180 / Math.PI, shot.HeadingAt(6), 0.2);
        Assert.Equal(shot.HeadingAt(4.1), shot.HeadingAt(6), 1e-9);
    }

    [Fact]
    public void OneSpeedGoesForAllTheWays()
    {
        var shot = FilmShot.Read("a 6 12:00 clear 0,0 0 speed=5 way=0,90");

        Assert.Equal([5, 5], new[] { shot.SpeedAt(1), shot.SpeedAt(5) });
    }

    [Theory]
    [InlineData("a 6 12:00 clear 0,0 0 speed=5,0 way=0,90,180")]
    [InlineData("a 6 12:00 clear 0,0 0 way=0,90,180 speed=5,0")]
    [InlineData("a 6 12:00 clear 0,0 0 speed=5,0")]
    public void AnyOtherNumberOfSpeedsIsRefused(string line) =>
        Assert.Contains(line, Assert.Throws<FormatException>(() => FilmShot.Read(line)).Message, StringComparison.Ordinal);

    // The bodies are made once for the whole film.
    [Fact]
    public void TheWomanCanBeFirst()
    {
        const string her = "a 1 12:00 clear 0,0 0 woman";
        const string him = "b 1 12:00 clear 0,0 0";

        Assert.True(FilmShot.Read(her).IsWoman);
        Assert.False(FilmShot.Read(him).IsWoman);
        Assert.Equal(2, FilmShot.ReadAll([her, her]).Count);
        Assert.Throws<FormatException>(() => FilmShot.ReadAll([her, him]));
        Assert.Throws<FormatException>(() => FilmShot.ReadAll([him, her]));
    }

    // A word that no script has is a word that nobody finds.
    [Fact]
    public void TheScriptsOfTheFilmToolCanBeReadAndHaveTheWordsForHowOneGoes()
    {
        var shots = (ClientProject.RepoFile("tools", "film", "trial.txt") + "\n" + ClientProject.RepoFile("tools", "film", "ways.txt")).Split('\n').Where(l => l.Trim().Length > 0 && l[0] != '#').Select(FilmShot.Read).ToList();

        Assert.Contains(shots, s => s.Ways.Count > 1 && s.Strolls);
        Assert.Contains(shots, s => s.Aims && s.Round is not null);
    }
}
