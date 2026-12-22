using Godot;

namespace Gametest.Client;

/// <summary>
/// A plain padded work suit on the placeholder's body, for the bench alone: the game's figure stays as it is. The cloth is
/// the body's own surface, moved out along its normals and drawn smooth as cloth is over what it covers, never nearer the
/// skin than cloth lies. It has no triangle more than the body, keeps its bones and weights, and so follows every
/// movement. Boots, gloves, belt, cap and seams are drawn where they are on the body at rest, by
/// <c>materials/work_suit.gdshader</c>, which the places below must agree with.
/// </summary>
/// <remarks>To dress a figure: <c>WorkSuit.Dress(body)</c>, once the body is in the tree.</remarks>
internal static class WorkSuit
{
    private const string ShaderPath = "res://materials/work_suit.gdshader";
    private const string BodyMesh = "SuperHero_Male";

    // The places on the body at rest: it stands with its arms straight out, its feet at 0, in metres. The arms run along x.
    private const float GloveFrom = 0.69f;
    private const float ArmFrom = 0.24f;
    private const float ArmsOver = 1.25f;
    private const float CollarTop = 1.57f;
    private const float HeadHalf = 0.13f;
    private const float BootTop = 0.3f;
    private const float FootTop = 0.1f;
    private const float SoleBottom = -0.012f;

    // How many times the cloth is drawn smooth, and how far each time.
    private const int Smoothings = 110;
    private const float Pull = 0.5f;

    // What faces less than this out from the limb, as a cosine, is in a fold of the body.
    private const float Fold = 0.7f;

    // How much of its cut a garment keeps when it is drawn smooth.
    private const float Kept = 0.8f;

    private static readonly Color Skin = new("#a87a58");
    private static readonly Color Dark = new("#2b221c");

    private static (Godot.Mesh Skin, ArrayMesh Sewn)? cloth;
    private static ShaderMaterial? suit;
    private static StandardMaterial3D? eyes;

    /// <summary>Puts the suit on the body, in place of its skin. The suit is made once and shared by all who have the same body.</summary>
    /// <exception cref="InvalidOperationException">
    /// The body is not in the tree yet, or is not the one that the suit is cut for; it is then left as it was.
    /// </exception>
    public static void Dress(PlaceholderBody body)
    {
        ArgumentNullException.ThrowIfNull(body);
        var parts = body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToList();
        if (parts.FirstOrDefault(part => part.Name == BodyMesh) is not { Mesh: { } skin } whole)
        {
            throw new InvalidOperationException(
                parts.Count == 0 ? "a figure cannot be dressed before it is in the tree" : $"the work suit is cut for a body whose mesh is called {BodyMesh}, and this has none");
        }

        if (skin == cloth?.Sewn)
        {
            return;
        }

        if (skin != cloth?.Skin)
        {
            cloth = (skin, Sew(skin));
        }

        suit ??= new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
        suit.SetShaderParameter("skin", Skin);
        eyes ??= new StandardMaterial3D { AlbedoColor = Dark, Roughness = 0.5f };
        whole.Mesh = cloth.Value.Sewn;
        whole.MaterialOverride = suit;
        foreach (var part in parts.Where(part => part != whole))
        {
            part.MaterialOverride = eyes;
        }
    }

