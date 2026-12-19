using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class ChannelPanelTests
{
    private static SensorNotice Notice(byte id, Channels channels) => new(id, (byte)channels);

    private static You WithSignature(OwnSignature? signature, params SensorNotice[] notices) =>
        new(0, 0, 0, notices, signature);

    private static OwnSignature Walker(int heat = 25, int sound = 30, int vibration = 12, int light = 0) =>
        new((byte)Pace.Walk, (byte)GroundKind.Firm, heat, sound, vibration, light);

    [Fact]
    public void NoSignatureGivesOneLine() =>
        Assert.Equal(["No signature yet"], ChannelPanel.Lines(WithSignature(null)));

    [Fact]
    public void ANoticedWalkerIsListedChannelByChannel() =>
        Assert.Equal(
            [
                "Walking on firm ground",
                "Heat 25 · carries 25 m",
                "Sound 30 · carries 30 m · gave you away to the valley buoy",
                "Vibration 12 · carries 12 m · gave you away to the valley buoy",
                "Light 0 · gives nothing",
            ],
            ChannelPanel.Lines(WithSignature(Walker(), Notice(1, Channels.Sound | Channels.Vibration))));

    [Fact]
    public void AStandingPlayerNoticedByNoOneEndsWithNothingGaveYouAway() =>
        Assert.Equal(
            [
                "Standing still on firm ground",
                "Heat 20 · carries 20 m",
                "Sound 0 · gives nothing",
                "Vibration 0 · gives nothing",
                "Light 0 · gives nothing",
                "Nothing gave you away",
            ],
            ChannelPanel.Lines(WithSignature(new((byte)Pace.Still, (byte)GroundKind.Firm, 20, 0, 0, 0))));

    [Fact]
    public void TwoBuoysOnHeatAreNamedInIdOrder() =>
        Assert.Equal(
            "Heat 25 · carries 25 m · gave you away to the valley buoy and the ridge buoy",
            ChannelPanel.Lines(WithSignature(
                Walker(),
                Notice(2, Channels.Heat),
                Notice(1, Channels.Heat)))[1]);

    [Fact]
    public void ThreeBuoysAreAllJoinedWithAnd() =>
        Assert.Equal(
            "Heat 25 · carries 25 m · gave you away to the valley buoy and the ridge buoy and buoy 3",
            ChannelPanel.Lines(WithSignature(
                Walker(),
                Notice(3, Channels.Heat),
                Notice(2, Channels.Heat),
                Notice(1, Channels.Heat)))[1]);

    [Fact]
    public void TheSameBuoyTwiceIsNamedOnce() =>
        Assert.Equal(
            "Heat 25 · carries 25 m · gave you away to the valley buoy",
            ChannelPanel.Lines(WithSignature(
                Walker(),
                Notice(1, Channels.Heat),
                Notice(1, Channels.Heat | Channels.Light)))[1]);

    [Fact]
    public void ABuoyIsNamedOnlyOnItsOwnChannels()
    {
        var lines = ChannelPanel.Lines(WithSignature(Walker(light: 5), Notice(1, Channels.Light)));
        Assert.Equal("Heat 25 · carries 25 m", lines[1]);
        Assert.Equal("Light 5 · carries 5 m · gave you away to the valley buoy", lines[4]);
        Assert.DoesNotContain("Nothing gave you away", lines);
    }

    [Theory]
    [InlineData(Pace.Still, "Standing still")]
    [InlineData(Pace.Creep, "Creeping")]
    [InlineData(Pace.Walk, "Walking")]
    [InlineData(Pace.Run, "Running")]
    public void EachPaceHasAWord(Pace pace, string expected) =>
        Assert.Equal(
            expected + " on firm ground",
            ChannelPanel.Lines(WithSignature(new((byte)pace, (byte)GroundKind.Firm, 0, 0, 0, 0)))[0]);

    [Theory]
    [InlineData(GroundKind.Firm, "Walking on firm ground")]
    [InlineData(GroundKind.Soft, "Walking on soft ground")]
    [InlineData(GroundKind.Rock, "Walking on rock")]
    [InlineData(GroundKind.Water, "Walking in water")]
    public void EachGroundHasAWord(GroundKind ground, string expected) =>
        Assert.Equal(
            expected,
            ChannelPanel.Lines(WithSignature(new((byte)Pace.Walk, (byte)ground, 0, 0, 0, 0)))[0]);

    [Fact]
    public void AnUnknownPaceIsMoving() =>
        Assert.Equal(
            "Moving on firm ground",
            ChannelPanel.Lines(WithSignature(new(99, (byte)GroundKind.Firm, 0, 0, 0, 0)))[0]);

    [Fact]
    public void AnUnknownGroundAddsNothing() =>
        Assert.Equal(
            "Walking",
            ChannelPanel.Lines(WithSignature(new((byte)Pace.Walk, 99, 0, 0, 0, 0)))[0]);

    [Fact]
    public void AnUnknownSensorIdIsNamedByItsNumber() =>
        Assert.Equal(
            "Heat 25 · carries 25 m · gave you away to buoy 7",
            ChannelPanel.Lines(WithSignature(Walker(), Notice(7, Channels.Heat)))[1]);

    [Fact]
    public void ARememberedNoticeAfterStoppingStillGaveYouAway() =>
        Assert.Equal(
            "Sound 0 · gives nothing · gave you away to the valley buoy",
            ChannelPanel.Lines(WithSignature(Walker(sound: 0), Notice(1, Channels.Sound)))[2]);

    [Fact]
    public void ReachIsWholeMetresRoundedDown() =>
        Assert.Equal(
            "Heat 1 · carries 1 m",
            ChannelPanel.Lines(WithSignature(Walker(heat: 1)))[1]);

    [Fact]
    public void NoNoticesAtAllMeansNothingGaveYouAway() =>
        Assert.Equal(
            "Nothing gave you away",
            ChannelPanel.Lines(new You(0, 0, 0, null, Walker()))[^1]);
}
