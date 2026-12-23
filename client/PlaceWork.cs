using Gametest.Generators;

namespace Gametest.Client;

/// <summary>All of the highland place that is worked out before it is seen: any thread can do it, without the engine.</summary>
/// <param name="Form">The ground.</param>
/// <param name="Marks">What has happened there, as the bytes of a texture.</param>
/// <param name="Hills">The ground's own hills, for the shadows of a low sun.</param>
/// <param name="Rocks">The stones and the red edge.</param>
/// <param name="Tufts">The grass that stands up.</param>
/// <param name="Traces">What was left close to the silo this week, as the bytes of a texture.</param>
/// <param name="Debris">What was left lying there, and its colours.</param>
internal sealed record PlaceWork(
    HighlandMesh Form, byte[] Marks, HighlandShade Hills, HighlandRocks Rocks, IReadOnlyList<HighlandTufts> Tufts, byte[] Traces, (Generators.Mesh Mesh, byte[] Colours) Debris)
{
    // How much of the sky is hidden from the ground right at a rock.
    private const double UnderRock = 0.72;

    /// <summary>Works out the place of a seed.</summary>
    public static PlaceWork Of(int seed, HighlandField chance, CancellationToken given)
    {
        var ground = new HighlandGround(seed);
        var (hills, marks) = (Task.Run(() => new HighlandShade(ground, given), given), Task.Run(() => new HighlandMarks(chance), given));
        var traces = Task.Run(() => HighlandTraces.Texture(chance, seed), given);
        var form = new HighlandMesh(ground, given);
        var cover = new HighlandCover(form, chance, marks.Result);
        var rocks = new HighlandRocks(ground, form, cover, seed, given);
        foreach (var rock in rocks.All)
        {
            marks.Result.Lay(rock.X, rock.Z, rock.Reach, UnderRock);
        }

        // After the stones: grass is left in peace at their feet.
        return new PlaceWork(form, marks.Result.Bytes(), hills.Result, rocks, HighlandGrass.Sow(form, cover, chance, seed, given), traces.Result, HighlandDebris.Build(form, seed));
    }
}
