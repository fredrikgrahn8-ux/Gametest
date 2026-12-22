using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// How near every point of a form is to the places where it is worn, in the cells of its <see cref="CavityVolume"/>: so
/// a shader reads once, however many places there are.
/// </summary>
/// <remarks>
/// A cell has a byte for each of four causes, in this order: edges, hands, moving parts and powder gas. In the middle of
/// a place it is the place's strength; at a distance d it is that times (1 - (d / radius)^2)^2, and nothing from the
/// radius on. Where places of one cause overlap, the strongest counts.
/// </remarks>
public static class WearField
{
    /// <summary>Bytes a cell.</summary>
    public const int Channels = 4;

    /// <summary>The field, x fastest, then y, then z: a three-dimensional texture of four channels, slice by slice.</summary>
    /// <param name="places">The places. Handling and dirt have none.</param>
    /// <param name="grid">The grid whose cells it has.</param>
    /// <exception cref="ArgumentException">A place's cause has no places.</exception>
    public static byte[] Of(IReadOnlyList<WearPlace> places, CavityVolume grid)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(grid);
        var field = new byte[grid.Filled.Length * Channels];
        foreach (var place in places)
        {
            var channel = place.Cause switch
            {
                WearCause.Edges => 0,
                WearCause.Hands => 1,
                WearCause.MovingParts => 2,
                WearCause.PowderGas => 3,
                _ => throw new ArgumentException($"{place.Cause} has no places.", nameof(places)),
            };
            var reach = new Vector3(place.Radius);
            var low = (Vector3.Min(place.From, place.To) - reach - grid.Origin) / grid.Cell;
            var high = (Vector3.Max(place.From, place.To) + reach - grid.Origin) / grid.Cell;
            var line = place.To - place.From;
            var length = line.LengthSquared();
            for (var z = First(low.Z); z < End(high.Z, grid.CountZ); z++)
            {
                for (var y = First(low.Y); y < End(high.Y, grid.CountY); y++)
                {
                    var row = Channels * grid.CountX * (y + grid.CountY * z) + channel;
                    for (var x = First(low.X); x < End(high.X, grid.CountX); x++)
                    {
                        var away = grid.Origin + grid.Cell * new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) - place.From;
                        var t = length > 0 ? Math.Clamp(Vector3.Dot(away, line) / length, 0f, 1f) : 0f;
                        var inside = Math.Max(0f, 1 - (away - t * line).LengthSquared() / (place.Radius * place.Radius));
                        var value = (byte)(place.Strength * inside * inside * 255 + 0.5f);
                        ref var cell = ref field[row + Channels * x];
                        cell = Math.Max(cell, value);
                    }
                }
            }
        }

        return field;
    }

    private static int First(float cell) => Math.Max(0, (int)MathF.Floor(cell));

    private static int End(float cell, int count) => Math.Min(count, (int)MathF.Ceiling(cell) + 1);
}
