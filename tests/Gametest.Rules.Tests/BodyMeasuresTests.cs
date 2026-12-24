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
        Assert.Null(today.Aims);
        Assert.Empty(today.Spread);
        Assert.Empty(today.Rests);
        Assert.False(today.LeftThumbAhead > 0);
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

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    public void APersonAimsWithTheButtInTheHollowOfTheShoulderAndABentArm(string who)
    {
        var measures = Of(who);
        var aims = measures.Aims;

        Assert.NotNull(aims);
        // Beside the neck's own breadth, and under the collarbone.
        Assert.InRange(aims.Butt.X, -0.16f, -0.1f);
        Assert.InRange(aims.Butt.Y, 1.38f, 1.48f);
        Assert.InRange(aims.Arm, 0.8f, 0.93f);
        // Nobody's neck is half as long again.
        Assert.InRange(aims.Neck, 1, 1.25f);
        Assert.InRange(aims.Turn.Most, aims.Turn.Least, 50);
        Assert.Equal(measures.Fingers.Count, measures.Spread.Count);
    }

    [Theory]
    [InlineData("butt")]
    [InlineData("cant")]
    [InlineData("lean")]
    [InlineData("turn")]
    [InlineData("arm")]
    [InlineData("hand")]
    [InlineData("head")]
    [InlineData("neck")]
    [InlineData("forward")]
    [InlineData("up")]
    public void AWayToAimThatSaysTooLittleIsRefused(string left)
    {
        var body = System.Text.Json.Nodes.JsonNode.Parse(ClientProject.RepoFile("client", "people", "man.json"))!.AsObject();

        Assert.True(body["aims"]!.AsObject().Remove(left));
        Assert.Contains($"aims.{left}", Assert.Throws<InvalidDataException>(() => BodyMeasures.Read(body.ToJsonString())).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    public void AWeaponThatIsLetDownStaysAgainstTheBody(string who)
    {
        var measures = Of(who);

        Assert.Equal(3, measures.Rests.Count);
        Assert.All(measures.Rests, rest =>
        {
            // In the hollow of the shoulder, or between the upper arm and the ribs: nowhere else does anything carry it.
            Assert.True(Vector3.Distance(rest.Butt, measures.Aims!.Butt) < 0.07f || rest.Butt is { X: > -0.25f and < -0.19f, Y: > 1.15f and < 1.3f, Z: > -0.05f and < 0.05f }, $"the butt is at {rest.Butt}");
            Assert.InRange(rest.Weapon.Y, -75, -10);
            Assert.InRange(rest.Arm, 0.6f, 0.93f);
        });
        // No two of them look the same: twelve degrees at least between where the weapons point.
        Assert.All(measures.Rests.SelectMany((one, i) => measures.Rests.Skip(i + 1), (one, other) => (one, other)), p => Assert.True(Apart(p.one.Weapon, p.other.Weapon) > 12));

        static double Apart(Vector3 one, Vector3 other)
        {
            static Vector3 Way(Vector3 w)
            {
                var (left, up) = (w.X * MathF.PI / 180, w.Y * MathF.PI / 180);
                return new Vector3(MathF.Sin(left) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(left) * MathF.Cos(up));
            }

            return Math.Acos(Math.Clamp(Vector3.Dot(Way(one), Way(other)), -1, 1)) * 180 / Math.PI;
        }
    }

    [Theory]
    [InlineData("butt")]
    [InlineData("weapon")]
    [InlineData("lean")]
    [InlineData("turn")]
    [InlineData("arm")]
    [InlineData("forward")]
    [InlineData("up")]
    [InlineData("left")]
    [InlineData("right")]
    public void AWayToLetTheWeaponDownThatSaysTooLittleIsRefused(string left)
    {
        var body = System.Text.Json.Nodes.JsonNode.Parse(ClientProject.RepoFile("client", "people", "man.json"))!.AsObject();

        Assert.True(body["rests"]!.AsArray()[1]!.AsObject().Remove(left));
        Assert.Contains($"rests.{left}", Assert.Throws<InvalidDataException>(() => BodyMeasures.Read(body.ToJsonString())).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("aside")]
    [InlineData("up")]
    [InlineData("forward")]
    public void AChestThatSaysTooLittleIsRefused(string left)
    {
        var body = System.Text.Json.Nodes.JsonNode.Parse(ClientProject.RepoFile("client", "people", "man.json"))!.AsObject();

        Assert.True(body["chest"]!.AsObject().Remove(left));
        Assert.Contains("chest", Assert.Throws<InvalidDataException>(() => BodyMeasures.Read(body.ToJsonString())).Message, StringComparison.Ordinal);
    }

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
