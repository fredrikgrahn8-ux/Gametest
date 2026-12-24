using System.Runtime.InteropServices;
using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>All of the outpost that is worked out before it is seen: any thread can do it, without the engine.</summary>
/// <param name="Levels">Its form in each level of detail, the finest first.</param>
/// <param name="Ready">All of its pieces, as the engine wants them.</param>
/// <param name="Sky">How open each place there is to the sky, and how much of the lamps' light it has.</param>
/// <param name="Sight">What is in the way of a camera.</param>
internal sealed record OutpostWork(IReadOnlyList<OutpostForm> Levels, IReadOnlyList<OutpostReady> Ready, OutpostSky Sky, OutpostSight Sight)
{
    /// <summary>Works it out for a ground.</summary>
    /// <param name="ground">The ground, from the town's middle.</param>
    /// <param name="given">Gives it up.</param>
    public static OutpostWork Of(IHighlandLie ground, CancellationToken given)
    {
        double Height(double x, double z) => ground.Drawn(x, z).Height;
        var levels = new OutpostForm[OutpostForm.Levels];
        Parallel.For(0, levels.Length, new ParallelOptions { CancellationToken = given }, i => levels[i] = OutpostForm.Build(Height, i));
        var sky = Task.Run(() => OutpostSky.Of(levels[^1], Height, given), given);
        var sight = Task.Run(() => OutpostSight.Of(levels[^1]), given);
        var pieces = levels.SelectMany((l, i) => l.Pieces.Select(p => (Piece: p, Level: i))).ToArray();
        var ready = new OutpostReady[pieces.Length];
        Parallel.For(0, ready.Length, new ParallelOptions { CancellationToken = given }, i => ready[i] = OutpostReady.Of(pieces[i].Piece, pieces[i].Level));
        return new OutpostWork(levels, ready, sky.Result, sight.Result);
    }
}

/// <summary>A piece of the outpost as the engine wants it, in parts so small that none of them holds up a frame.</summary>
/// <param name="Key">The piece's name.</param>
/// <param name="Level">Its level of detail, from the finest.</param>
/// <param name="Parts">Its parts.</param>
internal sealed record OutpostReady(string Key, int Level, IReadOnlyList<OutpostPart> Parts)
{
    // So many points at the most are in one part.
    private const int MostPoints = 8_000;

    // From so near the poured ground's rim on it has holes in it (outpost.gdshaderinc): a little before the shader begins with them.
    private const float RimFrom = 0.7f;

    /// <summary>Turns a piece.</summary>
    public static OutpostReady Of(OutpostPiece from, int level)
    {
        var all = from.Mesh.Mesh.Indices;
        var (whole, rim) = (new List<int>(all.Length), new List<int>());
        for (var i = 0; i < all.Length; i += 3)
        {
            // What has holes in it costs several times as much to draw as what has none: so it is by itself, and only near by.
            var isRim = level == 0 && Enumerable.Range(i, 3).Any(k => IsRim(from.Mesh, all[k]));
            (isRim ? rim : whole).AddRange([all[i], all[i + 1], all[i + 2]]);
        }

        List<OutpostPart> parts = [];
        Gather(from.Mesh, whole, false, parts);
        Gather(from.Mesh, rim, true, parts);
        return new OutpostReady(from.Key, level, parts);
    }

    private static bool IsRim(OutpostMesh piece, int point) => piece.Traits[4 * point] == (byte)OutpostStuff.Slab && piece.Weather[(2 * point) + 1] > RimFrom;

    private static void Gather(OutpostMesh piece, List<int> all, bool isRim, List<OutpostPart> parts)
    {
        // Where each point of the piece is in the part that is being gathered, or less than nothing.
        var placed = new int[piece.Mesh.Positions.Length / 3];
        Array.Fill(placed, -1);
        List<int> points = [];
        List<int> indices = [];
        for (var i = 0; i < all.Count; i += 3)
        {
            // The library winds a triangle counter-clockwise from outside, and the engine clockwise.
            foreach (var point in new[] { all[i], all[i + 2], all[i + 1] })
            {
                if (placed[point] < 0)
                {
                    placed[point] = points.Count;
                    points.Add(point);
                }

                indices.Add(placed[point]);
            }

            if (points.Count > MostPoints - 3 || i + 3 >= all.Count)
            {
                parts.Add(OutpostPart.Of(piece, points, [.. indices], isRim));
                points.ForEach(p => placed[p] = -1);
                points.Clear();
                indices.Clear();
            }
        }
    }
}

/// <summary>A part of a piece, turned into the engine's own numbers beside the frames: U's way as its tangent, the surface's own metres as UV, the weather as UV2 and the traits as colour.</summary>
internal sealed record OutpostPart(Vector3[] Points, Vector3[] Normals, float[] Tangents, Vector2[] Laid, Vector2[] Weather, Color[] Traits, int[] Indices, bool IsRim)
{
    /// <summary>The part of a piece that has these of its points.</summary>
    public static OutpostPart Of(OutpostMesh piece, List<int> of, int[] indices, bool isRim)
    {
        var count = of.Count;
        var (points, normals, tangents, laid, weather) = (new Vector3[count], new Vector3[count], new float[4 * count], new Vector2[count], new Vector2[count]);
        var traits = new Color[count];
        for (var i = 0; i < count; i++)
        {
            var from = of[i];
            points[i] = At(piece.Mesh.Positions, from);
            normals[i] = At(piece.Mesh.Normals, from);
            (tangents[4 * i], tangents[(4 * i) + 1], tangents[(4 * i) + 2], tangents[(4 * i) + 3]) = (piece.Along[3 * from], piece.Along[(3 * from) + 1], piece.Along[(3 * from) + 2], 1);
            laid[i] = new Vector2(piece.Laid[2 * from], piece.Laid[(2 * from) + 1]);
            weather[i] = new Vector2(piece.Weather[2 * from], piece.Weather[(2 * from) + 1]);
            traits[i] = Color.Color8(piece.Traits[4 * from], piece.Traits[(4 * from) + 1], piece.Traits[(4 * from) + 2], piece.Traits[(4 * from) + 3]);
        }

        return new OutpostPart(points, normals, tangents, laid, weather, traits, indices, isRim);

        static Vector3 At(float[] numbers, int i) => new(numbers[3 * i], numbers[(3 * i) + 1], numbers[(3 * i) + 2]);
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
