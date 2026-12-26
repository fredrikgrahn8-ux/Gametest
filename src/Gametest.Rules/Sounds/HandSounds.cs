using Gametest.Logic.Things;

namespace Gametest.Rules.Sounds;

/// <summary>What the player's own hands do, what lands on its suit, and the interface: dry, short and nearly nothing.</summary>
public static class HandSounds
{
    private const double HandLufs = -33;
    private const double InterfaceLufs = -42;

    /// <summary>What begins now.</summary>
    /// <param name="before">The last look.</param>
    /// <param name="now">What the client knows now.</param>
    /// <returns>What begins now.</returns>
    public static IReadOnlyList<SoundLayer> Blows(SoundSeen before, SoundSeen now)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);
        return
        [
            .. Moved(before.Things, now.Things, up: true),
            .. Moved(now.Things, before.Things, up: false),
            .. When(now.Lamp != before.Lamp, Sound.Lamp, HandLufs - 6),
            .. When(now.Hits > before.Hits, Sound.SuitHit, -19),
            .. When(now.Refusals > before.Refusals, Sound.UiNo, InterfaceLufs + 2),
            .. When(now.Uses > before.Uses, Sound.UiYes, InterfaceLufs),
            .. When(now.Changes > before.Changes, Sound.UiTick, InterfaceLufs - 2),
            .. When(now.Warned && !before.Warned, Sound.UiNotice, InterfaceLufs + 5),
        ];
    }

    // One sound for all that is taken up or put down in one look, as one movement is.
    private static IEnumerable<SoundLayer> Moved(IReadOnlyList<ThingHeld> from, IReadOnlyList<ThingHeld> to, bool up)
    {
        var had = from.Select(t => t.Id).ToHashSet();
        var moved = to.Where(t => !had.Contains(t.Id)).ToList();
        if (moved.Count == 0)
        {
            yield break;
        }

        var tool = moved.TrueForAll(t => t.Kind is ThingKind.Tool or ThingKind.Torch or ThingKind.Pack);
        var sound = (tool, up) switch
        {
            (true, true) => Sound.ToolUp,
            (true, false) => Sound.ToolDown,
            (false, true) => Sound.CrateUp,
            _ => Sound.CrateDown,
        };
        yield return new SoundLayer(sound, HandLufs + (up ? 0 : 2));
    }

    private static IEnumerable<SoundLayer> When(bool happened, Sound sound, double lufs) => happened ? [new SoundLayer(sound, lufs)] : [];
}
