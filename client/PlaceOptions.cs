using System.Globalization;
using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What the command line asks of the highland place: <c>--place-air=&lt;cheap, middle or rich&gt;</c>, <c>--place-time=&lt;HH:MM&gt;</c>,
/// <c>--place-state=&lt;a silo state&gt;</c>, <c>--place-seed=&lt;a whole number&gt;</c>, <c>--place-figure=&lt;today, woman or man&gt;</c>, <c>--place-wears=&lt;see <see cref="Outfit.Of"/>&gt;</c>, and <c>--place-album=&lt;folder&gt;</c>. What cannot be read is told in
/// the log, and all is then the usual.
/// </summary>
internal sealed record PlaceOptions
{
    /// <summary>The light, one of the three.</summary>
    public PlaceAir Air { get; init; } = PlaceAir.All[1];

    /// <summary>The hour, as HH:MM.</summary>
    public string Time { get; init; } = PlaceView.Day;

    /// <summary>How far the job on the silo has come.</summary>
    public SiloState State { get; init; } = SiloState.Named.First(n => n.Name == "lock-broken").State;

    /// <summary>Who stands there.</summary>
    public Figure Who { get; init; } = Figure.Today;

    /// <summary>What that one has on, if it is one of the two people.</summary>
    public Outfit Outfit { get; init; } = Outfit.Undersuit;

    /// <summary>The ground's seed.</summary>
    public int Seed { get; init; } = HighlandGround.TrialSeed;

    /// <summary>Where pictures are to be put when nobody sits at the bench.</summary>
    public string? Album { get; init; }

    /// <summary>Reads them.</summary>
    public static PlaceOptions Read(IReadOnlyList<string> args)
    {
        var usual = new PlaceOptions { Album = Given("--place-album=") };
        try
        {
            return usual with
            {
                Air = Given("--place-air=") is { } air ? PlaceAir.All.FirstOrDefault(a => a.Word == air) ?? throw new FormatException($"there is no light '{air}'") : usual.Air,
                Time = Given("--place-time=") is { } time ? TimeOnly.ParseExact(time, "HH:mm", CultureInfo.InvariantCulture).ToString("HH:mm", CultureInfo.InvariantCulture) : usual.Time,
                State = Given("--place-state=") is { } state ? ThingsView.StateOf(state) : usual.State,
                Who = Given("--place-figure=") is { } who ? Figure.Of(who) : usual.Who,
                Outfit = Given("--place-wears=") is { } wears ? Outfit.Of(wears) : usual.Outfit,
                Seed = Given("--place-seed=") is { } seed ? int.Parse(seed, CultureInfo.InvariantCulture) : usual.Seed,
            };
        }
        catch (Exception e) when (e is FormatException or OverflowException or ArgumentException)
        {
            GD.PrintErr($"bench: an option of the place could not be read, and all is the usual: {e.Message}");
            return usual;
        }

        string? Given(string option) => args.LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..];
    }
}
