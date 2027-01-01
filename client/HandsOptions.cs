using System.Globalization;
using Gametest.Generators;

namespace Gametest.Client;

/// <summary>What the command line asks of the view of the carbine in hands; see the remarks on <see cref="HandsView"/>.</summary>
internal sealed record HandsOptions
{
    private const string PictureOption = "--hands-picture=";
    private const string AlbumOption = "--hands-album=";
    private const string MeasureOption = "--hands-measure";
    private const string CheckOption = "--hands-check";
    private const string PoseOption = "--hands-pose=";
    private const string TimeOption = "--hands-time=";
    private const string WalkOption = "--hands-walk";
    private const string ConditionOption = "--hands-condition=";
    private const string MixOption = "--hands-mix=";
    private const string ViewOption = "--hands-view=";
    private const string ShoulderView = "shoulder";
    private const string PlayerView = "player";
    private const string FigureOption = "--hands-figure=";

    /// <summary>Where a picture is to be saved, or null.</summary>
    public string? Picture { get; private init; }

    /// <summary>Where the album's pictures are to be saved, or null.</summary>
    public string? Album { get; private init; }

    /// <summary>Whether the time of a frame is to be measured.</summary>
    public bool Measures { get; private init; }

    /// <summary>Whether it is to be printed how well the carbine is held.</summary>
    public bool Checks { get; private init; }

    /// <summary>Whether nobody sits at the bench, so that it ends by itself.</summary>
    public bool Ends => Picture is not null || Album is not null || Measures || Checks;

    public HoldPose Pose { get; private init; } = HoldPose.Ready;

    public bool Walks { get; private init; }

    /// <summary>The hour as HH:MM, or null.</summary>
    public string? Time { get; private init; }

    /// <summary>The carbine; how used it is and which copy are those of <see cref="Wear"/>. Null when nothing was said of it.</summary>
    public CarbineLine? Line { get; private init; }

    public Wear Wear { get; private init; }

    /// <summary>Who holds it.</summary>
    public Figure Who { get; private init; } = Figure.Today;

    /// <summary>Whether the camera starts over the shoulder.</summary>
    public bool OverShoulder { get; private init; }

    /// <summary>Whether it starts where the match's is.</summary>
    public bool AsPlayer { get; private init; }

    /// <summary>Degrees round and up, and metres; or null.</summary>
    public IReadOnlyList<double>? View { get; private init; }

    /// <summary>Why something could not be read, and then nothing of what is to be shown is taken; or null.</summary>
    public string? Wrong { get; private init; }

    /// <summary>Reads the options; what they do not say of the wear is as in <paramref name="usual"/>.</summary>
    public static HandsOptions Read(IReadOnlyList<string> args, Wear usual)
    {
        string? Given(string option) => args.LastOrDefault(a => a.StartsWith(option, StringComparison.Ordinal))?[option.Length..];
        var plain = new HandsOptions
        {
            Picture = Given(PictureOption), Album = Given(AlbumOption), Measures = args.Contains(MeasureOption), Checks = args.Contains(CheckOption), Wear = usual,
        };
        try
        {
            var line = Given(MixOption) is { } said ? CarbineLine.Read(said) : null;
            if (line is { IsFamily: true })
            {
                throw new FormatException("the figure holds one carbine, not the family");
            }

            if (line is { Mix.Frame.Handling.IsOneHanded: true })
            {
                throw new FormatException($"the figure holds with both hands, and the {line.Mix.Frame.Name} is held in one");
            }

            var condition = Given(ConditionOption) is { } used ? (float)Number(used) : line?.Condition ?? usual.Condition;
            var asked = Given(ViewOption);
            var view = asked is ShoulderView or PlayerView ? null : asked?.Split(',').Select(Number).ToArray();
            if (!(condition is >= 0 and <= 1) || view is { Length: not 3 })
            {
                throw new FormatException("a condition is from 0 to 1, and a view is three numbers");
            }

            var time = Given(TimeOption);
            _ = time is null ? 0 : Rules.DayClock.Parse(time);
            return plain with
            {
                Line = line,
                Wear = usual with { Condition = condition, Seed = line?.Copy ?? usual.Seed },
                Pose = Given(PoseOption) is { } pose ? Enum.Parse<HoldPose>(pose, ignoreCase: true) : plain.Pose,
                Time = time,
                Walks = args.Contains(WalkOption),
                Who = Given(FigureOption) is { } who ? Figure.Of(who) : Figure.Today,
                View = view,
                OverShoulder = asked == ShoulderView,
                AsPlayer = asked == PlayerView,
            };
        }
        catch (Exception e) when (e is FormatException or InvalidDataException or ArgumentException or OverflowException)
        {
            return plain with { Wrong = e.Message };
        }

        static double Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new FormatException($"'{text}' is no number; a decimal has a point, such as 0.65");
    }
}
