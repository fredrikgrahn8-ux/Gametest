using System.Text.Json;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>The suits' forms as they lie in the client: what is in which slot, and how much there is to draw.</summary>
public class SuitFilesTests
{
    // The approved plan of the person, and docs/game-concept.md 17.10. It is not raised here.
    private const int MostTriangles = 12_000;

    // What tools/suits/finish.py adds.
    private static readonly string[] Finished = ["Whole", "Hair", "Far"];
    private static readonly string[] SeenOfTheBody = ["neck_01", "head", "eye_l", "eye_r", "lid_l", "lid_r"];

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    [InlineData("woman", "hunter")]
    [InlineData("man", "hunter")]
    [InlineData("woman", "light")]
    [InlineData("man", "light")]
    [InlineData("woman", "medium")]
    [InlineData("man", "medium")]
    [InlineData("woman", "heavy")]
    [InlineData("man", "heavy")]
    public void EveryPartIsInASlotAndHasThreeLevels(string who, string suit)
    {
        var parts = Triangles($"client/suits/{who}_{suit}.glb");

        var near = parts.Keys.Where(name => !char.IsAsciiDigit(name[^1]) && !Finished.Contains(name)).ToArray();
        Assert.All(near, name => Assert.True(Enum.TryParse<GearSlot>(name, out _), $"{name} is no slot"));
        Assert.All(near, name => Assert.True(parts[name] >= parts[name + "1"] && parts[name + "1"] >= parts[name + "2"]));
        Assert.Contains(nameof(GearSlot.Helmet), near);
        Assert.Contains(nameof(GearSlot.Boots), near);
    }

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    [InlineData("woman", "hunter")]
    [InlineData("man", "hunter")]
    [InlineData("woman", "light")]
    [InlineData("man", "light")]
    [InlineData("woman", "medium")]
    [InlineData("man", "medium")]
    [InlineData("woman", "heavy")]
    [InlineData("man", "heavy")]
    public void ThePersonAndTheSuitTogetherAreNotTooMuchToDraw(string who, string suit)
    {
        // The undersuit and the hands are not drawn under a whole suit, nor the hair that is inside the hat, nor a head that is closed in all round.
        var suited = Triangles($"client/suits/{who}_{suit}.glb");
        var person = IsClosed(who, suit) ? 0 : Triangles($"client/people/{who}.glb").Where(p => p.Key is "Head" or "Eyes").Sum(p => p.Value) + suited.GetValueOrDefault("Hair");
        var worn = suited.Where(p => Enum.TryParse<GearSlot>(p.Key, out _)).Sum(p => p.Value);

        Assert.InRange(person + worn, 1, MostTriangles);
    }

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    [InlineData("woman", "hunter")]
    [InlineData("man", "hunter")]
    [InlineData("woman", "light")]
    [InlineData("man", "light")]
    [InlineData("woman", "medium")]
    [InlineData("man", "medium")]
    [InlineData("woman", "heavy")]
    [InlineData("man", "heavy")]
    public void AWholeSuitIsOneFormFarOffAndNothingIsMissingInIt(string who, string suit)
    {
        var parts = Triangles($"client/suits/{who}_{suit}.glb");

        int OfAll(string level) => parts.Where(p => p.Key.EndsWith(level, StringComparison.Ordinal) && Enum.TryParse<GearSlot>(p.Key[..^1], out _)).Sum(p => p.Value);

        Assert.Equal(OfAll("1"), parts["Whole1"]);
        Assert.Equal(OfAll("2"), parts["Whole2"]);
        // Near by, what takes a shape at bent joints is drawn for itself.
        Assert.InRange(parts["Whole"], 1, parts.Where(p => Enum.TryParse<GearSlot>(p.Key, out _)).Sum(p => p.Value) - 1);
    }

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    [InlineData("woman", "hunter")]
    [InlineData("man", "hunter")]
    [InlineData("woman", "light")]
    [InlineData("man", "light")]
    [InlineData("woman", "medium")]
    [InlineData("man", "medium")]
    [InlineData("woman", "heavy")]
    [InlineData("man", "heavy")]
    public void FarOffNothingIsLeftOfTheBodyButWhatTheSuitLeavesOpen(string who, string suit)
    {
        var path = $"client/suits/{who}_{suit}.glb";
        if (IsClosed(who, suit))
        {
            // Then nothing of the body is drawn, near by or far off.
            Assert.DoesNotContain(Triangles(path).Keys, name => name is "Far" or "Hair");
            return;
        }

        var bones = Bones(path).ToArray();
        var (joints, holds) = (Numbers(path, "Far", "JOINTS_0", (b, i) => (int)b[i]), Numbers(path, "Far", "WEIGHTS_0", (b, i) => BitConverter.ToSingle(b, i * 4)));

        Assert.NotEmpty(joints);
        Assert.Equal(joints.Length, holds.Length);
        for (var corner = 0; corner < joints.Length; corner += 4)
        {
            var open = Enumerable.Range(corner, 4).Where(i => SeenOfTheBody.Contains(bones[joints[i]])).Sum(i => holds[i]);
            Assert.True(open > 0.5f * holds.AsSpan(corner, 4).ToArray().Sum(), $"corner {corner / 4} is held by {bones[joints[corner]]}, which the suit covers");
        }
    }

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    [InlineData("woman", "hunter")]
    [InlineData("man", "hunter")]
    [InlineData("woman", "light")]
    [InlineData("man", "light")]
    [InlineData("woman", "medium")]
    [InlineData("man", "medium")]
    [InlineData("woman", "heavy")]
    [InlineData("man", "heavy")]
    public void ItsOwnBonesAreThoseThatTheClientMoves(string who, string suit)
    {
        // Others would hang on nothing: the client takes up these alone.
        var own = Bones($"client/suits/{who}_{suit}.glb").Except(Bones($"client/people/{who}.glb"));

        Assert.All(own, bone => Assert.True(bone is "bag" or "collar" or "gaiter" || bone.StartsWith("skirt_", StringComparison.Ordinal), $"the client does not know the bone '{bone}'"));
    }

