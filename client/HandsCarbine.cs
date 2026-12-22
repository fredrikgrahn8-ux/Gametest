using Gametest.Generators;
using Gametest.Logic;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>
/// The one place where the view of the carbine in hands gets its carbine: any mix of the library's parts in the recipe's
/// measures, in its worn surfaces, and what hands need to know of it. All in the carbine's own coordinates, in metres: x runs forward along the
/// bore, y up and z to the right.
/// </summary>
internal sealed class HandsCarbine : IDisposable
{
    // The project's own setting for how soft shadows are, as in the match: the target's own view asks for a finer one.
    private const string ShadowQualitySetting = "rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality";

    private readonly TargetScene scene = new();
    private IReadOnlyList<TargetPart> parts = [];
    private (Num.Vector3 Least, Num.Vector3 Most)[] boxes = [];

    public HandsCarbine() => RenderingServer.DirectionalSoftShadowFilterSetQuality(
        (RenderingServer.ShadowQuality)ProjectSettings.GetSettingWithOverride(ShadowQualitySetting).AsInt32());

    /// <summary>The carbine's node; null before the first build.</summary>
    public Node3D? Form { get; private set; }

    /// <summary>The frozen point that the shooting hand holds: in the middle of the grip.</summary>
    public Num.Vector3 Grip { get; private set; }

    /// <summary>The frozen point that the other hand holds: on the handguard's underside.</summary>
    public Num.Vector3 Support { get; private set; }

    /// <summary>The frozen butt: the rear of the stock, at the height of the bore.</summary>
    public Num.Vector3 Butt { get; private set; }

    /// <summary>The frozen point on the sight's line, over the middle of the receiver.</summary>
    public Num.Vector3 SightLine { get; private set; }

    /// <summary>The way down along the grip, a unit vector.</summary>
    public Num.Vector3 GripDown { get; private set; }

    /// <summary>How many triangles it has.</summary>
    public int Triangles => parts.Sum(p => p.Mesh.Indices.Length / 3);

    /// <summary>The lower and the upper end of what lies against the shoulder, over the bore.</summary>
    public (float Lower, float Upper) ButtEnds { get; private set; }

    /// <summary>The rear end of the sight: how far forward it is.</summary>
    public float SightRear { get; private set; }

    /// <summary>How near that the eye comes at the nearest.</summary>
    public float EyeRelief { get; private set; }

    /// <summary>How a body takes hold of a weapon of this frame.</summary>
    public WeaponHandling Handling { get; private set; } = WeaponHandling.Usual;

    /// <summary>Builds the mix's carbine under the parent, in place of the one before, as used as asked.</summary>
    public void Build(Node parent, CarbineRecipe recipe, CarbineMix mix, Wear wear)
    {
        var form = WornForm.Of(recipe, mix);
        Drop();
        Form = scene.AddTarget(parent, form, wear);
        parts = form.Parts;

        var size = mix.Frame.Range.As(recipe);
        var frozen = mix.Frame.Layout(size).Measures;
        static Num.Vector3 At(Point2 p) => new(p.X / 1000f, p.Y / 1000f, 0);
        (Grip, Support) = (At(frozen.GripHand), At(frozen.SupportHand));
        (Butt, SightLine) = (At(frozen.Butt), At(frozen.SightLine));
        var (sin, cos) = MathF.SinCos(Mathf.DegToRad(size.GripAngleTenthDeg / 10f));
        GripDown = new Num.Vector3(-sin, -cos, 0);

        EyeRelief = (float)mix.Parts[CarbineSlot.Sight].EyeRelief / 1000;
        Handling = mix.Frame.Handling;

        // Read off the form, so that a stock or a sight that nobody has thought of yet is met where it is.
        const float plate = 0.012f;
        const float beside = 0.012f;
        var each = parts.Select(p => p.Mesh.Positions.Chunk(3).Select(at => new Num.Vector3(at[0], at[1], at[2])).ToList()).ToList();
        boxes = [.. each.Select(of => (of.Aggregate(Num.Vector3.Min), of.Aggregate(Num.Vector3.Max)))];
        var points = each.SelectMany(p => p).ToList();
        var butt = points.Where(p => p.X < Butt.X + plate).Select(p => p.Y).DefaultIfEmpty(0).ToList();
        ButtEnds = (butt.Min(), butt.Max());
        SightRear = points.Where(p => p.Y > SightLine.Y - beside).Select(p => p.X).DefaultIfEmpty(SightLine.X).Min();
    }

    /// <summary>Shows the carbine in the mix's finish. Nothing is built again.</summary>
    public void Paint(CarbineRecipe recipe, CarbineMix mix)
    {
        if (Form is not null)
        {
            scene.Paint(Form, recipe, mix);
        }
    }

    /// <summary>Shows the carbine as used as this. Nothing is built again.</summary>
    public void Show(Wear wear)
    {
        if (Form is not null)
        {
            TargetScene.ShowWear(Form, wear);
        }
    }

    /// <summary>Whether a point is within one of the parts.</summary>
    public bool IsWithin(Num.Vector3 point)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            var (least, most) = boxes[i];
            if (point == Num.Vector3.Clamp(point, least, most) && Rules.Bodies.HandClosing.IsWithin(point, parts[i].Mesh.Positions, parts[i].Mesh.Indices))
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
    public IReadOnlyList<Num.Vector3> Near(Num.Vector3 middle, float reach, string? only = null, string? but = null)
    {
        var asked = parts.Where(p => p.Name == only || (but is not null && p.Name != but)).ToList();
        return [.. (asked.Count > 0 ? asked : parts).SelectMany(p => Rules.Bodies.HandClosing.Near(p.Mesh.Positions, p.Mesh.Indices, middle, reach))];
    }

    /// <summary>Frees the carbine and what it was made of.</summary>
    public void Drop()
    {
        if (Form is not null)
        {
            scene.Remove(Form);
        }

        Form = null;
        parts = [];
    }

    public void Dispose()
    {
        Drop();
        scene.Dispose();
    }
}
