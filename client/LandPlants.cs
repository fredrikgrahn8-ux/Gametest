using System.Collections.Concurrent;
using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The grass, the gravel and the stones of the match's ground round the camera, a cell at a time: what comes within reach is worked out beside the frames and put in a few cells a frame, before it is near enough to be
/// seen, and what is left behind goes. The shaders take tufts and pebbles away one by one with the distance, so that no cell is seen to come or go.
/// </summary>
internal sealed class LandPlants : IDisposable
{
    // Tufts and gravel grow fewer with the distance by this power: the shaders' own.
    private const float TuftsThin = 1.25f;
    private const float PebblesThin = 1.2f;
    private const float NearFormMetres = 2.5f;

    // Cells are asked for again when the camera has gone so far.
    private const float LooksEveryMetres = 1.5f;

    // And so much of a frame may go to putting them in.
    public const double PutsInMs = 1.6;

    // Kept, for they are told in every picture: a text given instead would make a name each time.
    private static readonly StringName Low = "low";
    private static readonly StringName Standing = "standing";
    private static readonly StringName Pixel = "pixel";

    private readonly Node3D node = new() { Name = "Plants" };
    private readonly LandGrowth growth;
    private readonly LandQuality quality;
    private readonly PlaceMaps maps;
    private readonly CancellationTokenSource closed = new();
    private readonly ConcurrentQueue<(Kind Kind, (int East, int North) Cell, IReadOnlyList<Sown> Sown)> done = new();
    private readonly Dictionary<(Kind Kind, int East, int North), List<Bulk>> there = [];
    private readonly Dictionary<Kind, LandCells> cells;
    private readonly Dictionary<string, Godot.Mesh> forms;
    private readonly ArrayMesh shortForm = PlaceGrowth.ToArrayMesh(HighlandGrass.ShortTuft());
    private readonly ArrayMesh nearForm = PlaceGrowth.ToArrayMesh(HighlandGrass.NearTuft());
    private readonly ArrayMesh tallForm = PlaceGrowth.ToArrayMesh(HighlandGrass.TallTuft());
    private readonly ShaderMaterial shortGrass;
    private readonly ShaderMaterial tallGrass;
    private readonly ShaderMaterial stones;
    private readonly ShaderMaterial pebbles;
    private readonly ShaderMaterial fungus = new() { Shader = WornSurfaces.ShaderAt("res://materials/land_fungus.gdshader") };
    // The combs' forms are kept after the fungus' own.
    private const int CombSort = LandFungus.Sorts;

    private readonly ShaderMaterial combs = new() { Shader = WornSurfaces.ShaderAt("res://materials/land_fungus.gdshader") };
    private readonly ArrayMesh wireForm = PlaceGrowth.ToArrayMesh(HighlandGrass.WireTuft());
    private readonly Dictionary<(string Form, bool IsFar), ArrayMesh> fungi = [];
    private Vector3? lookedFrom;
    private int working;

    /// <summary>Nothing is there before <see cref="LookFrom"/>.</summary>
    /// <param name="parent">The match.</param>
    /// <param name="growth">What grows where.</param>
    /// <param name="maps">What the shaders read; it is the caller's.</param>
    /// <param name="quality">How much of it.</param>
    public LandPlants(Node parent, LandGrowth growth, PlaceMaps maps, LandQuality quality)
    {
        (this.growth, this.quality, this.maps) = (growth, quality, maps);
        forms = PlaceRocks.FormsIn("stones").ToDictionary(f => f.Name, f => f.Form);
        shortGrass = NewGrass(maps, quality.Blades.Short);
        tallGrass = NewGrass(maps, quality.Blades.Tall);
        stones = NewRock("rock", maps);
        pebbles = NewRock("gravel", maps);
        pebbles.SetShaderParameter("near_metres", quality.Pebbles.Near);
        pebbles.SetShaderParameter("gone_metres", quality.Pebbles.Gone);
        cells = new Dictionary<Kind, LandCells>
        {
            [Kind.Pebbles] = new(HighlandGravel.CellMetres, quality.Pebbles.Gone + 3),
            [Kind.Short] = new(HighlandGrass.CellMetres, quality.Blades.Short + 3),
            [Kind.Tall] = new(HighlandGrass.CellMetres, quality.Blades.Tall + 3),
            [Kind.Stones] = new(LandGrowth.StoneCellMetres, quality.Stones),
            [Kind.Wires] = new(HighlandGrass.CellMetres, quality.Blades.Tall + 3),
            [Kind.Fungi] = new(LandGrowth.StoneCellMetres, quality.Fungi),
            [Kind.Combs] = new(LandGrowth.StoneCellMetres, quality.Combs),
        };
        maps.GiveTo(fungus);
        maps.GiveTo(combs);
        combs.SetShaderParameter("gone_metres", quality.Combs);
        combs.SetShaderParameter("dry", 1f);
        fungus.SetShaderParameter("gone_metres", quality.Fungi);
        foreach (var (sort, form, isFar) in from s in Enumerable.Range(0, LandFungus.Sorts) from f in Enumerable.Range(0, LandFungus.FormsEach) from far in Enumerable.Range(0, 2) select (s, f, far == 1))
        {
            var built = LandFungus.Build(sort, form, isFar);
            fungi[(FungusName(sort, form), isFar)] = MeshAdapter.ToArrayMesh(built.Mesh, built.Colours);
        }

        foreach (var (form, isFar) in from f in Enumerable.Range(0, LandFungus.CombForms) from far in Enumerable.Range(0, 2) select (f, far == 1))
        {
            var built = LandFungus.Comb(form, isFar);
            fungi[(FungusName(CombSort, form), isFar)] = MeshAdapter.ToArrayMesh(built.Mesh, built.Colours);
        }

        parent.AddChild(node);
    }

