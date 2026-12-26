using System.Globalization;
using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What the command line asks of the outpost's page: <c>--outpost-air=&lt;cheap, middle or rich&gt;</c>, <c>--outpost-time=&lt;HH:MM&gt;</c>, <c>--outpost-rain</c>, and <c>--outpost-album=&lt;folder&gt;</c> with
/// <c>--outpost-list=&lt;file&gt;</c>. What cannot be read is told in the log, and all is then the usual.
/// </summary>
internal sealed record OutpostOptions
{
    /// <summary>The light, one of the three.</summary>
    public PlaceAir Air { get; init; } = PlaceAir.All[1];

    /// <summary>The hour, as HH:MM: the lamps have just been lit.</summary>
    public string Time { get; init; } = OutpostPage.Dusk;

    /// <summary>Whether it rains.</summary>
    public bool Rains { get; init; }

    /// <summary>The seed of all that grows there.</summary>
    public int Seed { get; init; } = HighlandGround.TrialSeed;

    /// <summary>Where pictures are to be put when nobody sits at the bench.</summary>
    public string? Album { get; init; }

    /// <summary>The file with the pictures' lines, instead of the usual.</summary>
    public string? List { get; init; }

    /// <summary>Reads them.</summary>
    public static OutpostOptions Read(IReadOnlyList<string> args)
    {
        var usual = new OutpostOptions { Album = Given("--outpost-album="), List = Given("--outpost-list=") };
        try
        {
            return usual with
            {
                Air = Given("--outpost-air=") is { } air ? PlaceAir.All.FirstOrDefault(a => a.Word == air) ?? throw new FormatException($"there is no light '{air}'") : usual.Air,
                Time = Given("--outpost-time=") is { } time ? TimeOnly.ParseExact(time, "HH:mm", CultureInfo.InvariantCulture).ToString("HH:mm", CultureInfo.InvariantCulture) : usual.Time,
                Rains = args.Contains("--outpost-rain"),
            };
        }
        catch (FormatException e)
        {
            GD.PrintErr($"bench: an option of the outpost could not be read, and all is the usual: {e.Message}");
            return usual;
        }

        string? Given(string option) => args.LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..];
    }
}
