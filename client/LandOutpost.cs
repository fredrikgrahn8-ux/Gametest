using System.Diagnostics;
using System.Globalization;
using Gametest.Generators;
using Gametest.Logic.Outposts;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The outpost in its form in the match, where the rules have it and on the ground as it is drawn, in the match's own hour and weather. The match's plain boxes are hidden while it is seen, and come back with the
/// old look. It is made only where the server has said that there is an outpost, and its forms are worked out beside the frames.
/// </summary>
internal sealed class LandOutpost : IDisposable
{
    // Whoever is so near when the land comes waits for the outpost too, so that it does not come out of nothing before one's eyes.
    private const float NearMetres = 400;

    // So much of a frame is given to the pieces while they come.
    private const int FrameMs = 3;

    // And so much while something stands before it: the picture there is to go on moving.
    private const int CoveredFrameMs = 40;

    // How bright a lamp's middle is from far off, where the picture lets what is bright spread, and where it does not.
    private const float BrightWithGlow = 1.05f;
    private const float AmongOthersWithGlow = 0.3f;
    private const float Bright = 1.9f;

    // The painted line round the town in low sun and at night: it is no lamp.
    private const float LowTakes = 0.5f;
    private const float NightTakes = 0.75f;

    // Whoever is so near the counter has stepped up to it.
    private const float CustomerMetres = 6;

    private readonly OutpostView plain;
    private readonly Vector3 middle;
    private readonly Vector3 sellerAt;
    private OutpostTown? town;
    private OutpostTown? coming;
    private LandQuality? quality;
    private float lit = 1;
    private bool isGone;
    private int frameMs = FrameMs;
    private OutpostSight? sight;
    private OutpostSeller? seller;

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
        sellerAt = OutpostTown.SellerAt((east, north) => work.Ground.Drawn(x + east, z + north).Height - middle.Y);
        _ = Make(parent, work.Outpost!, field);
    }

    /// <summary>The town's middle, as the ground is drawn.</summary>
    public static (double X, double Z) Middle => ((Outpost.XCm / 100.0) - LandWay.Shift, (Outpost.ZCm / 100.0) - LandWay.Shift);

    /// <summary>Whether it is there, or never comes.</summary>
    public bool IsReady { get; private set; }

    /// <summary>Whether more of it may come in each frame, since nobody sees how long they take.</summary>
    public void Hurry(bool hurries) => frameMs = hurries ? CoveredFrameMs : FrameMs;

    /// <summary>Whether one who looks from there sees it come.</summary>
    public bool IsNear(Vector3 from) => new Vector2(from.X - middle.X, from.Z - middle.Z).Length() < NearMetres;

    /// <summary>How much of the way between two drawn places is free of its houses and roofs, 0 to 1; all of it while the plain boxes are what is seen.</summary>
    public float Free(Vector3 from, Vector3 to)
    {
        if (sight is null || quality is null)
        {
            return 1;
        }

        var (one, other) = (from - middle, to - middle);
        return sight.Free(new(one.X, one.Y, one.Z), new(other.X, other.Y, other.Z));
    }

    /// <summary>Whether a drawn place is inside one of its houses or things.</summary>
    public bool IsIn(Vector3 at) => sight is not null && quality is not null && sight.IsIn(new(at.X - middle.X, at.Y - middle.Y, at.Z - middle.Z));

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
            if (wanted.Glows)
            {
                town.Bright(BrightWithGlow, AmongOthersWithGlow);
            }
            else
            {
                town.Bright(Bright, 1);
            }
        }

        Follow();
    }

    /// <summary>The match's hour and weather.</summary>
    public void Tell(LandLight light)
    {
        var weather = light.Weather;
        town?.Tell(light.Low, light.Night, weather.Wet, weather.Rain, weather.Wind, weather.Overcast);
        lit = 1 - Math.Max(LowTakes * light.Low, NightTakes * light.Night);
    }

    /// <summary>One frame more for whoever stands behind the counter, who looks at the nearest of those who have stepped up to it.</summary>
    /// <param name="eyes">The eyes of all who are seen, in the world.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Look(IEnumerable<Vector3> eyes, double delta)
    {
        if (seller is null)
        {
            return;
        }

        if (town is not { Node.Visible: true })
        {
            seller.Leave();
            return;
        }

        var from = seller.GlobalPosition;
        seller.Show(eyes.Where(e => e.DistanceTo(from) < CustomerMetres).OrderBy(e => e.DistanceTo(from)).Select(e => (Vector3?)e).FirstOrDefault(), delta);
    }

    /// <summary>The own player's ore was sold at the counter: whoever stands behind it, if anybody does yet, looks down at it.</summary>
    public void Weigh() => seller?.Weigh();

    /// <summary>One frame more: another world may have none.</summary>
    public void Follow()
    {
        var isSeen = quality is not null && town is not null && plain.Visible;
        if (town is not null)
        {
            town.Node.Visible = isSeen;
        }

        plain.ShowForms(isSeen, quality is null ? 0 : (float)LandGrowth.HighestMetres, quality is null ? 1 : lit);
    }

    public void Dispose()
    {
        isGone = true;
        plain.ShowForms(false, 0, 1);
        (town ?? coming)?.Dispose();
        (town, coming) = (null, null);
    }

    /// <summary>Somebody comes behind the counter. Without the line that asks for her the outpost is as it was.</summary>
    private async Task Man(SceneTree tree, OutpostTown whole)
    {
        try
        {
            // In the old look nobody is made, and nothing of hers is read.
            while (quality is null || !OutpostSeller.HasCome())
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (isGone)
                {
                    return;
                }
            }

            var clock = Stopwatch.StartNew();
            var place = new Node3D { Name = "SellerAt", Position = sellerAt };
            whole.Node.AddChild(place);
            seller = new OutpostSeller(place);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: somebody stands behind the counter, made in {clock.ElapsedMilliseconds} ms"));
        }
        catch (Exception) when (isGone)
        {
            // The match was left meanwhile.
        }
        catch (Exception e)
        {
            GD.PrintErr($"match: nobody stands behind the counter: {e.GetType().Name}: {e.Message}");
        }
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

            // The land may be gone while a frame is waited for; the tree is not.
            var tree = parent.GetTree();
            var clock = Stopwatch.StartNew();
            var whole = new OutpostTown(parent, made, field, isGradual: true, hasRain: false);
            whole.Node.Visible = false;
            coming = whole;
            whole.Stand(middle);
            var (first, longest, frames) = (clock.ElapsedMilliseconds, 0L, 1);
            for (var from = clock.ElapsedMilliseconds; whole.AddNext();)
            {
                // One frame has room for some of them.
                if (clock.ElapsedMilliseconds - from < frameMs)
                {
                    continue;
                }

                longest = Math.Max(longest, clock.ElapsedMilliseconds - from);
                frames++;
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (isGone)
                {
                    return;
                }

                from = clock.ElapsedMilliseconds;
            }

            (town, coming, sight) = (whole, null, made.Sight);
            _ = Man(tree, whole);
            Show(quality);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the outpost is there, handed over in {frames} frames, the first {first} ms and none of the others over {longest} ms"));
        }
        catch (Exception) when (isGone)
        {
            // The match was left meanwhile.
        }
        catch (Exception e)
        {
            // The boxes are still there, and what was made of the town goes.
            coming?.Dispose();
            coming = null;
            GD.PrintErr($"match: the outpost could not be given its form: {e.GetType().Name}: {e.Message}");
        }

        IsReady = true;
    }
}
