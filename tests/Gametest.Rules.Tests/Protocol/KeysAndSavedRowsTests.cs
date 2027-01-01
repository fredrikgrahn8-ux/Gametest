using System.Reflection;
using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Outposts;
using Gametest.Services.Saving;
using MessagePack;

namespace Gametest.Rules.Tests.Protocol;

/// <summary>
/// The numbers of the fields on the wire and in the database, which two branches can take for two things without a word from the
/// one who joins them.
/// </summary>
public class KeysAndSavedRowsTests
{
    // A player who was down and had called for help, as the build with the distress signal and without the calm walk (c3d2228, protocol 39) wrote it.
    private const string DistressRow = "DC00130793CD015E0CD1FF06CD12670702010002CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90";

    // A player who walked with ore, as the build before one could log out (82f9e6b, protocol 40) wrote it on 26 December 2026.
    private const string WalkingRow = "DC00150793CD015E0CD1FF06CD12670702013C01CD125C9203129090C4021100CD01C2CD177005C30000C390";

    [Fact]
    public void NoTwoFieldsOfAMessageShareAKey()
    {
        var messages = typeof(HandOver).Assembly.GetTypes().Where(t => t.GetCustomAttribute<MessagePackObjectAttribute>() is not null).ToArray();
        Assert.Contains(typeof(Other), messages);

        foreach (var message in messages)
        {
            var twice = KeysOf(message).GroupBy(k => k.Key).Where(g => g.Count() > 1).Select(g => string.Join(" and ", g.Select(k => k.Name)));
            Assert.True(!twice.Any(), $"{message.Name}: {string.Join("; ", twice)} have the same key");
        }
    }

    // A saved player is a HandOver, so a number that has been given is never given to anything else.
    [Fact]
    public void TheFieldsOfASavedPlayerKeepTheirKeys() =>
        Assert.Equal(
            ["PlayerId", "State", "LastTurn", "Fence", "Place", "Helmet", "Suit", "Body", "ShotTurn", "Carried", "ChargesWh", "DrawnWh", "Places", "Ore", "CellsWh", "Press", "PressSpent", "DownedAt", "CalledAt", "Strolls", "Sees", "LeavesAt", "Away", "ReadyAt", "Lamp", "Fight", "Shots"],
            KeysOf(typeof(HandOver)).OrderBy(k => k.Key).Select(k => k.Name));

    // SavingModule leaves out a row that it cannot read, and says nothing: the player would have lost everything.
    [Fact]
    public async Task ARowThatTheBuildWithTheDistressSignalSavedIsReadWhole()
    {
        var store = new MemorySaveStore();
        await store.SaveAsync([new SavedRow(7, 1, 7, 1025, 0, -1, 0, Convert.FromHexString(DistressRow))], null, CancellationToken.None);

        var reply = Codec.DecodeInternal<LoadReply>((await new SavingModule(store).AnswerSavingAsync(Subjects.SavingLoad, Codec.EncodeInternal(new LoadRequest(1)), CancellationToken.None))!);

        var saved = Assert.Single(reply.Players).Player;
        Assert.Equal(
            new HandOver(
                7, new State(350, 12, -250), 4711, Fence: 7, Place: 2, Helmet: 1, Suit: 0, Body: (byte)BodyState.Downed, ShotTurn: 4700, Carried: [3, 18], ChargesWh: [0, 28], DrawnWh: [0, 2], Places: [17, 0], Ore: 450,
                CellsWh: 6000, Press: 5, PressSpent: true, DownedAt: 311_999_000, CalledAt: 311_999_120),
            saved);
        Assert.False(saved.Strolls);
        Assert.Empty(saved.Sees);
    }

    [Fact]
    public async Task ARowFromBeforeOneCouldLogOutIsOneWhoIsHereAndMayWork()
    {
        var saved = await ReadAsync(WalkingRow);

        Assert.Equal(
            new HandOver(
                7, new State(350, 12, -250), 4711, Fence: 7, Place: 2, Helmet: 1, Suit: 60, Body: (byte)BodyState.Damaged, ShotTurn: 4700, Carried: [3, 18], Places: [17, 0], Ore: 450, CellsWh: 6000, Press: 5,
                PressSpent: true, Strolls: true),
            saved);
        Assert.Equal((0u, false, 0u, false), (saved.LeavesAt, saved.Away, saved.ReadyAt, saved.Lamp));

        // And in a world that is kept it stands where that build left it.
        var preset = OutpostPresetTests.Load("evening");
        var world = new World(preset, new Registry(preset.Partition, preset.CellManager));
        world.Resume([new SavedPlayer(saved, 0, -1, 0, 1025, 7)]);
        Assert.Equal(new JoinReply(2, new State(350, 12, -250), 1, 0, 60, (byte)BodyState.Damaged, 0, true), world.Join(7));
    }

    // What a fight has made of a player is in its row by number too.
    [Fact]
    public void TheFieldsOfASavedFightKeepTheirKeys() =>
        Assert.Equal(
            ["SuitTenths", "BodyTenths", "Heat", "Reckoned", "ActsFrom", "RepliesFrom", "ShowsUntil", "Told", "ReadyFrom", "Marked", "Lock", "Aims", "AimsFrom", "GoesAt", "OnlyWalksUntil", "AimBeganXCm", "AimBeganZCm", "SlowedIn", "PutBack", "AimsAt", "HasWorked", "HiddenSince"],
            KeysOf(typeof(SavedFight)).OrderBy(k => k.Key).Select(k => k.Name));

    private static async Task<HandOver> ReadAsync(string row)
    {
        var store = new MemorySaveStore();
        await store.SaveAsync([new SavedRow(7, 1, 7, 1025, 0, -1, 0, Convert.FromHexString(row))], null, CancellationToken.None);
        var reply = Codec.DecodeInternal<LoadReply>((await new SavingModule(store).AnswerSavingAsync(Subjects.SavingLoad, Codec.EncodeInternal(new LoadRequest(1)), CancellationToken.None))!);
        return Assert.Single(reply.Players).Player;
    }

    private static IEnumerable<(int Key, string Name)> KeysOf(Type message) =>
        message.GetProperties().Select(p => (p.GetCustomAttribute<KeyAttribute>()?.IntKey, p.Name)).Where(k => k.IntKey is not null).Select(k => (k.IntKey!.Value, k.Name));
}
