using Gametest.Generators;
using Gametest.Logic;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>
/// The one place where the view of the carbine in hands gets its carbine: the parts built from the recipe, in their worn
/// surfaces, and what hands need to know of it. All in the carbine's own coordinates, in metres: x runs forward along the
/// bore, y up and z to the right.
/// </summary>
internal sealed class HandsCarbine : IDisposable
{
    // The project's own setting for how soft shadows are, as in the match: the target's own view asks for a finer one.
    private const string ShadowQualitySetting = "rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality";

    private readonly TargetScene scene = new();
    private IReadOnlyList<TargetPart> parts = [];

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

    /// <summary>Builds the recipe's carbine under the parent, in place of the one before, as used as asked.</summary>
    public void Build(Node parent, CarbineRecipe recipe, Wear wear)
    {
        Drop();
        parts = CarbineTarget.Build(recipe);
        Form = scene.AddTarget(parent, recipe, parts, wear);

        var frozen = CarbineMeasures.Of(recipe);
        static Num.Vector3 At(Point2 p) => new(p.X / 1000f, p.Y / 1000f, 0);
        (Grip, Support) = (At(frozen.GripHand), At(frozen.SupportHand));
        (Butt, SightLine) = (At(frozen.Butt), At(frozen.SightLine));
        var (sin, cos) = MathF.SinCos(Mathf.DegToRad(recipe.GripAngleTenthDeg / 10f));
        GripDown = new Num.Vector3(-sin, -cos, 0);
    }

    /// <summary>Shows the carbine as used as this. Nothing is built again.</summary>
    public void Show(Wear wear)
    {
        if (Form is not null)
        {
            TargetScene.ShowWear(Form, wear);
        }
    }

    /// <summary>
    /// The parts near a point, as triangles for a hand to close on; of the part called <paramref name="only"/> alone when
    /// it is given and there is one.
    /// </summary>
    public IReadOnlyList<Num.Vector3> Near(Num.Vector3 middle, float reach, string? only = null)
    {
        var asked = parts.Where(p => p.Name == only).ToList();
        return [.. (asked.Count > 0 ? asked : parts).SelectMany(p => Rules.Bodies.HandClosing.Near(p.Mesh.Positions, p.Mesh.Indices, middle, reach))];
    }

    /// <summary>Frees the carbine and what it was made of.</summary>
    public void Drop()
    {
        Form?.Free();
        Form = null;
        parts = [];
        scene.DropMeshes();
    }

    public void Dispose()
    {
        Drop();
        scene.Dispose();
    }
}
