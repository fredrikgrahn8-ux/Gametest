using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The undersuit of one who has trousers and boots on and no coat. Trousers are cut to hang under a coat and lie close to the leg: the undersuit's own legs would come through them as soon as somebody stands in another way than he was
/// measured in. So it ends just inside their upper edge.
/// </summary>
internal static class UndersuitCut
{
    private const BodyZone Below = BodyZone.Hips | BodyZone.Thighs | BodyZone.Knees | BodyZone.Shins | BodyZone.Feet;

    // How far in under the trousers it goes on, in metres.
    private const float GoesOn = 0.03f;

    // It is tucked in: from the edge down it lies so much closer to the body, and that begins so far over the edge.
    private const float Tucked = 0.015f;
    private const float Begins = 0.02f;

    private static readonly string[] legs = ["Hips", "Spine", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes", "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes"];

    // One for each form that has been cut, and at which height: the seller's two.
    private static readonly Dictionary<(Mesh, float), Mesh> made = [];

    /// <summary>Whether what is worn covers all of the body below the waist.</summary>
    public static bool IsFor(IReadOnlySet<GearSlot> worn) => (Below & ~GearZones.HiddenUnder(worn)) == BodyZone.None;

    /// <summary>An undersuit's form without what is under the trousers.</summary>
    /// <param name="whole">The form, which stays as it is.</param>
    /// <param name="skin">The bones that it hangs on.</param>
    /// <param name="skeleton">Whose bones they are.</param>
    /// <param name="edge">How high up the trousers reach in the pose that forms are kept in, in metres.</param>
    public static Mesh Of(Mesh whole, Skin skin, Skeleton3D skeleton, float edge)
    {
        if (made.TryGetValue((whole, edge), out var known))
        {
            return known;
        }

        var isLeg = Enumerable.Range(0, skin.GetBindCount()).Select(i => legs.Contains(skin.GetBindName(i) is { IsEmpty: false } name ? name.ToString() : skeleton.GetBoneName(skin.GetBindBone(i)))).ToArray();
        var cut = new ArrayMesh();
        for (var i = 0; i < whole.GetSurfaceCount(); i++)
        {
            var form = whole.SurfaceGetArrays(i);
            form[(int)Mesh.ArrayType.Index] = Left(form, isLeg, edge - GoesOn);
            form[(int)Mesh.ArrayType.Vertex] = Closer(form, isLeg, edge);
            cut.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, form);
            cut.SurfaceSetMaterial(i, whole.SurfaceGetMaterial(i));
        }

        return made[(whole, edge)] = cut;
    }

    /// <summary>The triangles that are not wholly below the edge, or are of an arm that hangs beside it.</summary>
    private static int[] Left(Godot.Collections.Array form, bool[] isLeg, float edge)
    {
        var (at, held) = (form[(int)Mesh.ArrayType.Vertex].AsVector3Array(), HeldBy(form, isLeg));
        var goes = at.Select((p, v) => p.Y < edge && held[v] > 0.5f).ToArray();
        return [.. form[(int)Mesh.ArrayType.Index].AsInt32Array().Chunk(3).Where(corners => !corners.All(v => goes[v])).SelectMany(corners => corners)];
    }

    private static Vector3[] Closer(Godot.Collections.Array form, bool[] isLeg, float edge)
    {
        var (at, away, held) = (form[(int)Mesh.ArrayType.Vertex].AsVector3Array(), form[(int)Mesh.ArrayType.Normal].AsVector3Array(), HeldBy(form, isLeg));
        return [.. at.Select((p, v) => p - (away[v] * Tucked * held[v] * Mathf.SmoothStep(edge + Begins, edge, p.Y)))];
    }

    /// <summary>How much of each corner the legs, the hips and the waist hold, from 0 to 1.</summary>
    private static float[] HeldBy(Godot.Collections.Array form, bool[] isLeg)
    {
        var (bones, holds) = (form[(int)Mesh.ArrayType.Bones].AsInt32Array(), form[(int)Mesh.ArrayType.Weights].AsFloat32Array());
        var each = bones.Length / form[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
        return [.. Enumerable.Range(0, bones.Length / each).Select(v => Enumerable.Range(v * each, each).Where(b => isLeg[bones[b]]).Sum(b => holds[b]))];
    }
}
