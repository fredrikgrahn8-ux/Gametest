using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The maps that all of the highland place's shaders read (<c>materials/highland.gdshaderinc</c>): the fields of chance, what has happened there, how high the ground is, how far the clouds have gone, and where the ground's own hills stand
/// in the sun's way. The last is worked out anew for each hour, beside the frames: one hour at a time, and the one before is seen until it is done.
/// </summary>
internal sealed class PlaceMaps : IDisposable
{
    private readonly List<ShaderMaterial> readers = [];
    private readonly ImageTexture chance;
    private readonly ImageTexture sunlit;
    private readonly byte[] inTheSun = new byte[HighlandShade.Size * HighlandShade.Size];
    private ImageTexture? marks;
    private ImageTexture? traces;
    private ImageTexture? high;
    private (Vector2 Gone, float Take, float Here) clouds = (Vector2.Zero, 0, 1);
    private HighlandShade? hills;
    private (Vector3 Sun, bool IsWanted) asked;
    private float marked = 1;
    private bool working;
    private bool isGone;

    /// <summary>The maps with these fields of chance; the others come when they are worked out.</summary>
    public PlaceMaps(HighlandField field)
    {
        Field = field;
        using (var image = Image.CreateFromData(HighlandNoise.Size, HighlandNoise.Size, false, Image.Format.Rgba8, field.Bytes))
        {
            image.GenerateMipmaps();
            chance = ImageTexture.CreateFromImage(image);
        }

        Array.Fill(inTheSun, (byte)255);
        using var light = Image.CreateFromData(HighlandShade.Size, HighlandShade.Size, false, Image.Format.R8, inTheSun);
        sunlit = ImageTexture.CreateFromImage(light);
    }

    /// <summary>The fields of chance, for a shader.</summary>
    public Texture2D Chance => chance;

    /// <summary>The same for what is reckoned here.</summary>
    public HighlandField Field { get; }

    /// <summary>The rest of them, worked out.</summary>
    public void Take(byte[] happened, byte[] left, HighlandShade ground)
    {
        using var close = Image.CreateFromData(HighlandTraces.Size, HighlandTraces.Size, false, Image.Format.Rg8, left);
        traces = ImageTexture.CreateFromImage(close);
        using var image = Image.CreateFromData(HighlandMarks.Size, HighlandMarks.Size, false, Image.Format.Rgba8, happened);
        marks = ImageTexture.CreateFromImage(image);
        using var heights = Image.CreateFromData(HighlandShade.Size, HighlandShade.Size, false, Image.Format.Rf, System.Runtime.InteropServices.MemoryMarshal.AsBytes(ground.Heights).ToArray());
        high = ImageTexture.CreateFromImage(heights);
        foreach (var reader in readers)
        {
            reader.SetShaderParameter("marks", marks);
            reader.SetShaderParameter("traces", traces);
            reader.SetShaderParameter("ground_high", high);
        }

        hills = ground;
        _ = Follow();
    }

    /// <summary>Lets a material read them, now and when they change.</summary>
    public void GiveTo(ShaderMaterial material)
    {
        readers.Add(material);
        material.SetShaderParameter("chance", chance);
        material.SetShaderParameter("sunlit", sunlit);
        material.SetShaderParameter("marked", marked);
        if (marks is not null)
        {
            material.SetShaderParameter("marks", marks);
            material.SetShaderParameter("traces", traces!);
            material.SetShaderParameter("ground_high", high!);
        }

        Tell(material);
    }

    /// <summary>Shows what has happened there, or not.</summary>
    public void ShowMarks(bool on)
    {
        marked = on ? 1 : 0;
        readers.ForEach(r => r.SetShaderParameter("marked", marked));
    }

    /// <summary>The shadows of clouds have gone so far, and take so much of the sun; and so much of it is left where one looks, which the sun itself has lost already.</summary>
    public void Cloud(Vector2 gone, float take, float here)
    {
        clouds = (gone, take, here);
        readers.ForEach(Tell);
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
        high?.Dispose();
    }

    private void Tell(ShaderMaterial material)
    {
        material.SetShaderParameter("clouds_gone", clouds.Gone);
        material.SetShaderParameter("clouds_take", clouds.Take);
        material.SetShaderParameter("sun_here", clouds.Here);
    }

    private async Task Follow()
    {
        if (working || hills is null)
        {
            return;
        }

        working = true;
        (Vector3 Sun, bool IsWanted)? done = null;
        while (done != asked && !isGone)
        {
            done = asked;
            var (sun, isWanted) = asked;
            var way = isWanted ? sun : Vector3.Up;
            var lit = await Task.Run(() => hills.Towards(way.X, way.Y, way.Z));
            if (!isGone)
            {
                using var image = Image.CreateFromData(HighlandShade.Size, HighlandShade.Size, false, Image.Format.R8, lit);
                sunlit.Update(image);
            }
        }

        working = false;
    }
}
