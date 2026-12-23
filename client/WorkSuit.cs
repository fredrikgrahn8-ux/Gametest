using Godot;

namespace Gametest.Client;

/// <summary>
/// A plain padded work suit on the placeholder's body, for the bench alone: the game's figure stays as it is. The cloth is
/// the body's own surface, moved out along its normals and drawn smooth as cloth is over what it covers, and nearer the
/// skin than cloth lies only where a body's own form would look wrong in it. It has no triangle more than the body, keeps its
/// bones, and follows every movement: over the shoulder more softly than skin does. Boots, gloves, belt, cap and seams are drawn where they are on the body at rest, by
/// <c>materials/work_suit.gdshader</c>, which the places below must agree with.
/// </summary>
/// <remarks>To dress a figure: <c>WorkSuit.Dress(body)</c>, once the body is in the tree.</remarks>
internal static class WorkSuit
{
    private const string ShaderPath = "res://materials/work_suit.gdshader";
    private const string BodyMesh = "SuperHero_Male";

    /// <summary>How thick the gloves are; the hold reckons with it, from today's figure's file.</summary>
    private const float GloveMetres = 0.0025f;

    // The places on the body at rest: it stands with its arms straight out, its feet at 0, in metres. The arms run along x.
    private const float GloveFrom = 0.69f;
    // Where the arm begins; the sleeve's seam is drawn a little nearer the neck, at the shader's SLEEVE_FROM.
    private const float ArmFrom = 0.24f;
    private const float ArmsOver = 1.25f;
    private const float CollarTop = 1.57f;
    private const float HeadHalf = 0.13f;
    private const float EarsFrom = 0.077f;
    private const float BootTop = 0.3f;
    private const float FootTop = 0.1f;
    private const float SoleBottom = -0.012f;

    // How many times the cloth is drawn smooth, and how far each time.
    private const int Smoothings = 110;
    private const float Pull = 0.5f;

    // Round the shoulder, from this height up, how many times the bones' hold on the cloth is drawn smooth.
    private const float ShoulderFrom = 1.25f;
    private const int ShoulderSoftenings = 14;

    // What faces less than this out from the limb, as a cosine, is in a fold of the body.
    private const float Fold = 0.7f;

    // How much of its cut a garment keeps when it is drawn smooth.
    private const float Kept = 0.8f;

    private static readonly Color Skin = new("#a87a58");
    private static readonly Color Dark = new("#2b221c");

    private static (Godot.Mesh Skin, ArrayMesh Sewn)? cloth;
    private static ShaderMaterial? suit;
    private static StandardMaterial3D? eyes;

