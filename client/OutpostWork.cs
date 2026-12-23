using System.Runtime.InteropServices;
using Gametest.Generators;

namespace Gametest.Client;

/// <summary>All of the outpost that is worked out before it is seen: any thread can do it, without the engine.</summary>
/// <param name="Levels">Its form in each level of detail, the finest first.</param>
/// <param name="Sky">How open each place there is to the sky, and how much of the lamps' light it has.</param>
/// <param name="Crates">The crates' forms, by the names that they have among the outpost's things.</param>
internal sealed record OutpostWork(IReadOnlyList<OutpostForm> Levels, OutpostSky Sky, IReadOnlyDictionary<string, ThingForm> Crates)
{
    private static readonly string[] CrateForms = ["crate", "heavy"];

    /// <summary>Works it out for a ground.</summary>
    /// <param name="ground">The ground, from the town's middle.</param>
    /// <param name="given">Gives it up.</param>
    public static OutpostWork Of(IHighlandLie ground, CancellationToken given)
    {
        double Height(double x, double z) => ground.Drawn(x, z).Height;
        var levels = new OutpostForm[OutpostForm.Levels];
        Parallel.For(0, levels.Length, new ParallelOptions { CancellationToken = given }, i => levels[i] = OutpostForm.Build(Height, i));
        var crates = Task.Run(() => CrateForms.ToDictionary(k => k, k => FormOf(k, given)), given);
        return new OutpostWork(levels, OutpostSky.Of(levels[^1], Height, given), crates.Result);
    }

    private static ThingForm FormOf(string key, CancellationToken given)
    {
        var (parts, worn, scorched) = ThingsShown.All.First(t => t.Key == key).Forms[0](SiloState.Named[0].State);
        return new ThingForm(parts, worn, scorched, given);
    }
}

/// <summary>The land that the bench shows the outpost on: the rules' own ground, with what grows there and what has happened.</summary>
/// <param name="Land">The ground.</param>
/// <param name="Hills">Its hills, for the shadows of a low sun.</param>
/// <param name="Marks">What has happened there, as the bytes of a texture.</param>
/// <param name="Tufts">The grass that stands up.</param>
/// <param name="Town">The outpost itself.</param>
internal sealed record OutpostLandWork(OutpostLand Land, HighlandShade Hills, byte[] Marks, IReadOnlyList<HighlandTufts> Tufts, OutpostWork Town)
{
    // So far from the town's middle grass stands up, in metres.
    private const double GrownMetres = 100;
    private static readonly bool[] Sorts = [false, true];

    /// <summary>Works it out.</summary>
    public static OutpostLandWork Of(int seed, HighlandField chance, CancellationToken given)
    {
        const int spacing = GroundView.MatchSpacingCm;
        const double step = spacing / 100.0;
        var heights = MemoryMarshal.Cast<byte, float>(GroundView.HeightBytes(spacing)).ToArray();
        given.ThrowIfCancellationRequested();
        // As it is drawn in the match, a metre west and south of the rules' own coordinates.
        const double west = -2_000 - LandWay.Shift;
        var rules = new LandGround(heights, step, west, chance, given);
        var land = new OutpostLand(rules, new LandBeyond(rules, seed, given), (-1_850 - LandWay.Shift, 330 - LandWay.Shift), given);
        var happened = new OutpostHappened(chance);
        var (hills, marks, town) = (Task.Run(land.Hills, given), Task.Run(happened.Bytes, given), Task.Run(() => OutpostWork.Of(land, given), given));
        var tufts = Sow(land, new HighlandCover(land, chance, happened), chance, seed, given);
        return new OutpostLandWork(land, hills.Result, marks.Result, tufts, town.Result);
    }

    private static HighlandTufts[] Sow(OutpostLand land, HighlandCover cover, HighlandField chance, int seed, CancellationToken given)
    {
        const double cell = HighlandGrass.CellMetres;
        var half = (int)Math.Ceiling(GrownMetres / cell);
        var cells = (from i in Enumerable.Range(-half, 2 * half) from k in Enumerable.Range(-half, 2 * half) from tall in Sorts select (i, k, tall)).ToArray();
        var sown = new HighlandTufts?[cells.Length];
        Parallel.For(0, cells.Length, new ParallelOptions { CancellationToken = given }, c =>
        {
            var (i, k, tall) = cells[c];
            sown[c] = HighlandGrass.SowCell(land, cover, chance, i * cell, k * cell, new HighlandSward(tall, tall ? 0.62 : 0.2, LandGrowth.HighestMetres), seed + (c * 7919), Grows);
        });
        return [.. sown.OfType<HighlandTufts>()];

        static bool Grows(double x, double z) => (x * x) + (z * z) < GrownMetres * GrownMetres && OutpostHappened.Buildings(x, z) > 0.12;
    }
}