    [Theory]
    [InlineData("woman", "hunter", "ChestPlate")]
    [InlineData("woman", "hunter", "ChestPlate1")]
    [InlineData("woman", "hunter", "ChestPlate2")]
    [InlineData("man", "hunter", "ChestPlate")]
    [InlineData("man", "hunter", "ChestPlate1")]
    [InlineData("man", "hunter", "ChestPlate2")]
    [InlineData("woman", "light", "Cloak")]
    [InlineData("woman", "light", "Cloak1")]
    [InlineData("woman", "light", "Cloak2")]
    [InlineData("man", "light", "Cloak")]
    [InlineData("man", "light", "Cloak1")]
    [InlineData("man", "light", "Cloak2")]
    public void WhatIsSlitBehindIsNotSewnTogetherOverItsSlit(string who, string suit, string part)
    {
        // The slit is between the strips 3 and 4: what hangs on the lower halves of both would hold it shut.
        var path = $"client/suits/{who}_{suit}.glb";
        var bones = Bones(path).ToArray();
        var (joints, holds) = (Numbers(path, part, "JOINTS_0", (b, i) => (int)b[i]), Numbers(path, part, "WEIGHTS_0", (b, i) => BitConverter.ToSingle(b, i * 4)));

        float On(int corner, string bone) => Enumerable.Range(corner, 4).Where(i => bones[joints[i]] == bone).Sum(i => holds[i]);

        var corners = Enumerable.Range(0, joints.Length / 4).Select(c => (One: On(c * 4, "skirt_3_1"), Other: On(c * 4, "skirt_4_1"))).ToArray();
        Assert.Contains(corners, c => c.One > 0.9f);
        Assert.Contains(corners, c => c.Other > 0.9f);
        Assert.DoesNotContain(corners, c => Math.Min(c.One, c.Other) > 0.1f);
    }

    [Theory]
    [InlineData("woman", "light")]
    [InlineData("man", "light")]
    [InlineData("woman", "medium")]
    [InlineData("man", "medium")]
    [InlineData("woman", "heavy")]
    [InlineData("man", "heavy")]
    public void UnderACombatSuitsHelmetNoHairIsDrawn(string who, string suit) =>
        Assert.DoesNotContain(Triangles($"client/suits/{who}_{suit}.glb").Keys, name => name.StartsWith("Hair", StringComparison.Ordinal));

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    [InlineData("woman", "hunter")]
    [InlineData("man", "hunter")]
    public void UnderTheHatOfACoatTheHairIsSeenNearByAndFartherOff(string who, string suit)
    {
        var parts = Triangles($"client/suits/{who}_{suit}.glb");

        Assert.InRange(parts.GetValueOrDefault("Hair1"), 1, parts.GetValueOrDefault("Hair") - 1);
    }

