using Godot;

namespace Gametest.Client;

/// <summary>The engine's own settings for shadows, edges and what lies close together, which are the whole program's: whoever changes them for a while gives them back.</summary>
internal static class LightSettings
{
    private const string ShadowSettings = "rendering/lights_and_shadows/directional_shadow/";
    private const string ContactSettings = "rendering/environment/ssao/";
    private const string EdgeSettings = "rendering/anti_aliasing/quality/";

    // The project's, before anybody has said otherwise.
    private static readonly Viewport.Msaa edgesAtFirst = (Viewport.Msaa)ProjectSettings.GetSettingWithOverride(EdgeSettings + "msaa_3d").AsInt32();

    // With this the line above is read before anything here is done, and not when somebody first asks for it: that may be after WillHave.
    static LightSettings()
    {
    }

    /// <summary>
    /// Tells the engine beforehand how many points each edge is to have. What it makes ready beside the frames it makes for the number that the project's settings say, and not for the view's own; with another number there all of it would be
    /// made once more when it is drawn, and the picture stand still meanwhile. Only the running program is told, and no view is changed by it.
    /// </summary>
    public static void WillHave(Viewport.Msaa edges) => ProjectSettings.SetSetting(EdgeSettings + "msaa_3d", (int)edges);

    /// <summary>Draws a view as this says.</summary>
    /// <param name="view">The view.</param>
    /// <param name="air">Its air, which has the darkening between things that lie close.</param>
    /// <param name="setting">How.</param>
    public static void Use(Viewport view, Godot.Environment air, PlaceAir setting)
    {
        air.SsaoEnabled = setting.Contacts;
        // Half the picture's size, and few samples: it is soft all the same. The other means that the engine has for light between things were tried
        // and left out: they cost from a half to more than all of the rest of the frame here, and out of doors the sky's own underside does as well.
        RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Low, true, 0.5f, 2, 40, 90);
        RenderingServer.DirectionalShadowAtlasSetSize(setting.ShadowPoints, true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(setting.Shadows);
        WillHave(setting.Edges);
        view.Msaa3D = setting.Edges;
        view.ScreenSpaceAA = setting.Edges == Viewport.Msaa.Disabled ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled;
        view.Scaling3DScale = setting.Scale;
    }

    /// <summary>Shares a sun's shadow map out: so far it goes, and so far each of its parts but the first.</summary>
    /// <param name="sun">The sun.</param>
    /// <param name="metres">How far.</param>
    /// <param name="nextPart">Where the third part begins.</param>
    /// <param name="thirdPart">Where the fourth begins.</param>
    /// <param name="inFour">Whether it is in four parts; or in two, the first and all the rest, for which everything is drawn half as many times.</param>
    public static void Reach(DirectionalLight3D sun, float metres, float nextPart, float thirdPart, bool inFour = true)
    {
        sun.DirectionalShadowMode = inFour ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits;
        sun.DirectionalShadowMaxDistance = metres;
        sun.DirectionalShadowSplit2 = nextPart / metres;
        sun.DirectionalShadowSplit3 = thirdPart / metres;
        sun.DirectionalShadowBlendSplits = false;
        sun.DirectionalShadowFadeStart = 0.85f;
        (sun.ShadowBias, sun.ShadowNormalBias, sun.ShadowBlur) = (0.05f, 1.6f, 1f);
    }

    /// <summary>All of the program's settings are the project's again.</summary>
    public static void GiveBack()
    {
        RenderingServer.DirectionalShadowAtlasSetSize(Number(ShadowSettings + "size"), Given(ShadowSettings + "16_bits").AsBool());
        RenderingServer.DirectionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)Number(ShadowSettings + "soft_shadow_filter_quality"));
        RenderingServer.EnvironmentSetSsaoQuality((RenderingServer.EnvironmentSsaoQuality)Number(ContactSettings + "quality"), Given(ContactSettings + "half_size").AsBool(),
            Share(ContactSettings + "adaptive_target"), Number(ContactSettings + "blur_passes"), Share(ContactSettings + "fadeout_from"), Share(ContactSettings + "fadeout_to"));

        static Variant Given(string setting) => ProjectSettings.GetSettingWithOverride(setting);
        static int Number(string setting) => Given(setting).AsInt32();
        static float Share(string setting) => Given(setting).AsSingle();
    }

    /// <summary>A window's own edges and size of picture are the project's again.</summary>
    public static void GiveBack(Viewport view)
    {
        WillHave(edgesAtFirst);
        view.Msaa3D = edgesAtFirst;
        view.ScreenSpaceAA = (Viewport.ScreenSpaceAAEnum)ProjectSettings.GetSettingWithOverride(EdgeSettings + "screen_space_aa").AsInt32();
        view.Scaling3DScale = ProjectSettings.GetSettingWithOverride("rendering/scaling_3d/scale").AsSingle();
    }
}
