using System.Text.Json;
using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Bodies;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>A named list of start places; read from disk by the cell server.</summary>
public sealed record Preset(string Name, IReadOnlyList<State> Places)
{
    private const int ExtraPlayerStepCm = 100;

    /// <summary>Who owns which cell; a preset without a border is one server.</summary>
    public Partition Partition { get; init; } = Partition.SingleServer();

    /// <summary>Whether the match draws the border line and the cell server's number.</summary>
    public bool ShowBorder { get; init; }

    /// <summary>The cell manager's figures; the defaults when the preset has no "cellManager" block.</summary>
    public CellManagerSettings CellManager { get; init; } = new();

    /// <summary>
    /// The helmet of each place, in the order of <see cref="Places"/>; a place past the end of the list wears a simple
    /// helmet (see <see cref="HelmetFor"/>).
    /// </summary>
    public IReadOnlyList<HelmetKind> Helmets { get; init; } = [];

    /// <summary>The world clock's start and whether it is pinned; the default when the preset has no "clock".</summary>
    public PresetClock Clock { get; init; } = PresetClock.Default;

    /// <summary>Whether the world has its work sites (<see cref="Gametest.Logic.WorkSite.InWorld"/>); the preset's "workSites".</summary>
    public bool WorkSites { get; init; }

    /// <summary>Whether the world has the silo (<see cref="Gametest.Logic.Work.Silo"/>); the preset's "silo".</summary>
    public bool Silo { get; init; }

    /// <summary>How many of the silo's steps are done when the world begins (<see cref="Cell.BeginSiloAt"/>), 0 to 3, for a play test of what comes after them; the preset's "siloSteps", 0 without. Needs the silo.</summary>
    public int SiloSteps { get; init; }

    /// <summary>Whether the world has the fallen lift car (<see cref="Gametest.Logic.Places.TheCar"/>); the preset's "car".</summary>
    public bool Car { get; init; }

    /// <summary>Whether the silo's lock can break and be repaired (<see cref="Cell.Repairs"/>); the preset's "repair". Needs the silo.</summary>
    public bool Repair { get; init; }

    /// <summary>Whether the world has the outpost (<see cref="Gametest.Logic.Outposts.Outpost"/>), and with it its zones; the preset's "outpost".</summary>
    public bool Outpost { get; init; }

    /// <summary>Whether the line of buoys stands across the valley (<see cref="Gametest.Logic.Outposts.BuoyLine"/>) beside the world's own; the preset's "buoyLine". Needs the outpost.</summary>
    public bool BuoyLine { get; init; }

    /// <summary>Whether one who is down calls for help and wakes in the outpost (<see cref="Cell.Distress"/>); the preset's "distress". Needs the outpost.</summary>
    public bool Distress { get; init; }

    /// <summary>Whether a body outlives its window and stands for <see cref="Gametest.Logic.Outposts.LogOut"/> seconds; the preset's "logOut". Without it a closed window's body goes in the same turn.</summary>
    public bool LogOut { get; init; }

    /// <summary>Whether a player puts a thing on the ground (<see cref="Gametest.Rules.Protocol.PutDown"/>); the preset's "handToHand", which only the bots' presets have.</summary>
    public bool HandToHand { get; init; }

    /// <summary>When one who fell stands up and when all are whole, in a world where a fall costs nothing; the preset's "trial", null without. Never with the outpost.</summary>
    public TrialRules? Trial { get; init; }

    /// <summary>
    /// Whether one fights by the rules of <see cref="Gametest.Logic.Fights"/>, with the figures of cluster/fight.json; the preset's
    /// "fight". Without it the aimed shot goes as before.
    /// </summary>
    public bool Fight { get; init; }

    /// <summary>
    /// Who keeps watch at the car and is met there by those who play: "first" for the first grade, null for nobody; the preset's
    /// "opponent". Needs the car, the fight and the trial, and stands beside neither the silo, the outpost nor the distress signal.
    /// </summary>
    public string? Opponent { get; init; }

