using Gametest.Generators;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>How much of the highland the match draws in one of its looks.</summary>
/// <param name="Air">Light, shadows and edges.</param>
internal sealed record LandQuality(PlaceAir Air)
{
    /// <summary>How close the grass is sown.</summary>
    public LandRichness Grass { get; init; } = new(0.2, 0.62);

    /// <summary>From where tufts are taken away, and where the last of the short and of the tall sort is gone, in metres.</summary>
    public (float Near, float Short, float Tall) Blades { get; init; } = (5.5f, 24, 48);

    /// <summary>The same of the gravel at one's feet.</summary>
    public (float Near, float Gone) Pebbles { get; init; } = (3, 14);

    /// <summary>How far off stones are laid, in metres.</summary>
    public float Stones { get; init; } = 96;

    /// <summary>How far off what grows without leaves is seen, in metres.</summary>
    public float Fungi { get; init; } = 34;

    /// <summary>The same of the wind combs, that stand in rows.</summary>
    public float Combs { get; init; } = 64;

    /// <summary>How far off they still have all their ribs and threads, in metres.</summary>
    public float CombsNear { get; init; } = 5;

    /// <summary>From one to the next of the stiff stems that stand in the place of grass here and there, in metres.</summary>
    public double WireStep { get; init; } = 0.6;

    /// <summary>How far the sun's shadows reach.</summary>
    public float Shadows { get; init; } = 130;

    /// <summary>Whether they are drawn in four parts, each finer than the next, or in two.</summary>
    public bool FourShadows { get; init; } = true;

    /// <summary>How far off a stone still casts one, in metres.</summary>
    public float StonesShade { get; init; } = float.PositiveInfinity;

    /// <summary>Whether what is brighter than the eye bears, as the sun and a lamp in the dusk, spreads a little.</summary>
    public bool Glows { get; init; }

    /// <summary>How many drops are in the air round the camera when it rains.</summary>
    public int Drops { get; init; } = 7_000;

    /// <summary>What a look is drawn with; the old look is not drawn by this at all.</summary>
    public static LandQuality Of(LandLook look) => look switch
    {
        LandLook.Cheap => new(PlaceAir.All[0]) { Blades = (4.5f, 18, 30), Stones = 72, Fungi = 26, Combs = 48, WireStep = 0.7, Drops = 3_000, Shadows = 60, FourShadows = false, StonesShade = 25 },
        LandLook.Middle => new(PlaceAir.All[1] with { Scale = 0.76f }) { Blades = (5, 21, 40), Stones = 84, Drops = 4_500, Shadows = 70, FourShadows = false, StonesShade = 40 },
        _ => new(new PlaceAir("rich") { Contacts = true, Shadows = RenderingServer.ShadowQuality.SoftHigh, ShadowPoints = 6144, Edges = Viewport.Msaa.Msaa4X })
        {
            Grass = new(0.145, 0.5), Blades = (8, 40, 84), Pebbles = (4.5f, 22), Stones = 150, Fungi = 58, Combs = 125, CombsNear = 16, WireStep = 0.42, Drops = 14_000, Shadows = 190, Glows = true,
        },
    };
}
