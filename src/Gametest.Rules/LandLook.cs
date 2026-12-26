namespace Gametest.Rules;

/// <summary>How the match's ground, sky and things are drawn. The rules are the same in all of them.</summary>
public enum LandLook
{
    /// <summary>The highland with everything in it: the usual one.</summary>
    Rich,

    /// <summary>The highland for a machine that is not so fast.</summary>
    Middle,

    /// <summary>The highland with as little as it can do with.</summary>
    Cheap,

    /// <summary>The plain sand, the boxes and the light that the match had before, to the letter.</summary>
    Old,
}

/// <summary>Which look a start asks for.</summary>
public static class LandLooks
{
    /// <summary>The option that asks for one, as in <c>--look=old</c>.</summary>
    public const string Option = "--look=";

    /// <summary>The looks that the key goes round among, the fullest first. The old one is for a timeline and for whoever asks for it.</summary>
    public static IReadOnlyList<LandLook> Round { get; } = [LandLook.Rich, LandLook.Middle, LandLook.Cheap];

    private const string TimelineOption = "--timeline=";

    /// <summary>
    /// The look that a window begins with. What a person starts is <see cref="LandLook.Rich"/>, or what <see cref="StartsIn"/> says of the machine. A match that is played by a timeline is drawn to be held against approved pictures, and keeps the old look
    /// (<c>tools/draw-frames.sh</c>, the frames job). Either gives way to the option.
    /// </summary>
    /// <param name="args">The client's own arguments.</param>
    /// <returns>The look; a word that is none of the four is as if it were not there.</returns>
    public static LandLook Asked(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var given = args.LastOrDefault(a => a.StartsWith(Option, StringComparison.Ordinal))?[Option.Length..];
        return Of(given) ?? (args.Any(a => a.StartsWith(TimelineOption, StringComparison.Ordinal)) ? LandLook.Old : LandLook.Rich);
    }

    /// <summary>Whether a start asks for a look of its own, or is one that is held against approved pictures: such a window never changes its look by itself.</summary>
    /// <param name="args">The client's own arguments.</param>
    public static bool IsAsked(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return args.Any(a => a.StartsWith(TimelineOption, StringComparison.Ordinal) || (a.StartsWith(Option, StringComparison.Ordinal) && Of(a[Option.Length..]) is not null));
    }

    /// <summary>
    /// The look of a start that nobody has chosen one for. A card that is built into the processor shares the memory and the watts with it, and there the rich one would be slow for the first quarter of a minute, every time
    /// until the game has gone over from it. A processor that draws by itself is no card, and begins as every other does.
    /// </summary>
    /// <param name="isBuiltIn">Whether the graphics card is built into the processor.</param>
    public static LandLook StartsIn(bool isBuiltIn) => isBuiltIn ? LandLook.Middle : LandLook.Rich;

    /// <summary>The look with this name, in small letters; null for any other word.</summary>
    public static LandLook? Of(string? word) => word switch
    {
        "rich" => LandLook.Rich,
        "middle" => LandLook.Middle,
        "cheap" => LandLook.Cheap,
        "old" => LandLook.Old,
        _ => null,
    };

    /// <summary>The next one in the <see cref="Round"/>; from the old one, which is not in it, the first.</summary>
    public static LandLook Next(LandLook look) => look switch
    {
        LandLook.Rich => LandLook.Middle,
        LandLook.Middle => LandLook.Cheap,
        _ => LandLook.Rich,
    };

    /// <summary>The one that the game goes over from when it goes over to this one by itself.</summary>
    public static LandLook Before(LandLook look) => look == LandLook.Cheap ? LandLook.Middle : LandLook.Rich;

    /// <summary>Its name, as the option takes it.</summary>
    public static string Word(LandLook look) => look switch
    {
        LandLook.Rich => "rich",
        LandLook.Middle => "middle",
        LandLook.Cheap => "cheap",
        _ => "old",
    };
}