    /// <summary>What the cells go by for the <see cref="Opponent"/>: the round about the car, and the spots there; null when there is none.</summary>
    public WatchWorld? Watch => Opponent is null ? null : new(Gametest.Logic.Places.TheCar.Watch, Gametest.Logic.Places.TheCar.Spots);

    /// <summary>The ore each player who joins is handed out of the silo, for a trial of one step; the preset's "startOre", 0 without. Needs the silo.</summary>
    public int StartOre { get; init; }

    /// <summary>
    /// The suit that each player wears, by the player's number, as <see cref="Wardrobe.Words"/> names them; whoever has a higher number has today's coat. The preset's "clothes".
    /// It is a trial of how suits look in a match, and nothing else: no suit protects, weighs or sounds for it. It goes away, with the message that tells it, when a suit is a thing that is put on.
    /// </summary>
    public IReadOnlyList<string> Clothes { get; init; } = [];

    /// <summary>
    /// The crates lying on the ground at the start, each the recipe its "recipe" names ("first", the default, or "heavy"), ids 1, 2, ... in the order of
    /// the preset's "crates"; none when it has no such key.
    /// </summary>
    public IReadOnlyList<(int Id, int XCm, int ZCm, CrateRecipe Recipe)> Crates { get; init; } = [];

    /// <summary>
    /// The charge of each cell thing (a cell pack or a cassette) at the start, in watt-hours, by the thing's id and in id
    /// order: the preset's "chargeWh", or the full capacity when a pack or cassette has none; none for a crate.
    /// </summary>
    public IReadOnlyList<(int Id, int ChargeWh)> Charges { get; init; } = [];

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static Preset Parse(string json)
    {
        PresetFile? file;
        try
        {
            file = JsonSerializer.Deserialize<PresetFile>(json, Options);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The preset is not valid JSON.", e);
        }

        if (file?.Places is not { Count: > 0 } places)
        {
            throw new InvalidDataException("The preset has no places.");
        }

        if (file.Border is not null && file.Corner is not null)
        {
            throw new InvalidDataException("The preset has both a border and a corner; it can have only one.");
        }

        CheckOpponent(file);
        if (file.Repair && !file.Silo)
        {
            throw new InvalidDataException("The preset has the repair but no silo; the repair needs the silo.");
        }

        if (file.SiloSteps < 0 || file.SiloSteps >= Gametest.Logic.Work.Silo.Steps.Count || (file.SiloSteps > 0 && !file.Silo))
        {
            throw new InvalidDataException($"The preset begins with {file.SiloSteps} of the silo's steps done; it can be 0 to {Gametest.Logic.Work.Silo.Steps.Count - 1}, and needs the silo they are of.");
        }

        if (file.StartOre is < 0 or > Gametest.Logic.Work.Silo.Ore || (file.StartOre > 0 && !file.Silo))
        {
            throw new InvalidDataException($"The preset hands out {file.StartOre} ore at the start; it can be 0 to {Gametest.Logic.Work.Silo.Ore}, and needs the silo it comes from.");
        }

        if (file.BuoyLine && !file.Outpost)
        {
            throw new InvalidDataException("The preset has the line of buoys but no outpost; the line stands on the way to it.");
        }

        if (file.Distress && !file.Outpost)
        {
            throw new InvalidDataException("The preset has the distress signal but no outpost; the outpost is where one wakes.");
        }

        if (file.Trial is not null && file.Outpost)
        {
            throw new InvalidDataException("The preset is a trial and has the outpost; in a world with the outpost a fall has its price.");
        }

        if (file.Clock is { Waits: true } && (!file.Outpost || file.Clock.Fixed))
        {
            throw new InvalidDataException("The preset's clock waits for the first to leave town: that needs the outpost and a clock that is not fixed.");
        }

        var cellManager = file.CellManager is { } c ? c.ToSettings() : new CellManagerSettings();
        cellManager.Check();
        var clock = file.Clock is { } k ? k.ToClock() : PresetClock.Default;
        if (file.Weather is { } w)
        {
            clock = w.On(clock);
        }

        return new Preset(
            file.Name ?? string.Empty,
            places.ConvertAll(p => new State(p.XCm, p.ZCm, Heading.Normalise(p.HeadingCentiDegrees))))
        {
            Helmets = places.Select((p, i) => ParseHelmet(p.Helmet, i + 1)).ToList(),
            Partition = file.Border is { } b
                ? Partition.SplitAtX(b.XCm, b.West, b.East)
                : file.Corner is { } c3 ? Partition.CornerAt(c3.XCm, c3.ZCm, c3.West, c3.SouthEast, c3.NorthEast) : Partition.SingleServer(),
            ShowBorder = file.ShowBorder,
            CellManager = cellManager,
            Clock = clock,
            WorkSites = file.WorkSites,
            Silo = file.Silo,
            SiloSteps = file.SiloSteps,
            Car = file.Car,
            Repair = file.Repair,
            Outpost = file.Outpost,
            StartOre = file.StartOre,
            BuoyLine = file.BuoyLine,
            Distress = file.Distress,
            LogOut = file.LogOut,
            HandToHand = file.HandToHand,
            Trial = file.Trial?.ToRules(),
            Fight = file.Fight,
            Opponent = file.Opponent,
            Clothes = [.. (file.Clothes ?? []).Select(ParseSuit)],
            Crates = [.. (file.Crates ?? []).Select((c, i) => (i + 1, c.XCm, c.ZCm, ParseRecipe(c.Recipe, i + 1)))],
            Charges = [.. (file.Crates ?? []).Select((c, i) => (Id: i + 1, ChargeWh: ParseCharge(c, i + 1))).Where(c => c.ChargeWh >= 0)],
        };
    }

