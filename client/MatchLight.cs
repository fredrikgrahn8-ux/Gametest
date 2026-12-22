using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The match's own sky, fog and sun, taken from its scene, in one of the bench's 3D views, at an hour that is chosen. How the sun's shadow is
/// drawn is the view's own business.
/// </summary>
internal sealed class MatchLight : IDisposable
{
    private const string MatchScene = "res://Match.tscn";

    private readonly Godot.Environment sky;
    private readonly Basis sceneSun;
    private readonly bool sceneShadow;

    /// <summary>The light in this view.</summary>
    public MatchLight(Node parent)
    {
        // The match's scene is made but never put in the tree, so that nothing of it runs: only its light is taken.
        var match = GD.Load<PackedScene>(MatchScene).Instantiate();
        try
        {
            sky = (Godot.Environment)match.GetNode<WorldEnvironment>("Environment").Environment.Duplicate();
            Sun = match.GetNode<DirectionalLight3D>("Sun");
            match.RemoveChild(Sun);
            Sun.Owner = null;
        }
        finally
        {
            match.Free();
        }

        (sceneSun, sceneShadow) = (Sun.Basis, Sun.ShadowEnabled);
        Air = new WorldEnvironment { Environment = sky };
        parent.AddChild(Air);
        parent.AddChild(Sun);
    }

    /// <summary>What shows the match's own sky and fog, until a view gives it others.</summary>
    public WorldEnvironment Air { get; }

    /// <summary>The sun; it is the view's.</summary>
    public DirectionalLight3D Sun { get; }

    /// <summary>The light of a time of day, as the match sets it in clear weather.</summary>
    public void ShowTime(uint dayMs)
    {
        var light = DayLight.At(dayMs);
        var r = DayLight.SunTurn(light.ElevationDegrees, light.AzimuthDegrees);
        var turn = new Basis(
            new Vector3((float)r[0], (float)r[3], (float)r[6]),
            new Vector3((float)r[1], (float)r[4], (float)r[7]),
            new Vector3((float)r[2], (float)r[5], (float)r[8]));
        Sun.Basis = turn * sceneSun;
        Sun.LightColor = new Color(light.Sun.Red, light.Sun.Green, light.Sun.Blue);
        Sun.LightEnergy = light.SunEnergy;
        Sun.ShadowEnabled = light.SunShines && sceneShadow;
        sky.AmbientLightEnergy = light.AmbientEnergy;
        sky.BackgroundEnergyMultiplier = light.BackgroundEnergy;
        sky.AmbientLightSkyContribution = light.SkyShare;
        sky.AmbientLightColor = new Color(DayLight.AmbientColour.Red, DayLight.AmbientColour.Green, DayLight.AmbientColour.Blue);
        sky.FogLightEnergy = light.FogEnergy;
    }

    public void Dispose() => sky.Dispose();
}