    /// <summary>
    /// How far out the clothes are at a place on the body at rest, how freely they hang, from 0 to 1, and how near the skin
    /// they may come.
    /// </summary>
    private static (float Thick, float Loose, float Least) At(Vector3 p)
    {
        var aside = Math.Abs(p.X);
        if (p.Y > ArmsOver && aside > ArmFrom)
        {
            // Down the sleeve, tight at the cuff, and then the glove, which is as thick as the hold reckons with.
            var cuff = Mathf.SmoothStep(GloveFrom, GloveFrom - 0.05f, aside);
            return aside > GloveFrom ? (HandShape.GloveMetres, 0, 0) : ((float)Mathf.Lerp(0.006, 0.02, cuff), 1, (float)Mathf.Lerp(0.004, 0.012, cuff));
        }

        if (p.Y > CollarTop && aside < HeadHalf)
        {
            // The face as it is, and a cap over the rest.
            return p.Y > CapEdge(p.Z) ? (0.009f, 0.8f, 0.005f) : (0, 0, 0);
        }

        if (p.Y < BootTop)
        {
            // The front of the boot is given by its last, which has no toes.
            return p.Y < FootTop ? (0.02f, p.Z > 0 ? 0.12f : 0.7f, p.Z > 0 ? -0.05f : 0.015f) : (0.03f, 1, 0.024f);
        }

        // Loosest round the waist and down the legs, where a body is narrow; the collar closes round the neck.
        var waist = Mathf.SmoothStep(0.24f, 0.03f, Math.Abs(p.Y - 1.05f));
        var legs = Mathf.SmoothStep(0.98f, 0.8f, p.Y);
        var neck = Mathf.SmoothStep(CollarTop - 0.09f, CollarTop - 0.03f, p.Y) * Mathf.SmoothStep(HeadHalf + 0.03f, HeadHalf - 0.03f, aside);
        var hang = 0.012f + (0.022f * (float)waist) + (0.014f * (float)legs);
        return (Mathf.Lerp(1.5f * hang, 0.012f, (float)neck), 1, Mathf.Lerp(hang, 0.004f, (float)neck));
    }

    /// <summary>
    /// Cuts the jacket's lower half and the trousers' legs: at every height a rounded section round the whole trunk or leg, as
    /// wide as the body is there or a little over or under. So they fall straight, and what the body does within is not seen.
    /// </summary>
    private static void Cut(List<Vector3> skin, Vector3[] facing, Vector3[] points)
    {
        const float around = 0.02f;
        const float nearness = 0.09f;
        const float between = 0.004f;
        const float roundness = 2.5f;
        // For each garment its points, and how far it is cut and not only laid on, by height.
        var garments = new (Func<Vector3, bool> Has, Func<float, float> Much)[]
        {
            (p => p.Y is > 0.76f and < 1.4f && !(p.Y > ArmsOver - 0.05f && Math.Abs(p.X) > ArmFrom - 0.05f),
                y => (float)(Mathf.SmoothStep(0.86f, 0.94f, y) * Mathf.SmoothStep(1.38f, 1.2f, y))),
            (p => p.Y is > BootTop - 0.02f and < 0.9f && p.X > 0, y => (float)(Mathf.SmoothStep(BootTop, BootTop + 0.06f, y) * Mathf.SmoothStep(0.88f, 0.8f, y))),
            (p => p.Y is > BootTop - 0.02f and < 0.9f && p.X < 0, y => (float)(Mathf.SmoothStep(BootTop, BootTop + 0.06f, y) * Mathf.SmoothStep(0.88f, 0.8f, y))),
        };
        foreach (var (has, much) in garments)
        {
            var part = Enumerable.Range(0, skin.Count).Where(i => has(skin[i])).OrderBy(i => skin[i].Y).ToList();
            var isLeg = !has(new Vector3(0, 1, 0));
            foreach (var i in part)
            {
                var y = skin[i].Y;
                var here = part.Where(k => Math.Abs(skin[k].Y - y) < nearness).Select(k => skin[k]).ToList();
                var (x0, x1) = (here.Min(p => p.X) - around, here.Max(p => p.X) + around);
                var (z0, z1) = (here.Min(p => p.Z) - around, here.Max(p => p.Z) + around);
                if (isLeg)
                {
                    // The legs do not go into each other.
                    (x0, x1) = skin[i].X > 0 ? (Math.Max(x0, between), x1) : (x0, Math.Min(x1, -between));
                }

                var middle = new Vector2((x0 + x1) / 2, (z0 + z1) / 2);
                var half = new Vector2((x1 - x0) / 2, (z1 - z0) / 2);
                var (u, v) = ((points[i].X - middle.X) / half.X, (points[i].Z - middle.Y) / half.Y);
                var size = MathF.Pow(MathF.Pow(Math.Abs(u), roundness) + MathF.Pow(Math.Abs(v), roundness), 1 / roundness);
                if (size > 1e-3f)
                {
                    // But not what faces down, in the crotch, which is not on the way round.
                    points[i] = points[i].Lerp(new Vector3(middle.X + (u / size * half.X), points[i].Y, middle.Y + (v / size * half.Y)), much(y) * (float)Mathf.SmoothStep(-0.75f, -0.3f, facing[i].Y));
                }
            }
        }
    }

