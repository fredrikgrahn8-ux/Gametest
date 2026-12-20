using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

/// <summary>
/// The two-far preset puts two players 200 m apart on the ground plane. The places, x = -30 000 and x = -10 000 cm
/// (z = 0), were found by scanning the small world: both lie on the firm plain west of the cell border at x = 0, so
/// neither is on the border and neither on soft ground (a run on soft ground reaches only 216 m), and the line between
/// them is clear both ways.
/// </summary>
public class TwoFarPresetTests
{
    private const int DistanceCm = 20_000;

    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "two-far.json")));
    }

    private static long ReachCm(ChannelStrengths strengths) =>
        Perceiving.Person.Max(sense => strengths.Of(sense.Channel) > 0
            ? Sensing.ReachCm(strengths.Of(sense.Channel), sense.AcuityPercent)
            : 0);

    [Fact]
    public void TwoFarPutsTwoPlayersTwoHundredMetresApartOnGroundWhereARunIsPerceivedAndACreepIsNot()
    {
        var preset = Load();
        var a = preset.PlaceFor(0);
        var b = preset.PlaceFor(1);
        var ground = Ground.SmallWorld;

        Assert.Equal(DistanceCm, (int)Math.Round(Math.Sqrt(Math.Pow(b.XCm - a.XCm, 2) + Math.Pow(b.ZCm - a.ZCm, 2))));
        Assert.True(Sightline.Clear(ground, a.XCm, a.ZCm, b.XCm, b.ZCm));
        Assert.True(Sightline.Clear(ground, b.XCm, b.ZCm, a.XCm, a.ZCm));

        foreach (var place in new[] { a, b })
        {
            var kind = ground.KindAt(place.XCm, place.ZCm);
            var run = FootSignature.Of(Pace.Run, kind, 0);
            var creep = FootSignature.Of(Pace.Creep, kind, 0);

            Assert.True(ReachCm(run) >= 23_000, $"run reaches {ReachCm(run)} cm on {kind}");
            Assert.True(ReachCm(creep) <= 15_000, $"creep reaches {ReachCm(creep)} cm on {kind}");
            Assert.NotEqual(Channels.None, Perceiving.Perceives(run, DistanceCm, true));
            Assert.Equal(Channels.None, Perceiving.Perceives(creep, DistanceCm, true));
        }
    }

    [Fact]
    public void TwoFarPlacesFaceEachOther()
    {
        var preset = Load();

        Assert.Equal(9000, preset.PlaceFor(0).HeadingCentiDegrees);
        Assert.Equal(-9000, preset.PlaceFor(1).HeadingCentiDegrees);
    }
}
