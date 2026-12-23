using Gametest.Generators;

namespace Gametest.Client;

/// <summary>All of the highland place that is worked out before it is seen: any thread can do it, without the engine.</summary>
/// <param name="Form">The ground.</param>
/// <param name="Marks">What has happened there, as the bytes of a texture.</param>
/// <param name="Hills">The ground's own hills, for the shadows of a low sun.</param>
/// <param name="Rocks">The stones.</param>
/// <param name="Pebbles">The gravel at one's feet.</param>
/// <param name="TarnLevel">How high the tarn's water stands.</param>
/// <param name="Tufts">The grass that stands up.</param>
/// <param name="Traces">What was left close to the silo this week, as the bytes of a texture.</param>
/// <param name="Debris">What was left lying there, and its colours.</param>
/// <param name="Banks">The earth against what stands there.</param>
/// <param name="Soot">The soot over the silo's holes, as the bytes of a texture.</param>
internal sealed record PlaceWork(
    HighlandMesh Form, byte[] Marks, HighlandShade Hills, HighlandRocks Rocks, IReadOnlyList<HighlandPebbles> Pebbles, double TarnLevel, IReadOnlyList<HighlandTufts> Tufts, byte[] Traces, (Generators.Mesh Mesh, byte[] Colours) Debris,
    Generators.Mesh Banks, byte[] Soot)
{
    // How much of the sky is hidden from the ground right at a rock.
    private const double UnderRock = 0.72;

    /// <summary>Works out the place of a seed.</summary>
    public static PlaceWork Of(int seed, HighlandField chance, CancellationToken given)
    {
        var ground = new HighlandGround(seed);
        var (hills, marks) = (Task.Run(() => new HighlandShade(ground, given), given), Task.Run(() => new HighlandMarks(chance, HighlandYard.Bench), given));
        var traces = Task.Run(() => HighlandTraces.Texture(chance, seed, HighlandYard.Bench), given);
        var form = new HighlandMesh(ground, given);
        var cover = new HighlandCover(form, chance, marks.Result);
        var rocks = new HighlandRocks(form, cover, seed, given);
        foreach (var rock in rocks.All)
        {
            marks.Result.Lay(rock.X, rock.Z, rock.Reach, UnderRock);
        }

        // After the stones: grass is left in peace at their feet.
        return new PlaceWork(form, marks.Result.Bytes(), hills.Result, rocks, HighlandGravel.Lay(form, cover, seed, given), ground.TarnLevel,
            HighlandGrass.Sow(form, cover, chance, seed, given), traces.Result, HighlandDebris.Build(form, seed, HighlandYard.Bench),
            HighlandBanks.Build(form, chance, HighlandYard.Bench), HighlandSoot.Texture(chance));
    }
}
