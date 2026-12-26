using Godot;

namespace Gametest.Client;

/// <summary>
/// An undersuit on the plain body, for as long as it is seen where the highland is or is to come: while that is made, and before somebody new has a person of his own. Skin on the head and the hands, and the rest in the undersuit's two undyed
/// shades. What is what is told by the bone that a point of the form follows. The old look and the benches show the plain body as it is.
/// </summary>
internal static class PlainDress
{
    // How far the wool stands out from the body, and how often its form is evened out, which takes away what only bare skin shows.
    private const float LooseMetres = 0.013f;
    private const int Evened = 24;

    private static readonly Color Skin = new(0.255f, 0.148f, 0.104f);
    private static readonly Color Shirt = new(0.150f, 0.134f, 0.108f);
    private static readonly Color Trousers = new(0.060f, 0.058f, 0.054f);
    private static readonly Color Brows = new(0.020f, 0.016f, 0.013f);
    private static readonly Color Eyes = new(0.30f, 0.28f, 0.26f);

    // Made once for each form and shared by all who wear it.
    private static readonly Dictionary<Mesh, ArrayMesh> dressed = [];
    private static StandardMaterial3D? cloth;

    /// <summary>Dresses the forms of a body.</summary>
    /// <returns>What gives each form back what it had on.</returns>
    public static Action PutOn(Node body)
    {
        Action takeOff = () => { };
        cloth ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.95f, MetallicSpecular = 0.2f };
        foreach (var part in body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().Where(p => p.Skin is not null))
        {
            if (!dressed.TryGetValue(part.Mesh, out var mesh))
            {
                dressed[part.Mesh] = mesh = Dress(part.Mesh, part.Skin);
            }

            var (bare, plain) = (part.Mesh, part.MaterialOverride);
            takeOff += () => (part.Mesh, part.MaterialOverride) = (bare, plain);
            (part.Mesh, part.MaterialOverride) = (mesh, cloth);
        }

        return takeOff;
    }

    private static ArrayMesh Dress(Mesh form, Skin skin)
    {
        var made = new ArrayMesh();
        for (var surface = 0; surface < form.GetSurfaceCount(); surface++)
        {
            var name = form.SurfaceGetMaterial(surface)?.ResourceName ?? "";
            Color? one = name.Contains("Hair", StringComparison.Ordinal) ? Brows : name.Contains("Eyes", StringComparison.Ordinal) ? Eyes : null;
            var arrays = form.SurfaceGetArrays(surface);
            var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var (bones, weights) = (arrays[(int)Mesh.ArrayType.Bones].AsInt32Array(), arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array());
            var each = bones.Length / points.Length;
            // Once for each bone, not for each point: a name asked for is a new one every time.
            var wornOn = Enumerable.Range(0, skin.GetBindCount()).Select(b => Of(skin.GetBindName(b).ToString())).ToArray();
            var colours = new Color[points.Length];
            var cloths = new float[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                var (sum, all, covered) = (new Color(0, 0, 0), 0f, 0f);
                for (var k = i * each; k < (i + 1) * each && one is null; k++)
                {
                    var of = wornOn[bones[k]];
                    sum += weights[k] * of;
                    all += weights[k];
                    covered += of == Skin ? 0 : weights[k];
                }

                cloths[i] = all > 0 ? Mathf.SmoothStep(0.3f, 0.8f, covered / all) : 0;

                colours[i] = one ?? (all > 0 ? sum / all : Shirt) with { A = 1 };
            }

            using var worn = new Godot.Collections.Array();
            worn.Resize((int)Mesh.ArrayType.Max);
            foreach (var kind in new[] { Mesh.ArrayType.Vertex, Mesh.ArrayType.Normal, Mesh.ArrayType.Bones, Mesh.ArrayType.Weights, Mesh.ArrayType.Index })
            {
                worn[(int)kind] = arrays[(int)kind];
            }

            if (one is null)
            {
                (worn[(int)Mesh.ArrayType.Vertex], worn[(int)Mesh.ArrayType.Normal]) = Loose(points, arrays[(int)Mesh.ArrayType.Normal].AsVector3Array(), arrays[(int)Mesh.ArrayType.Index].AsInt32Array(), cloths);
            }

            worn[(int)Mesh.ArrayType.Color] = colours;
            made.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, worn, flags: each > 4 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0);
        }

        return made;
    }

    /// <summary>The form as cloth lies over it: evened out, and a little way off.</summary>
    private static (Vector3[] Points, Vector3[] Normals) Loose(Vector3[] points, Vector3[] normals, int[] index, float[] cloths)
    {
        // Points of the same place are one, or the seams of the pictures would open.
        var places = new Dictionary<Vector3I, int>();
        var place = points.Select(p =>
        {
            var key = (Vector3I)(p * 20000).Round();
            return places.TryGetValue(key, out var known) ? known : places[key] = places.Count;
        }).ToArray();
        var (at, covers) = (new Vector3[places.Count], new float[places.Count]);
        for (var i = 0; i < points.Length; i++)
        {
            (at[place[i]], covers[place[i]]) = (points[i], cloths[i]);
        }

        for (var round = 0; round < Evened; round++)
        {
            var (sum, count) = (new Vector3[at.Length], new int[at.Length]);
            for (var i = 0; i < index.Length; i++)
            {
                var (a, b) = (place[index[i]], place[index[i % 3 == 2 ? i - 2 : i + 1]]);
                sum[a] += at[b];
                sum[b] += at[a];
                count[a]++;
                count[b]++;
            }

            for (var i = 0; i < at.Length; i++)
            {
                at[i] = count[i] > 0 ? at[i].Lerp(sum[i] / count[i], 0.5f * covers[i]) : at[i];
            }
        }

        var faces = new Vector3[at.Length];
        for (var i = 0; i < index.Length; i += 3)
        {
            var (a, b, c) = (place[index[i]], place[index[i + 1]], place[index[i + 2]]);
            // Godot's triangles go round with the clock.
            var out_ = (at[c] - at[a]).Cross(at[b] - at[a]);
            faces[a] += out_;
            faces[b] += out_;
            faces[c] += out_;
        }

        var turned = normals.Select((n, i) => n.Lerp(faces[place[i]].Normalized(), cloths[i]).Normalized()).ToArray();
        return ([.. place.Select(p => at[p] + (LooseMetres * covers[p] * faces[p].Normalized()))], turned);
    }

    private static Color Of(string bone) =>
        bone is "Head" or "Neck" || (bone.Contains("Hand", StringComparison.Ordinal) || bone.Contains("Thumb", StringComparison.Ordinal) || bone.Contains("Index", StringComparison.Ordinal)
            || bone.Contains("Middle", StringComparison.Ordinal) || bone.Contains("Ring", StringComparison.Ordinal) || bone.Contains("Little", StringComparison.Ordinal)) ? Skin
        : bone is "Hips" || bone.Contains("Leg", StringComparison.Ordinal) || bone.Contains("Foot", StringComparison.Ordinal) || bone.Contains("Toes", StringComparison.Ordinal) ? Trousers
        : Shirt;
}
