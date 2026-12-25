using System.Runtime.InteropServices;
using Gametest.Generators;

namespace Gametest.Client;

/// <summary>All of the match's highland that is worked out before it is seen: any thread can do it, without the engine.</summary>
/// <param name="Ground">The rules' ground, and what is seen on it.</param>
/// <param name="Slopes">How much it rises, as the bytes of a texture.</param>
/// <param name="Hills">Its own hills, for the shadows of a low sun.</param>
/// <param name="Beyond">What is seen where it ends.</param>
/// <param name="Rocks">The walls of rock that stand there, and the earth round the great ring.</param>
/// <param name="Stead">The same ground from the silo's middle.</param>
/// <param name="Marks">What has happened round the silo, as the bytes of a texture.</param>
/// <param name="Traces">What those have left who have opened it, as the bytes of a texture.</param>
/// <param name="Growth">What grows and lies on the ground, a cell at a time.</param>
/// <param name="Banks">The earth against the silo's feet.</param>
/// <param name="Debris">What fell when it was cut open, and its colours.</param>
/// <param name="Soot">The soot over its holes, as the bytes of a texture.</param>
/// <param name="Feet">What is under a foot on it, for the ear.</param>
/// <param name="Place">What has happened round what else is built on the ground, and its middle: of the first such place, for the shader has room for one.</param>
/// <param name="Scars">Craters, glass, beds and veins, as the bytes of a texture.</param>
/// <param name="Wrecks">What people have left on it.</param>
internal sealed record LandWork(
    LandGround Ground, byte[] Slopes, HighlandShade Hills, LandBeyond Beyond, IReadOnlyList<HighlandPatch> Rocks, LandStead Stead, byte[] Marks, byte[] Traces, LandGrowth Growth, Mesh Banks, (Mesh Mesh, byte[] Colours) Debris, byte[] Soot, Gametest.Generators.LandFeet Feet, ((double X, double Z) Middle, byte[] Marks)? Place, byte[] Scars, IReadOnlyList<LandWreck> Wrecks)
{
    /// <summary>The outpost's form on this ground, on its way: the land does not wait for it. Null where there is no outpost.</summary>
    public Task<OutpostWork>? Outpost { get; init; }

    /// <summary>The same without what is only handed on, once it has been: what the card alone reads, and the outpost's form. Nobody asks for it again, for what is drawn anew when another look is chosen is made of the rest.</summary>
    public LandWork HandedOn() => this with { Slopes = [], Marks = [], Traces = [], Scars = [], Place = null, Rocks = [], Wrecks = [], Outpost = null };

    /// <summary>The seed of all that is ours; the ground itself has the rules' own.</summary>
    public const int Seed = HighlandGround.TrialSeed;

    /// <summary>Works it out from the heights that the engine has been given.</summary>
    /// <param name="heights">As <see cref="GroundView.HeightBytes"/> gives them.</param>
    /// <param name="step">From one to the next, in metres.</param>
    /// <param name="west">Where the first is drawn.</param>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="places">What is built on it besides the silo.</param>
    /// <param name="outpost">The outpost's middle, where there is one.</param>
    /// <param name="given">Gives it up.</param>
    public static LandWork Of(byte[] heights, double step, double west, HighlandField chance, IReadOnlyList<LandPlace> places, (double X, double Z)? outpost, CancellationToken given)
    {
        var marks = Task.Run(() => new HighlandMarks(chance, HighlandYard.Match), given);
        var traces = Task.Run(() => HighlandTraces.Texture(chance, Seed, HighlandYard.Match), given);
        var soot = Task.Run(() => HighlandSoot.Texture(chance), given);
        var placed = places.FirstOrDefault(p => p.Happened is not null);
        var placeMarks = Task.Run(() => placed?.Bytes(), given);
        var ground = new LandGround(MemoryMarshal.Cast<byte, float>(heights).ToArray(), step, west, chance, given);
        var town = outpost is { } middle ? Task.Run(() => OutpostWork.Of(new LandStead(ground, middle), given), given) : null;
        var beyond = new LandBeyond(ground, Seed, given);
        var rocks = Task.Run<IReadOnlyList<HighlandPatch>>(
            () =>
            {
                var dykes = new LandDykes(beyond, ground.Half, Seed);
                return [.. dykes.Patches, dykes.Blocks, .. LandMound.Build(beyond, Seed)];
            },
            given);
        var stead = new LandStead(ground, LandWay.Silo);
        var scars = new LandScars(ground, chance, places);
        var scarred = Task.Run(() => scars.Bytes(given), given);
        var happened = places.Aggregate((IHighlandHappened)new LandHappened(marks.Result, chance, scars), (rest, place) => place.Among(rest));
        var cover = new HighlandCover(ground, chance, happened, knollsRise: true);
        return new LandWork(
            ground, ground.Slopes(), ground.Hills(), beyond, rocks.Result, stead, marks.Result.Bytes(), traces.Result, new LandGrowth(beyond, cover, chance, Seed, places, scars),
            HighlandBanks.Build(stead, chance, HighlandYard.Match), HighlandDebris.Build(stead, Seed, HighlandYard.Match), soot.Result, new Gametest.Generators.LandFeet(ground, cover, chance, places), placeMarks.Result is { } bytes ? (placed!.Middle, bytes) : null, scarred.Result, LandWrecks.All(beyond, ground, scars, places))
        {
            Outpost = town,
        };
    }
}
