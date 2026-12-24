using Godot;

namespace Gametest.Client;

/// <summary>
/// The dark under those who stand and walk where no sun casts their shadow: under a closed sky the light comes from all of it, and a body keeps some of that from the ground by its feet. Without it they would seem to float.
/// It is the engine's own decal, laid on whatever is under them, and comes as the sun's shadow goes. Only who is drawn has one, and it lies nearer to them than an arm is long.
/// </summary>
internal sealed class LandFeet : IDisposable
{
    // So broad it is, and it lies on nothing that is farther than this above or below the feet.
    private const float Metres = 2;
    private const float HighMetres = 0.7f;

    // How dark it is in the middle; and where it is let go, for it is a few pixels there.
    private const float Darkest = 0.8f;
    private const float GoneFrom = 60;
    private const float GoneOver = 25;

    // Paler than this it is not drawn.
    private const float Unseen = 0.01f;
    private const int Side = 64;

    private readonly Node3D node = new() { Name = "Feet" };
    private readonly List<Decal> decals = [];
    private readonly ImageTexture dark = Dark();

    // And what lies there is dull and out of the sky's light: else the wet ground would shine there as much as beside it.
    private readonly ImageTexture dull = Of(new Color(0.15f, 1, 0));

    /// <summary>None yet, under the match.</summary>
    public LandFeet(Node parent) => parent.AddChild(node);

    /// <summary>Lies under all who are drawn.</summary>
    /// <param name="people">The people who are drawn, and those who are hidden.</param>
    /// <param name="closed">How closed the sky is, 0 to 1: as much as the sun's own shadow has gone.</param>
    public void Follow(IReadOnlyList<Node3D> people, float closed)
    {
        node.Visible = closed > Unseen;
        if (!node.Visible)
        {
            return;
        }

        while (decals.Count < people.Count)
        {
            var one = new Decal
            {
                Size = new Vector3(Metres, HighMetres, Metres), TextureAlbedo = dark, TextureOrm = dull, NormalFade = 0.35f, UpperFade = 0.6f, LowerFade = 0.6f, DistanceFadeEnabled = true, DistanceFadeBegin = GoneFrom, DistanceFadeLength = GoneOver,
            };
            decals.Add(one);
            node.AddChild(one);
        }

        for (var i = 0; i < decals.Count; i++)
        {
            decals[i].Visible = i < people.Count && people[i].IsVisibleInTree();
            if (decals[i].Visible)
            {
                decals[i].GlobalPosition = people[i].GlobalPosition;
                decals[i].Modulate = new Color(1, 1, 1, closed);
            }
        }
    }

    /// <summary>Takes them away, for the old look.</summary>
    public void Hide() => node.Visible = false;

    public void Dispose()
    {
        node.Free();
        dark.Dispose();
        dull.Dispose();
    }

    private static ImageTexture Of(Color colour)
    {
        using var image = Image.CreateEmpty(4, 4, false, Image.Format.Rgb8);
        image.Fill(colour);
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Black, thickest in the middle and gone at the border without an edge.</summary>
    private static ImageTexture Dark()
    {
        using var image = Image.CreateEmpty(Side, Side, false, Image.Format.Rgba8);
        for (var i = 0; i < Side * Side; i++)
        {
            var (x, y) = ((((i % Side) + 0.5f) / Side * 2) - 1, (((i / Side) + 0.5f) / Side * 2) - 1);
            var left = Math.Max(1 - ((x * x) + (y * y)), 0);
            image.SetPixel(i % Side, i / Side, new Color(0, 0, 0, Darkest * left * MathF.Sqrt(left)));
        }

        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
