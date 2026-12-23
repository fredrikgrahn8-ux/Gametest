using System.Text.Json;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>The suits' forms as they lie in the client: what is in which slot, and how much there is to draw.</summary>
public class SuitFilesTests
{
    private const int MostTriangles = 20_000;

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    public void EveryPartIsInASlotAndHasThreeLevels(string who, string suit)
    {
        var parts = Triangles($"client/suits/{who}_{suit}.glb");

        var near = parts.Keys.Where(name => !char.IsAsciiDigit(name[^1])).ToArray();
        Assert.All(near, name => Assert.True(Enum.TryParse<GearSlot>(name, out _), $"{name} is no slot"));
        Assert.All(near, name => Assert.True(parts[name] >= parts[name + "1"] && parts[name + "1"] >= parts[name + "2"]));
        Assert.Contains(nameof(GearSlot.Helmet), near);
        Assert.Contains(nameof(GearSlot.Boots), near);
    }

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    public void ThePersonAndTheSuitTogetherAreNotTooMuchToDraw(string who, string suit)
    {
        // The undersuit and the hands are not drawn under a whole suit.
        var person = Triangles($"client/people/{who}.glb").Where(p => p.Key is "Head" or "Hair" or "Eyes").Sum(p => p.Value);
        var worn = Triangles($"client/suits/{who}_{suit}.glb").Where(p => !char.IsAsciiDigit(p.Key[^1])).Sum(p => p.Value);

        Assert.InRange(person + worn, 1, MostTriangles);
    }

    /// <summary>How many triangles each named mesh of a .glb has.</summary>
    private static Dictionary<string, int> Triangles(string path)
    {
        var bytes = File.ReadAllBytes(RepoFile(path));
        using var read = JsonDocument.Parse(bytes.AsMemory(20, BitConverter.ToInt32(bytes, 12)));
        var root = read.RootElement;
        var counts = root.GetProperty("accessors").EnumerateArray().Select(a => a.GetProperty("count").GetInt32()).ToArray();
        return root.GetProperty("nodes").EnumerateArray().Where(n => n.TryGetProperty("mesh", out _)).ToDictionary(
            n => n.GetProperty("name").GetString()!,
            n => root.GetProperty("meshes")[n.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray().Sum(p => counts[p.GetProperty("indices").GetInt32()]) / 3);
    }

    private static string RepoFile(string path)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Gametest.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder!.FullName, path);
    }
}
