using System.IO.Compression;

namespace Gametest.Rules.Tests;

/// <summary>Drill rows 28 and 29 (never merged): leaves one candidate image for the approve workflow.</summary>
public class DrillApproveCandidateTests
{
    [Fact]
    public void WritesACandidateImage()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Gametest.slnx")))
        {
            root = Path.GetDirectoryName(root) ?? throw new DirectoryNotFoundException("Gametest.slnx");
        }

        var target = Path.Combine(root, "artifacts", "approve", "baselines", "drill-row-29.png");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllBytes(target, Png());

        Assert.Equal(Png(), File.ReadAllBytes(target));
    }

    private static byte[] Png()
    {
        var raw = new List<byte>();
        for (var y = 0; y < 4; y++)
        {
            raw.Add(0);
            for (var x = 0; x < 4; x++)
            {
                raw.AddRange(new byte[] { 0, 120, 255 });
            }
        }

        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Chunk(png, "IHDR", [0, 0, 0, 4, 0, 0, 0, 4, 8, 2, 0, 0, 0]);
        using (var packed = new MemoryStream())
        {
            using (var z = new ZLibStream(packed, CompressionLevel.Optimal, leaveOpen: true))
            {
                z.Write(raw.ToArray());
            }

            Chunk(png, "IDAT", packed.ToArray());
        }

        Chunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(BigEndian((uint)data.Length));
        s.Write(typeBytes);
        s.Write(data);
        s.Write(BigEndian(Crc(typeBytes.Concat(data).ToArray())));
    }

    private static byte[] BigEndian(uint v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];

    private static uint Crc(byte[] bytes)
    {
        var c = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            c ^= b;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }
        }

        return c ^ 0xFFFFFFFFu;
    }
}
