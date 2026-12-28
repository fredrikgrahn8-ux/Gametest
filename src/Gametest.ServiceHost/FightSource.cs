using System.Globalization;
using System.Security.Cryptography;
using Gametest.Logic.Fights;
using Gametest.Rules;
using Gametest.Rules.Fights;

namespace Gametest.ServiceHost;

/// <summary>
/// Where a world's fight comes from: its file, which lies beside the service host, and a seed that is drawn anew at every start.
/// Only the world module asks, once, and gives what it got to every cell server. A world without a fight opens no file.
/// </summary>
public static class FightSource
{
    /// <summary>The file's name, in the service host's own folder.</summary>
    public const string FileName = "fight.json";

    private const int TurnsPerSecond = 1000 / TurnClock.TurnMilliseconds;

    /// <summary>Reads the file of a world that has a fight, and draws its seed.</summary>
    /// <param name="preset">The preset the world runs.</param>
    /// <param name="path">Where the file lies.</param>
    /// <returns>The file's text and the seed, which is never 0; null and 0 when the preset has no fight.</returns>
    /// <exception cref="InvalidDataException">The file is not there, cannot be read or is not in the form; the message says which.</exception>
    public static (string? Json, ulong Seed) Read(Preset preset, string path)
    {
        ArgumentNullException.ThrowIfNull(preset);
        if (!preset.Fight)
        {
            return (null, 0);
        }

        try
        {
            var json = File.ReadAllText(path);
            FightFile.Parse(json);
            return (json, Drawn(() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)))));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            var why = e is FileNotFoundException or DirectoryNotFoundException ? "it is not there" : e.Message;
            throw new InvalidDataException($"The fight's file at {path} could not be used: {why}", e);
        }
    }

    /// <summary>A seed: what is drawn, and drawn again for as long as it is 0, which stands for no fight.</summary>
    /// <param name="draw">Draws a number.</param>
    /// <returns>The first that is not 0.</returns>
    public static ulong Drawn(Func<ulong> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        ulong seed;
        do
        {
            seed = draw();
        }
        while (seed == 0);

        return seed;
    }

    /// <summary>The line the world module says at its start, so that one sees which file it has.</summary>
    /// <param name="figures">The figures.</param>
    /// <returns>The line.</returns>
    public static string Says(FightFigures figures)
    {
        ArgumentNullException.ThrowIfNull(figures);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"the fight's file is read: a suit of {figures.SuitTenths / 10m:0.#}, a body of {figures.BodyTenths / 10m:0.#}, a pause of {(decimal)figures.PauseTurns / TurnsPerSecond:0.#} s");
    }
}
