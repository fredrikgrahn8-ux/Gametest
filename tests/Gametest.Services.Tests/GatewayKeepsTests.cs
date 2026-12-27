using System.Security.Cryptography;
using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>
/// A gateway of a world that is kept knows its windows from the evening before, and lets no one in whom it does not know how to
/// know again (<see cref="Cluster"/>).
/// </summary>
public class GatewayKeepsTests
{
    private static readonly byte[] Hash = SHA256.HashData(Cluster.Key);

    private readonly MemorySaveStore saves = new();

    [Fact]
    public async Task NothingIsAskedOfTheSavingWithoutAName()
    {
        await using var world = new Cluster();
        await using var window = await world.OpenAsync();
        await world.LetInAsync();

        Assert.Equal([Subjects.EconomyThings, Subjects.WorldJoin], world.Questions);
    }

    // The saving is slow, and whoever came in now would be a stranger to its own goods.
    [Fact]
    public async Task NoOneIsLetInBeforeThePersonsAreRead()
    {
        await saves.RememberAsync(new KnownPerson(Hash, 5), CancellationToken.None);
        var read = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var world = new Cluster(saves, beforeSaving: _ => read.Task);
        await Cluster.UntilAsync(() => world.Questions.Contains(Subjects.SavingPersons));
        await using var window = world.Knock();
        await Task.Delay(1_200);
        Assert.False(window.IsOpen);

        read.SetResult(true);

        await Cluster.UntilAsync(() => window.IsOpen);
        Assert.Equal(5, (await world.LetInWhoAsync()).PlayerId);
        Assert.Equal([Subjects.EconomyThings, Subjects.SavingPersons, Subjects.WorldJoin], world.Questions);
    }

    [Fact]
    public async Task ThePersonsAreAskedForUntilTheyAreRead()
    {
        using var log = new StringWriter();
        var silent = 2;
        await using (var world = new Cluster(saves, log, _ => silent-- > 0 ? throw new NatsNoRespondersException() : Task.FromResult(true)))
        await using (await world.OpenAsync())
        {
            await world.LetInAsync();
            Assert.Equal(3, world.Questions.Count(s => s == Subjects.SavingPersons));
        }

        Assert.Single(log.ToString().Split(Environment.NewLine), "waiting for the saving to say who has been here before");
    }

    [Fact]
    public async Task ANewWindowIsRememberedBeforeItsJoinIsAsked()
    {
        await using var world = new Cluster(saves);
        await using (await world.OpenAsync())
        {
            Assert.Equal(1, (await world.LetInWhoAsync()).PlayerId);
        }

        Assert.Equal([Subjects.EconomyThings, Subjects.SavingPersons, Subjects.SavingRemember, Subjects.WorldJoin], world.Questions);
        var kept = Assert.Single((await saves.LoadPersonsAsync(CancellationToken.None)).Persons);
        Assert.Equal(Hash, kept.KeyHash);
        Assert.Equal(1, kept.PlayerId);

        // Once is enough.
        await world.LeftAsync(new LastSeen(new State(0, 0, 0), 100, (byte)BodyState.Healthy));
        await using (await world.OpenAsync())
        {
            Assert.Equal(1, (await world.LetInWhoAsync()).PlayerId);
        }

        Assert.Single(world.Questions, Subjects.SavingRemember);
    }

    // Else what it earns is booked to a number that no one has the next evening.
    [Fact]
    public async Task AWindowThatCannotBeRememberedIsLetGoAndNeverJoins()
    {
        await using var world = new Cluster(saves, beforeSaving: subject => Task.FromResult(subject != Subjects.SavingRemember));
        await using (var window = await world.OpenAsync())
        {
            await Cluster.UntilAsync(() => window.Farewell is not null);

            Assert.Equal("no world server", window.Farewell);
            Assert.Equal((3, 0), (world.Questions.Count(s => s == Subjects.SavingRemember), world.Asked));
        }

        // The next time it is asked again, and then it goes.
        world.BeforeSaving = _ => Task.FromResult(true);
        await using (await world.OpenAsync())
        {
            Assert.Equal(1, (await world.LetInWhoAsync()).PlayerId);
        }

        Assert.Equal(1, Assert.Single((await saves.LoadPersonsAsync(CancellationToken.None)).Persons).PlayerId);
    }

    // It is written, and the gateway does not hear so: the same question again finds it kept.
    [Fact]
    public async Task OneWhoseAnswerIsLostIsAskedForAgainAndLetIn()
    {
        await using var world = new Cluster(saves) { AnswersLost = 1 };
        await using var window = await world.OpenAsync();

        Assert.Equal(1, (await world.LetInWhoAsync()).PlayerId);
        Assert.Equal([Subjects.EconomyThings, Subjects.SavingPersons, Subjects.SavingRemember, Subjects.SavingRemember, Subjects.WorldJoin], world.Questions);
        Assert.Equal(1, Assert.Single((await saves.LoadPersonsAsync(CancellationToken.None)).Persons).PlayerId);
    }

    // The older is let go while it is being remembered: it never joins, and the newer is the same player.
    [Fact]
    public async Task OfTwoWindowsWithOneKeyWhileItIsRememberedOnlyTheNewerJoins()
    {
        var written = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var world = new Cluster(saves, beforeSaving: subject => subject == Subjects.SavingRemember ? written.Task : Task.FromResult(true));
        await using var older = await world.OpenAsync();
        await Cluster.UntilAsync(() => world.Questions.Contains(Subjects.SavingRemember));
        await using var newer = await world.OpenAsync();
        await Cluster.UntilAsync(() => older.Farewell is not null && newer.HasToWait);

        written.SetResult(true);

        Assert.Equal(1, (await world.LetInWhoAsync()).PlayerId);
        Assert.Equal(AgainText.OlderWindow, older.Farewell);
        Assert.Null(newer.Farewell);
        Assert.Equal(1, world.Asked);
        Assert.Equal(1, Assert.Single((await saves.LoadPersonsAsync(CancellationToken.None)).Persons).PlayerId);
    }

    [Fact]
    public async Task NoLogLineHasTheHash()
    {
        // It is refused, and then let in as one who has been here before, so that the log has all there is to say of it.
        using var log = new StringWriter();
        var kept = false;
        await using (var world = new Cluster(saves, log, subject => Task.FromResult(kept || subject != Subjects.SavingRemember)))
        {
            await using (var window = await world.OpenAsync())
            {
                await Cluster.UntilAsync(() => window.Farewell is not null);
            }

            kept = true;
            await using var again = await world.OpenAsync();
            await world.LetInAsync();
        }

        var said = log.ToString();
        Assert.Contains("client 1 is let go: no world server", said, StringComparison.Ordinal);
        Assert.Contains("who has been here before", said, StringComparison.Ordinal);
        foreach (var secret in new[] { Cluster.Key, Hash })
        {
            Assert.DoesNotContain(Convert.ToHexString(secret), said.Replace("-", "", StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Convert.ToBase64String(secret), said, StringComparison.Ordinal);
        }
    }
}