    /// <summary>
    /// Place <paramref name="joinIndex"/> while there are places; past the last, the last place moved
    /// 100 cm further along its own back direction per extra player.
    /// </summary>
    public State PlaceFor(int joinIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(joinIndex);
        if (joinIndex < Places.Count)
        {
            return Places[joinIndex];
        }

        var last = Places[^1];
        var extra = joinIndex - (Places.Count - 1);
        var radians = last.HeadingCentiDegrees / 100.0 * Math.PI / 180.0;
        // Heading h faces (sin h, -cos h); back is (-sin h, +cos h).
        var x = last.XCm - (int)Math.Round(Math.Sin(radians) * ExtraPlayerStepCm * extra);
        var z = last.ZCm + (int)Math.Round(Math.Cos(radians) * ExtraPlayerStepCm * extra);
        return new State(x, z, last.HeadingCentiDegrees);
    }

    /// <summary>
    /// Where the one at a place starts, and stands up after a fall where one practises: the <see cref="Opponent"/>, whose number no player's
    /// place has, at his first post and looking out from the car, and everybody else as <see cref="PlaceFor"/> says.
    /// </summary>
    /// <param name="joinIndex">The place's number, counted from 0.</param>
    /// <returns>The place, and which way one looks there.</returns>
    public State StartOf(int joinIndex) => Watch is { } watch && joinIndex == Fights.Watch.Place - 1 ? watch.FirstPost : PlaceFor(joinIndex);

    /// <summary>
    /// The helmet of the player at place <paramref name="joinIndex"/>, counted from 0: the place's own, and simple for a
    /// player past the last place, as for a place without one.
    /// </summary>
    public HelmetKind HelmetFor(int joinIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(joinIndex);
        return joinIndex < Helmets.Count ? Helmets[joinIndex] : HelmetKind.Simple;
    }

    // A place's "helmet": "simple" or "sensor", in lower case; a missing one is simple, any other value is refused.
    private static HelmetKind ParseHelmet(string? helmet, int placeNumber) => helmet switch
    {
        null or "simple" => HelmetKind.Simple,
        "sensor" => HelmetKind.Sensor,
        _ => throw new InvalidDataException($"Place {placeNumber} of the preset has the helmet \"{helmet}\"; it can be simple or sensor."),
    };

