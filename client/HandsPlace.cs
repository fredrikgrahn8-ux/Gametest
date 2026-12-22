using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Where the figure with the carbine stands: the game's small-world ground, as the match draws it, and the match's own sky,
/// fog and sun, taken from its scene, at an hour that is chosen.
/// </summary>
internal sealed class HandsPlace : IDisposable
{
    private const string MatchScene = "res://Match.tscn";

    /// <summary>Which way the figure faces, by the match's heading: toward the valley's side, where it rises highest.</summary>
    public const double StartHeading = 120;

    // On the valley's floor, in the world's centimetres. The great ridge itself lies two kilometres off and rises so
    // slowly that nothing is seen of it from here but the horizon.
    private const int StartXCm = -120_000;
    private const int StartZCm = -65_000;

    // The match shares its shadow map evenly over 500 m, so that a figure's shadow is a blot that begins half a step from
    // its feet, and it seems to float. The reach is the same here, but the first part of the map covers these fractions.
    private static readonly (float First, float Second, float Third) ShadowParts = (0.016f, 0.07f, 0.3f);

    // The heights are the same every time: they are worked out once, off the main thread, and kept until the game ends.
    private static Task<byte[]>? heights;

    private readonly Godot.Environment sky;
    private readonly DirectionalLight3D sun;
    private readonly Basis sceneSun;
    private readonly bool sceneShadow;
    private readonly GroundView ground;

    /// <summary>The place in a 3D view of its own; there is no ground before <see cref="Prepare"/> is done.</summary>
    public HandsPlace(Node parent)
    {
        // The match's scene is made but never put in the tree, so that nothing of it runs: only its light is taken.
        var match = GD.Load<PackedScene>(MatchScene).Instantiate();
        try
        {
            sky = (Godot.Environment)match.GetNode<WorldEnvironment>("Environment").Environment.Duplicate();
            sun = match.GetNode<DirectionalLight3D>("Sun");
            match.RemoveChild(sun);
            sun.Owner = null;
        }
        finally
        {
            match.Free();
        }

        (sun.DirectionalShadowSplit1, sun.DirectionalShadowSplit2, sun.DirectionalShadowSplit3) = ShadowParts;
        (sceneSun, sceneShadow) = (sun.Basis, sun.ShadowEnabled);
        parent.AddChild(new WorldEnvironment { Environment = sky });
        parent.AddChild(sun);
        ground = new GroundView { Name = "Ground" };
        parent.AddChild(ground);
    }

    /// <summary>The ground, for the feet.</summary>
    public GroundView Ground => ground;

    /// <summary>The drawn point where the figure starts, its height as the ground is drawn.</summary>
    public Vector3 Start => OnGround(ground.Drawn(StartXCm / 100f, 0, StartZCm / 100f));

    /// <summary>The drawn point on the ground over or under this one.</summary>
    public Vector3 OnGround(Vector3 at) => at with { Y = ground.DrawnSurface(at.X, at.Z).Height };

    /// <summary>The ground, worked out as the match works it out and then given to Terrain3D; false when <paramref name="wanted"/> no longer holds.</summary>
    public async Task<bool> Prepare(Node3D figure, Func<bool> wanted)
    {
        if (!GroundView.Loads)
        {
            throw new InvalidOperationException("Terrain3D did not load, so there is no ground");
        }

        heights ??= Task.Run(() => GroundView.HeightBytes(GroundView.MatchSpacingCm));
        var bytes = await heights;
        if (!wanted())
        {
            return false;
        }

        ground.Import(bytes, GroundView.MatchSpacingCm, figure, vertexGrid: false);
        return true;
    }

    /// <summary>The light of a time of day, as the match sets it in clear weather.</summary>
    public void ShowTime(uint dayMs)
    {
        var light = DayLight.At(dayMs);
        var r = DayLight.SunTurn(light.ElevationDegrees, light.AzimuthDegrees);
        var turn = new Basis(
            new Vector3((float)r[0], (float)r[3], (float)r[6]),
            new Vector3((float)r[1], (float)r[4], (float)r[7]),
            new Vector3((float)r[2], (float)r[5], (float)r[8]));
        sun.Basis = turn * sceneSun;
        sun.LightColor = new Color(light.Sun.Red, light.Sun.Green, light.Sun.Blue);
        sun.LightEnergy = light.SunEnergy;
        sun.ShadowEnabled = light.SunShines && sceneShadow;
        sky.AmbientLightEnergy = light.AmbientEnergy;
        sky.BackgroundEnergyMultiplier = light.BackgroundEnergy;
        sky.AmbientLightSkyContribution = light.SkyShare;
        sky.AmbientLightColor = new Color(DayLight.AmbientColour.Red, DayLight.AmbientColour.Green, DayLight.AmbientColour.Blue);
        sky.FogLightEnergy = light.FogEnergy;
    }

    public void Dispose() => sky.Dispose();
}
