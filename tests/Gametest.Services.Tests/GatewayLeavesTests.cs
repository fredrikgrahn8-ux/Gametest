using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Protocol;

namespace Gametest.Services.Tests;

/// <summary>
/// Closing the window is no way home, whenever it is closed (review 4): a real gateway with real connections, and the real world
/// module behind it (<see cref="Cluster"/>).
/// </summary>
public class GatewayLeavesTests
{
    [Theory]
    [InlineData((byte)BodyState.Downed)]
    [InlineData((byte)BodyState.Healthy)]
    public async Task OneThatIsClosedWhileItWaitsToBeLetInIsStillWhereItWas(byte body)
    {
        var last = new LastSeen(new State(-110_000, -500, 0), 20, body);
        await using var world = new Cluster();
        await using (await world.OpenAsync())
        {
            Assert.Equal(0, (await world.LetInAsync()).Place.XCm);
        }

        await world.LeftAsync(last);

        // Opened and closed, twice, each time while the one before has just left and it is told that it has to wait; and then time
        // for the questions that would have been asked.
        for (var i = 0; i < 2; i++)
        {
            await using var window = await world.OpenAsync();
            await Cluster.UntilAsync(() => window.HasToWait);
        }

        await Task.Delay(TimeSpan.FromMilliseconds(Persons.QuietMs + 500));
        Assert.Equal(1, world.Asked);
        await using (await world.OpenAsync())
        {
            var home = await world.LetInAsync();
            Assert.Equal((last.Place, last.Suit, last.Body), (home.Place, home.Suit, home.Body));
        }
    }

    // It is closed in the moment between the question and the answer: the world has the player's place taken, and frees it.
    [Theory]
    [InlineData((byte)BodyState.Downed)]
    [InlineData((byte)BodyState.Healthy)]
    public async Task OneThatIsClosedBetweenTheQuestionAndTheAnswerIsStillWhereItWas(byte body)
    {
        var last = new LastSeen(new State(-110_000, -500, 0), 20, body);
        await using var world = new Cluster();
        await using (await world.OpenAsync())
        {
            await world.LetInAsync();
        }

        await world.LeftAsync(last);
        world.Hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using (await world.OpenAsync())
        {
            await Cluster.UntilAsync(() => world.Asked == 2);
        }

        await Task.Delay(300);
        world.Hold.SetResult();

        await using (await world.OpenAsync())
        {
            var home = await world.LetInAsync();
            Assert.Equal((last.Place, last.Suit, last.Body), (home.Place, home.Suit, home.Body));
        }
    }
}
