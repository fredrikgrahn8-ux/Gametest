using System.Globalization;

namespace Gametest.Rules;

/// <summary>A number that goes from one value to another while a shot lasts, slowly at both ends.</summary>
/// <param name="From">At the beginning.</param>
/// <param name="To">At the end.</param>
public readonly record struct FilmGlide(double From, double To)
{
    /// <summary>The value when so much of the shot has gone, 0 to 1.</summary>
    public double At(double share)
    {
        var s = Math.Clamp(share, 0, 1);
        return From + ((To - From) * s * s * (3 - (2 * s)));
    }
}

/// <summary>
/// One shot of a film of the evening, as a line of its script has it: <c>name seconds time weather x,z heading</c>, the place in metres and the heading in degrees as the rules have them, and then words, of which each may be
/// left out: <c>speed=</c> in metres a second, one or as many as there are ways, so that they can start and stop; <c>way=</c> how many degrees to the right of where they look they walk, or several with commas between, one after the other for equal parts of the shot; <c>strolls</c>, their slow steps are the calm walk's and not the creep's; <c>woman</c>, the first of them is she and not he, in every shot of the script; <c>aims</c>, the player has the weapon up and aims where a match would show it; <c>round=</c> how many metres ahead of the player the other stands still, whom he keeps his face to whichever way he goes; <c>mate=ahead,aside</c> in metres, one more who walks alike, and a third number for how much more he is turned; <c>pitch=</c>, <c>distance=</c>, <c>aside=</c> and <c>lens=</c>
/// for the camera behind the player, each a number or <c>from:to</c>; <c>stands=</c> and <c>gaze=</c>, each a part of the shot from 0 to 1: the camera stands where it would be then, and looks at where the player is then; <c>then=weather@second</c>; <c>silo=</c> its state; <c>work=</c> the step that goes on, and after a comma the one that the other is at; <c>load=</c> how many kilograms each has on the back; <c>shot=</c> and <c>heard=</c>, the second when a shot falls and
/// when the buoys begin to hear; <c>nobody</c>; <c>fade=in</c>, <c>out</c> or <c>both</c>.
/// </summary>
public sealed record FilmShot
{
    private const double BowSeconds = 1 / 60.0;

    /// <summary>What it is called in the log.</summary>
    public required string Name { get; init; }

    /// <summary>How long it lasts.</summary>
    public required double Seconds { get; init; }

    /// <summary>The hour when it begins.</summary>
    public required uint DayMs { get; init; }

    /// <summary>The weather when it begins: the rules' byte.</summary>
    public required byte Weather { get; init; }

    /// <summary>Where the player is when it begins.</summary>
    public required double X { get; init; }

    /// <summary>Where the player is when it begins.</summary>
    public required double Z { get; init; }

    /// <summary>Which way the player looks and walks.</summary>
    public required double Heading { get; init; }

    /// <summary>How fast the players walk: one speed for all the ways, or one for each.</summary>
    public IReadOnlyList<double> Speeds { get; init; } = [0];

    /// <summary>How fast they walk when it begins.</summary>
    public double Speed => Speeds[0];

    /// <summary>Which ways they walk, one after the other, in degrees to the right of where they look.</summary>
    public IReadOnlyList<double> Ways { get; init; } = [0];

    /// <summary>Whether their slow steps are the calm walk's; else they creep.</summary>
    public bool Strolls { get; init; }

    /// <summary>Whether the player is the woman, and the other the man; else it is the other way about.</summary>
    public bool IsWoman { get; init; }

    /// <summary>Whether the player has the weapon up and aims, at the speeds at which a match would show it.</summary>
    public bool Aims { get; init; }

    /// <summary>How far ahead of the player the other stands whom he keeps his face to; null when he looks one way all through.</summary>
    public double? Round { get; init; }

    /// <summary>Where the other is from the player, and how much more he is turned; null for nobody.</summary>
    public (double Ahead, double Aside, double Turned)? Mate { get; init; }

    /// <summary>How high the camera looks down from, in degrees.</summary>
    public FilmGlide Pitch { get; init; } = Still(Camera.CameraRig.DefaultPitchDegrees);

    /// <summary>How far off the camera is, in metres.</summary>
    public FilmGlide Distance { get; init; } = Still(Camera.CameraRig.DefaultDistanceMetres);

    /// <summary>How far round the player the camera has gone, in degrees.</summary>
    public FilmGlide Aside { get; init; }