    /// <summary>
    /// Gives the front of each boot the form of a last: at every length of the foot a rounded box round it, and a rounded tip.
    /// What lies between the toes comes to lie in the box's side with the rest.
    /// </summary>
    private static void MakeLasts(List<Vector3> skin, Vector3[] points)
    {
        const float from = -0.02f;
        const float full = 0.03f;
        const float around = 0.015f;
        foreach (var side in new[] { -1, 1 })
        {
            var foot = Enumerable.Range(0, skin.Count).Where(i => skin[i].Y < FootTop && skin[i].Z > from - 0.02f && skin[i].X * side > 0).ToList();
            if (foot.Count == 0)
            {
                continue;
            }

            var tip = foot.Max(i => skin[i].Z);
            foreach (var i in foot)
            {
                var z = skin[i].Z;
                // The foot's outline here, as wide as it is behind the toes' tips.
                var here = foot.Where(k => Math.Abs(skin[k].Z - Math.Min(z, tip - 0.055f)) < 0.02f).Select(k => skin[k]).ToList();
                var (inner, outer) = (here.Min(p => p.X) - around, here.Max(p => p.X) + around);
                var top = Math.Max(here.Max(p => p.Y) + around, 0.052f);
                var round = MathF.Sqrt(Math.Max(1 - MathF.Pow(Math.Max((z - (tip - 0.06f)) / 0.072f, 0), 2.5f), 0.02f));
                var middle = new Vector2((inner + outer) / 2, (top + SoleBottom) / 2);
                var half = new Vector2((outer - inner) / 2 * round, (top - SoleBottom) / 2 * Mathf.Lerp(1, round, 0.5f));
                var (u, v) = ((points[i].X - middle.X) / half.X, (points[i].Y - middle.Y) / half.Y);
                var size = MathF.Pow(MathF.Pow(Math.Abs(u), 3.5f) + MathF.Pow(Math.Abs(v), 3.5f), 1 / 3.5f);
                if (size > 1e-3f)
                {
                    var on = new Vector3(middle.X + (u / size * half.X), middle.Y + (v / size * half.Y), points[i].Z);
                    points[i] = points[i].Lerp(on, (float)Mathf.SmoothStep(from, full, z));
                }
            }
        }
    }

    /// <summary>The way out from the middle of the arm, the trunk or the leg that a place on the body at rest is on.</summary>
    private static Vector3 Outward(Vector3 p)
    {
        const float armUp = 1.455f;
        const float armBack = -0.065f;
        const float trunkBack = -0.02f;
        const float legAside = 0.115f;
        const float legBack = -0.04f;
        const float crotch = 0.86f;
        var way = p.Y > ArmsOver && Math.Abs(p.X) > ArmFrom ? new Vector3(0, p.Y - armUp, p.Z - armBack)
            : p.Y > crotch ? new Vector3(p.X, 0, p.Z - trunkBack)
            : new Vector3(p.X - (Math.Sign(p.X) * legAside), 0, p.Z - legBack);
        return way.Normalized();
    }

    /// <summary>The cap's edge: over the brows in front and down to the neck behind.</summary>
    private static float CapEdge(float z) => 1.742f + (0.55f * (z - 0.08f));

