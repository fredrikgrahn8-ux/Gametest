using Gametest.Generators;
using Gametest.Logic;
using Gametest.Rules.Bodies;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>
/// What hands need to know of one carbine: its bodies as triangles to feel for, and the points where it is held. All in the
/// carbine's own coordinates, in metres: x runs forward along the bore, y up and z to the right. It never changes and has nothing
/// of the engine in it, so a hold can be worked out from it on any thread.
/// </summary>
internal sealed class HeldForm
{
    private readonly IReadOnlyList<TargetPart> parts;
    private readonly (Num.Vector3 Least, Num.Vector3 Most)[] boxes;

    /// <summary>Reads the carbine of these bodies, which are the recipe's.</summary>
    public HeldForm(IReadOnlyList<TargetPart> parts, CarbineRecipe recipe, CarbineMix mix)
    {
        this.parts = parts;
        var size = mix.Frame.Range.As(recipe);
        var layout = mix.Frame.Layout(size);
        var frozen = layout.Measures;
        EyeRelief = (float)mix.Parts[CarbineSlot.Sight].EyeRelief / 1000;
        var held = new CarbineFit(mix.Frame, size).Held(mix.Parts);
        Handling = held with { GripLower = held.GripLower + ((float)mix.Parts[CarbineSlot.Grip].HeldLower / 1000) };
        static Num.Vector3 At(Point2 p) => new(p.X / 1000f, p.Y / 1000f, 0);
        (Grip, Support) = (At(frozen.GripHand), At(frozen.SupportHand));
        (Butt, SightLine) = (At(frozen.Butt), At(frozen.SightLine));
        var (sin, cos) = MathF.SinCos(Godot.Mathf.DegToRad((float)(mix.Parts[CarbineSlot.Grip].Leans?.Invoke(layout) ?? size.GripAngleTenthDeg / 10.0)));
        GripDown = new Num.Vector3(-sin, -cos, 0);

        // Read off the form, so that a stock or a sight that nobody has thought of yet is met where it is.
        const float plate = 0.012f;
        const float beside = 0.012f;
        var each = parts.Select(p => p.Mesh.Positions.Chunk(3).Select(at => new Num.Vector3(at[0], at[1], at[2])).ToList()).ToList();
        boxes = [.. each.Select(of => (of.Aggregate(Num.Vector3.Min), of.Aggregate(Num.Vector3.Max)))];
        var points = each.SelectMany(p => p).ToList();
        var butt = points.Where(p => p.X < Butt.X + plate).Select(p => p.Y).DefaultIfEmpty(0).ToList();
        ButtEnds = (butt.Min(), butt.Max());
        SightRear = points.Where(p => p.Y > SightLine.Y - beside).Select(p => p.X).DefaultIfEmpty(SightLine.X).Min();
        Muzzle = points.Max(p => p.X);
    }

    /// <summary>How near that the eye comes at the nearest.</summary>
    public float EyeRelief { get; }

    /// <summary>How a body takes hold of a weapon of this frame with these parts.</summary>
    public WeaponHandling Handling { get; }

    /// <summary>The frozen point that the shooting hand holds: in the middle of the grip.</summary>
    public Num.Vector3 Grip { get; }

    /// <summary>The frozen point that the other hand holds: on the handguard's underside.</summary>
    public Num.Vector3 Support { get; }

    /// <summary>The frozen butt: the rear of the stock, at the height of the bore.</summary>
    public Num.Vector3 Butt { get; }

    /// <summary>The frozen point on the sight's line, over the middle of the receiver.</summary>
    public Num.Vector3 SightLine { get; }

    /// <summary>The way down along the grip, a unit vector.</summary>
    public Num.Vector3 GripDown { get; }

    /// <summary>The lower and the upper end of what lies against the shoulder, over the bore.</summary>
    public (float Lower, float Upper) ButtEnds { get; }

    /// <summary>The rear end of the sight: how far forward it is.</summary>
    public float SightRear { get; }

    /// <summary>The foremost end: how far forward it is.</summary>
    public float Muzzle { get; }

    /// <summary>Points on what is behind <paramref name="ahead"/> on the bore, no two of them in the same cube of <paramref name="apart"/> metres.</summary>
    public IReadOnlyList<Num.Vector3> PointsBehind(float ahead, float apart)
    {
        var found = new Dictionary<(int, int, int), Num.Vector3>();
        foreach (var mesh in parts.Select(p => p.Mesh))
        {
            Num.Vector3 Corner(int i) => new(mesh.Positions[mesh.Indices[i] * 3], mesh.Positions[(mesh.Indices[i] * 3) + 1], mesh.Positions[(mesh.Indices[i] * 3) + 2]);
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var (a, b, c) = (Corner(i), Corner(i + 1), Corner(i + 2));
                var steps = Math.Max(1, (int)MathF.Ceiling(Math.Max((b - a).Length(), (c - a).Length()) / apart));
                foreach (var at in from u in Enumerable.Range(0, steps + 1) from v in Enumerable.Range(0, steps + 1 - u) select a + (((b - a) * u) + ((c - a) * v)) / steps)
                {
                    if (at.X < ahead)
                    {
                        found.TryAdd(((int)MathF.Floor(at.X / apart), (int)MathF.Floor(at.Y / apart), (int)MathF.Floor(at.Z / apart)), at);
                    }
                }
            }
        }

        return [.. found.Values];
    }

    /// <summary>The triangles that have a corner behind <paramref name="ahead"/> on the bore, three corners each and counter-clockwise from outside, and which of the weapon's bodies each is of.</summary>
    public (IReadOnlyList<Num.Vector3> Corners, IReadOnlyList<int> Bodies) TrianglesBehind(float ahead)
    {
        var (corners, bodies) = (new List<Num.Vector3>(), new List<int>());
        for (var body = 0; body < parts.Count; body++)
        {
            var mesh = parts[body].Mesh;
            foreach (var three in mesh.Indices.Select(i => new Num.Vector3(mesh.Positions[i * 3], mesh.Positions[(i * 3) + 1], mesh.Positions[(i * 3) + 2])).Chunk(3).Where(t => t.Any(c => c.X < ahead)))
            {
                corners.AddRange(three);
                bodies.Add(body);
            }
        }

        return (corners, bodies);
    }

    /// <summary>Whether a point is within one of the parts.</summary>
    public bool IsWithin(Num.Vector3 point)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            var (least, most) = boxes[i];
            if (point == Num.Vector3.Clamp(point, least, most) && HandClosing.IsWithin(point, parts[i].Mesh.Positions, parts[i].Mesh.Indices))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The parts near a point, as triangles for a hand to close on; of the part called <paramref name="only"/> alone when
    /// it is given and there is one, and never of the one called <paramref name="but"/>.
    /// </summary>
    public FeltForm Near(Num.Vector3 middle, float reach, string? only = null, string? but = null)
    {
        var asked = parts.Where(p => p.Name == only || (but is not null && p.Name != but)).ToList();
        return new((asked.Count > 0 ? asked : parts).SelectMany(p => HandClosing.Near(p.Mesh.Positions, p.Mesh.Indices, middle, reach)));
    }
}