    /// <summary>
    /// Puts the suit on the body, in place of its skin. The suit is made once and shared by all who have the same body. It is cut for today's figure; the two people have
    /// an undersuit of their own, and are left in it.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The body is not in the tree yet, or is not the one that the suit is cut for; it is then left as it was.
    /// </exception>
    public static void Dress(PlaceholderBody body)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (body.Who.IsPerson)
        {
            return;
        }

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
            // Over the shoulder's ball, which is broad enough and stands in a corner when the arm hangs, it is drawn so tight that it comes in under it.
            var ball = Mathf.SmoothStep(0.36f, 0.3f, aside) * Mathf.SmoothStep(0.215f, 0.25f, aside) * Mathf.SmoothStep(1.43f, 1.49f, p.Y);
            var sleeve = Mathf.Lerp(0.018, -0.004, ball);
            return aside > GloveFrom ? (GloveMetres, 0, 0)
                : ((float)Mathf.Lerp(0.006, sleeve, cuff) + Ridge(p), 1, (float)Mathf.Lerp(0.004, Mathf.Lerp(0.011, -0.03, ball), cuff) + Ridge(p));
        }

        if (p.Y > CollarTop && aside < HeadHalf)
        {
            // The face as it is, and a cap over the rest, which presses the ears flat.
            return p.Y > CapEdge(p.Z) ? (0.009f, 0.8f, aside > EarsFrom ? -0.03f : 0.005f) : (0, 0, 0);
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
        var shoulder = (float)Mathf.SmoothStep(0.12f, 0.2f, aside) * (float)Mathf.SmoothStep(1.3f, 1.4f, p.Y);
        // The jacket falls straight from the shoulder blades, over the hollow of the back.
        var back = (float)Mathf.SmoothStep(0.18f, 0.04f, Math.Abs(p.Y - 1.17f)) * (float)Mathf.SmoothStep(-0.02f, -0.09f, p.Z);
        var hang = 0.012f - (0.005f * shoulder) + Math.Max(0.034f * (float)waist, 0.026f * back) + (0.014f * (float)legs) + Ridge(p);
        return (Mathf.Lerp(1.5f * hang, 0.012f, (float)neck), 1, Mathf.Lerp(hang, 0.004f, (float)neck));
    }

    /// <summary>
    /// The padding over the shoulder's joint. Half way over from the shoulder's bone to the arm's the surface is drawn in when the arm hangs, as an arm
    /// nearly always does, and then stands in two corners with a flat between them. So much more there makes it round.
    /// </summary>
    private static float Ridge(Vector3 p)
    {
        const float high = 0.018f;
        const float middle = 0.21f;
        const float half = 0.05f;
        return p.Y < ShoulderFrom ? 0 : high * (float)(Mathf.SmoothStep(half, 0, Math.Abs(Math.Abs(p.X) - middle)) * Mathf.SmoothStep(1.44f, 1.5f, p.Y));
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
            var sewing = new Sewing(skin, indices);
            var (cloths, turned) = Smooth(sewing, skin, normals, indices);
            var (bones, weights) = Soften(sewing, skin, arrays[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array(), arrays[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array());

            using var made = new Godot.Collections.Array();
            made.Resize((int)Godot.Mesh.ArrayType.Max);
            made[(int)Godot.Mesh.ArrayType.Vertex] = cloths;
            made[(int)Godot.Mesh.ArrayType.Normal] = turned;
            made[(int)Godot.Mesh.ArrayType.Index] = indices;
            made[(int)Godot.Mesh.ArrayType.Bones] = bones;
            made[(int)Godot.Mesh.ArrayType.Weights] = weights;
            // Where each point is at rest, for the shader.
            made[(int)Godot.Mesh.ArrayType.Custom0] = cloths.SelectMany(p => new[] { p.X, p.Y, p.Z }).ToArray();
            var flags = (long)Godot.Mesh.ArrayCustomFormat.RgbFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift;
            if (bones.Length == skin.Length * 8)
            {
                flags |= (long)Godot.Mesh.ArrayFormat.FlagUse8BoneWeights;
            }

            sewn.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, made, flags: (Godot.Mesh.ArrayFormat)flags);
        }

        return sewn;
    }

    /// <summary>The body's surface as one piece: points that lie in the same place are one, for the body is cut along its texture's seams.</summary>
    private sealed class Sewing
    {
        public Sewing(Vector3[] skin, int[] indices)
        {
            var places = new Dictionary<Vector3, int>();
            Of = new int[skin.Length];
            for (var i = 0; i < skin.Length; i++)
            {
                if (!places.TryGetValue(skin[i], out Of[i]))
                {
                    places.Add(skin[i], Of[i] = At.Count);
                    At.Add(skin[i]);
                }
            }

            Beside = [.. At.Select(_ => new HashSet<int>())];
            for (var i = 0; i < indices.Length; i++)
            {
                var (one, other) = (Of[indices[i]], Of[indices[(i % 3 == 2) ? i - 2 : i + 1]]);
                Beside[one].Add(other);
                Beside[other].Add(one);
            }
        }

        /// <summary>Which point each of the body's is.</summary>
        public int[] Of { get; }

        /// <summary>Where the points are on the body at rest.</summary>
        public List<Vector3> At { get; } = [];

        /// <summary>The points that each has a line to.</summary>
        public HashSet<int>[] Beside { get; }
    }

    /// <summary>
    /// The bones that the cloth follows, and how much. Skin goes over from the shoulder's bone to the arm's on a few centimetres, and stands in a corner
    /// there when the arm is far from its rest; a padded jacket does not bend so sharply, so round the shoulder it goes over on a longer way.
    /// </summary>
    private static (int[] Bones, float[] Weights) Soften(Sewing sewing, Vector3[] skin, int[] bones, float[] weights)
    {
        var each = bones.Length / skin.Length;
        var count = sewing.At.Count;
        var follows = new Dictionary<int, float>[count];
        for (var i = 0; i < skin.Length; i++)
        {
            follows[sewing.Of[i]] = Enumerable.Range(i * each, each).Where(k => weights[k] > 0).GroupBy(k => bones[k]).ToDictionary(g => g.Key, g => g.Sum(k => weights[k]));
        }

        var soft = sewing.At.Select(p => p.Y < ShoulderFrom ? 0 : (float)(Mathf.SmoothStep(0.1f, 0.15f, Math.Abs(p.X)) * Mathf.SmoothStep(0.42f, 0.34f, Math.Abs(p.X)))).ToArray();
        for (var time = 0; time < ShoulderSoftenings; time++)
        {
            var next = (Dictionary<int, float>[])follows.Clone();
            for (var i = 0; i < count; i++)
            {
                if (soft[i] <= 0)
                {
                    continue;
                }

                var part = Pull * soft[i];
                var mixed = follows[i].ToDictionary(f => f.Key, f => f.Value * (1 - part));
                foreach (var (bone, much) in sewing.Beside[i].SelectMany(other => follows[other]))
                {
                    mixed[bone] = mixed.GetValueOrDefault(bone) + (much * part / sewing.Beside[i].Count);
                }

                next[i] = mixed;
            }

            follows = next;
        }

        // The most of them that a point can have, which together are one again.
        var (newBones, newWeights) = (new int[bones.Length], new float[weights.Length]);
        for (var i = 0; i < skin.Length; i++)
        {
            var most = follows[sewing.Of[i]].OrderByDescending(f => f.Value).ThenBy(f => f.Key).Take(each).ToList();
            var all = most.Sum(f => f.Value);
            for (var k = 0; k < most.Count; k++)
            {
                (newBones[(i * each) + k], newWeights[(i * each) + k]) = (most[k].Key, most[k].Value / all);
            }
        }

        return (newBones, newWeights);
    }

    /// <summary>The cloth's points, and which way it faces there.</summary>
    private static (Vector3[] Points, Vector3[] Normals) Smooth(Sewing sewing, Vector3[] skin, Vector3[] normals, int[] indices)
    {
        var (of, at, beside) = (sewing.Of, sewing.At, sewing.Beside);
        var count = at.Count;
        var outward = new Vector3[count];
        for (var i = 0; i < skin.Length; i++)
        {
            outward[of[i]] += normals[i];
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
