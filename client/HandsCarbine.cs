using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The one place where the view of the carbine in hands gets its carbine: any mix of the library's parts in the recipe's
/// measures, in its worn surfaces, and what hands need to know of it.
/// </summary>
internal sealed class HandsCarbine : IDisposable
{
    // The project's own setting for how soft shadows are, as in the match: the target's own view asks for a finer one.
    private const string ShadowQualitySetting = "rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality";

    private readonly TargetScene scene = new();

    public HandsCarbine() => RenderingServer.DirectionalSoftShadowFilterSetQuality(
        (RenderingServer.ShadowQuality)ProjectSettings.GetSettingWithOverride(ShadowQualitySetting).AsInt32());

    /// <summary>The carbine's node; null before the first is shown.</summary>
    public Node3D? Form { get; private set; }

    /// <summary>What hands need to know of the one that is shown.</summary>
    public HeldForm? Held { get; private set; }

    /// <summary>How many triangles it has.</summary>
    public int Triangles { get; private set; }

    /// <summary>Works out the mix's carbine and what hands need to know of it. Any thread can do it.</summary>
    public static (WornForm Form, HeldForm Held) WorkOut(CarbineRecipe recipe, CarbineMix mix)
    {
        var form = WornForm.Of(recipe, mix);
        return (form, new HeldForm(form.Parts, recipe, mix));
    }

    /// <summary>Shows a carbine that has been worked out under the parent, in place of the one before, as used as asked.</summary>
    public void Put(Node parent, (WornForm Form, HeldForm Held) made, Wear wear)
    {
        Drop();
        Form = scene.AddTarget(parent, made.Form, wear);
        Held = made.Held;
        Triangles = made.Form.Parts.Sum(p => p.Mesh.Indices.Length / 3);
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

    /// <summary>Frees the carbine and what it was made of.</summary>
    public void Drop()
    {
        if (Form is not null)
        {
            scene.Remove(Form);
        }

        (Form, Held) = (null, null);
    }

    public void Dispose()
    {
        Drop();
        scene.Dispose();
    }
}
