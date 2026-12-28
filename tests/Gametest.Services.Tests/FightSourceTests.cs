using System.Buffers.Binary;
using System.Globalization;
using System.Reflection;
using System.Text;
using Gametest.Logic.Fights;
using Gametest.Rules;
using Gametest.Rules.Fights;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Fights;
using Gametest.ServiceHost;
using MessagePack;

namespace Gametest.Services.Tests;

/// <summary>
/// The fight's one file and its seed: read and drawn by the world module as it starts, given to every cell server, and the file's
/// text, never the seed, from there to every window.
/// </summary>
public sealed class FightSourceTests : IDisposable
{
    private const ulong Seed = 0x9E37_79B9_7F4A_7C15;
    private const string Places = "\"name\": \"x\", \"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ]";
    private const string WithAFight = "{" + Places + ", \"fight\": true }";
    private const string WithoutOne = "{" + Places + "}";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("fight-");

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public async Task EveryServerGetsTheSameFileAndSeed()
    {
        var path = Written(OurFight.Json);
        var fight = FightSource.Read(Preset.Parse(WithAFight), path);
        File.WriteAllText(path, "changed since the world module started");
        await using var nats = new FakeNats();
        var host = Host(WithAFight, nats, TextWriter.Null, fight);

        var given = new[] { host.Register(1, 1), host.Register(2, 2), host.Register(1, 3) }.Select(r => r.Reply).ToList();

        Assert.All(given, g => Assert.Equal((OurFight.Json, fight.Seed), (g.FightJson, g.FightSeed)));
        Assert.All(given, g => Assert.True(g.IsValid()));
        Assert.NotEqual(0ul, fight.Seed);
    }

    // Two starts: two seeds. And 0, which stands for no fight, is drawn again.
    [Fact]
    public void EveryStartHasASeedOfItsOwnAndNeverNought()
    {
        var path = Written(OurFight.Json);
        var preset = Preset.Parse(WithAFight);
        var drawn = Enumerable.Range(0, 20).Select(_ => FightSource.Read(preset, path).Seed).ToList();
        Assert.Equal(20, drawn.Distinct().Count());
        Assert.Contains(drawn, d => d > uint.MaxValue);

        var next = new Queue<ulong>([0, 0, 7, 8]);
        Assert.Equal(7ul, FightSource.Drawn(next.Dequeue));
    }

    // One careless line in the log would else have told it.
    [Fact]
    public async Task WhatTheWorldModuleHoldsSaysNoSeedWhenItIsWrittenOut()
    {
        await using var nats = new FakeNats();
        var host = Host(WithAFight, nats, TextWriter.Null, new(OurFight.Json, Seed));

        var said = $"{host.Fight}";

        Assert.Contains(OurFight.Json, said, StringComparison.Ordinal);
        SaysNoSeed(said);
    }

    [Fact]
    public async Task AWorldWithoutAFightGetsNeither()
    {
        await using var nats = new FakeNats();
        var host = Host(WithoutOne, nats, TextWriter.Null, FightSource.Read(Preset.Parse(WithoutOne), Written(OurFight.Json)));

        var given = host.Register(1, 1).Reply;

        Assert.Equal((null, 0ul), (given.FightJson, given.FightSeed));
        Assert.True(given.IsValid());
        Assert.Null(new Cell { Fight = FightWorld.Of(Preset.Parse(WithoutOne), given) }.Join(1, default, "abc").Fight);
    }

    [Fact]
    public void ABadOrMissingFileStopsAFight()
    {
        var fight = Preset.Parse(WithAFight);
        var bad = OurFight.Json.Replace("\"suitPoints\"", "\"suitPionts\"", StringComparison.Ordinal);
        var why = Assert.Throws<InvalidDataException>(() => FightFile.Parse(bad)).Message;
        var path = Written(bad);
        Assert.Equal($"The fight's file at {path} could not be used: {why}", Assert.Throws<InvalidDataException>(() => FightSource.Read(fight, path)).Message);
        Assert.Contains("suitPionts", why, StringComparison.Ordinal);

        foreach (var missing in new[] { Path.Combine(folder.FullName, "none.json"), Path.Combine(folder.FullName, "nowhere", "fight.json") })
        {
            Assert.Equal($"The fight's file at {missing} could not be used: it is not there", Assert.Throws<InvalidDataException>(() => FightSource.Read(fight, missing)).Message);
        }

        // A folder of that name: whatever the system says of it.
        Assert.StartsWith($"The fight's file at {folder.FullName} could not be used: ", Assert.Throws<InvalidDataException>(() => FightSource.Read(fight, folder.FullName)).Message, StringComparison.Ordinal);
    }