    /// <summary>How wide the camera sees, in degrees from top to bottom.</summary>
    public FilmGlide Lens { get; init; } = Still(75);

    /// <summary>The part of the shot, 0 to 1, whose camera is where the camera stands all through; null when it goes along with the player.</summary>
    public double? Stands { get; init; }

    /// <summary>The part of the shot, 0 to 1, when the player is where the camera looks all through; null when it follows him.</summary>
    public double? Gaze { get; init; }

    /// <summary>The weather that comes, and in which second; null when it stays.</summary>
    public (byte Weather, double At)? Then { get; init; }

    /// <summary>The name of the silo's state; null while it is closed.</summary>
    public string? Silo { get; init; }

    /// <summary>The step of the silo's job that is worked on; null for none.</summary>
    public int? Work { get; init; }

    /// <summary>The step that the other is at; null for none.</summary>
    public int? MateWork { get; init; }

    /// <summary>What the player and the other have on their backs, in kilograms.</summary>
    public (double Own, double Mate) LoadKg { get; init; }

    /// <summary>The second when a shot falls; null for none.</summary>
    public double? ShotAt { get; init; }

    /// <summary>The second when the buoys that are near begin to hear the player; null for never.</summary>
    public double? HeardAt { get; init; }

    /// <summary>Whether the player is seen.</summary>
    public bool IsSeen { get; init; } = true;

    /// <summary>Whether it comes out of the dark.</summary>
    public bool FadesIn { get; init; }

    /// <summary>Whether it goes into the dark.</summary>
    public bool FadesOut { get; init; }

    /// <summary>Which way they walk so many seconds into the shot.</summary>
    public double WayAt(double seconds) => Ways[Leg(seconds)];

    /// <summary>How fast they walk so many seconds into the shot.</summary>
    public double SpeedAt(double seconds) => SpeedOf(Leg(seconds));

    /// <summary>How far they have walked then, in metres along x and z.</summary>
    public (double X, double Z) WalkedAt(double seconds)
    {
        var (x, z) = (0.0, 0.0);
        if (Round is not null)
        {
            // One who keeps his face to a mark goes in a bow, which is so many short straight ways; each by where the mark is from the middle of it.
            var steps = (int)Math.Ceiling(Math.Max(seconds, 0) / BowSeconds);
            for (var step = 0; step < steps; step++)
            {
                var (from, to) = (step * BowSeconds, Math.Min((step + 1) * BowSeconds, seconds));
                var half = Along(HeadingFrom(x, z) + WayAt(from), SpeedAt(from) * (to - from) / 2);
                var whole = Along(HeadingFrom(x + half.X, z + half.Z) + WayAt(from), SpeedAt(from) * (to - from));
                (x, z) = (x + whole.X, z + whole.Z);
            }

            return (x, z);
        }

        var each = Seconds / Ways.Count;
        for (var leg = 0; leg <= Leg(seconds); leg++)
        {
            var gone = Along(Heading + Ways[leg], SpeedOf(leg) * (leg == Ways.Count - 1 ? seconds - (leg * each) : Math.Min(seconds - (leg * each), each)));
            (x, z) = (x + gone.X, z + gone.Z);
        }

        return (x, z);
    }

    /// <summary>Which way the player looks so many seconds into the shot.</summary>
    public double HeadingAt(double seconds)
    {
        if (Round is null)
        {
            return Heading;
        }

        var (x, z) = WalkedAt(seconds);
        return HeadingFrom(x, z);
    }

    private double HeadingFrom(double x, double z)
    {
        var (markX, markZ) = Along(Heading, Round ?? 0);
        return Bodies.Gait.Bearing(markX - x, markZ - z);
    }

    private static (double X, double Z) Along(double heading, double metres)
    {
        var (sin, cos) = Math.SinCos(heading * Math.PI / 180);
        return (metres * sin, -metres * cos);
    }

    private double SpeedOf(int leg) => Speeds[Speeds.Count == 1 ? 0 : leg];

    private int Leg(double seconds) => Math.Clamp((int)Math.Floor(seconds / Seconds * Ways.Count), 0, Ways.Count - 1);

    /// <summary>The part of the shot whose camera's place it is when <paramref name="share"/> of it has gone.</summary>
    public double StandsAt(double share) => Stands ?? share;

    /// <summary>The part of the shot whose player the camera looks at when <paramref name="share"/> of it has gone.</summary>
    public double GazesAt(double share) => Gaze ?? share;