    private sealed record PresetFile(string? Name, List<PlaceFile>? Places, BorderFile? Border, CornerFile? Corner, bool ShowBorder, CellManagerFile? CellManager, ClockFile? Clock, WeatherFile? Weather, bool WorkSites, bool Silo, List<CrateFile>? Crates, bool Repair, bool Outpost, int StartOre, bool BuoyLine, bool Distress, bool LogOut, bool Car, TrialFile? Trial, bool Fight, bool HandToHand, int SiloSteps, List<string>? Clothes, string? Opponent);

    // The preset's "opponent": "first", in lower case; any other word is refused. He is a member of a cell like any player, so where the rules of
    // a place would have him work, be called out or be carried home, he is not let in.
    private static void CheckOpponent(PresetFile file)
    {
        if (file.Opponent is null)
        {
            return;
        }

        if (file.Opponent != "first")
        {
            throw new InvalidDataException($"The preset has the opponent \"{file.Opponent}\"; it can be first.");
        }

        var missing = !file.Car ? "the car" : !file.Fight ? "the fight" : file.Trial is null ? "the trial" : null;
        if (missing is not null)
        {
            throw new InvalidDataException($"The preset has an opponent and not {missing}: he walks round the car, fights by the fight's figures, and stands up as the trial says.");
        }

        var beside = file.Silo ? "the silo" : file.Distress ? "the distress signal" : file.Outpost ? "the outpost" : null;
        if (beside is not null)
        {
            throw new InvalidDataException($"The preset has an opponent and {beside}; its rules would take him for a player.");
        }
    }

    // One of the preset's "clothes", in lower case; a suit that nobody has made is refused.
    private static string ParseSuit(string suit) => Wardrobe.Words.Contains(suit)
        ? suit
        : throw new InvalidDataException($"The preset has the suit \"{suit}\" in its clothes; it can be {string.Join(", ", Wardrobe.Words)}.");

    // A crate's "recipe": "first" or "heavy", in lower case; a missing one is first, any other value is refused.
    private static CrateRecipe ParseRecipe(string? recipe, int crateNumber) => recipe switch
    {
        null or "first" => CrateRecipe.First,
        "heavy" => CrateRecipe.Heavy,
        "pack" => CellThings.Pack,
        "cassette" => CellThings.Cassette,
        "tool" => GearThings.TestTool,
        "suit" => GearThings.TestSuit,
        "torch" => GearThings.CuttingTorch,
        _ => throw new InvalidDataException($"Crate {crateNumber} of the preset has the recipe \"{recipe}\"; it can be first, heavy, pack, cassette, tool, suit or torch."),
    };

    // A thing's charge in Wh: -1 when it holds none to book (a crate); a pack or cassette has its "chargeWh" or its full capacity.
    private static int ParseCharge(CrateFile crate, int crateNumber)
    {
        var capacity = CellThings.CapacityWh(CellThings.KindOf(ParseRecipe(crate.Recipe, crateNumber)));
        if (capacity == 0)
        {
            return crate.ChargeWh is null
                ? -1
                : throw new InvalidDataException($"Crate {crateNumber} of the preset has a chargeWh but is not a pack or a cassette.");
        }

        var charge = crate.ChargeWh ?? capacity;
        return charge >= 0 && charge <= capacity
            ? charge
            : throw new InvalidDataException($"Thing {crateNumber} of the preset has the chargeWh {charge}; it can be from 0 to {capacity}.");
    }

    private sealed record CrateFile(int XCm, int ZCm, string? Recipe, int? ChargeWh);

    // A "trial": both figures in whole seconds; one left out reads as 0 and is refused with the rest.
    private sealed record TrialFile(int UpAfterSeconds, int WholeAfterSeconds)
    {
        private const int MostSeconds = 60;

