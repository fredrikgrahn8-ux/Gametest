using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The maps that all of the highland place's shaders read (<c>materials/highland.gdshaderinc</c>): the fields of chance, what has happened there, how high the ground is, how far the clouds have gone, and where the ground's own hills stand
/// in the sun's way. The last is worked out anew for each hour, beside the frames: one hour at a time, and the one before is seen until it is done.
/// </summary>
internal sealed class PlaceMaps : IDisposable
{
    // Kept, for they are told in every picture: a text given instead would make a name each time.
    private static readonly StringName CloudsGone = "clouds_gone";
    private static readonly StringName CloudsTake = "clouds_take";
    private static readonly Dictionary<string, StringName> SunNames = SunShare.At(1, 1, 1).Told.ToDictionary(t => t.Name, t => new StringName(t.Name));

    private readonly List<(object Owner, Action<StringName, Variant> Reader)> readers = [];
    private readonly Dictionary<StringName, Variant> more = [];
    private readonly ImageTexture chance;
    private readonly ImageTexture sunlit;
    private ImageTexture? marks;
    private ImageTexture? traces;
    private ImageTexture? placeMarks;
    private ImageTexture? scars;
    private ImageTexture? high;
    private (Vector2 Gone, float Take, (string Name, float Value)[] Sun) clouds = (Vector2.Zero, 0, SunShare.At(1, 1, 1).Told);
    private HighlandShade? hills;
    private (Vector3 Sun, bool IsWanted) asked;
    private float marked = 1;
    private bool working;
    private bool isGone;

    /// <summary>The maps with these fields of chance; the others come when they are worked out.</summary>
    /// <param name="field">The fields of chance.</param>
    /// <param name="points">How many points along each side the map has of where the ground stands in the sun's way.</param>
    public PlaceMaps(HighlandField field, int points = HighlandShade.Size)
    {
        Field = field;
        using (var image = Image.CreateFromData(HighlandNoise.Size, HighlandNoise.Size, false, Image.Format.Rgba8, field.Bytes))
        {
            image.GenerateMipmaps();
            chance = ImageTexture.CreateFromImage(image);
        }

        var inTheSun = new byte[points * points];
        Array.Fill(inTheSun, (byte)255);
        using var light = Image.CreateFromData(points, points, false, Image.Format.R8, inTheSun);
        sunlit = ImageTexture.CreateFromImage(light);
    }

    /// <summary>The fields of chance, for a shader.</summary>
    public Texture2D Chance => chance;

    /// <summary>The same for what is reckoned here.</summary>
    public HighlandField Field { get; }

    /// <summary>The rest of them, worked out.</summary>
    /// <param name="happened">What has happened there, as <see cref="HighlandMarks"/>' bytes.</param>
    /// <param name="left">What was left close to the silo, as <see cref="HighlandTraces"/>' bytes.</param>
    /// <param name="ground">The ground's own hills.</param>
    /// <param name="exact">How high the ground is, where that is known more finely than to those; as many in each row as there are rows.</param>
    public void Take(byte[] happened, byte[] left, HighlandShade ground, ReadOnlySpan<float> exact = default)
    {
        var known = exact.IsEmpty ? ground.Heights : exact;
        var side = (int)Math.Round(Math.Sqrt(known.Length));
        using var close = Image.CreateFromData(HighlandTraces.Size, HighlandTraces.Size, false, Image.Format.Rg8, left);
        traces = ImageTexture.CreateFromImage(close);
        using var image = Image.CreateFromData(HighlandMarks.Size, HighlandMarks.Size, false, Image.Format.Rgba8, happened);
        marks = ImageTexture.CreateFromImage(image);
        using var heights = Image.CreateFromData(side, side, false, Image.Format.Rf, System.Runtime.InteropServices.MemoryMarshal.AsBytes(known).ToArray());
        high = ImageTexture.CreateFromImage(heights);
        foreach (var (_, reader) in readers)
        {
            reader("marks", marks);
            reader("traces", traces);
            reader("ground_high", high);
        }

        hills = ground;
        _ = Follow();
    }

    /// <summary>The craters of the match's ground and what else is of its own past.</summary>
    /// <param name="all">As <see cref="LandScars"/>' bytes.</param>
    public void TakeScars(byte[] all)
    {
        using var image = Image.CreateFromData(LandScars.Size, LandScars.Size, false, Image.Format.Rgba8, all);
        image.GenerateMipmaps();
        scars = ImageTexture.CreateFromImage(image);
        TellAll("scars", scars);
    }

