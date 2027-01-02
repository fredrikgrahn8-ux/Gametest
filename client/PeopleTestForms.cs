using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>How many triangles each of the people has near by, and how they are made, for a row of the measure of twelve people (<see cref="PeopleTest"/>).</summary>
/// <param name="Triangles">Of body and clothes, the weapon apart.</param>
/// <param name="IsNewWay">Whether jacket and trousers have as many shapes, and as many pictures to read, as clothes that are made the new way.</param>
/// <param name="IsCoarse">Whether the clothes are made from the suits' second level in place of their first.</param>
internal readonly record struct PeopleTestKind(int Triangles, bool IsNewWay = false, bool IsCoarse = false);

/// <summary>
/// The match's people with more triangles than they have: what each of them wears near by is halved (<see cref="MoreTriangles"/>) and hung where it was. Every row's forms go through the same making, also those of the people as they are today,
/// so that nothing but the number tells the rows apart: the same kind of mesh, packed as the file's is, its triangles and points put in the order that a card takes them best. Nothing that the people share with others is changed.
/// </summary>
internal sealed class PeopleTestForms : IDisposable
{
    // The jacket and the trousers of the new way have so many shapes in all. Two of those that are added always act, beside what today's joints do.
    private const int JacketShapes = 4;
    private const int TrouserShapes = 7;
    private const int Acting = 2;
    private const float Acts = 0.4f;

    private const string SuitShader = "res://materials/suit.gdshader";
    private const string ReadsAfter = "vec4 made = texture(made_map, UV);";
    private const string NamedBefore = "void vertex() {";
    private static readonly string[] More = ["more_one", "more_two", "more_three"];

    private readonly List<Person> people = [];
    private readonly Dictionary<Mesh, SkinnedForm> read = [];
    private readonly Dictionary<(Mesh From, int Triangles, int Shapes), ArrayMesh> made = [];
    private readonly Dictionary<(Material Of, Figure Who), ShaderMaterial> newWay = [];
    private readonly Dictionary<(Person Who, PeopleTestKind Kind), (Part Part, ArrayMesh Mesh)[]> worn = [];
    private Shader? shader;

    /// <summary>What is not as it is to be, of what was found in the people and their forms.</summary>
    public List<string> Faults { get; } = [];

    /// <summary>The forms of these people, who are dressed already, in each of these kinds. The halving goes on beside the frames.</summary>
    public async Task Make(IReadOnlyList<PersonFigure> figures, IReadOnlyList<PeopleTestKind> kinds, Func<Task> nextFrame)
    {
        foreach (var figure in figures)
        {
            people.Add(Found(figure));
        }

        foreach (var mesh in people.SelectMany(p => p.Near.Concat(p.Coarse)).Select(p => p.Mesh).Distinct())
        {
            read[mesh] = Read(mesh);
        }

        // As much for each part as it has of the whole, and what a part could not take (it can lack one) to the next.
        var halving = Task.Run(() =>
        {
            var halved = new Dictionary<(Mesh, int), SkinnedForm>();
            var plans = new List<(Person, PeopleTestKind, (Part Part, int Triangles, SkinnedForm Form)[])>();
            foreach (var (who, kind) in people.SelectMany(p => kinds.Select(k => (p, k))))
            {
                var parts = who.Near.Where(p => !kind.IsCoarse || !p.IsSuit).ToList();
                // The body keeps what it has in the row that the coarse clothes are held against, so that only the clothes differ.
                var shares = Shares([.. who.Near], kind.Triangles);
                var plan = new List<(Part, int, SkinnedForm)>();
                var left = 0;
                foreach (var part in parts)
                {
                    left = Give(part, shares[who.Near.IndexOf(part)], left);
                }

                if (kind.IsCoarse)
                {
                    var rest = MoreTriangles.Share([.. who.Coarse.Select(Count)], who.Near.Select((p, i) => p.IsSuit ? shares[i] : 0).Sum());
                    for (var i = 0; i < who.Coarse.Count; i++)
                    {
                        left = Give(who.Coarse[i], rest[i], left);
                    }
                }

                plans.Add((who, kind, [.. plan]));

                int Give(Part part, int asked, int more)
                {
                    asked += part.IsEyes ? 0 : more;
                    if (!halved.TryGetValue((part.Mesh, asked), out var form))
                    {
                        halved[(part.Mesh, asked)] = form = MoreTriangles.Of(read[part.Mesh], asked);
                    }

                    var has = form.Triangles.Length / 3;
                    plan.Add((part, has, form));
                    return part.IsEyes ? more : asked - has;
                }
            }

            return plans;
        });
        while (!halving.IsCompleted)
        {
            await nextFrame();
        }

        foreach (var (who, kind, plan) in await halving)
        {
            var meshes = new List<(Part, ArrayMesh)>();
            foreach (var (part, triangles, form) in plan)
            {
                var shapes = kind.IsNewWay ? part.Cloth switch { Cloth.Jacket => JacketShapes, Cloth.Trousers => TrouserShapes, _ => 0 } : 0;
                if (!made.TryGetValue((part.Mesh, triangles, shapes), out var mesh))
                {
                    made[(part.Mesh, triangles, shapes)] = mesh = Built(part.Mesh, form, shapes);
                }

                meshes.Add((part, mesh));
            }

            worn[(who, kind)] = [.. meshes];
            await nextFrame();
        }

        read.Clear();
    }