    private static ArrayMesh Sew(Godot.Mesh body)
    {
        var sewn = new ArrayMesh();
        for (var surface = 0; surface < body.GetSurfaceCount(); surface++)
        {
            var arrays = body.SurfaceGetArrays(surface);
            var skin = arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            var normals = arrays[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
            var indices = arrays[(int)Godot.Mesh.ArrayType.Index].AsInt32Array();
            var (cloths, turned) = Smooth(skin, normals, indices);

            using var made = new Godot.Collections.Array();
            made.Resize((int)Godot.Mesh.ArrayType.Max);
            made[(int)Godot.Mesh.ArrayType.Vertex] = cloths;
            made[(int)Godot.Mesh.ArrayType.Normal] = turned;
            made[(int)Godot.Mesh.ArrayType.Index] = indices;
            made[(int)Godot.Mesh.ArrayType.Bones] = arrays[(int)Godot.Mesh.ArrayType.Bones];
            made[(int)Godot.Mesh.ArrayType.Weights] = arrays[(int)Godot.Mesh.ArrayType.Weights];
            // Where each point is at rest, for the shader.
            made[(int)Godot.Mesh.ArrayType.Custom0] = cloths.SelectMany(p => new[] { p.X, p.Y, p.Z }).ToArray();
            var flags = (long)Godot.Mesh.ArrayCustomFormat.RgbFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift;
            if (arrays[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array().Length == skin.Length * 8)
            {
                flags |= (long)Godot.Mesh.ArrayFormat.FlagUse8BoneWeights;
            }

            sewn.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, made, flags: (Godot.Mesh.ArrayFormat)flags);
        }

        return sewn;
    }

    /// <summary>The cloth's points, and which way it faces there.</summary>
    private static (Vector3[] Points, Vector3[] Normals) Smooth(Vector3[] skin, Vector3[] normals, int[] indices)
    {
        // Points that lie in the same place are one: the body is cut along its texture's seams.
        var places = new Dictionary<Vector3, int>();
        var of = new int[skin.Length];
        var at = new List<Vector3>();
        var outward = new List<Vector3>();
        for (var i = 0; i < skin.Length; i++)
        {
            if (!places.TryGetValue(skin[i], out of[i]))
            {
                places.Add(skin[i], of[i] = at.Count);
                at.Add(skin[i]);
                outward.Add(Vector3.Zero);
            }

            outward[of[i]] += normals[i];
        }

        var count = at.Count;
        var beside = Enumerable.Range(0, count).Select(_ => new HashSet<int>()).ToArray();
        for (var i = 0; i < indices.Length; i++)
        {
            var (one, other) = (of[indices[i]], of[indices[(i % 3 == 2) ? i - 2 : i + 1]]);
            beside[one].Add(other);
            beside[other].Add(one);
        }

        var facing = outward.Select(n => n.Normalized()).ToArray();
        var worn = at.Select((p, i) =>
        {
            var there = At(p);
            // What lies in a fold of the body, and does not face out from it, the cloth goes straight over.
            return p.Y > FootTop && there.Loose >= 1 && facing[i].Dot(Outward(p)) < Fold ? there with { Least = -0.05f } : there;
        }).ToArray();
        var points = at.Select((p, i) => p + (worn[i].Thick * facing[i])).ToArray();
        Cut(at, facing, points);
        MakeLasts(at, points);
        for (var i = 0; i < count; i++)
        {
            // What has been cut wide is not drawn in to the body again.
            worn[i].Least = worn[i].Least < 0 ? worn[i].Least : Math.Max(worn[i].Least, Kept * (points[i] - at[i]).Dot(facing[i]));
        }

        for (var time = 0; time < Smoothings; time++)
        {
            var next = (Vector3[])points.Clone();
            for (var i = 0; i < count; i++)
            {
                if (worn[i].Loose <= 0 || beside[i].Count == 0)
                {
                    continue;
                }

                var middle = Vector3.Zero;
                foreach (var other in beside[i])
                {
                    middle += points[other];
                }

                var moved = points[i].Lerp(middle / beside[i].Count, Pull * worn[i].Loose);
                var over = (moved - at[i]).Dot(facing[i]);
                next[i] = moved + (Math.Max(worn[i].Least - over, 0) * facing[i]);
            }

            points = next;
        }

        for (var i = 0; i < count; i++)
        {
            // A sole is flat, and lies on the ground.
            points[i].Y = Math.Max(points[i].Y, SoleBottom);
        }

        var sums = new Vector3[count];
        for (var i = 0; i < indices.Length; i += 3)
        {
            var (a, b, c) = (of[indices[i]], of[indices[i + 1]], of[indices[i + 2]]);
            // Godot's triangles go round with the clock, seen from outside. Its length weighs it by the triangle's size.
            var face = (points[c] - points[a]).Cross(points[b] - points[a]);
            sums[a] += face;
            sums[b] += face;
            sums[c] += face;
        }

        return ([.. of.Select(i => points[i])], [.. of.Select(i => worn[i].Thick > 0 ? sums[i].Normalized() : facing[i])]);
    }
}
