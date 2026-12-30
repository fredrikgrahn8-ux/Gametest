using Gametest.Logic;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Sounds;

/// <summary>
/// A shot, put together from what the weapon is (concept 17.7): the bang, by barrel and muzzle; the mechanics, close by; and the
/// tail, by the land. Another's shot is heard as far as the rules say that a shot is (<see cref="Loud.ShotSound"/>); the own one, at the ear, is as loud
/// as when a shot was heard like one who runs, so that it does not drown the rest.
/// </summary>
public static class ShotSounds
{
    /// <summary>A shot is over before the ear has measured it, so it is played this much over what its reach says.</summary>
    public const double BlowDb = 7;

    /// <summary>What everybody fires, for the ear, here as in the tests: the rules have a shot and no weapon that it comes from, so it is that of the carbine that is seen.</summary>
    public static readonly ShotSeen Weapon = new(0, ShotWeapon.Carbine, 360, ShotMuzzle.Brake);

    /// <summary>From here on only the far recording is heard.</summary>
    public const double FarFromMetres = 60;

    private const double MechanicsHeardMetres = 15;

    // Each round after the first is so much quieter than the one before it, so that the three are heard as one shot; and none is more than
    // so much quieter than the first, or the end of a long burst would be gone.
    private const double RepeatDb = 3;
    private const double RepeatMostDb = 6;
    private const int CarbineBarrelMm = 400;
    private const int RifleBarrelMm = 600;

    /// <summary>The layers of one shot.</summary>
    /// <param name="shot">The shot.</param>
    /// <param name="seen">What the client knows.</param>
    /// <returns>The layers; none beyond where the rules let a person hear it.</returns>
    public static IEnumerable<SoundLayer> Of(ShotSeen shot, SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        var metres = shot.Place?.Metres ?? 0;
        var reach = Loudness.ReachMetres(shot.Place is null ? FootSignature.Of(Pace.Run, GroundKind.Firm, 0).Sound : Loud.ShotSound, seen.Conditions);
        if (Loudness.At(reach, metres) is not { } edge)
        {
            yield break;
        }

        var rifle = shot.Weapon == ShotWeapon.Rifle;
        var middle = rifle ? RifleBarrelMm : CarbineBarrelMm;
        var shorter = Math.Clamp((middle - shot.BarrelMm) / (double)middle, -0.4, 0.4);
        var pitch = 1 + (0.2 * shorter);
        var heard = edge + BlowDb + (4 * shorter) + (rifle ? 1.5 : 0) + (shot.Muzzle == ShotMuzzle.Brake ? 1.5 : shot.Muzzle == ShotMuzzle.Slim ? -4 : 0);
        var cutoff = Math.Min(Air.CutoffHz(metres, seen.Weather), shot.Muzzle == ShotMuzzle.Slim ? 6500 : Air.OpenHz);

        // From the first round that is not over: most often the first, and it is on its way through the air.
        var first = Enumerable.Range(0, shot.Rounds).First(r => r == shot.Rounds - 1 || HeardInMs(r) >= -ShotsShown.FlashMs);
        var late = Math.Max(0, HeardInMs(first));
        if (metres < FarFromMetres)
        {
            yield return new SoundLayer(rifle ? Sound.RifleNear : Sound.CarbineNear, heard, shot.Place, pitch, cutoff, late);
        }

        // The far recording is the shot from a way off, and close by what the ground around gives back.
        yield return new SoundLayer(rifle ? Sound.RifleFar : Sound.CarbineFar, metres < FarFromMetres ? heard - 9 : heard, shot.Place, pitch, cutoff, late + (metres < FarFromMetres ? 15 : 0));

        for (var round = first + 1; round < shot.Rounds; round++)
        {
            yield return new SoundLayer(Bang(rifle, metres), heard - Math.Min((round - first) * RepeatDb, RepeatMostDb), shot.Place, pitch, cutoff, Math.Max(0, HeardInMs(round)));
        }

        var valley = seen.Terrain == Terrain.Valley;
        yield return new SoundLayer(valley ? Sound.TailValley : Sound.TailOpen, heard - (valley ? 7 : 11), null, 1, Math.Min(cutoff, 5000), late + 90);
        if (metres > MechanicsHeardMetres)
        {
            yield break;
        }

        yield return new SoundLayer(Sound.Action, heard - 13, shot.Place, 1, cutoff, late + 45);
        if (rifle)
        {
            yield return new SoundLayer(Sound.ActionBolt, heard - 11, shot.Place, 1, cutoff, late + 620);
        }

        yield return new SoundLayer(Sound.Casing, heard - 21, shot.Place, 1, cutoff, late + (rifle ? 1250 : 430));

        double HeardInMs(int round) => (round * ShotsShown.RoundMs) + Air.DelayMs(metres) - shot.SinceMs;
    }

    private static Sound Bang(bool rifle, double metres) => (rifle, metres < FarFromMetres) switch
    {
        (true, true) => Sound.RifleNear,
        (true, false) => Sound.RifleFar,
        (false, true) => Sound.CarbineNear,
        _ => Sound.CarbineFar,
    };
}
