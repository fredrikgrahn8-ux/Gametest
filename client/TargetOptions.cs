using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;

namespace Gametest.Client;

/// <summary>What the command line asks of the target's view; see the remarks on <see cref="TargetView"/>.</summary>
internal sealed record TargetOptions
{
    private const string PictureOption = "--target-picture=";
    private const string TodayOption = "--target-today";
    private const string SheetLightOption = "--target-sheet-light";
    private const string ConditionOption = "--target-condition=";
    private const string SeedOption = "--target-seed=";
    private const string CauseOption = "--target-cause=";
    private const string ViewOption = "--target-view=";
    private const string MixOption = "--target-mix=";

    /// <summary>Where a picture is to be saved, or null.</summary>
    public string? Picture { get; private init; }

    /// <summary>Whether to start on today's carbine.</summary>
    public bool Today { get; private init; }

    /// <summary>Whether to start in the sheet's light.</summary>
    public bool SheetLight { get; private init; }

    /// <summary>What to show; its condition and copy are those of <see cref="Wear"/>. Null when nothing was said of it.</summary>
    public CarbineLine? Line { get; private init; }

    /// <summary>How used, and which copy.</summary>
    public Wear Wear { get; private init; }

    /// <summary>Yaw and pitch in degrees, and a point and a distance in millimetres; or null.</summary>
    public IReadOnlyList<float>? View { get; private init; }

    /// <summary>Why the carbine, its wear or its view could not be read, and then nothing of these is taken; or null.</summary>
    public string? Wrong { get; private init; }

    /// <summary>Reads the options; what they do not say of the wear is as in <paramref name="usual"/>.</summary>
    public static TargetOptions Read(IReadOnlyList<string> args, Wear usual)
    {
        string? Given(string option) => args.LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..];
        // Not with a comma: it would be taken for one between thousands, and 0,1 for 1.
        static float Number(string text) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new FormatException($"'{text}' is no number; a decimal has a point, such as 0.65");
        var plain = new TargetOptions
        {
            Picture = Given(PictureOption), Today = args.Contains(TodayOption), SheetLight = args.Contains(SheetLightOption), Wear = usual,
        };
        try
        {
            var line = Given(MixOption) is { } said ? CarbineLine.Read(said) : null;
            var condition = Given(ConditionOption) is { } used ? Number(used) : line?.Condition ?? usual.Condition;
            if (!(condition is >= 0 and <= 1))
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"a condition is from 0 to 1, not {condition}"));
            }

            var view = Given(ViewOption)?.Split(',').Select(Number).ToArray();
            if (view is { Length: not 6 })
            {
                throw new FormatException($"a view is six numbers, not {view.Length}");
            }

            if (plain.Today && line is { IsFamily: false } && line.Mix.Frame != CarbineTarget.Frame)
            {
                throw new FormatException($"there is no {line.Mix.Frame.Name} of today's, only a carbine");
            }

            return plain with
            {
                Line = line,
                Wear = new Wear(
                    condition,
                    Given(SeedOption) is { } seed ? int.Parse(seed, CultureInfo.InvariantCulture) : line?.Copy ?? usual.Seed,
                    Given(CauseOption) is { } cause ? Enum.Parse<WearCause>(cause, ignoreCase: true) : null),
                View = view,
            };
        }
        catch (Exception e) when (e is FormatException or ArgumentException or OverflowException)
        {
            return plain with { Wrong = e.Message };
        }
    }
}
