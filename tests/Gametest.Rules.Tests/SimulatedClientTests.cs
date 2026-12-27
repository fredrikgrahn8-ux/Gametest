using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The own player where one practises, in the window that the tests of the server have.
public class SimulatedClientTests
{
    private static readonly TrialNow Down = new((byte)TrialState.Down, 60, (byte)TrialHit.AimedShot);
    private static readonly TrialNow Up = new((byte)TrialState.Waits, 40);

    // The word that it is up and its place come after one another, and how its body is comes before them, after them or not at all. The
    // keys are held all the time, and it does not move from where it lies before it stands at its start, nor is it seen between.
    [Theory]
    [InlineData(-100, 4_800)]
    [InlineData(0, 4_800)]
    [InlineData(300, 4_800)]
    [InlineData(-100, 200)]
    [InlineData(0, 200)]
    [InlineData(300, 200)]
    [InlineData(10_000, 200)]
    public void WhoStandsUpIsThereAtOnceWhicheverWordComesFirst(int bodyAfterMs, int cm)
    {
        var start = new State(cm, 0, -9_000);
        var client = new SimulatedClient(new State(0, 0, 1_000), 0) { Walks = (0, 600) };
        client.Tell(Down, 0);
        client.Tell(Body(1, BodyState.Downed), 0);
        for (var now = 0L; now < 1_800; now += 10)
        {
            if (now == 1_000)
            {
                client.Tell(Up, now);
                client.Tell(new PutBack(5, start), now);
            }

            if (now % 100 == 0 && now > 0)
            {
                client.Tell(Body((uint)now, now < 1_000 + bodyAfterMs ? BodyState.Downed : BodyState.Healthy), now);
            }

            client.Look(now);
            Assert.Equal(now < 1_000 ? new State(0, 0, 1_000) : start, client.Place with { ZCm = 0 });
            Assert.True(now > 1_000 || client.Place.ZCm == 0, $"it moves at {now} ms");
        }

        Assert.InRange(client.Place.ZCm, 400, 900);
    }

    // A state from where it lay was on its way, and the answer to it comes a moment later: that is a step taken back, and where it looks
    // by then is its own.
    [Fact]
    public void OnlyTheFirstPutBackIsTheNewPlace()
    {
        var client = new SimulatedClient(default, 0) { Walks = (0, 600) };
        client.Tell(Down, 0);
        client.Look(0);
        client.Tell(Up, 0);

        client.Tell(new PutBack(5, new State(200, 0, -9_000)), 0);
        client.Look(10);
        Assert.Equal(new State(200, 0, -9_000), client.Place);
        for (var now = 20; now <= 200; now += 10)
        {
            client.Look(now);
        }

        var walked = client.Place;
        client.Tell(new PutBack(6, new State(200, 0, 4_000)), 210);
        client.Look(210);
        client.Look(285);

        Assert.InRange(client.Place.ZCm, 1, walked.ZCm - 1);
        Assert.Equal(-9_000, client.Place.HeadingCentiDegrees);
    }

    // It stays waited for when what comes first is too old to be taken.
    [Fact]
    public void AnOldPutBackDoesNotUseUpTheNewPlace()
    {
        var client = new SimulatedClient(default, 0);
        client.Tell(new PutBack(20, default), 0);
        client.Look(0);
        client.Look(200);
        client.Tell(Down, 200);
        client.Tell(Up, 210);
        client.Tell(new PutBack(19, new State(90, 0, 0)), 210);
        client.Tell(new PutBack(21, new State(200, 0, -9_000)), 220);
        client.Look(220);

        Assert.Equal(new State(200, 0, -9_000), client.Place);
    }

    private static WorldState Body(uint turn, BodyState body) => new(turn, [], new You(100, (byte)body, 0));
}