    private enum Kind
    {
        Pebbles,
        Short,
        Tall,
        Stones,
        Wires,
        Fungi,
        Combs,
    }

    /// <summary>Whether all that is wanted from here is in its place.</summary>
    public bool IsReady => lookedFrom is not null && Volatile.Read(ref working) == 0 && done.IsEmpty;

    /// <summary>How many tufts, pebbles and stones there are.</summary>
    public int Count => there.Values.Sum(b => b.Sum(o => o.Count));

    /// <summary>Shows it all, or keeps it from sight while the look before is still what is seen.</summary>
    public void Show(bool on) => node.Visible = on;

    /// <summary>The sun is so low, 0 to 1.</summary>
    public void ShowLow(float low)
    {
        stones.SetShaderParameter(Low, low);
        pebbles.SetShaderParameter(Low, low);
    }

    /// <summary>Who stands in the grass: see <see cref="LandSurface.Shade"/>.</summary>
    public void Part(Vector4[] standing)
    {
        shortGrass.SetShaderParameter(Standing, standing);
        tallGrass.SetShaderParameter(Standing, standing);
    }

    /// <summary>One frame more: asks for what has come within reach, puts in what is done, and draws of each cell what is worth it from here.</summary>
    /// <param name="camera">Where the camera is.</param>
    /// <param name="pixelMetres">How broad a pixel is at one metre.</param>
    /// <param name="mostMs">For so long in this frame what is done is put in; the rest of it waits for the next.</param>
    public void LookFrom(Vector3 camera, float pixelMetres, double mostMs = PutsInMs)
    {
        if (lookedFrom is not { } last || new Vector2(last.X - camera.X, last.Z - camera.Z).Length() > LooksEveryMetres)
        {
            lookedFrom = camera;
            Ask(camera);
        }

        PutIn(mostMs);
        shortGrass.SetShaderParameter(Pixel, pixelMetres);
        tallGrass.SetShaderParameter(Pixel, pixelMetres);
        foreach (var bulk in there.Values.SelectMany(b => b))
        {
            bulk.LookFrom(camera);
        }
    }

    public void Dispose()
    {
        closed.Cancel();
        foreach (var material in new[] { shortGrass, tallGrass, stones, pebbles, fungus, combs })
        {
            maps.Forget(material);
        }

        node.Free();
        foreach (var bulk in there.Values.SelectMany(b => b))
        {
            bulk.Mesh.Dispose();
        }

        there.Clear();
        foreach (var made in new IDisposable[] { shortForm, nearForm, tallForm, wireForm, shortGrass, tallGrass, stones, pebbles, fungus, combs }.Concat(fungi.Values))
        {
            made.Dispose();
        }

        closed.Dispose();
    }