    /// <summary>All of them in this kind from the next picture on.</summary>
    public void Show(PeopleTestKind kind)
    {
        foreach (var who in people)
        {
            foreach (var part in who.Near.Concat(who.Coarse))
            {
                var isCoarse = who.Coarse.Contains(part);
                part.Node.Visible = isCoarse || !(kind.IsCoarse && part.IsSuit);
                if (isCoarse)
                {
                    // It is seen near by for as long as it stands in for the finer one.
                    PersonLook.ShowAt(part.Node, kind.IsCoarse ? 0 : 1);
                    Hang(part.Node, part.Mesh);
                }
            }

            foreach (var (part, mesh) in worn[(who, kind)])
            {
                Hang(part.Node, mesh);
                part.Node.MaterialOverride = kind.IsNewWay && part.Cloth != Cloth.None ? NewWay(part, who.Figure.Body.Who) : part.Material;
                for (var (i, acting) = (part.Mesh is ArrayMesh own ? own.GetBlendShapeCount() : 0, 0); i < mesh.GetBlendShapeCount() && acting < Acting; i++, acting++)
                {
                    part.Node.SetBlendShapeValue(i, Acts);
                }
            }
        }
    }

    /// <summary>What everybody is drawn with near by, and whether all of it was made here; for the check.</summary>
    public IEnumerable<(PersonFigure Who, int Triangles, bool IsAllMade)> Count()
    {
        var own = made.Values.ToHashSet<Mesh>();
        foreach (var who in people)
        {
            var near = Parts(who.Figure).Where(p => p.IsVisibleInTree() && p.VisibilityRangeBegin <= 0 && p.Mesh is not null).ToArray();
            yield return (who.Figure, near.Sum(p => p.Mesh.GetFaces().Length / 3), near.Length > 0 && near.All(p => own.Contains(p.Mesh)));
        }
    }

    /// <summary>What the first of them who looks like this is made of, for the report: the parts that are drawn near by, and how many triangles each has in its file.</summary>
    public IEnumerable<string> Told() => people.DistinctBy(p => (p.Figure.Body.Who.Word, p.Suit)).Select(p =>
        $"{p.Figure.Body.Who.Word} {p.Suit}: {p.Near.Sum(Faces)} in the files near by ({string.Join(", ", p.Near.Select(n => $"{n.Name} {Faces(n)}"))}); coarse {string.Join(", ", p.Coarse.Select(Faces))}");

    /// <summary>The forms are let go of. To be called when the people are gone, or have been given their own again.</summary>
    public void Dispose()
    {
        foreach (var part in people.SelectMany(p => p.Near.Concat(p.Coarse)).Where(p => GodotObject.IsInstanceValid(p.Node)))
        {
            part.Node.MaterialOverride = part.Material;
            part.Node.Visible = true;
            Hang(part.Node, part.Mesh);
            PersonLook.ShowAt(part.Node, part.IsNear ? 0 : 1);
        }

        people.Clear();
        worn.Clear();
        foreach (var one in made.Values.Cast<Resource>().Concat(newWay.Values))
        {
            one.Dispose();
        }

        made.Clear();
        newWay.Clear();
        shader?.Dispose();
        shader = null;
    }

