using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

/// <summary>
/// The Quaternius placeholder body under client/placeholder/quaternius-body/, written by tools/quaternius/extract.gd:
/// its movements name only Godot's humanoid profile bones, it has exactly the four clips, and it stays small.
/// </summary>
public partial class PlaceholderBodyTests
{
    /// <summary>
    /// Godot 4.7.1's SkeletonProfileHumanoid, in its own order (printed from SkeletonProfileHumanoid.new() with the
    /// installed Godot 4.7.1 mono, 19 December 2026).
    /// </summary>
    private static readonly string[] ProfileBones =
    [
        "Root", "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head", "LeftEye", "RightEye", "Jaw",
        "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
        "LeftThumbMetacarpal", "LeftThumbProximal", "LeftThumbDistal",
        "LeftIndexProximal", "LeftIndexIntermediate", "LeftIndexDistal",
        "LeftMiddleProximal", "LeftMiddleIntermediate", "LeftMiddleDistal",
        "LeftRingProximal", "LeftRingIntermediate", "LeftRingDistal",
        "LeftLittleProximal", "LeftLittleIntermediate", "LeftLittleDistal",
        "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
        "RightThumbMetacarpal", "RightThumbProximal", "RightThumbDistal",
        "RightIndexProximal", "RightIndexIntermediate", "RightIndexDistal",
        "RightMiddleProximal", "RightMiddleIntermediate", "RightMiddleDistal",
        "RightRingProximal", "RightRingIntermediate", "RightRingDistal",
        "RightLittleProximal", "RightLittleIntermediate", "RightLittleDistal",
        "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
        "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes",
    ];

    /// <summary>The Unreal-mannequin joint names of both Quaternius packs (65 joints), less "Head", which the profile shares.</summary>
    private static readonly string[] SourceBones =
    [
        "root", "pelvis", "spine_01", "spine_02", "spine_03", "neck_01",
        "clavicle_l", "upperarm_l", "lowerarm_l", "hand_l",
        "index_01_l", "index_02_l", "index_03_l", "index_04_leaf_l",
        "middle_01_l", "middle_02_l", "middle_03_l", "middle_04_leaf_l",
        "pinky_01_l", "pinky_02_l", "pinky_03_l", "pinky_04_leaf_l",
        "ring_01_l", "ring_02_l", "ring_03_l", "ring_04_leaf_l",
        "thumb_01_l", "thumb_02_l", "thumb_03_l", "thumb_04_leaf_l",
        "clavicle_r", "upperarm_r", "lowerarm_r", "hand_r",
        "index_01_r", "index_02_r", "index_03_r", "index_04_leaf_r",
        "middle_01_r", "middle_02_r", "middle_03_r", "middle_04_leaf_r",
        "pinky_01_r", "pinky_02_r", "pinky_03_r", "pinky_04_leaf_r",
        "ring_01_r", "ring_02_r", "ring_03_r", "ring_04_leaf_r",
        "thumb_01_r", "thumb_02_r", "thumb_03_r", "thumb_04_leaf_r",
        "thigh_l", "calf_l", "foot_l", "ball_l", "ball_leaf_l",
        "thigh_r", "calf_r", "foot_r", "ball_r", "ball_leaf_r",
    ];

    private const long MaxFileBytes = 2L * 1024 * 1024;

    private static string BodyFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "client", "placeholder", "quaternius-body");
    }

    private static string BodyFile(string name) => File.ReadAllText(Path.Combine(BodyFolder(), name));

    [GeneratedRegex("""^tracks/\d+/path = NodePath\("([^"]*)"\)""", RegexOptions.Multiline)]
    private static partial Regex TrackPath();

    [GeneratedRegex("""^&?"([^"]+)": SubResource\(""", RegexOptions.Multiline)]
    private static partial Regex LibraryEntry();

    [GeneratedRegex("""\.(png|jpe?g|webp|ktx2?|dds|tga|exr|hdr)$""", RegexOptions.IgnoreCase)]
    private static partial Regex ImageFile();

    [Fact]
    public void LocomotionNamesOnlyProfileBones()
    {
        var text = BodyFile("locomotion.tres");
        var paths = TrackPath().Matches(text).Select(m => m.Groups[1].Value).ToList();

        Assert.NotEmpty(paths);
        foreach (var path in paths)
        {
            var colon = path.LastIndexOf(':');
            Assert.True(colon > 0, $"track path without a bone: {path}");
            Assert.Contains(path[(colon + 1)..], ProfileBones);
            Assert.DoesNotContain(path[..colon], SourceBones);
        }

        foreach (var source in SourceBones)
        {
            Assert.DoesNotMatch($@"[:""/]{Regex.Escape(source)}[""/]", text);
        }
    }

    [Fact]
    public void LocomotionHasExactlyTheFourClips()
    {
        var clips = LibraryEntry().Matches(BodyFile("locomotion.tres")).Select(m => m.Groups[1].Value).Order(StringComparer.Ordinal);

        Assert.Equal(["Idle_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Walk_Loop"], clips);
    }

    [Fact]
    public void PlaceholderFilesAreSmall()
    {
        var files = Directory.GetFiles(BodyFolder());

        Assert.Contains(files, f => f.EndsWith("body.gltf", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("body.bin", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("body.gltf.import", StringComparison.Ordinal));
        foreach (var file in files)
        {
            Assert.True(new FileInfo(file).Length < MaxFileBytes, $"{file} is 2 MB or more");
        }
    }

    [Fact]
    public void PlaceholderBodyHasNoTextures()
    {
        Assert.DoesNotContain(Directory.GetFiles(BodyFolder()), f => ImageFile().IsMatch(f));

        var gltf = BodyFile("body.gltf");
        Assert.DoesNotContain("\"images\"", gltf, StringComparison.Ordinal);
        Assert.DoesNotContain("\"textures\"", gltf, StringComparison.Ordinal);
        Assert.DoesNotContain("Texture\"", gltf, StringComparison.Ordinal);
    }

    [Fact]
    public void PlaceholderBodyIsBoundToTheHumanoidProfile()
    {
        var import = BodyFile("body.gltf.import");

        Assert.Contains("retarget/bone_map", import, StringComparison.Ordinal);
        Assert.Contains("SkeletonProfileHumanoid", import, StringComparison.Ordinal);
    }

    [Fact]
    public void PlaceholderReadmeSaysItIsReplaced()
    {
        var readme = BodyFile("README.md");

        Assert.Contains("MPFB2", readme, StringComparison.Ordinal);
        Assert.Contains("CC0", readme, StringComparison.Ordinal);
        Assert.Contains("cc73fc4e495b8295", readme, StringComparison.Ordinal);
        Assert.Contains("fdbf1804c90dfc1e", readme, StringComparison.Ordinal);
    }
}
