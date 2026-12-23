using System.Diagnostics;
using System.Globalization;
using Gametest.Generators;
using Gametest.Logic.Outposts;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The outpost in its form in the match, where the rules have it and on the ground as it is drawn, in the match's own hour and weather. The match's plain boxes are hidden while it is seen, with their words left, and come back with the
/// old look. It is made only where the server has said that there is an outpost, and its forms are worked out beside the frames.
/// </summary>
internal sealed class LandOutpost : IDisposable
{
    // Whoever is so near when the land comes waits for the outpost too, so that it does not come out of nothing before one's eyes.
    private const float NearMetres = 400;

    private readonly OutpostView plain;
    private readonly Vector3 middle;
    private OutpostTown? town;
    private LandQuality? quality;
    private bool isGone;

    /// <summary>The outpost of a match; the plain boxes are what is seen until its form is done.</summary>
    /// <param name="parent">The land.</param>
    /// <param name="work">What is worked out of the land, and of the outpost on it.</param>
    /// <param name="field">The fields of chance.</param>
    /// <param name="plain">The match's own boxes.</param>
    public LandOutpost(Node parent, LandWork work, HighlandField field, OutpostView plain)
    {
        this.plain = plain;
        var (x, z) = Middle;
        middle = new Vector3((float)x, work.Ground.Drawn(x, z).Height, (float)z);
        _ = Make(parent, work.Outpost!, field);
    }

    /// <summary>The town's middle, as the ground is drawn.</summary>
    public static (double X, double Z) Middle => ((Outpost.XCm / 100.0) - LandWay.Shift, (Outpost.ZCm / 100.0) - LandWay.Shift);

    /// <summary>Whether it is there, or never comes.</summary>
    public bool IsReady { get; private set; }

    /// <summary>Whether one who looks from there sees it come.</summary>
    public bool IsNear(Vector3 from) => new Vector2(from.X - middle.X, from.Z - middle.Z).Length() < NearMetres;

    /// <summary>Keeps rain from falling under its roofs.</summary>
    public void Shelter(LandAir air)
    {
        if (town is not null && !air.IsSheltered)
        {
            air.Shelter(town.GiveAround, middle);
        }
    }

    /// <summary>It is seen, with so much of the light worked out; or with null the plain boxes are.</summary>
    public void Show(LandQuality? wanted)
    {
        quality = wanted;
        if (town is not null && wanted is not null)
        {
            town.Set(wanted.Air);
        }

        Follow();
    }

    /// <summary>The match's hour and weather.</summary>
    public void Tell(LandLight light)
    {
        var weather = light.Weather;
        town?.Tell(light.Low, light.Night, weather.Wet, weather.Rain, weather.Wind, weather.Overcast);
    }

    /// <summary>One frame more: another world may have none.</summary>
    public void Follow()
    {
        var isSeen = quality is not null && town is not null && plain.Visible;
        if (town is not null)
        {
            town.Node.Visible = isSeen;
        }

        plain.ShowForms(isSeen, quality is null ? 0 : (float)LandGrowth.HighestMetres);
    }

    public void Dispose()
    {
        isGone = true;
        plain.ShowForms(false, 0);
        town?.Dispose();
        town = null;
    }

    private async Task Make(Node parent, Task<OutpostWork> work, HighlandField field)
    {
        try
        {
            var made = await work;
            if (isGone)
            {
                return;
            }

            var clock = Stopwatch.StartNew();
            town = new OutpostTown(parent, made, field, hasRain: false);
            town.Stand(middle);
            Show(quality);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the outpost is there, handed over in {clock.ElapsedMilliseconds} ms"));
        }
        catch (Exception) when (isGone)
        {
            // The match was left meanwhile.
        }
        catch (Exception e)
        {
            // The boxes are still there.
            GD.PrintErr($"match: the outpost could not be given its form: {e.GetType().Name}: {e.Message}");
        }

        IsReady = true;
    }
}