    private static IEnumerable<MeshInstance3D> Parts(PersonFigure figure) => figure.Body.Skeleton!.GetChildren().OfType<MeshInstance3D>();

    // Of the mesh as the file has it; asked beside the frames too, so it is taken from what was read.
    private int Count(Part part) => read[part.Mesh].Triangles.Length / 3;

    private static int Faces(Part part) => part.Mesh.GetFaces().Length / 3;

    // The eyes cast no shadow, so they keep what they have: then all that is added is drawn in the shadows too.
    private int[] Shares(Part[] parts, int all)
    {
        var shared = MoreTriangles.Share([.. parts.Select(p => p.IsEyes ? 0 : Count(p))], all - parts.Where(p => p.IsEyes).Sum(Count));
        return [.. shared.Select((s, i) => parts[i].IsEyes ? Count(parts[i]) : s)];
    }

    private Person Found(PersonFigure figure)
    {
        var suit = figure.Worn?.Parts.ToHashSet() ?? [];
        var seen = Parts(figure).Where(p => p.Visible && p.Mesh is not null).ToList();
        var near = seen.Where(p => p.VisibilityRangeBegin <= 0).Select(p => new Part(p, p.Mesh, p.MaterialOverride, suit.Contains(p), true, ClothOf(p))).ToList();
        var second = (float)PersonLevels.Of(1).From;
        var coarse = seen.Where(p => suit.Contains(p) && Mathf.IsEqualApprox(p.VisibilityRangeBegin, second)).Select(p => new Part(p, p.Mesh, p.MaterialOverride, true, false, Cloth.None)).ToList();
        foreach (var part in near.Concat(coarse))
        {
            if (part.Mesh.GetSurfaceCount() != 1)
            {
                Faults.Add($"{part.Name} has {part.Mesh.GetSurfaceCount()} surfaces, and only one is measured");
            }
        }

        if (near.Count(p => p.Cloth == Cloth.Jacket) != 1 || near.Count(p => p.Cloth == Cloth.Trousers) != 1)
        {
            Faults.Add($"player {figure.GetParent<Player>().Number} has not one jacket and one pair of trousers");
        }

        return new Person(figure, string.Join("+", figure.Worn?.Slots.Values.Distinct().Select(s => s.Word) ?? []), near, coarse);
    }

    // A part of a suit has no name, but what bends at the elbow is the jacket, and what bends at the knee the trousers.
    private static Cloth ClothOf(MeshInstance3D part) => part.FindBlendShapeByName("elbow_l") >= 0 ? Cloth.Jacket : part.FindBlendShapeByName("knee_l") >= 0 ? Cloth.Trousers : Cloth.None;

    /// <summary>Another form on a part, which is bent as it was.</summary>
    private static void Hang(MeshInstance3D part, Mesh mesh)
    {
        if (part.Mesh == mesh)
        {
            return;
        }

        var bent = Enumerable.Range(0, part.GetBlendShapeCount()).Select(part.GetBlendShapeValue).ToArray();
        part.Mesh = mesh;
        for (var i = 0; i < Math.Min(bent.Length, part.GetBlendShapeCount()); i++)
        {
            part.SetBlendShapeValue(i, bent[i]);
        }
    }