        public TrialRules ToRules() =>
            UpAfterSeconds >= 1 && WholeAfterSeconds > UpAfterSeconds && WholeAfterSeconds <= MostSeconds
                ? new TrialRules(Turns(UpAfterSeconds), Turns(WholeAfterSeconds))
                : throw new InvalidDataException($"The preset's trial stands up after {UpAfterSeconds} and is whole after {WholeAfterSeconds} seconds; whole seconds from 1 to {MostSeconds} are needed, the second the larger.");

        private static uint Turns(int seconds) => (uint)(seconds * 1000 / TurnClock.TurnMilliseconds);
    }

    private sealed record ClockFile(string? StartAt, bool Fixed, bool Waits)
    {
        public PresetClock ToClock() => new(StartAt is null ? DayClock.DefaultStartAtMs : DayClock.Parse(StartAt), Fixed, Waits: Waits);
    }

    private sealed record WeatherFile(string? Is, bool Turns, string? Until, string? Then)
    {
        public PresetClock On(PresetClock clock)
        {
            var start = Read(Is);
            if (Until is null && Then is null)
            {
                return clock with { StartWeather = start, WeatherTurns = Turns };
            }

            if (Until is null || Then is null || Turns || clock.Fixed)
            {
                throw new InvalidDataException("The preset's weather changes once with both \"until\" and \"then\", without \"turns\", and under a clock that is not fixed.");
            }

            return clock with { StartWeather = start, ThenWeather = Read(Then), ThenAtMs = DayClock.Parse(Until) };
        }

        private static Weather Read(string? name) => name switch
        {
            "clear" => Weather.Clear,
            "fog" => Weather.Fog,
            "rain" => Weather.Rain,
            _ => throw new InvalidDataException($"The preset's weather is \"{name}\"; it can be clear, fog or rain."),
        };
    }

    private sealed record CellManagerFile(int? SplitAbove, int? MergeAtMost, int? ServerCeiling, int? ServerFloor, double? PaceSeconds)
    {
        public CellManagerSettings ToSettings()
        {
            var defaults = new CellManagerSettings();
            return new CellManagerSettings
            {
                SplitAbove = SplitAbove ?? defaults.SplitAbove,
                MergeAtMost = MergeAtMost ?? defaults.MergeAtMost,
                ServerCeiling = ServerCeiling ?? defaults.ServerCeiling,
                ServerFloor = ServerFloor ?? defaults.ServerFloor,
                Pace = PaceSeconds is { } seconds
                    ? (seconds is >= 0 and <= 86_400 ? TimeSpan.FromSeconds(seconds) : throw new InvalidDataException($"The cell manager's paceSeconds ({seconds}) is not from 0 to 86 400."))
                    : defaults.Pace,
            };
        }
    }

    private sealed record BorderFile(int XCm, int West, int East);

    private sealed record CornerFile(int XCm, int ZCm, int West, int SouthEast, int NorthEast);

    private sealed record PlaceFile(int XCm, int ZCm, int HeadingCentiDegrees, string? Helmet);
}

/// <summary>
/// A preset's "clock" and "weather": the time of day the world starts at, whether it stays there, the weather it
/// starts with, and whether the weather turns about once an hour; or the one time of day it changes ("until") and what it
/// changes to ("then"). With "waits" the time stands at its start until the first player leaves town.
/// </summary>
public sealed record PresetClock(uint StartAtMs, bool Fixed, Weather StartWeather = Weather.Clear, bool WeatherTurns = false, Weather ThenWeather = Weather.Clear, uint? ThenAtMs = null, bool Waits = false)
{
    /// <summary>A preset with no "clock": the day starts at 10:00 and runs, clear and not turning.</summary>
    public static PresetClock Default { get; } = new(DayClock.DefaultStartAtMs, false);
}

public static class Heading
{
    /// <summary>Normalises hundredths of a degree into (-18000, 18000].</summary>
    public static short Normalise(int centiDegrees)
    {
        var n = ((centiDegrees % 36000) + 36000) % 36000;
        return (short)(n > 18000 ? n - 36000 : n);
    }
}
