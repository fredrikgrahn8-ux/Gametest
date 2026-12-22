namespace Gametest.Generators;

/// <summary>
/// How much of the sky each cell round a form is open to: all of it in the open, and little or nothing inside the form and under it. A
/// shader darkens by it what the sky's light does not reach, and lets rain and dust come only where they can.
/// </summary>
public static class SkyShare
{
    /// <summary>A cell that is filled so much, or more, lets nothing by.</summary>
    public const double Tight = 0.35;

    // The ways that are looked along, in cells, and how much each counts: straight up most, and level least.
    private static readonly (int X, int Y, int Z, double Weight)[] Ways =
    [
        (0, 1, 0, 1), (1, 1, 0, 0.7), (-1, 1, 0, 0.7), (0, 1, 1, 0.7), (0, 1, -1, 0.7),
        (1, 1, 1, 0.55), (-1, 1, 1, 0.55), (-1, 1, -1, 0.55), (1, 1, -1, 0.55),
        (1, 0, 0, 0.3), (-1, 0, 0, 0.3), (0, 0, 1, 0.3), (0, 0, -1, 0.3),
    ];

    /// <summary>The share in each of the grid's cells, 0 to 255, in the cells' own order.</summary>
    /// <param name="grid">
    /// The form, looked at no further than a cell round about: with a radius just over the cell, so that what is thin still shuts the light out.
    /// </param>
    public static byte[] Of(CavityVolume grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var passes = new float[grid.Filled.Length];
        for (var i = 0; i < passes.Length; i++)
        {
            passes[i] = (float)Math.Max(0, 1 - grid.Filled[i] / (255 * Tight));
        }

        var seen = new float[Ways.Length][];
        Parallel.For(0, Ways.Length, w => seen[w] = Along(grid, passes, Ways[w]));
        var most = Ways.Sum(w => w.Weight);
        var share = new byte[passes.Length];
        for (var i = 0; i < share.Length; i++)
        {
            var sum = 0.0;
            for (var w = 0; w < seen.Length; w++)
            {
                sum += Ways[w].Weight * seen[w][i];
            }

            share[i] = (byte)(sum / most * 255 + 0.5);
        }

        return share;
    }

    /// <summary>How much comes to each cell along one way, from outside the grid, through all the cells between.</summary>
    private static float[] Along(CavityVolume grid, float[] passes, (int X, int Y, int Z, double Weight) way)
    {
        var (countX, countY, countZ) = (grid.CountX, grid.CountY, grid.CountZ);
        var open = new float[passes.Length];
        var step = way.X + countX * (way.Y + countY * way.Z);

        // The next cell along the way always comes before the cell itself.
        for (var k = 0; k < countZ; k++)
        {
            var z = way.Z > 0 ? countZ - 1 - k : k;
            for (var j = 0; j < countY; j++)
            {
                var y = way.Y > 0 ? countY - 1 - j : j;
                var row = countX * (y + countY * z);
                var outside = z + way.Z < 0 || z + way.Z >= countZ || y + way.Y >= countY;
                for (var i = 0; i < countX; i++)
                {
                    var x = way.X > 0 ? countX - 1 - i : i;
                    var next = row + x + step;
                    open[row + x] = outside || x + way.X < 0 || x + way.X >= countX ? 1 : open[next] * passes[next];
                }
            }
        }

        return open;
    }
}