    /// <summary>The shots of a script: a line each, and those that begin with # are for people.</summary>
    /// <exception cref="FormatException">Something in a line cannot be understood, and the message has the line; or some of the shots have the word <c>woman</c> and others not.</exception>
    public static IReadOnlyList<FilmShot> ReadAll(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        FilmShot[] shots = [.. lines.Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').Select(Read)];
        // The bodies are made once, for all of them.
        return shots.Select(s => s.IsWoman).Distinct().Count() > 1 ? throw new FormatException("some of the shots have the word woman and others not") : shots;
    }

    /// <summary>The shot of a line.</summary>
    /// <exception cref="FormatException">Something in it cannot be understood; the message has the line.</exception>
    public static FilmShot Read(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        try
        {
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < 6)
            {
                throw new FormatException("a shot is at least a name, seconds, a time, a weather, a place and a heading");
            }

            var place = Numbers(words[4], 2, 2);
            var shot = new FilmShot { Name = words[0], Seconds = Number(words[1]), DayMs = DayClock.Parse(words[2]), Weather = WeatherOf(words[3]), X = place[0], Z = place[1], Heading = Number(words[5]) };
            shot = words.Skip(6).Aggregate(shot, With);
            return shot.Speeds.Count == 1 || shot.Speeds.Count == shot.Ways.Count ? shot : throw new FormatException($"{shot.Speeds.Count} speeds are neither one nor one for each of {shot.Ways.Count} ways");
        }
        catch (Exception e) when (e is FormatException or ArgumentException or OverflowException)
        {
            throw new FormatException($"'{line}' is no shot: {e.Message}", e);
        }
    }

    private static FilmShot With(FilmShot shot, string word)
    {
        var (name, value) = word.Split('=', 2) is [var n, var v] ? (n, v) : (word, "");
        return name switch
        {
            "speed" => shot with { Speeds = Numbers(value, 1, 16) },
            "way" => shot with { Ways = Numbers(value, 1, 16) },
            "strolls" => shot with { Strolls = true },
            "woman" => shot with { IsWoman = true },
            "aims" => shot with { Aims = true },
            "round" => shot with { Round = Number(value) is > 0 and var metres ? metres : throw new FormatException($"'{word}' is not ahead") },
            "mate" => shot with { Mate = Numbers(value, 2, 3) is var m ? (m[0], m[1], m.Length > 2 ? m[2] : 0) : null },
            "pitch" => shot with { Pitch = Glide(value) },
            "distance" => shot with { Distance = Glide(value) },
            "aside" => shot with { Aside = Glide(value) },
            "lens" => shot with { Lens = Glide(value) },
            "stands" => shot with { Stands = Part(value) },
            "gaze" => shot with { Gaze = Part(value) },
            "then" when value.Split('@') is [var weather, var at] => shot with { Then = (WeatherOf(weather), Number(at)) },
            "silo" => shot with { Silo = value },
            "work" => Numbers(value, 1, 2) is var steps ? shot with { Work = (int)steps[0], MateWork = steps.Length > 1 ? (int)steps[1] : null } : shot,
            "load" => shot with { LoadKg = Numbers(value, 1, 2) is var kg ? (kg[0], kg[^1]) : default },
            "shot" => shot with { ShotAt = Number(value) },
            "heard" => shot with { HeardAt = Number(value) },
            "nobody" => shot with { IsSeen = false },
            "fade" when value is "in" or "out" or "both" => shot with { FadesIn = value != "out", FadesOut = value != "in" },
            _ => throw new FormatException($"'{word}' is not known"),
        };
    }

    private static FilmGlide Still(double value) => new(value, value);

    private static FilmGlide Glide(string text) => text.Split(':') is [var from, var to] ? new(Number(from), Number(to)) : Still(Number(text));

    private static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static double Part(string text) => Number(text) is >= 0 and <= 1 and var part ? part : throw new FormatException($"'{text}' is no part of a shot, 0 to 1");

    private static double[] Numbers(string text, int least, int most)
    {
        var all = text.Split(',').Select(Number).ToArray();
        return all.Length >= least && all.Length <= most ? all : throw new FormatException($"'{text}' has not the numbers it is to have");
    }

    private static byte WeatherOf(string word) => word switch
    {
        "clear" => 0,
        "fog" => 1,
        "rain" => 2,
        _ => throw new FormatException($"'{word}' is no weather"),
    };
}
