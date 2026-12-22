using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// How near every point of a form is to the places where it is worn, in the cells of its <see cref="CavityVolume"/>: so
/// a shader reads once, however many places there are.
/// </summary>
/// <remarks>
/// A cell has a byte for each channel that is asked for. In the middle of a place it is the place's strength; at a
/// distance d it is that times (1 - (d / radius)^2)^2, and nothing from the radius on. Where places of one cause overlap,
/// the strongest counts.
/// </remarks>
public static class WearField
{
    /// <summary>The field, x fastest, then y, then z, a byte for each channel: a three-dimensional texture, slice by slice.</summary>
    /// <param name="places">The places; those of causes that are not asked for are left out.</param>
    /// <param name="grid">The grid whose cells it has.</param>
    /// <param name="channels">The cause of each channel; null is the grid's own <see cref="CavityVolume.Filled"/>.</param>
    public static byte[] Of(IReadOnlyList<WearPlace> places, CavityVolume grid, params WearCause?[] channels)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(channels);
        var field = new byte[grid.Filled.Length * channels.Length];
        for (var channel = 0; channel < channels.Length; channel++)
        {
            if (channels[channel] is null)
            {
                for (var i = 0; i < grid.Filled.Length; i++)
                {
                    field[channels.Length * i + channel] = grid.Filled[i];
                }
            }
        }

        foreach (var place in places)
        {
            var channel = Array.IndexOf(channels, place.Cause);
            if (channel < 0)
            {
                continue;
            }

            var reach = new Vector3(place.Radius);
            var low = (Vector3.Min(place.From, place.To) - reach - grid.Origin) / grid.Cell;
            var high = (Vector3.Max(place.From, place.To) + reach - grid.Origin) / grid.Cell;
            var line = place.To - place.From;
            var length = line.LengthSquared();
            for (var z = First(low.Z); z < End(high.Z, grid.CountZ); z++)
            {
                for (var y = First(low.Y); y < End(high.Y, grid.CountY); y++)
                {
                    var row = channels.Length * grid.CountX * (y + grid.CountY * z) + channel;
                    for (var x = First(low.X); x < End(high.X, grid.CountX); x++)
                    {
                        var away = grid.Origin + grid.Cell * new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) - place.From;
                        var t = length > 0 ? Math.Clamp(Vector3.Dot(away, line) / length, 0f, 1f) : 0f;
                        var inside = Math.Max(0f, 1 - (away - t * line).LengthSquared() / (place.Radius * place.Radius));
                        var value = (byte)(place.Strength * inside * inside * 255 + 0.5f);
                        ref var cell = ref field[row + channels.Length * x];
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