    // It is not even opened: what is held by another cannot be.
    [Fact]
    public void ABadOrMissingFileStopsNoOtherWorld()
    {
        var plain = Preset.Parse(WithoutOne);
        Assert.Equal(default, FightSource.Read(plain, Path.Combine(folder.FullName, "none.json")));
        Assert.Equal(default, FightSource.Read(plain, Written("not json")));

        var held = Written(OurFight.Json);
        using var hold = new FileStream(held, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.Throws<InvalidDataException>(() => FightSource.Read(Preset.Parse(WithAFight), held));
        Assert.Equal(default, FightSource.Read(plain, held));
    }

    // Here the build's own folder is the tests': the file comes there with the service host's project, as the presets do.
    [Fact]
    public void TheFileLiesBesideTheHost()
    {
        var beside = Path.Combine(Path.GetDirectoryName(typeof(FightSource).Assembly.Location)!, FightSource.FileName);

        var (json, seed) = FightSource.Read(Preset.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "presets", "fight-car.json"))), beside);

        Assert.Equal(File.ReadAllText(RepoPath("cluster", "fight.json")), json);
        Assert.NotEqual(0ul, seed);
    }

    // The two programs are the only links between these that no test runs.
    [Theory]
    [InlineData("Gametest.ServiceHost", "fight = FightSource.Read(preset, Path.Combine(AppContext.BaseDirectory, FightSource.FileName));")]
    [InlineData("Gametest.CellServer", "fight = FightWorld.Of(preset, assignment);")]
    public void TheProgramsHandTheFightOn(string project, string made)
    {
        var program = File.ReadAllText(RepoPath("src", project, "Program.cs"));

        Assert.Contains(made, program, StringComparison.Ordinal);
        Assert.Contains(" Fight = fight, ", program, StringComparison.Ordinal);
    }

    // Today's file fits in one datagram, and one with more abilities or comments may not: then it comes in pieces.
    [Fact]
    public async Task TheFileComesWholeToAWindow()
    {
        await using var world = new Cluster();
        await using var window = await world.OpenAsync();
        await world.LetInAsync();
        var welcome = new Welcome(1, 40, default, "abc", Fight: OurFight.Json + new string(' ', 4_000));

        world.Tells(1, welcome, window: 1);

        await Cluster.UntilAsync(() => window.Received.OfType<Welcome>().Any());
        Assert.Equal(welcome, window.Received.OfType<Welcome>().Single());
    }

    // No message to a client has room for it, nothing a window is sent has its bytes, and neither the world module nor a cell server
    // says it; both have it all the while.
    [Fact]
    public async Task NobodyIsToldTheSeed()
    {
        var reached = Reached([.. typeof(IMessage).Assembly.GetTypes().Where(t => typeof(IMessage).IsAssignableFrom(t) && !t.IsInterface)]);
        Assert.True(reached.Count > 50, $"only {reached.Count} types were looked through");
        Assert.DoesNotContain(typeof(FightWorld), reached);
        Assert.DoesNotContain(typeof(AssignmentReply), reached);
        Assert.DoesNotContain(reached.SelectMany(t => t.GetProperties()), p => p.PropertyType == typeof(ulong) || p.Name == nameof(AssignmentReply.FightSeed));

        // The world module, with two cell servers that ask, and one of them again.
        using var written = new StringWriter();
        await using var nats = new FakeNats();
        var answers = new List<AssignmentReply>();
        nats.Published = (subject, data) =>
        {
            if (subject == "reply")
            {
                lock (answers)
                {
                    answers.Add(Codec.DecodeInternal<AssignmentReply>(data));
                }
            }
        };
        using var stopping = new CancellationTokenSource();
        var running = Host(WithAFight, nats, TextWriter.Synchronized(written), new(OurFight.Json, Seed)).RunAsync(stopping.Token);
        foreach (var server in new[] { 1, 2, 1 })
        {
            nats.Say("world.>", Subjects.WorldAssignment, Codec.EncodeInternal(new AssignmentRequest(server)), "reply");
        }

        await Cluster.UntilAsync(() =>
        {
            lock (answers)
            {
                return answers.Count == 3;
            }
        });
        await stopping.CancelAsync();
        Assert.True(await running);
        Assert.All(answers, a => Assert.Equal(Seed, a.FightSeed));
        Assert.Contains("the fight's file is read: a suit of 200, a body of 50, a pause of 1 s", written.ToString().Split(Environment.NewLine));
        SaysNoSeed(written.ToString());

        // A cell server with it, and two who come in; one presses, and it hits: the throw of that hit is made from the seed.
        var cell = new Cell { Fight = FightWorld.Of(Preset.Parse(WithAFight), answers[0]) };
        await using var cellServer = new OneCellServer(new MemorySaveStore(), new MemoryLedgerStore(), keepsWorld: false, cell: cell);
        cellServer.Join(default);
        cellServer.Join(new State(500, 0, 0), 2);
        cellServer.Send(new PlayerState(1, new State(0, 0, 9_000)));
        cellServer.Send(new Mark());
        await cellServer.UntilAsync(() => cellServer.Told<Effect>().Any(e => e.YourLock >= 40));
        cellServer.Send(new PressAbility((byte)FightAbility.ControlledBurst, 1));
        await cellServer.UntilAsync(() => cellServer.Told<Positions>(2).Any(p => p.You?.Suit < 100));
        await cellServer.UntilAsync(() => cellServer.Told<Welcome>().Count == 1 && cellServer.Told<Welcome>(2).Count == 1 && cellServer.ToPlayer().Count > 20);
        Assert.Equal(new PressAnswer(1, 0, 10), Assert.Single(cellServer.Told<PressAnswer>()));
        Assert.Equal(OurFight.Json, cellServer.Told<Welcome>()[0].Fight);
        SaysNoSeed(string.Join('\n', cellServer.Log));
        Assert.All([.. cellServer.ToPlayer(), .. cellServer.ToPlayer(2)], e => Assert.False(HasTheSeed(e.Payload), "a window was sent the seed"));
        Assert.True(HasTheSeed(Codec.EncodeInternal(answers[0])), "the seed is not found where it is, so this says nothing");
    }

    // The types a message is made of, itself among them, as deep as they go.
    private static HashSet<Type> Reached(IEnumerable<Type> from)
    {
        var reached = new HashSet<Type>();
        var left = new Queue<Type>(from);
        while (left.TryDequeue(out var type))
        {
            if (type.GetElementType() is { } element)
            {
                left.Enqueue(element);
            }

            foreach (var argument in type.GetGenericArguments())
            {
                left.Enqueue(argument);
            }

            if (type.Namespace?.StartsWith("Gametest", StringComparison.Ordinal) == true && reached.Add(type))
            {
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetCustomAttribute<IgnoreMemberAttribute>() is null))
                {
                    left.Enqueue(property.PropertyType);
                }
            }
        }

        return reached;
    }

    private static string[] Forms(ulong seed) =>
        [seed.ToString(CultureInfo.InvariantCulture), unchecked((long)seed).ToString(CultureInfo.InvariantCulture), seed.ToString("x", CultureInfo.InvariantCulture)];

    // As a number, whichever end comes first, or written out in a text.
    private static bool HasTheSeed(byte[] bytes)
    {
        var big = new byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64BigEndian(big, Seed);
        return new[] { big, BitConverter.GetBytes(Seed) }.Concat(Forms(Seed).Select(Encoding.UTF8.GetBytes)).Any(form => bytes.AsSpan().IndexOf(form) >= 0);
    }

    private static void SaysNoSeed(string said)
    {
        Assert.NotEmpty(said);
        Assert.All(Forms(Seed), form => Assert.DoesNotContain(form, said, StringComparison.OrdinalIgnoreCase));
    }

    private static WorldHost Host(string json, FakeNats nats, TextWriter log, FightGiven fight)
    {
        var preset = Preset.Parse(json);
        var registry = new Registry(preset.Partition, preset.CellManager);
        return new WorldHost(new World(preset, registry), registry, new MemoryRegistryStore(), json, nats, log, TimeProvider.System) { Fight = fight };
    }

    private static string RepoPath(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine([dir.FullName, .. parts]);
    }

    private string Written(string json)
    {
        var path = Path.Combine(folder.FullName, "fight.json");
        File.WriteAllText(path, json);
        return path;
    }
}