    /// <summary>What has happened round something that is built on the match's ground besides the silo.</summary>
    /// <param name="middle">Its middle.</param>
    /// <param name="happened">As <see cref="HighlandMarks"/>' bytes.</param>
    public void TakePlace(Vector2 middle, byte[] happened)
    {
        using var image = Image.CreateFromData(HighlandMarks.Size, HighlandMarks.Size, false, Image.Format.Rgba8, happened);
        placeMarks = ImageTexture.CreateFromImage(image);
        TellAll("place_marks", placeMarks);
        TellAll("place_at", new Vector3(middle.X, middle.Y, 1));
    }

    /// <summary>Lets a material read them, now and when they change.</summary>
    public void GiveTo(ShaderMaterial material) => GiveTo(material, (name, value) => material.SetShaderParameter(name, value));

    /// <summary>The same for one that is told in a way of its own, as Terrain3D's is.</summary>
    /// <param name="owner">Whose it is, for <see cref="Forget"/>.</param>
    /// <param name="reader">How it is told.</param>
    public void GiveTo(object owner, Action<StringName, Variant> reader)
    {
        readers.Add((owner, reader));
        TellAgain(reader);
    }

    /// <summary>This one is told nothing more: before it is disposed of, while the maps live on.</summary>
    public void Forget(object owner) => readers.RemoveAll(r => ReferenceEquals(r.Owner, owner));

    /// <summary>Tells one all of it once more, as when it has been away.</summary>
    public void TellAgain(Action<StringName, Variant> reader)
    {
        reader("chance", chance);
        reader("sunlit", sunlit);
        reader("marked", marked);
        if (marks is not null)
        {
            reader("marks", marks);
            reader("traces", traces!);
            reader("ground_high", high!);
        }

        foreach (var (name, value) in more)
        {
            reader(name, value);
        }

        Tell(reader);
    }

    /// <summary>Tells all who read the maps something more; those that come later are told it too.</summary>
    public void TellAll(StringName name, Variant value)
    {
        more[name] = value;
        readers.ForEach(r => r.Reader(name, value));
    }

    /// <summary>Shows what has happened there, or not.</summary>
    public void ShowMarks(bool on)
    {
        marked = on ? 1 : 0;
        TellAll("marked", marked);
    }

    /// <summary>The shadows of clouds have gone so far, and take so much of the sun; and so much of it is left where one looks, which the sun itself has lost already.</summary>
    public void Cloud(Vector2 gone, float take, SunShare sun)
    {
        clouds = (gone, take, sun.Told);
        readers.ForEach(r => Tell(r.Reader));
    }

    /// <summary>The sun is now this way, or the ground is not to stand in its way at all.</summary>
    public void Follow(Vector3 toSun, bool isWanted)
    {
        asked = (toSun, isWanted);
        _ = Follow();
    }

    public void Dispose()
    {
        isGone = true;
        chance.Dispose();
        sunlit.Dispose();
        marks?.Dispose();
        traces?.Dispose();
        placeMarks?.Dispose();
        scars?.Dispose();
        high?.Dispose();
    }

    private void Tell(Action<StringName, Variant> reader)
    {
        reader(CloudsGone, clouds.Gone);
        reader(CloudsTake, clouds.Take);
        foreach (var (name, value) in clouds.Sun)
        {
            reader(SunNames[name], value);
        }
    }

    private async Task Follow()
    {
        if (working || hills is null)
        {
            return;
        }

        working = true;
        try
        {
            (Vector3 Sun, bool IsWanted)? done = null;
            while (done != asked && !isGone)
            {
                done = asked;
                var (sun, isWanted) = asked;
                var way = isWanted ? sun : Vector3.Up;
                var lit = await Task.Run(() => hills.Towards(way.X, way.Y, way.Z));
                if (!isGone)
                {
                    using var image = Image.CreateFromData(hills.Points, hills.Points, false, Image.Format.R8, lit);
                    sunlit.Update(image);
                }
            }
        }
        catch (Exception e)
        {
            // The hour before is what is seen, until the next is asked for.
            GD.PrintErr($"highland: the hills' shadows could not be worked out: {e.GetType().Name}: {e.Message}");
        }
        finally
        {
            working = false;
        }
    }
}
