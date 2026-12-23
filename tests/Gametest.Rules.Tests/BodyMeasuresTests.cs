using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>What the holds need of each body, as its file says it.</summary>
public class BodyMeasuresTests
{
    private static BodyMeasures Of(string who) => BodyMeasures.Read(ClientProject.RepoFile("client", "people", who + ".json"));

    [Fact]
    public void TodaysFigureHasTheNumbersThatItsHoldsWereMadeWith()
    {
        var today = Of("today");

        Assert.Equal(
            [
                new Vector3(-0.02f, 0.105f, 0.02f), new Vector3(0.02f, 0.105f, 0.019f), new Vector3(0.002f, 0.098f, 0.022f), new Vector3(-0.02f, 0.07f, 0.026f),
                new Vector3(0.015f, 0.065f, 0.031f), new Vector3(0f, 0.045f, 0.03f),
            ],
            today.Palm);
        Assert.Equal(new Vector3(0.01f, 0, 0), today.RightHolds);
        Assert.Equal([0.0105f, 0.009f, 0.009f, 0.0085f, 0.008f], today.Fingers);
        Assert.Equal(BitConverter.SingleToInt32Bits(0.0025f), BitConverter.SingleToInt32Bits(today.Glove));
        Assert.Equal(new Vector3(-0.034f, 0.1f, 0.095f), today.RightEye);
        Assert.Equal(new Vector3(0, 0.57f, 0.82f), today.ShoulderSlope);
        Assert.Equal(10, today.Cheek.Count);
        Assert.Equal((new Vector3(-0.07f, 0.066f, -0.003f), 0.012f), today.Cheek[^1]);
        Assert.Equal([0.05f, 0.25f, 0.85f], today.TriggerFrom);
        Assert.Equal([0.3f, 0.65f, 1.5f], today.TriggerTo);
        Assert.Equal([0.05f, 0.3f, 0.6f], today.ThumbBends);
        Assert.Null(today.Chest);
        Assert.Null(today.Turned);
    }

    [Fact]
    public void APlaceOnTodaysChestStaysWhereItIs()
    {
        var place = new Vector3(-0.13f, 1.5f, 0.06f);

        Assert.Equal(place, Of("today").OnChest(place));
    }

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    public void APersonsChestIsFoundWhereTheirsIs(string who)
    {
        var measures = Of(who);
        var place = new Vector3(-0.13f, 1.45f, 0.076f);
        var there = measures.OnChest(place);

        Assert.NotNull(measures.Chest);
        Assert.InRange(there.X, -0.13f, -0.08f);
        Assert.InRange(there.Y - place.Y, -0.08f, 0.02f);
        Assert.InRange(there.Z - place.Z, -0.06f, 0.06f);
    }

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    public void APersonsArmsAreLongEnoughForEveryWeapon(string who) => Assert.InRange(Of(who).ArmMetres, 0.495, 0.56);

    [Fact]
    public void BetweenTwoHeightsTheChestIsBetweenThem()
    {
        var chest = new ChestPlace(0.9f, -0.02f, [new(1.4f, 0.01f), new(1.5f, 0.03f)]);

        var at = chest.Of(new Vector3(-0.1f, 1.45f, 0.05f));

        Assert.InRange(at.X, -0.0901f, -0.0899f);
        Assert.InRange(at.Y, 1.4299f, 1.4301f);
        Assert.InRange(at.Z, 0.0699f, 0.0701f);
        Assert.InRange(chest.Of(new Vector3(0, 2, 0)).Z, 0.0299f, 0.0301f);
        Assert.InRange(chest.Of(new Vector3(0, 1, 0)).Z, 0.0099f, 0.0101f);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"palm": [[0, 1]]}""")]
    [InlineData("no")]
    public void AFileThatSaysTooLittleIsNoBody(string text) => Assert.Throws<InvalidDataException>(() => BodyMeasures.Read(text));
}