    private static SkinnedForm Read(Mesh mesh)
    {
        var arrays = mesh.SurfaceGetArrays(0);
        var at = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var shapes = new List<Num.Vector3[]>();
        // The cloth's own measure goes along as one more shape, and so does all that the real shapes have; all of it is only averaged.
        if (arrays[(int)Mesh.ArrayType.TexUV2] is { VariantType: not Variant.Type.Nil } second)
        {
            shapes.Add([.. second.AsVector2Array().Select(u => new Num.Vector3(u.X, u.Y, 0))]);
        }

        foreach (var shape in mesh.SurfaceGetBlendShapeArrays(0))
        {
            shapes.Add(Plain(shape[(int)Mesh.ArrayType.Vertex].AsVector3Array()));
            shapes.Add(Plain(shape[(int)Mesh.ArrayType.Normal].AsVector3Array()));
            shapes.Add([.. shape[(int)Mesh.ArrayType.Tangent].AsFloat32Array().Chunk(4).Select(t => new Num.Vector3(t[0], t[1], t[2]))]);
        }

        return new SkinnedForm(
            Plain(at),
            Plain(arrays[(int)Mesh.ArrayType.Normal].AsVector3Array()),
            [.. arrays[(int)Mesh.ArrayType.Tangent].AsFloat32Array().Chunk(4).Select(t => new Num.Vector4(t[0], t[1], t[2], t[3]))],
            [.. arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array().Select(u => new Num.Vector2(u.X, u.Y))],
            arrays[(int)Mesh.ArrayType.Color] is { VariantType: not Variant.Type.Nil } colours ? [.. colours.AsColorArray().Select(c => new Num.Vector4(c.R, c.G, c.B, c.A))] : [],
            arrays[(int)Mesh.ArrayType.Bones].AsInt32Array(),
            arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array(),
            arrays[(int)Mesh.ArrayType.Index].AsInt32Array(),
            shapes);

        static Num.Vector3[] Plain(Vector3[] all) => [.. all.Select(v => new Num.Vector3(v.X, v.Y, v.Z))];
    }

    /// <summary>A mesh of a form, of the same kind as the one that the form was read from, with so many shapes in all if it is to have more.</summary>
    private ArrayMesh Built(Mesh from, SkinnedForm form, int shapes)
    {
        var source = (ArrayMesh)from;
        form = MoreTriangles.InOrder(form, ForTheCard(form));
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = Points(form.At);
        arrays[(int)Mesh.ArrayType.Normal] = Points(form.Normals);
        arrays[(int)Mesh.ArrayType.Tangent] = form.Tangents.SelectMany(t => new[] { t.X, t.Y, t.Z, t.W }).ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = form.Uvs.Select(u => new Vector2(u.X, u.Y)).ToArray();
        if (form.Colours.Length > 0)
        {
            arrays[(int)Mesh.ArrayType.Color] = form.Colours.Select(c => new Color(c.X, c.Y, c.Z, c.W)).ToArray();
        }

        arrays[(int)Mesh.ArrayType.Bones] = form.Bones;
        arrays[(int)Mesh.ArrayType.Weights] = form.Holds;
        arrays[(int)Mesh.ArrayType.Index] = form.Triangles;
        var own = source.GetBlendShapeCount();
        var first = form.Shapes.Count - (3 * own);
        if (first > 0)
        {
            arrays[(int)Mesh.ArrayType.TexUV2] = form.Shapes[0].Select(u => new Vector2(u.X, u.Y)).ToArray();
        }

        var mesh = new ArrayMesh { BlendShapeMode = source.BlendShapeMode };
        var bent = new Godot.Collections.Array<Godot.Collections.Array>();
        for (var i = 0; i < Math.Max(own, shapes); i++)
        {
            mesh.AddBlendShape(i < own ? source.GetBlendShapeName(i) : $"more_{i}");
            var shape = new Godot.Collections.Array();
            shape.Resize((int)Mesh.ArrayType.Max);
            var isOwn = i < own;
            // A shape that is added lies where the form does: it costs what any other does, and nothing is seen of it.
            var isWhole = source.BlendShapeMode == Mesh.BlendShapeMode.Normalized;
            shape[(int)Mesh.ArrayType.Vertex] = Points(isOwn ? form.Shapes[first + (3 * i)] : isWhole ? form.At : new Num.Vector3[form.At.Length]);
            shape[(int)Mesh.ArrayType.Normal] = Points(isOwn ? [.. form.Shapes[first + (3 * i) + 1].Select(n => n.LengthSquared() > 1e-12f && isWhole ? Num.Vector3.Normalize(n) : n)] : isWhole ? form.Normals : new Num.Vector3[form.At.Length]);
            var tangents = isOwn ? form.Shapes[first + (3 * i) + 2] : isWhole ? [.. form.Tangents.Select(t => new Num.Vector3(t.X, t.Y, t.Z))] : new Num.Vector3[form.At.Length];
            shape[(int)Mesh.ArrayType.Tangent] = tangents.Zip(form.Tangents).SelectMany(t => new[] { t.First.X, t.First.Y, t.First.Z, t.Second.W }).ToArray();
            bent.Add(shape);
        }

        // Packed as the file's is.
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, bent, null, source.SurfaceGetFormat(0) & Mesh.ArrayFormat.FlagCompressAttributes);
        if (mesh.SurfaceGetFormat(0) != source.SurfaceGetFormat(0) || (mesh.ShadowMesh is null) != (source.ShadowMesh is null) || mesh.GetBlendShapeCount() != Math.Max(own, shapes))
        {
            Faults.Add($"a form is not of the same kind as its file's: {mesh.SurfaceGetFormat(0)} and {source.SurfaceGetFormat(0)}, a form of its own for shadows {mesh.ShadowMesh is not null} and {source.ShadowMesh is not null}");
        }

