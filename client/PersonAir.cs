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
    private const double BreathLasts = 1.2;

    // The breath's width when it is largest.
    private const float BreathMetres = 0.36f;

    private static readonly StringName Gone = "gone";
    private static readonly StringName Thick = "thick";
    private static GradientTexture2D? shade;
    private static ShaderMaterial? mist;
    private static StandardMaterial3D? glow;

    private readonly Decal[] soles;
    private readonly MeshInstance3D breath;
    private readonly float chance;
    private Node3D? flame;
    private OmniLight3D? light;
    private CpuParticles3D? sparks;
    private double breathes;
    private double since = BreathLasts;
    private float strength;
    private Vector3 moves;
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
            Name = "Breath", TopLevel = true, Visible = false, Mesh = new QuadMesh { Size = BreathMetres * Vector2.One }, MaterialOverride = mist, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd = SeenMetres,
        };
        AddChild(breath);
        breath.SetInstanceShaderParameter("seed", chance);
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
    /// <param name="cold">How cold the air is, 0 to 1.</param>
    /// <param name="effort">How hard one breathes, 0 to 1.</param>
    /// <param name="wind">The wind, in metres a second.</param>
    /// <param name="delta">The time.</param>
    public void Breathe(Vector3 mouth, Vector3 ahead, float cold, double effort, Vector3 wind, double delta)
    {
        var before = PersonBearing.BreathOut(breathes);
        breathes += delta / PersonBearing.BreathSeconds(effort);
        since += delta;
        if (before <= 0 && PersonBearing.BreathOut(breathes) > 0 && cold > 0.05f)
        {
            (since, strength) = (0, cold * (0.42f + (0.25f * (float)effort)));
            moves = (0.42f * ahead) + new Vector3(0, 0.06f, 0);
            breath.GlobalPosition = mouth + (0.04f * ahead);
        }

        breath.Visible = since < BreathLasts;
        if (breath.Visible)
        {
            moves = moves.Lerp((0.22f * wind) + new Vector3(0, 0.1f, 0), 1 - Mathf.Exp(-1.8f * (float)delta));
            breath.GlobalPosition += (float)delta * moves;
            breath.SetInstanceShaderParameter(Gone, (float)(since / BreathLasts));
            breath.SetInstanceShaderParameter(Thick, strength);
        }
    }

    /// <summary>The torch's flame while it cuts; the light of it is on what is near, and never quite still.</summary>
    public void Burn(Vector3 at, Vector3 along, bool isOn, double delta)
    {
        if (!isOn)
        {
            flame?.Visible = false;
            if (sparks is not null)
            {
                sparks.Emitting = false;
            }

            return;
        }

        if (flame is null)
        {
            glow ??= new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(12f, 10f, 7.5f) };
            flame = new Node3D { Name = "Flame", TopLevel = true };
            flame.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.011f, Height = 0.075f, RadialSegments = 8, Rings = 4 }, MaterialOverride = glow, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, RotationDegrees = new Vector3(90, 0, 0) });
            light = new OmniLight3D { LightColor = new Color(1f, 0.72f, 0.42f), OmniRange = 4.5f, OmniAttenuation = 1.6f, Position = new Vector3(0, 0, -0.1f) };
            flame.AddChild(light);
            sparks = new CpuParticles3D
            {
                Name = "Sparks", TopLevel = true, Amount = 36, Lifetime = 0.7, LocalCoords = false, Spread = 38, InitialVelocityMin = 0.8f, InitialVelocityMax = 2.6f, Gravity = new Vector3(0, -9.8f, 0), ScaleAmountMin = 0.4f, ScaleAmountMax = 1,
                Mesh = new SphereMesh { Radius = 0.0035f, Height = 0.007f, RadialSegments = 4, Rings = 2 }, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(5f, 2.4f, 0.7f) },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = SeenMetres,
            };
            AddChild(flame);
            AddChild(sparks);
        }

        burns += delta;
        flame.Visible = true;
        flame.GlobalTransform = new Transform3D(Basis.LookingAt(along, Math.Abs(along.Y) > 0.95f ? Vector3.Right : Vector3.Up), at);
        var t = (float)burns + (chance * 10);
        light!.LightEnergy = 1.5f + (0.35f * Mathf.Sin(t * 31)) + (0.3f * Mathf.Sin(t * 47.3f)) + (0.2f * Mathf.Sin(t * 13.1f));
        sparks!.GlobalPosition = at;
        sparks.Direction = (-along + (0.9f * Vector3.Down)).Normalized();
        sparks.Emitting = true;
    }

    private static Decal NewSole(string name) => new()
    {
        Name = name, TopLevel = true, Size = new Vector3(0.2f, 0.22f, 0.4f), TextureAlbedo = shade, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = SeenMetres * 0.6f, DistanceFadeLength = SeenMetres * 0.4f,
        UpperFade = 0.5f, LowerFade = 0.5f,
    };
}
