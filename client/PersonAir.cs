using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What is round a person and not of the body: the shade that each foot has on the ground under it, the breath in cold air, and the flame before the torch.
/// </summary>
internal sealed partial class PersonAir : Node3D
{
    // Farther off than this nobody sees them.
    private const float SeenMetres = 26;

    private static readonly StringName Gone = "gone";
    private static readonly StringName Thick = "thick";
    private static readonly StringName Wide = "wide";
    private static GradientTexture2D? shade;
    private static ShaderMaterial? mist;
    private static StandardMaterial3D? glow;
    private static StandardMaterial3D? spark;

    private readonly Decal[] soles;
    private readonly MeshInstance3D breath;
    private readonly Breath cloud = new();
    private readonly float chance;
    private readonly Node3D flame = new() { Name = "Flame", TopLevel = true, Visible = false };
    private readonly OmniLight3D light = new() { LightColor = new Color(1f, 0.72f, 0.42f), OmniRange = 4.5f, OmniAttenuation = 1.6f, Position = new Vector3(0, 0, -0.1f) };
    private readonly CpuParticles3D sparks = new()
    {
        Name = "Sparks", TopLevel = true, Emitting = false, Amount = 36, Lifetime = 0.7, LocalCoords = false, Spread = 38, InitialVelocityMin = 0.8f, InitialVelocityMax = 2.6f, Gravity = new Vector3(0, -9.8f, 0), ScaleAmountMin = 0.4f, ScaleAmountMax = 1,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = SeenMetres,
    };
    private double breathes;
    private float strength;
    private double burns;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public PersonAir() => (soles, breath) = ([], new MeshInstance3D());

    /// <summary>All of it under a node that stands where the person does.</summary>
    /// <param name="parent">The node.</param>
    /// <param name="chance">What tells one from another, 0 to 1.</param>
    public PersonAir(Node3D parent, float chance)
    {
        Name = "Air";
        parent.AddChild(this);
        this.chance = chance;
        breathes = chance;
        shade ??= new GradientTexture2D
        {
            Gradient = new Gradient { Offsets = [0, 0.35f, 0.7f, 1], Colors = [new Color(0, 0, 0, 0.62f), new Color(0, 0, 0, 0.44f), new Color(0, 0, 0, 0.13f), new Color(0, 0, 0, 0)] },
            Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1, 0.5f), Width = 64, Height = 64,
        };
        soles = [NewSole("LeftShade"), NewSole("RightShade")];
        foreach (var sole in soles)
        {
            AddChild(sole);
        }

        mist ??= new ShaderMaterial { Shader = WornSurfaces.ShaderAt("res://materials/person_breath.gdshader") };
        breath = new MeshInstance3D
        {
            Name = "Breath", TopLevel = true, Visible = false, Mesh = new QuadMesh(), MaterialOverride = mist, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd = SeenMetres,
        };
        AddChild(breath);
        breath.SetInstanceShaderParameter("seed", chance);

        // Made now, and seen when it burns: the engine makes ready beside the frames what is there already.
        glow ??= Shining(new Color(12f, 10f, 7.5f));
        spark ??= Shining(new Color(5f, 2.4f, 0.7f));
        flame.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.011f, Height = 0.075f, RadialSegments = 8, Rings = 4 }, MaterialOverride = glow, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, RotationDegrees = new Vector3(90, 0, 0) });
        flame.AddChild(light);
        sparks.Mesh = new SphereMesh { Radius = 0.0035f, Height = 0.007f, RadialSegments = 4, Rings = 2 };
        sparks.MaterialOverride = spark;
        AddChild(flame);
        AddChild(sparks);
    }

    /// <summary>The shade under each foot: less of it when the foot is lifted.</summary>
    public void Stand(Stance stance, Vector3 ahead, bool isSeen)
    {
        for (var i = 0; i < soles.Length; i++)
        {
            var (at, up, high) = stance.Soles[i];
            soles[i].Visible = isSeen && up != Vector3.Zero;
            if (soles[i].Visible)
            {
                var along = (ahead - (ahead.Dot(up) * up)).Normalized();
                // The ankle is behind the middle of the foot.
                soles[i].GlobalTransform = new Transform3D(new Basis(up.Cross(along), up, along), at + (0.055f * along));
                soles[i].AlbedoMix = Math.Clamp(1 - ((high - 0.09f) / 0.16f), 0, 1);
            }
        }
    }

    /// <summary>One moment more of breathing.</summary>
    /// <param name="mouth">The mouth, in the world.</param>
    /// <param name="ahead">Which way the face is.</param>
    /// <param name="cloth">How far before the lips the front of what covers them is, in metres; 0 where the mouth is bare.</param>
    /// <param name="cold">How cold the air is, 0 to 1.</param>
    /// <param name="effort">How hard one breathes, 0 to 1.</param>
    /// <param name="wind">The wind, in metres a second.</param>
    /// <param name="delta">The time.</param>
    public void Breathe(Vector3 mouth, Vector3 ahead, float cloth, float cold, double effort, Vector3 wind, double delta)
    {
        var before = PersonBearing.BreathOut(breathes);
        breathes += delta / PersonBearing.BreathSeconds(effort);
        var (from, to, takes) = (ToRules(mouth), ToRules(ahead), ToRules(wind));
        if (before <= 0 && PersonBearing.BreathOut(breathes) > 0 && cold > 0.05f)
        {
            strength = cold * (0.34f + (0.2f * (float)effort));
            cloud.Leave(from, to, cloth);
        }

        cloud.Go(from, to, takes, delta);
        breath.Visible = cloud.Share > 0;
        if (breath.Visible)
        {
            breath.GlobalPosition = new Vector3(cloud.At.X, cloud.At.Y, cloud.At.Z);
            breath.SetInstanceShaderParameter(Gone, (float)cloud.Gone);
            breath.SetInstanceShaderParameter(Wide, 2 * (float)cloud.Radius);
            breath.SetInstanceShaderParameter(Thick, strength * (float)cloud.Share);
        }
    }

    /// <summary>The torch's flame while it cuts; the light of it is on what is near, and never quite still.</summary>
    public void Burn(Vector3 at, Vector3 along, bool isOn, double delta)
    {
        flame.Visible = isOn;
        sparks.Emitting = isOn;
        if (!isOn)
        {
            return;
        }

        burns += delta;
        flame.GlobalTransform = new Transform3D(Basis.LookingAt(along, Math.Abs(along.Y) > 0.95f ? Vector3.Right : Vector3.Up), at);
        var t = (float)burns + (chance * 10);
        light.LightEnergy = 1.5f + (0.35f * Mathf.Sin(t * 31)) + (0.3f * Mathf.Sin(t * 47.3f)) + (0.2f * Mathf.Sin(t * 13.1f));
        sparks.GlobalPosition = at;
        sparks.Direction = (-along + (0.9f * Vector3.Down)).Normalized();
    }

    private static System.Numerics.Vector3 ToRules(Vector3 v) => new(v.X, v.Y, v.Z);

    private static StandardMaterial3D Shining(Color colour) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = colour };

    private static Decal NewSole(string name) => new()
    {
        Name = name, TopLevel = true, Size = new Vector3(0.2f, 0.22f, 0.4f), TextureAlbedo = shade, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = SeenMetres * 0.6f, DistanceFadeLength = SeenMetres * 0.4f,
        UpperFade = 0.5f, LowerFade = 0.5f,
    };
}
