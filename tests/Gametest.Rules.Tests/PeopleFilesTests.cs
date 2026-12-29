using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

/// <summary>The files of the two people and of the weigh house's keeper under client/people/, made by tools/person/: that they keep to their budget and have what the client asks of them.</summary>
public class PeopleFilesTests
{
    private const int NearTriangles = 9_000;
    private const long PictureBytes = 12L * 1000 * 1000;

    private static readonly string[] Near = ["Head", "Hands", "Eyes", "Hair", "Undersuit"];

    private static string Folder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "client", "people");
    }

    /// <summary>The first part of a binary glTF file, which says what is in the rest.</summary>
    private static JsonElement Contents(string who)
    {
        var bytes = File.ReadAllBytes(Path.Combine(Folder(), who + ".glb"));
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        return JsonDocument.Parse(Encoding.UTF8.GetString(bytes, 20, length)).RootElement;
    }

    private static Dictionary<string, int> Triangles(JsonElement contents)
    {
        var accessors = contents.GetProperty("accessors");
        return contents.GetProperty("nodes").EnumerateArray().Where(n => n.TryGetProperty("mesh", out _)).ToDictionary(
            n => n.GetProperty("name").GetString()!,
            n => contents.GetProperty("meshes")[n.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray().Sum(p => accessors[p.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32() / 3));
    }

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    [InlineData("seller")]
    public void HeadHairEyesAndHandsKeepToTheirBudget(string who)
    {
        var triangles = Triangles(Contents(who));

        Assert.InRange(triangles["Head"] + triangles["Hair"] + triangles["Eyes"] + triangles["Hands"], 3_000, NearTriangles);
        Assert.InRange(triangles["Undersuit"], 1_000, 4_400);
        Assert.InRange(Near.Sum(n => triangles[n]), 5_000, 13_500);
    }

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    [InlineData("seller")]
    public void ThereAreThreeLevelsOfDetailAndTheLastIsOneForm(string who)
    {
        var triangles = Triangles(Contents(who));

        Assert.Equal(Near.Concat(Near.Select(n => n + "1")).Append("Far").Order(StringComparer.Ordinal), triangles.Keys.Order(StringComparer.Ordinal));
        var (near, middle) = (Near.Sum(n => triangles[n]), Near.Sum(n => triangles[n + "1"]));
        Assert.InRange(middle, 500, near * 0.4);
        Assert.InRange(triangles["Far"], 200, middle * 0.4);
    }

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    [InlineData("seller")]
    public void EyesAndLidsHaveBones(string who)
    {
        var names = Contents(who).GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("name").GetString()).ToList();

        Assert.All(["eye_l", "eye_r", "lid_l", "lid_r", "head", "root"], bone => Assert.Contains(bone, names));
        var import = File.ReadAllText(Path.Combine(Folder(), who + ".glb.import"));
        Assert.Contains("""
            "bone_map/LeftEye":&"eye_l"
            """.Trim(), import, StringComparison.Ordinal);
        Assert.Contains("SkeletonProfileHumanoid", import, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    [InlineData("seller")]
    public void TheNearestFaceHasTheWaysThatTheClientAsksFor(string who)
    {
        var heads = Contents(who).GetProperty("meshes").EnumerateArray().Where(m => m.TryGetProperty("extras", out var said) && said.TryGetProperty("targetNames", out _)).ToList();

        var ways = Assert.Single(heads).GetProperty("extras").GetProperty("targetNames").EnumerateArray().Select(n => n.GetString());
        Assert.Equal(["strains", "braces", "aims"], ways);
    }

    /// <summary>A movement that is asked for by a name that the file does not have leaves the body in its rest pose, and nothing says so.</summary>
    [Fact]
    public void TheMovementsThatTheBodyAsksForAreInTheFile()
    {
        var asked = Regex.Matches(File.ReadAllText(Path.Combine(Folder(), "..", "PlaceholderBody.cs")), """internal const string (?:Kneel|Fall) = "(\w+)";""").Select(m => m.Groups[1].Value).ToList();
        var file = File.ReadAllBytes(Path.Combine(Folder(), "moves.res"));

        Assert.Equal(2, asked.Count);
        asked.AddRange([Gametest.Rules.Bodies.Gait.Stroll, Gametest.Rules.Bodies.Gait.Trot, Gametest.Rules.Bodies.Gait.Run]);
        // The names are written out in it, each with its length before it and a zero after it.
        Assert.All(asked, name => Assert.True(file.AsSpan().IndexOf(Written(name)) > 0, $"there is no movement {name}"));
        Assert.InRange(file.Length, 10_000, 400_000);

        static byte[] Written(string name) => [.. BitConverter.GetBytes(name.Length + 1), .. Encoding.UTF8.GetBytes(name), 0];
    }

    [Fact]
    public void ThePicturesOfAllThreeAreSmallAndEachHasItsOwn()
    {
        var pictures = Directory.GetFiles(Folder(), "*.webp");

        Assert.Equal(15, pictures.Length);
        Assert.InRange(pictures.Sum(p => new FileInfo(p).Length), 1, PictureBytes);
        Assert.All(pictures, p => Assert.Contains("mipmaps/generate=true", File.ReadAllText(p + ".import"), StringComparison.Ordinal));
        // A form is no colour: the engine must not take it for a normal map of its own kind and throw two of its four parts away.
        Assert.All(pictures.Where(p => p.EndsWith("_form.webp", StringComparison.Ordinal)), p => Assert.Contains("compress/normal_map=2", File.ReadAllText(p + ".import"), StringComparison.Ordinal));
    }

    [Fact]
    public void TheSourcesSayWhereAllComesFromAndThatNobodyIsMeant()
    {
        var sources = File.ReadAllText(Path.Combine(Folder(), "SOURCES.md"));

        Assert.All(["MPFB", "2.0.18", "CC0", "makehuman_system_assets", "No real person"], word => Assert.Contains(word, sources, StringComparison.Ordinal));
    }
}