        return mesh;

        static Vector3[] Points(Num.Vector3[] all) => [.. all.Select(v => new Vector3(v.X, v.Y, v.Z))];
    }

    /// <summary>The form's triangles in the order that lets a card work out the fewest points twice, by the engine's own means.</summary>
    private static int[] ForTheCard(SkinnedForm form)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = form.At.Select(v => new Vector3(v.X, v.Y, v.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = form.Triangles;
        using var tool = new SurfaceTool();
        tool.CreateFromArrays(arrays);
        tool.OptimizeIndicesForCache();
        return tool.CommitToArrays()[(int)Mesh.ArrayType.Index].AsInt32Array();
    }

    /// <summary>A suit's own surface, which reads three pictures more for each point. They are those of the other suits, which are on the card already, so that it must fetch them and not find them in what it has just read.</summary>
    private ShaderMaterial NewWay(Part part, Figure who)
    {
        if (newWay.TryGetValue((part.Material, who), out var known))
        {
            return known;
        }

        var own = (ShaderMaterial)part.Material;
        shader ??= new Shader { Code = WithMore(WornSurfaces.ShaderAt(SuitShader).Code) };
        var material = new ShaderMaterial { Shader = shader };
        foreach (var name in own.Shader.GetShaderUniformList().Select(u => u.AsGodotDictionary()["name"].AsStringName()))
        {
            material.SetShaderParameter(name, own.GetShaderParameter(name));
        }

        var others = Suit.All.Where(s => s.Word is "hunter" or "light" or "medium").Select(s => SuitFiles.Of(s, who)).Where(f => f.Form != own.GetShaderParameter("form_map").As<Texture2D>()).ToArray();
        Texture2D[] pictures = [others[0].Form, others[0].Made, others[1].Form];
        for (var i = 0; i < More.Length; i++)
        {
            material.SetShaderParameter(More[i], pictures[i]);
        }

        return newWay[(part.Material, who)] = material;
    }

    private static string WithMore(string code)
    {
        if (!code.Contains(ReadsAfter, StringComparison.Ordinal) || !code.Contains(NamedBefore, StringComparison.Ordinal))
        {
            throw new FormatException("the suits' shader is not as it was: three pictures more cannot be read in it");
        }

        // So little of them is used that nobody sees it, but the card cannot know that.
        var named = string.Concat(More.Select(m => $"uniform sampler2D {m} : filter_linear_mipmap_anisotropic, repeat_disable;\n"));
        var reads = $"\n\tmade += ({string.Join(" + ", More.Select(m => $"texture({m}, UV)"))}) * 0.00001;";
        return code.Replace(NamedBefore, named + NamedBefore, StringComparison.Ordinal).Replace(ReadsAfter, ReadsAfter + reads, StringComparison.Ordinal);
    }

    private enum Cloth
    {
        None,
        Jacket,
        Trousers,
    }

    private sealed record Part(MeshInstance3D Node, Mesh Mesh, Material Material, bool IsSuit, bool IsNear, Cloth Cloth)
    {
        public string Name { get; } = IsSuit ? Cloth == Cloth.None ? "suit" : Cloth.ToString().ToLowerInvariant() : Node.Name.ToString();

        public bool IsEyes => Name == "Eyes";
    }

    private sealed record Person(PersonFigure Figure, string Suit, List<Part> Near, List<Part> Coarse);
}