    private static bool IsClosed(string who, string suit) => SuitMeasures.Read(File.ReadAllText(RepoFile($"client/suits/{who}_{suit}.json"))).Sealed;

    [Theory]
    [InlineData("woman", "ChestPlate")]
    [InlineData("woman", "ChestPlate1")]
    [InlineData("woman", "ChestPlate2")]
    [InlineData("man", "ChestPlate")]
    [InlineData("man", "ChestPlate1")]
    [InlineData("man", "ChestPlate2")]
    public void TheHuntersCollarHangsOnItsBoneAsTheRuleHasIt(string who, string part)
    {
        var path = $"client/suits/{who}_hunter.glb";
        var bones = Bones(path).ToArray();
        var (joints, holds) = (Numbers(path, part, "JOINTS_0", (b, i) => (int)b[i]), Numbers(path, part, "WEIGHTS_0", (b, i) => BitConverter.ToSingle(b, i * 4)));

        float Most(string bone) => joints.Zip(holds).Where(h => bones[h.First] == bone).Select(h => h.Second).DefaultIfEmpty(0).Max();

        // The rule sends the collar's bone so much farther than the edge is to go: with other weights the edge would go too far, or not far enough.
        Assert.Equal(CollarBend.OnBone, Most("collar"), 0.005f);
        // The gaiter goes as its bone does, all of his and nearly all of hers. Without the bone it would stay behind, and nothing would say so.
        Assert.InRange(Most("gaiter"), 0.7f, 1.001f);
    }

    [Theory]
    [InlineData("woman", "coat", false)]
    [InlineData("man", "coat", false)]
    [InlineData("woman", "hunter", true)]
    [InlineData("man", "hunter", true)]
    [InlineData("woman", "light", false)]
    [InlineData("man", "light", false)]
    [InlineData("woman", "medium", false)]
    [InlineData("man", "medium", false)]
    [InlineData("woman", "heavy", false)]
    [InlineData("man", "heavy", false)]
    public void ASuitSaysWhetherItsCollarHangsOnABone(string who, string suit, bool hangs)
    {
        // The client turns these two with the head where a suit has them; a suit without them turns no collar.
        var bones = Bones($"client/suits/{who}_{suit}.glb").ToArray();

        Assert.Equal(hangs, bones.Contains("collar"));
        Assert.Equal(hangs, bones.Contains("gaiter"));
    }

    /// <summary>The numbers of one kind that a mesh has, four for each corner, laid close as the tools do.</summary>
    private static T[] Numbers<T>(string path, string name, string kind, Func<byte[], int, T> read)
    {
        var root = Root(path);
        var mesh = root.GetProperty("nodes").EnumerateArray().Single(n => n.GetProperty("name").GetString() == name).GetProperty("mesh").GetInt32();
        var told = root.GetProperty("accessors")[root.GetProperty("meshes")[mesh].GetProperty("primitives")[0].GetProperty("attributes").GetProperty(kind).GetInt32()];
        var view = root.GetProperty("bufferViews")[told.GetProperty("bufferView").GetInt32()];
        var file = File.ReadAllBytes(RepoFile(path));
        var from = 28 + BitConverter.ToInt32(file, 12) + view.GetProperty("byteOffset").GetInt32();
        var bytes = file[from..(from + view.GetProperty("byteLength").GetInt32())];
        return [.. Enumerable.Range(0, told.GetProperty("count").GetInt32() * 4).Select(i => read(bytes, i))];
    }

    private static IEnumerable<string> Bones(string path)
    {
        var root = Root(path);
        var nodes = root.GetProperty("nodes").EnumerateArray().ToArray();
        return root.GetProperty("skins").EnumerateArray().SelectMany(s => s.GetProperty("joints").EnumerateArray()).Select(j => nodes[j.GetInt32()].GetProperty("name").GetString()!);
    }

    private static JsonElement Root(string path)
    {
        var bytes = File.ReadAllBytes(RepoFile(path));
        using var read = JsonDocument.Parse(bytes.AsMemory(20, BitConverter.ToInt32(bytes, 12)));
        return read.RootElement.Clone();
    }

    /// <summary>How many triangles each named mesh of a .glb has.</summary>
    private static Dictionary<string, int> Triangles(string path)
    {
        var root = Root(path);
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
