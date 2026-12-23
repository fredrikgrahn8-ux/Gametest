namespace Gametest.Generators;

/// <summary>
/// A cube of chance for a shader that breaks wear up into patches: four numbers of a byte each in every cell, worked
/// out in whole numbers from the cell's place, so that every machine has the same. Read between the cells' middles and
/// repeated, it is smooth noise; a surface lays it askew and in several sizes, so that no repeat is seen.
/// </summary>
public static class WearNoise
{
    /// <summary>Cells along each side.</summary>
    public const int Size = 32;

    /// <summary>Four bytes a cell, x fastest, then y, then z: a three-dimensional texture of four channels, slice by slice.</summary>
    public static byte[] Volume()
    {
        var cells = new byte[Size * Size * Size * 4];
        var i = 0;
        for (var z = 0u; z < Size; z++)
        {
            for (var y = 0u; y < Size; y++)
            {
                for (var x = 0u; x < Size; x++)
                {
                    BitConverter.TryWriteBytes(cells.AsSpan(i), Mixed(x + Size * (y + Size * z)));
                    i += 4;
                }
            }
        }

        return cells;
    }

    // PCG's step and output: near numbers give results that have nothing to do with each other.
    internal static uint Mixed(uint number)
    {
        var state = number * 747796405u + 2891336453u;
        var word = ((state >> (int)((state >> 28) + 4)) ^ state) * 277803737u;
        return (word >> 22) ^ word;
    }
}