    private static ShaderMaterial NewRock(string shader, PlaceMaps maps)
    {
        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt($"res://materials/land_{shader}.gdshader") };
        maps.GiveTo(material);
        material.SetShaderParameter("colours", PlaceRocks.Loaded<Texture2D>("stones_colour.webp"));
        material.SetShaderParameter("forms", PlaceRocks.Loaded<Texture2D>("stones_form.webp"));
        return material;
    }

    private ShaderMaterial NewGrass(PlaceMaps maps, float gone)
    {
        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt("res://materials/land_grass.gdshader") };
        maps.GiveTo(material);
        material.SetShaderParameter("near_metres", quality.Blades.Near);
        material.SetShaderParameter("gone_metres", gone);
        return material;
    }

    private void Ask(Vector3 camera)
    {
        var wanted = new List<(Kind Kind, (int East, int North) Cell)>();
        foreach (var (kind, grid) in cells)
        {
            var (come, go) = grid.Follow(camera.X, camera.Z);
            foreach (var (east, north) in go)
            {
                Drop((kind, east, north));
            }

            wanted.AddRange(come.Select(c => (kind, c)));
        }

        if (wanted.Count == 0)
        {
            return;
        }

        Interlocked.Increment(ref working);
        var given = closed.Token;
        // Not all of the processor: the game goes on beside it.
        var options = new ParallelOptions { CancellationToken = given, MaxDegreeOfParallelism = Math.Max(System.Environment.ProcessorCount / 2, 1) };
        _ = Task.Run(() =>
        {
            try
            {
                Parallel.ForEach(Partitioner.Create(wanted, EnumerablePartitionerOptions.NoBuffering), options, w => done.Enqueue((w.Kind, w.Cell, [.. Sow(w.Kind, w.Cell)])));
            }
            catch (OperationCanceledException)
            {
                // The match was left meanwhile.
            }
            catch (Exception e)
            {
                // The ground is bare there, and the game goes on.
                GD.PrintErr($"match: what grows could not be worked out: {Causes(e)}");
            }
            finally
            {
                Interlocked.Decrement(ref working);
            }
        }, CancellationToken.None);
    }

    private static string Causes(Exception e) =>
        string.Join("; ", (e is AggregateException all ? all.Flatten().InnerExceptions : [e]).Select(one => $"{one.GetType().Name}: {one.Message}").Distinct());

    private IEnumerable<Sown> Sow(Kind kind, (int East, int North) cell)
    {
        switch (kind)
        {
            case Kind.Stones:
                return growth.Stones(cell.East, cell.North).Groups.Select(g => new Sown(g.Numbers, $"{(char)('a' + g.Shape)}{g.Level}", g.Class == HighlandRockClass.Big) { At = Middle(cell, g.Numbers[7]) });
            case Kind.Pebbles:
                return growth.Gravel(cell.East, cell.North).Select(g => new Sown(g.Numbers, $"{(char)('a' + g.Shape)}", false) { At = new((float)g.X, (float)g.Y, (float)g.Z) });
            case Kind.Fungi:
                return growth.Fungi(cell.East, cell.North).Select(g => new Sown(g.Numbers, FungusName(g.Sort, g.Form), false) { At = Middle(cell, g.Numbers[7]) });
            case Kind.Combs:
                return growth.Combs(cell.East, cell.North).Select(g => new Sown(g.Numbers, FungusName(CombSort, g.Form), false) { At = Middle(cell, g.Numbers[7]) });
            default:
                var tufts = kind == Kind.Wires ? growth.Wires(cell.East, cell.North, quality.WireStep) : growth.Grass(cell.East, cell.North, kind == Kind.Tall, quality.Grass);
                return tufts is null ? [] : [new Sown(tufts.Numbers, "", false) { At = new((float)tufts.X, (float)tufts.Y, (float)tufts.Z) }];
        }
    }

    private static string FungusName(int sort, int form) => $"{sort}{form}";

    private static Vector3 Middle((int East, int North) cell, float high) =>
        new((float)((cell.East + 0.5) * LandGrowth.StoneCellMetres), high, (float)((cell.North + 0.5) * LandGrowth.StoneCellMetres));

    private void Drop((Kind Kind, int East, int North) key)
    {
        if (there.Remove(key, out var gone))
        {
            foreach (var bulk in gone)
            {
                bulk.Node.QueueFree();
                bulk.Mesh.Dispose();
            }
        }
    }

    private void PutIn(double mostMs)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.Elapsed.TotalMilliseconds < mostMs && done.TryDequeue(out var next))
        {
            // It may have been left behind while it was made, or be there already.
            if (cells[next.Kind].Take(next.Cell))
            {
                there[(next.Kind, next.Cell.East, next.Cell.North)] = [.. next.Sown.Select(s => Put(next.Kind, s))];
            }
        }
    }

    private Bulk Put(Kind kind, Sown sown)
    {
        var isGrass = kind is Kind.Short or Kind.Tall or Kind.Wires;
        var (near, far) = kind switch
        {
            Kind.Short => (nearForm, shortForm),
            Kind.Tall => (tallForm, tallForm),
            Kind.Wires => (wireForm, wireForm),
            Kind.Fungi or Kind.Combs => (fungi[(sown.Form, false)], fungi[(sown.Form, true)]),
            Kind.Pebbles => (forms[sown.Form + HighlandStone.Coarse], forms[sown.Form + HighlandStone.Coarsest]),
            _ => (forms[sown.Form], forms[sown.Form]),
        };
        var count = sown.Numbers.Length / (isGrass ? HighlandTufts.NumbersEach : HighlandRockGroup.NumbersEach);
        var mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = isGrass, UseCustomData = true, Mesh = far, InstanceCount = count };
        mesh.Buffer = sown.Numbers;
        var instance = new MultiMeshInstance3D
        {
            Multimesh = mesh, Layers = LandLight.LandLayer, MaterialOverride = kind switch { Kind.Short => shortGrass, Kind.Tall or Kind.Wires => tallGrass, Kind.Fungi => fungus, Kind.Combs => combs, Kind.Pebbles => pebbles, _ => stones },
            CastShadow = sown.IsBig ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
        };
        if (kind == Kind.Stones)
        {
            // Small ones are no more than a pixel or two from here on.
            instance.LodBias = PlaceRocks.Detail;
            instance.VisibilityRangeEnd = sown.IsBig ? 0 : quality.Stones * 0.6f;
        }
        else if (kind is not (Kind.Fungi or Kind.Combs))
        {
            const float side = (float)HighlandGrass.CellMetres;
            instance.CustomAabb = new Aabb(sown.At - new Vector3((side / 2) + 0.4f, 2.5f, (side / 2) + 0.4f), new Vector3(side + 0.8f, 5, side + 0.8f));
        }

        node.AddChild(instance);
        var (thins, from, gone) = kind switch
        {
            Kind.Short => (TuftsThin, quality.Blades.Near, quality.Blades.Short),
            Kind.Tall or Kind.Wires => (TuftsThin, quality.Blades.Near, quality.Blades.Tall),
            Kind.Pebbles => (PebblesThin, quality.Pebbles.Near, quality.Pebbles.Gone),
            _ => (0f, 0f, float.PositiveInfinity),
        };
        return new Bulk(instance, mesh, sown.At, count, near, far) { Thins = thins, From = from, Gone = gone, Half = (float)(kind is Kind.Fungi or Kind.Combs or Kind.Stones ? LandGrowth.StoneCellMetres : HighlandGrass.CellMetres) / 2, HasTwoForms = kind is Kind.Fungi or Kind.Combs, Shades = sown.IsBig ? quality.StonesShade : 0, NearForm = kind == Kind.Combs ? quality.CombsNear : NearFormMetres };
    }

    /// <summary>What has been worked out for a cell: the numbers of all of one form.</summary>
    private sealed record Sown(float[] Numbers, string Form, bool IsBig)
    {
        public Vector3 At { get; init; }
    }

    /// <summary>All of one form in one cell, as the engine has it.</summary>
    private sealed record Bulk(MultiMeshInstance3D Node, MultiMesh Mesh, Vector3 At, int Count, Godot.Mesh Near, Godot.Mesh Far)
    {
        private int drawn = -1;
        private bool isNear;
        private bool casts = Node.CastShadow == GeometryInstance3D.ShadowCastingSetting.On;

        /// <summary>By what power they grow fewer with the distance, from where, and where all are gone; 0 where they do not.</summary>
        public float Thins { get; init; }

        public float From { get; init; }

        public float Gone { get; init; }

        /// <summary>So near it has its finer form.</summary>
        public float NearForm { get; init; } = NearFormMetres;

        /// <summary>Half the side of its cell.</summary>
        public float Half { get; init; }

        /// <summary>Whether it has a form for near by even though it does not grow fewer.</summary>
        public bool HasTwoForms { get; init; }

        /// <summary>How far off it still casts a shadow, in metres.</summary>
        public float Shades { get; init; }

        public void LookFrom(Vector3 camera)
        {
            if (Thins <= 0 && !HasTwoForms && Shades <= 0)
            {
                return;
            }

            var off = (camera - At).Abs() - new Vector3(Half, 1, Half);
            var away = new Vector3(Math.Max(off.X, 0), Math.Max(off.Y, 0), Math.Max(off.Z, 0)).Length();
            // As in the shader, for the nearest of them: one more is there, too low to be seen, when it is about to come up.
            var left = Thins <= 0 ? 1 : 1.25f * MathF.Pow(From / Math.Max(away, From), Thins);
            var now = away > Gone ? 0 : Math.Min(Count, (int)(Count * left) + 1);
            if (now != drawn)
            {
                drawn = now;
                Node.Visible = now > 0;
                Mesh.VisibleInstanceCount = now;
            }

            if (casts != away < Shades)
            {
                casts = !casts;
                Node.CastShadow = casts ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            }

            var comesNear = away < NearForm;
            if (comesNear != isNear)
            {
                isNear = comesNear;
                Mesh.Mesh = comesNear ? Near : Far;
            }
        }
    }
}
