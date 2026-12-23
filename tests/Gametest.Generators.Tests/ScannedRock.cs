using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Gametest.Generators.Tests;

/// <summary>The forms in one of the client's files of scanned rock, read as they are: what is laid out here is held to what is there.</summary>
internal static class ScannedRock
{
    /// <summary>The red cliff in its levels, and the block.</summary>
    public static IReadOnlyDictionary<string, Mesh> Cliff { get; } = Read("cliff");

    /// <summary>The stones, each in its levels.</summary>
    public static IReadOnlyDictionary<string, Mesh> Stones { get; } = Read("stones");

    private static Dictionary<string, Mesh> Read(string name, [CallerFilePath] string here = "")
    {
        var file = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client", "rocks", name + ".glb"));
        var length = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(12));
        using var told = JsonDocument.Parse(file.AsMemory(20, length));
        var root = told.RootElement;
        var data = file.AsMemory(20 + length + 8);
        ReadOnlySpan<byte> Bytes(int accessor)
        {
            var view = root.GetProperty("bufferViews")[root.GetProperty("accessors")[accessor].GetProperty("bufferView").GetInt32()];
            return data.Span.Slice(view.GetProperty("byteOffset").GetInt32(), view.GetProperty("byteLength").GetInt32());
        }

        return root.GetProperty("meshes").EnumerateArray().ToDictionary(m => m.GetProperty("name").GetString()!, m =>
        {
            var one = m.GetProperty("primitives")[0];
            var at = one.GetProperty("attributes");
            var indices = one.GetProperty("indices").GetInt32();
            var isShort = root.GetProperty("accessors")[indices].GetProperty("componentType").GetInt32() == 5123;
            int[] corners = isShort ? [.. MemoryMarshal.Cast<byte, ushort>(Bytes(indices)).ToArray().Select(i => (int)i)] : MemoryMarshal.Cast<byte, int>(Bytes(indices)).ToArray();
            return new Mesh(
                MemoryMarshal.Cast<byte, float>(Bytes(at.GetProperty("POSITION").GetInt32())).ToArray(), MemoryMarshal.Cast<byte, float>(Bytes(at.GetProperty("NORMAL").GetInt32())).ToArray(), corners);
        });
    }
}
