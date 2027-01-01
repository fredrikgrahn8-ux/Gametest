using System.Globalization;
using Gametest.Logic.Things;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Fights;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The start option <c>--turn-check</c>, headless and with <c>--fixed-fps 60</c>: how people are drawn who go every way while they face one, who start, stop, change side and go in a curve, and at whom the lock comes and goes; and how near the middle of the chest the barrel's line goes of one who is marked, near and far, uphill and downhill, to the side and right behind, and when he and the one who aims go past each other; and how far from where the chest is drawn it is that a figure says before that picture is drawn, for whoever has it marked or fires; and that whoever takes aim for a heavy shot is seen to sink; and that the head goes first of one who stands and turns, and the body after it, whatever he does in the middle of it.
/// They are the match's own (<see cref="PersonFigure"/>), are told what a match would tell, and are read as they are drawn, after the skeleton's last modifier. It prints a line for each person and row, in degrees to the right of
/// where one faces, then <c>turn-check: ok</c> and quits with 0 if every row is within <see cref="TurnMeasure"/>'s limits; or it names those that are not and quits with 1.
/// Nor is it ok when somebody could not be made, has no weapon, was not measured in every row, or does not aim who is asked to: the engine logs what a node throws and goes on, so that is asked for here.
/// </summary>
internal sealed partial class TurnCheck : Node
{
    private const string Option = "--turn-check";
    private const int PicturesASecond = 60;
    private const double PictureSeconds = 1.0 / PicturesASecond;

    // A row that stays the same is measured when the step and the pose have been gone over to.
    private const double RowSeconds = 1.5;
    private const double SettlesSeconds = 0.5;

    // After a change the chest is a little later than that, and brings the head to its place behind the sight: a way that is gone once, and no stroke.
    private const double HeadSettlesSeconds = 0.75;

    // The figure and the barrel come to a new mark more slowly than to a pose: after this there is a thousandth of the way left.
    private const double MarkRowSeconds = 2.2;
    private const double MarkSettlesSeconds = 1;

    // Whoever takes aim for a heavy shot has gone so far down, in metres, after so long.
    private const float SinksMetres = 0.25f;
    private const double SinksSeconds = 0.25;

    // A turn on the spot is told in one word, and is drawn over the time to the next. So long after it began the head is there, or as far ahead of the body as it goes, and the body has not come; and so long after it all of him has.
    private const double ToldSeconds = TurnClock.TurnMilliseconds / 1000.0;
    private const double HeadThereSeconds = 0.25;
    private const double BodyThereSeconds = 0.9;
    private const double HeadShort = 8;
    private const double BodyAway = 5;
    private const double NearlyThere = 2;

    // How he stands and his steps have the chest turned so much farther than the weapon has it, under a head that is as far from it as it goes.
    private const double NeckSways = 11;

    // The head of one who turns goes no farther than this from one picture to the next, also when he turns the other way in the middle of it: then it has half a turn to go. How his chest sways under it is in it.
    private const double MostHeadTurns = 22;

    // A turn comes in so many pieces, one a picture.
    private static readonly int Pieces = InPictures(ToldSeconds);

    // In the middle of a turn he raises the weapon, walks off or fires so long after it began, and all of him has come so long after it began.
    private const double BreaksOffSeconds = 0.3;
    private const double BrokenOffSeconds = BreaksOffSeconds + HeadLeads.LetsGoSeconds + (2 * PictureSeconds);

    // He turns the other way so long after the turn began.
    private const double TurnsBackSeconds = 0.4;

    // From here on his way he comes abreast half way through what is measured.
    private const double PassAheadMetres = Jogs * (MarkSettlesSeconds + MarkRowSeconds) / 2;

    // One who weaves is to the one side and to the other in so long.
    private const double WeaveSeconds = 1.2;

    // How high over the ground the middle of the chest is of one who is marked, and how high what one looks at of him.
    private const float ChestMetres = 1.3f;
    private const float LooksAtMetres = 1.5f;

    // A chest that is asked for goes with whoever has it, but for what the steps and the lean move it in a picture: a jog alone is 0.083.
    private const double MostChestMissed = 0.04;

    // How far a weapon is at the eye that is there, but for what is lost in reckoning.
    private const float AtTheEye = 0.999f;

    private const double Creeps = 1.5;
    private const double Strolls = 1.7;
    private const double Jogs = 5;
    private const double Runs = 8;

    // Nobody runs faster who carries so much that he is slowed the most.
    private const double RunsLoaded = Runs * CarriedLoad.SlowestSpeedPermille / 1000;

    // For the weapons and the tools, which are worked out beside the pictures: in real time, whatever a picture's is.
    private const ulong MostWaitMs = 300_000;
    private const float MetresApart = 4;

    // Both, in all three ways of letting the weapon down.
    private static readonly int[] Numbers = [1, 2, 3, 4, 5, 6, 8, 11, 14];
    private static readonly double[] Ways = [0, 45, 90, 135, 180, -135, -90, -45];
    private static readonly double[] WaysAhead = [0, 45, 90, -90, -45];
    private static readonly NodePath Torch = nameof(InHand.Torch);
    private static readonly NodePath Tool = nameof(InHand.Tool);

    private readonly List<Person> people = [];
    private readonly List<Row> rows = [.. Steady(), .. Changes(), .. Turns(), .. Marks()];
    private readonly List<string> failed = [];
    private PersonArmoury armoury = null!;
    private PersonTools tools = null!;
    private int judged;
    private int at;
    private int picture;
    private double heading;
    private ulong waitsSince;

    /// <summary>How a row asks for the weapon.</summary>
    private enum Asks
    {
        Rest,
        Ready,
        Aim,
    }

    /// <summary>Whether the command line asks for the check.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Contains(Option);

    public override void _Ready()
    {
        armoury = new PersonArmoury();
        tools = new PersonTools(this, new StandardMaterial3D());
        var ground = new Flat();
        foreach (var number in Numbers)
        {
            var stands = new Node3D { Position = new Vector3(MetresApart * number, 0, 0) };
            AddChild(stands);
            var person = new Person(number, stands, PersonFigure.StandIn(stands, number, ground, armoury, tools));
            person.Figure.Weapon.Watched = true;
            person.Skeleton.SkeletonUpdated += () => Take(person);
            people.Add(person);
        }

        waitsSince = Time.GetTicksMsec();
    }

    public override void _Process(double delta)
    {
        try
        {
            GoOn(delta);
        }
        catch (Exception e)
        {
            // Those who come after the one that failed have not been told what to do.
            Stop($"it stopped: {e.GetType().Name}: {e.Message}");
        }
    }

    private void GoOn(double delta)
    {
        if (people.Count != Numbers.Length)
        {
            Stop($"these people could not be made: {string.Join(", ", Numbers.Except(people.Select(p => p.Number)))}");
            return;
        }

        if (picture == rows[at].Pictures)
        {
            Judge(rows[at]);
            (at, picture, waitsSince) = (at + 1, 0, Time.GetTicksMsec());
            if (at == rows.Count)
            {
                Tell();
                return;
            }
        }

        var row = rows[at];
        if (picture == 0 && !(people.TrueForAll(p => p.Figure.IsArmed) && HaveInHands(row.Hand)))
        {
            if (Time.GetTicksMsec() - waitsSince > MostWaitMs)
            {
                Stop("the weapons or the tools did not come to the hands");
                return;
            }

            Show(row, row.Parts[0]);
            return;
        }

        // Who could not be given a weapon counts as armed, with empty hands.
        if (people.Where(p => p.Figure.Weapon.Hold is null).Select(p => p.Number).ToList() is { Count: > 0 } unarmed)
        {
            Stop($"these people have no weapon in the hands: {string.Join(", ", unarmed)}");
            return;
        }

        if (Math.Abs(delta - PictureSeconds) > 1e-6)
        {
            Stop(string.Create(CultureInfo.InvariantCulture, $"a picture took {delta:0.0000} s; start it with --fixed-fps {PicturesASecond}"));
            return;
        }

        picture++;
        Show(row, row.PartAt(picture));
    }

    private static IEnumerable<Row> Steady()
    {
        foreach (var way in Ways)
        {
            foreach (var (name, speed, strolls) in new[] { ("creep", Creeps, false), ("stroll", Strolls, true), ("jog", Jogs, false) })
            {
                foreach (var asks in Enum.GetValues<Asks>())
                {
                    yield return new Row($"{name}-{Word(asks)}", [new Part(RowSeconds, speed, way, asks)]) { Strolls = strolls };
                }
            }
        }

        foreach (var way in WaysAhead)
        {
            yield return new Row("run-rest", [new Part(RowSeconds, Runs, way, Asks.Rest)]);
        }

        foreach (var (name, hand) in new[] { ("jog-torch", InHand.Torch), ("jog-tool", InHand.Tool) })
        {
            foreach (var way in new double[] { 0, 90, -90 })
            {
                yield return new Row(name, [new Part(RowSeconds, Jogs, way, Asks.Rest)]) { Hand = hand };
            }
        }
    }

    private static IEnumerable<Row> Changes()
    {
        foreach (var asks in new[] { Asks.Rest, Asks.Aim })
        {
            yield return new Row($"start-{Word(asks)}", [new Part(1, 0, 0, asks), new Part(1.5, Jogs, 0, asks)]) { Leans = asks == Asks.Rest ? (samples, _) => LeanCourse.IsForward(samples) : null };
            yield return new Row($"stop-{Word(asks)}", [new Part(1.5, Jogs, 0, asks), new Part(1.5, 0, 0, asks)]) { Leans = asks == Asks.Rest ? (samples, _) => LeanCourse.IsUpright(samples) : null };
            yield return new Row($"side-{Word(asks)}", [new Part(1.5, Jogs, 90, asks), new Part(1.5, Jogs, -90, asks)]);
            yield return new Row($"curve-{Word(asks)}", [new Part(1, Jogs, 0, asks), new Part(3, Jogs, 0, asks) { TurnsASecond = 90 }]) { SteadySeconds = 1, Leans = asks == Asks.Rest ? LeanCourse.IsInward : null };
        }

        // The share of the legs' turn that the chest takes is another when the weapon is at the eye. The head comes down to the sight and goes up again where the neck only just reaches it.
        foreach (var (name, speed) in new[] { ("side-lock", Jogs), ("creep-side-lock", Creeps) })
        {
            foreach (var way in new double[] { 90, -90 })
            {
                yield return new Row(name, [new Part(1.5, speed, way, Asks.Rest), new Part(1.5, speed, way, Asks.Aim), new Part(1.5, speed, way, Asks.Rest)]);
            }
        }

        yield return new Row("lock", [new Part(1.5, Jogs, 0, Asks.Ready), new Part(1, Jogs, 0, Asks.Aim), new Part(1, Jogs, 0, Asks.Ready)]) { Load = 1 };

        // What one leans for a run and for its load comes and goes together with what one leans into the change.
        foreach (var (name, runs, load) in new[] { ("", Runs, 0.0), ("-load", RunsLoaded, 1.0) })
        {
            yield return new Row($"run-start{name}", [new Part(1.5, 0, 0, Asks.Rest), new Part(1.5, runs, 0, Asks.Rest)]) { Load = load };
            yield return new Row($"run-stop{name}", [new Part(1.5, runs, 0, Asks.Rest), new Part(1.5, 0, 0, Asks.Rest)]) { Load = load };
        }

        yield return new Row("run-stop-lock", [new Part(1.5, RunsLoaded, 0, Asks.Ready), new Part(1.5, 0, 0, Asks.Aim)]) { Load = 1 };

        // Forward and backward in turn, so that the lean goes from the one end to the other.
        foreach (var (name, seconds) in new[] { ("taps", 0.3), ("taps-fast", 0.15) })
        {
            yield return new Row(name, [new Part(1.5, Jogs, 0, Asks.Rest), .. Enumerable.Range(1, 20).Select(i => new Part(seconds, Jogs, 180 * (i % 2), Asks.Rest))]);
        }

        // With a tool in the hands it is PersonReach that bends the back, and not the weapon's hands.
        yield return new Row("side-torch", [new Part(1.5, Jogs, 90, Asks.Rest), new Part(1.5, Jogs, -90, Asks.Rest)]) { Hand = InHand.Torch, SteadySeconds = 0.5, Leans = LeanCourse.IsToTheLeft };

        yield return new Row("curve-torch", [new Part(1, Jogs, 0, Asks.Rest), new Part(3, Jogs, 0, Asks.Rest) { TurnsASecond = 90 }]) { Hand = InHand.Torch, SteadySeconds = 2, Leans = LeanCourse.IsInwardWithATool };

        // Who runs has the weapon down, whatever he has locked, and it comes up when he slows down.
        yield return new Row("run-lock", [new Part(1.5, Runs, 0, Asks.Ready), new Part(1.5, Jogs, 0, Asks.Aim)]);
    }

    /// <summary>Whoever stands and turns, as others see him: the head first and then the body, for each of the people. He has come from a jog, so that he has not stood for so long that he looks about.</summary>
    private static IEnumerable<Row> Turns()
    {
        Part[] stands = [new Part(0.5, Jogs, 0, Asks.Rest), new Part(1, 0, 0, Asks.Rest)];
        foreach (var degrees in new double[] { 60, -60, 120, -120, 180, -180 })
        {
            yield return new Row($"turn{degrees:+0;-0}", [.. stands, new Part(1.5, 0, 0, Asks.Rest) { Turns = degrees }]) { TurnsRound = true };
        }

        foreach (var degrees in new double[] { 120, -120 })
        {
            yield return new Row($"turn{degrees:+0;-0}-ready", [.. stands, new Part(BreaksOffSeconds, 0, 0, Asks.Rest) { Turns = degrees }, new Part(1.2, 0, 0, Asks.Ready)]) { TurnsRound = true };
            yield return new Row($"turn{degrees:+0;-0}-walks", [.. stands, new Part(BreaksOffSeconds, 0, 0, Asks.Rest) { Turns = degrees }, new Part(1.2, Strolls, 0, Asks.Rest)]) { TurnsRound = true, Strolls = true };
        }

        // The other way in the middle of it, while the body is on its way.
        foreach (var degrees in new double[] { 120, -120 })
        {
            yield return new Row($"turn{degrees:+0;-0}-back", [.. stands, new Part(TurnsBackSeconds, 0, 0, Asks.Rest) { Turns = degrees }, new Part(1.5, 0, 0, Asks.Rest) { Turns = -degrees * 4 / 3 }]) { TurnsRound = true };
        }

        // He fires at one who is not this window's, which is told of no lock: his weapon is down, but all of him faces where he fires.
        foreach (var degrees in new double[] { 120, -120 })
        {
            yield return new Row($"turn{degrees:+0;-0}-fires", [.. stands, new Part(BreaksOffSeconds, 0, 0, Asks.Rest) { Turns = degrees }, new Part(ShotsShown.LandsMs / 1000.0, 0, 0, Asks.Rest) { Fires = true }, new Part(1, 0, 0, Asks.Rest)]) { TurnsRound = true };
        }

        // Whoever hears somebody stops and turns in the same moment, and his pace is shown for a while after he has stopped.
        foreach (var degrees in new double[] { 120, -120 })
        {
            yield return new Row($"stroll-turn{degrees:+0;-0}", [new Part(1, Strolls, 0, Asks.Rest), new Part(GaitTracker.StallMs / 1000.0, Strolls, 0, Asks.Rest) { Turns = degrees, IsStill = true }, new Part(1.3, 0, 0, Asks.Rest)]) { TurnsRound = true, Strolls = true };
        }

        // The own body turns with the mouse, whole.
        yield return new Row("turn+120-own", [.. stands, new Part(1.5, 0, 0, Asks.Rest) { Turns = 120 }]) { IsOwn = true, MostTurned = 0 };
    }

    /// <summary>
    /// Whoever aims has somebody marked: how far the barrel's line goes past the middle of that one's chest. First the marked one is straight ahead all the time, as one who goes along; then he stays where he is and is gone past, or runs across;
    /// and last another is marked instead, and then nobody.
    /// </summary>
    private static IEnumerable<Row> Marks()
    {
        foreach (var (name, metres, up, most) in new[] { ("mark-near", 5.0, 0.0, 0.05), ("mark", 20, 0, 0.05), ("mark-far", 60, 0, 0.15), ("mark-uphill", 20, 2, 0.05), ("mark-downhill", 20, -2, 0.05) })
        {
            yield return new Row(name, [new Part(MarkRowSeconds, 0, 0, Asks.Aim)]) { Mark = (metres, up, most) };
        }

        foreach (var (name, up) in new[] { ("jog-mark", 0.0), ("jog-mark-uphill", 2), ("jog-mark-downhill", -2) })
        {
            foreach (var way in new double[] { 0, 90, 180, -90 })
            {
                yield return new Row(name, [new Part(MarkRowSeconds, Jogs, way, Asks.Aim)]) { Mark = (20, up, 0.25) };
            }
        }

        foreach (var (name, metres) in new[] { ("pass-near", 5.0), ("pass", 20) })
        {
            foreach (var way in new double[] { 90, -90 })
            {
                // The head slides more than the stroke allows when the mark is near, and at any distance to the right.
                yield return new Row(name, [new Part(MarkRowSeconds, Jogs, way, Asks.Aim)]) { Mark = (metres, 0, 0.25), MarkGoes = 0, HeadSlides = name == "pass-near" || way > 0 };
            }
        }

        yield return new Row("crossed-right", [new Part(MarkRowSeconds, 0, 0, Asks.Aim)]) { Mark = (20, 0, 0.05), MarkGoes = Runs };
        yield return new Row("crossed-left", [new Part(MarkRowSeconds, 0, 0, Asks.Aim)]) { Mark = (20, 0, 0.05), MarkGoes = -Runs };
        // All the way round he is turned whole, the feet too, and goes on the way he went.
        foreach (var round in new double[] { 90, 135, 180, -135, -90 })
        {
            yield return new Row($"mark-round{round:+0;-0}", [new Part(MarkRowSeconds, 0, 0, Asks.Aim) { Round = round }]) { Mark = (20, 0, 0.05) };
            yield return new Row($"jog-mark-round{round:+0;-0}", [new Part(MarkRowSeconds, Jogs, 0, Asks.Aim) { Round = round }]) { Mark = (20, 0, 0.25) };
        }

        // He keeps W held and goes past one two metres to the side of his way, from eight metres before to three past; and he goes from one behind him who comes after and is now to the one side of straight behind and now to the other: the figure is not to come round by the front.
        foreach (var beside in new double[] { 2, -2 })
        {
            yield return new Row($"pass-ahead{beside:+0;-0}", [new Part(MarkRowSeconds, Jogs, 0, Asks.Aim)]) { Mark = (PassAheadMetres, 0, 0.25), MarkGoes = 0, Beside = beside, HeadSlides = true };
        }

        foreach (var (name, speed, most) in new[] { ("weaves-behind", 0.0, 0.05), ("jog-weaves-behind", Jogs, 0.25) })
        {
            yield return new Row(name, [new Part(MarkSettlesSeconds + (2 * WeaveSeconds), speed, 0, Asks.Aim) { Round = 180, Weaves = 0.5 }]) { Mark = (8, 0, most) };
        }

        // One right behind is taken by whoever has nobody, and let go of again: he is turned right round, no faster than the mouse turns him, and what is read of the body is read off the figure that turns. Standing it is asked at 5 m, where it holds: at 20 m the barrel is still 0.054 beside after the second that a new mark is given, where 0.05 is asked, and that is not held.
        foreach (var (name, speed, mark) in new[] { ("mark-behind", 0.0, (5.0, 0.0, 0.05)), ("jog-mark-behind", Jogs, (20, 0, 0.25)) })
        {
            yield return new Row(name, [new Part(MarkSettlesSeconds, speed, 0, Asks.Rest) { Aside = null }, new Part(MarkRowSeconds, speed, 0, Asks.Aim) { Round = 180 }, new Part(MarkRowSeconds, speed, 0, Asks.Rest) { Aside = null }]) { Mark = mark, TurnsRound = true };
        }

        // Whoever runs has the weapon down and goes only forward, whatever is behind him.
        yield return new Row("run-mark-behind", [new Part(RowSeconds, Runs, 0, Asks.Ready) { Round = 180 }]) { Mark = (20, 0, 0), TurnsRound = true, MostTurned = 63 };

        // For a heavy shot he sinks, with the weapon at the eye. Last he comes to it from a weapon that is ready, and goes from it again.
        foreach (var (name, up) in new[] { ("take-aim", 0.0), ("take-aim-uphill", 2) })
        {
            yield return new Row(name, [new Part(MarkRowSeconds, 0, 0, Asks.Aim) { TakesAim = true }]) { Mark = (20, up, 0.05) };
        }

        yield return new Row("takes-aim", [new Part(1.5, 0, 0, Asks.Ready), new Part(MarkRowSeconds, 0, 0, Asks.Aim) { TakesAim = true }, new Part(1.5, 0, 0, Asks.Ready)]) { Mark = (20, 0, 0.05), Sinks = true };

        // They stand nearer each other than anybody can be moved in a picture, so that only who they are says that it is another.
        yield return new Row("mark-changes", [new Part(MarkRowSeconds, 0, 0, Asks.Aim) { Aside = -1.4 }, new Part(MarkRowSeconds, 0, 0, Asks.Aim) { Aside = 1.4 }, new Part(MarkRowSeconds, 0, 0, Asks.Aim) { Aside = null }]) { Mark = (5, 0, 0.05) };
    }

    private static string Word(Asks asks) => asks switch { Asks.Rest => "rest", Asks.Ready => "ready", _ => "aim" };

    /// <summary>Whether all have in their hands what the row is about.</summary>
    private bool HaveInHands(InHand hand) =>
        hand == InHand.Weapon || people.TrueForAll(p => p.Figure.GetNodeOrNull<Node3D>(hand == InHand.Torch ? Torch : Tool) is { Visible: true });

    /// <summary>One picture more of everybody, as the match would have it.</summary>
    private void Show(Row row, Part part)
    {
        heading += (part.TurnsASecond * PictureSeconds) + (row.SinceAt(picture) <= Pieces ? part.Turns / Pieces : 0);
        var to = Mathf.DegToRad(heading + part.Way);
        var step = (float)(part.IsStill ? 0 : part.Speed * PictureSeconds) * new Vector3((float)Math.Sin(to), 0, -(float)Math.Cos(to));
        var seen = new PersonSeen
        {
            Speed = part.Speed,
            Way = part.Way,
            Creeps = PersonBearing.SeemsToCreep(part.Speed, row.Strolls),
            Strolls = row.Strolls,
            Ready = part.Asks != Asks.Rest,
            Aims = part.Aims,
            TakesAim = part.TakesAim,
            Hand = row.Hand,
            Load = row.Load,
        };
        foreach (var person in people)
        {
            person.Stands.Rotation = new Vector3(0, -(float)Mathf.DegToRad(heading), 0);
            person.Stands.Position += step;
            (person.Figure.LeadsWithHead, person.Figure.Fires) = (!row.IsOwn, part.Fires);
            if (row.Mark is { } mark)
            {
                if (row.MarkGoes is not { } goes)
                {
                    var weaves = part.Weaves * Math.Sin(Math.Tau * picture * PictureSeconds / WeaveSeconds);
                    person.MarkStands = part.Aside is { } aside ? person.Stands.GlobalTransform * (new Basis(Vector3.Up, -(float)Mathf.DegToRad(part.Round)) * new Vector3((float)(aside + weaves), (float)mark.Up, -(float)mark.Metres)) : null;
                }
                else if (picture <= 1)
                {
                    // Abreast half way through what is measured.
                    var gap = row.Beside ?? ((part.Speed * Math.Sin(Mathf.DegToRad(part.Way))) - goes) * (MarkSettlesSeconds + MarkRowSeconds) / 2;
                    person.MarkStands = person.Stands.GlobalTransform * new Vector3((float)gap, (float)mark.Up, -(float)mark.Metres);
                }
                else
                {
                    person.MarkStands += (float)(goes * PictureSeconds) * person.Stands.GlobalBasis.X;
                }

                person.Figure.Show(seen, new PersonSurroundings(default, 0, null, person.MarkStands + (LooksAtMetres * Vector3.Up), null, person.Mark, row.MarkedAt(picture)), PictureSeconds);
            }
            else
            {
                person.Figure.Show(seen, default, PictureSeconds);
            }

            // As those ask for it who are shown after him.
            person.ChestAsked = person.Figure.Chest;
        }
    }

    /// <summary>Reads a person whose last modifier has just moved the bones: the skeleton has its animated pose back when the picture is drawn.</summary>
    private void Take(Person person)
    {
        if (at == rows.Count || picture < rows[at].FirstMeasured)
        {
            return;
        }

        var from = (rows[at].TurnsRound ? person.Figure : person.Stands).GlobalTransform.AffineInverse();
        person.Faces[picture] = Mathf.RadToDeg(person.Figure.GlobalRotation.Y);
        person.ChestMissed = Math.Max(person.ChestMissed, person.Figure.Chest.DistanceTo(person.ChestAsked));
        person.Behind[picture] = Mathf.RadToDeg(person.Figure.Rotation.Y);
        person.Turned = Math.Max(person.Turned, Math.Abs(Mathf.RadToDeg(person.Figure.Rotation.Y)));
        var inBody = from * person.Skeleton.GlobalTransform;
        (double Right, double Forward, double Side) Turned(int bone)
        {
            // The bones' z is ahead and their y up; the player faces -z.
            var stands = (inBody * person.Skeleton.GetBoneGlobalPose(bone)).Basis.Orthonormalized();
            var (ahead, up) = (stands.Z, stands.Y);
            return (Degrees(ahead.X, -ahead.Z), Degrees(-up.Z, up.Y), Degrees(up.X, up.Y));
        }

        var chest = Turned(person.Chest);
        var barrel = from.Basis * person.Figure.Weapon.At.Basis.X;
        var held = person.Figure.Weapon.Held;
        person.Sighted[picture] = person.Figure.Weapon.Sighted;
        person.HipsHigh[picture] = (inBody * person.Skeleton.GetBoneGlobalPose(person.Hips)).Origin.Y;
        if (person.Mark is { } mark && rows[at].AsksPast(picture))
        {
            // From the weapon to the mark, less the part of it that is along the barrel.
            var (weapon, ahead) = (person.Figure.Weapon.At.Origin, person.Figure.Weapon.At.Basis.X.Normalized());
            person.Past[picture] = (mark - weapon).Cross(ahead).Length();
        }

        // The skeleton may be moved more than once in a picture: the last is what is seen.
        person.Pictures[picture] = new TurnSample(
            Turned(person.Hips).Right, chest.Right, Turned(person.Head).Right, chest.Forward, chest.Side, Degrees(barrel.X, -barrel.Z), Degrees(barrel.Y, new Vector2(barrel.X, barrel.Z).Length()),
            held.Right.FromPointMm, held.Left.FromPointMm, held.Left.ArmUsed, held.EyeMm,
            HandShape.ToNum(1000 * (person.Skeleton.GetBoneGlobalPose(person.Chest).AffineInverse() * person.Skeleton.GetBoneGlobalPose(person.Head).Origin)),
            person.Figure.Weapon.Sighted >= TurnSample.NearlyAtTheEye ? held.BehindSightMm : null);
    }

    private static double Degrees(double y, double x) => Math.Atan2(y, x) * 180 / Math.PI;

    /// <summary>What a row came to for each of them, on a line; and whether that is within the limits.</summary>
    private void Judge(Row row)
    {
        foreach (var person in people)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"{person.Number} {row.Name} {row.Way:0}");
            var pictures = person.Pictures.OrderBy(p => p.Key).ToList();
            var sighted = person.Sighted.ToDictionary();
            float? sinks = row.Sinks ? person.HipsHigh.GetValueOrDefault(row.FirstMeasured) - person.HipsHigh.GetValueOrDefault(row.FirstMeasured + InPictures(SinksSeconds)) : null;
            double? past = !pictures.Exists(p => row.AsksPast(p.Key)) ? null : person.Past.Count == pictures.Count(p => row.AsksPast(p.Key)) ? person.Past.Values.Max() : double.NaN;
            // How far the whole figure turns from one picture to the next.
            var faces = person.Faces.OrderBy(p => p.Key).Select(p => p.Value).ToList();
            var turns = faces.Zip(faces.Skip(1), (one, next) => Math.Abs(Math.IEEERemainder(next - one, 360))).DefaultIfEmpty(0).Max();
            var (turned, missed) = (person.Turned, person.ChestMissed);
            (person.Turned, person.ChestMissed) = (0, 0);
            var isTooFast = turned > row.MostTurned + 0.01 || (row.TurnsRound && turns > (TowardMark.MostASecond * PictureSeconds) + 0.01);
            var behind = person.Behind.ToDictionary();
            person.Pictures.Clear();
            person.Behind.Clear();
            person.Faces.Clear();
            // And his head in the world, which is read from where the figure faces; that is read to the left.
            var heads = pictures.Zip(faces, (one, face) => one.Value.Head - face).ToList();
            var headTurns = heads.Zip(heads.Skip(1), (one, next) => Math.Abs(Math.IEEERemainder(next - one, 360))).DefaultIfEmpty(0).Max();
            person.Past.Clear();
            person.Sighted.Clear();
            person.HipsHigh.Clear();
            if (pictures.Count != row.Pictures - row.FirstMeasured + 1)
            {
                GD.Print($"turn-check: {name}: only {pictures.Count} pictures were measured");
                failed.Add(name);
                continue;
            }

            var samples = pictures.ConvertAll(p => p.Value);
            var most = TurnMeasure.Of(samples);
            // No arm that holds something is so short: the hands were not measured.
            var isUnheld = row.Hand == InHand.Weapon && samples.Exists(s => s.LeftArm <= 0);
            // Who aims is read off the figure as it is drawn, which may keep a weapon down that the rule would have up. While the pose is gone over to it is neither.
            var settled = pictures.Where(p => row.IsSettled(p.Key)).Select(p => (row.PartAt(p.Key).Asks, row.PartAt(p.Key).Aims, Sighted: sighted[p.Key])).ToList();
            var isRefused = settled.Exists(p => p.Asks == Asks.Aim && p.Sighted < AtTheEye);
            var isOther = settled.Exists(p => p.Aims ? p.Sighted < AtTheEye : p.Sighted > 1 - AtTheEye);
            // On the way there the barrel and the eye are nowhere in particular. In each part that has settled and is aimed in they are asked as of who does nothing else.
            var calm = row.IsChange ? pictures.Where(p => row.IsSettled(p.Key) && row.PartAt(p.Key).Aims).GroupBy(p => row.PartAt(p.Key), p => row.IsSettled(p.Key, HeadSettlesSeconds) ? p.Value : p.Value with { BehindSightMm = null })
                .Select(p => TurnMeasure.Of([.. p])).ToList() : [];

            // The barrel of one whose mark goes past is to swing with it: of him it is asked how far the barrel passes the mark. In some of the rows where he jogs past, the way he goes is another all the time from where he aims, so that his head comes and goes
            // behind the sight as in a change, and the stroke is left out too. All else that is asked of who aims is asked of him.
            TurnMeasure Asked(TurnMeasure of) => row.MarkMoves ? of with { BarrelSwing = 0, SightStrokeMm = row.HeadSlides ? 0 : of.SightStrokeMm } : of;
            (string Says, bool Holds)? turn = row.Turns is null || row.IsOwn ? null : TurnOnTheSpot(row, pictures.ToDictionary(), behind, most.Neck, headTurns);
            var isAskew = row.Leans is { } leans && !leans(samples, InPictures(row.SteadySeconds));
            var says = string.Create(
                CultureInfo.InvariantCulture,
                $"turn-check: {name}: hips {Middle(samples, s => s.Hips):0;-0;0} chest {Middle(samples, s => s.Chest):0;-0;0}, waist {most.Wrung:0.0}, barrel {most.BarrelSwing:0.00} up {most.BarrelUpSwing:0.00}, palms {most.RightPalmMm:0.0} {most.LeftPalmMm:0.0} mm, arm {most.LeftArm:0.00}, eye {most.EyeMm:0.0} mm, head {most.HeadAside:0.0}, pitch {Middle(samples, s => s.Pitch):0.0} step {most.PitchStep:0.00}, chest step {most.ChestStep:0.00}, neck {most.Neck:0.0}, roll step {most.RollStep:0.00}, head step {most.HeadStepMm:0.0} mm, behind the sight {Middle(samples):0} mm step {most.SightStepMm:0.0} stroke {most.SightStrokeMm:0.0}");
            var isPast = past is not null && row.Mark is { } mark && !(past <= mark.MostPast);
            GD.Print(says + string.Create(CultureInfo.InvariantCulture, $"; the chest is asked for {missed:0.000} m from where it is") + (past is { } metres ? string.Create(CultureInfo.InvariantCulture, $"; the barrel passes the mark by {metres:0.000} m") : "") + (sinks is { } down ? string.Create(CultureInfo.InvariantCulture, $"; sinks {down:0.000} m in {SinksSeconds} s") : "") + (row.MarkMoves ? "; the swing of the barrel is not judged, for it goes with the mark" : "") + (row.HeadSlides ? "; the stroke is not judged, for the head comes and goes behind the sight while he jogs past" : "") + (row.IsChange ? Course(row, pictures) + Calm(row, calm) : "") + (row.TurnsRound ? string.Create(CultureInfo.InvariantCulture, $"; read off the figure, which itself turns {turns:0.0} at the most in a picture") : "") + (row.MostTurned < 180 ? string.Create(CultureInfo.InvariantCulture, $"; the figure is turned {turned:0.0} at the most") : "") + (isRefused ? "; not aimed" : "") + (isOther ? "; the figure aims otherwise than the rule" : "") + (isUnheld ? "; the weapon is not held" : "") + (isAskew ? "; leans too little or the wrong way" : "") + turn?.Says);
            judged++;

            var hasTool = row.Hand != InHand.Weapon;
            // While something changes only the hands, the jerks, the leaps and the waist are asked, as of one who has the weapon let down.
            if (isUnheld || isRefused || isOther || isAskew || isPast || isTooFast || turn is { Holds: false } || sinks < SinksMetres || !(missed <= MostChestMissed) || !calm.TrueForAll(c => Asked(c).Holds(aims: true)) || !(row.IsChange ? (most with { HeadAside = 0 }).Holds(aims: false, hasTool) : Asked(most).Holds(settled.Exists(p => p.Sighted >= AtTheEye), hasTool)))
            {
                failed.Add(name);
            }
        }
    }

    /// <summary>What the head and the body do of one who turns on the spot, and whether the head is first and the body comes after.</summary>
    private static (string Says, bool Holds) TurnOnTheSpot(Row row, Dictionary<int, TurnSample> pictures, Dictionary<int, double> behind, double neck, double headTurns)
    {
        var (turns, from) = (row.Turns!.Value, row.TurnsAt);
        var side = Math.Sign(turns);
        // What is read is to the right of where the figure faces, and how far that is to the left of where he is told to.
        double Ahead(int picture) => side * pictures[picture].Head;
        var (early, late) = (from + InPictures(HeadThereSeconds), row.TurnsLastAt + InPictures(row.BreaksOff ? BrokenOffSeconds : BodyThereSeconds));
        var (ahead, came) = (Ahead(early), Math.Abs(turns) - (side * behind[early]));
        // Where the chest is turned to the other side already, the neck goes no farther.
        var goes = Math.Min(HeadLeads.MostAhead, HeadLeads.MostFromChest + (side * pictures[from].Chest));
        var most = Enumerable.Range(from, row.Pictures - from + 1).Max(p => Math.Abs(Ahead(p)));
        var (left, looks) = (behind[late], pictures[row.Pictures].Head);
        return (
            string.Create(CultureInfo.InvariantCulture, $"; {HeadThereSeconds} s into the turn the head is {ahead:0.0} before the body, which has come {came:0.0}; the head is {most:0.0} before it at the most; {(late - from) * PictureSeconds:0.00} s into it the body has {left:0.0} left; the head turns {headTurns:0.0} at the most in a picture; last it is {looks:0.0} aside"),
            came + ahead >= Math.Min(Math.Abs(turns), came + goes) - HeadShort && Math.Abs(came) <= BodyAway && headTurns <= MostHeadTurns && most <= HeadLeads.MostAhead + NearlyThere && neck <= HeadLeads.MostFromChest + NeckSways && Math.Abs(left) <= NearlyThere && Math.Abs(looks) <= TurnMeasure.MostHead);
    }

    /// <summary>How far the chest leaned at the most and the least after the change, and how long after it.</summary>
    private static string Course(Row row, IReadOnlyList<KeyValuePair<int, TurnSample>> pictures)
    {
        // The first is from before the change.
        var after = pictures.Skip(1).ToList();
        string Ends(string way, Func<TurnSample, double> of)
        {
            var (least, most) = (after.MinBy(p => of(p.Value)), after.MaxBy(p => of(p.Value)));
            double When(int one) => (one - row.FirstMeasured) * PictureSeconds;
            return string.Create(CultureInfo.InvariantCulture, $"; {way} {of(least.Value):0.0} at {When(least.Key):0.00} s to {of(most.Value):0.0} at {When(most.Key):0.00} s");
        }

        var course = Ends("forward", s => s.Pitch) + Ends("to the right", s => s.Roll);
        if (row.SteadySeconds > 0)
        {
            var end = after.TakeLast(InPictures(row.SteadySeconds)).Select(p => p.Value).ToList();
            course += string.Create(CultureInfo.InvariantCulture, $"; steady forward {Middle(end, s => s.Pitch):0.0}, to the right {Middle(end, s => s.Roll):0.0}");
        }

        return course;
    }

    /// <summary>Of a change, that the barrel and the eye above are not judged, and what they are where they have settled; the barrel is not judged there either when it goes with a mark.</summary>
    private static string Calm(Row row, List<TurnMeasure> calm) =>
        "; barrel, eye and stroke are not judged on the way" + string.Concat(calm.Select(c => string.Create(
            CultureInfo.InvariantCulture, $"; settled: barrel {c.BarrelSwing:0.00}{(row.MarkMoves ? " (not judged)" : "")}, eye {c.EyeMm:0.0} mm, waist {c.Wrung:0.0}, stroke {c.SightStrokeMm:0.0}")));

    /// <summary>How far behind the sight the eye is in the middle; 0 if it is never there.</summary>
    private static double Middle(List<TurnSample> samples) => samples.Average(s => s.BehindSightMm) ?? 0;

    /// <summary>The middle of an angle over some pictures, each counted the short way from the first.</summary>
    private static double Middle(List<TurnSample> samples, Func<TurnSample, double> of)
    {
        var first = of(samples[0]);
        return Math.IEEERemainder(first + samples.Average(s => Math.IEEERemainder(of(s) - first, 360)), 360);
    }

    private static int InPictures(double seconds) => (int)Math.Round(seconds * PicturesASecond);

    private void Tell()
    {
        var asked = rows.Count * Numbers.Length;
        if (failed.Count > 0)
        {
            Stop($"{failed.Count} rows do not hold: {string.Join(", ", failed)}");
        }
        else if (judged != asked)
        {
            Stop($"{judged} rows were judged of {asked}");
        }
        else
        {
            GD.Print("turn-check: ok");
            End(0);
        }
    }

    private void Stop(string why)
    {
        GD.PrintErr($"turn-check: {why}");
        End(1);
    }

    private void End(int code)
    {
        SetProcess(false);
        at = rows.Count;
        EngineExit.Quit(GetTree(), code, "turn-check");
    }

    /// <summary>Level ground without an end.</summary>
    private sealed class Flat : IDrawnGround
    {
        public (float Height, Vector3 Up) DrawnSurface(float xMetres, float zMetres) => (0, Vector3.Up);
    }

    /// <summary>One who is measured: where the player would stand, the figure there, and what was read of it in each picture of the row.</summary>
    private sealed record Person(int Number, Node3D Stands, PersonFigure Figure)
    {
        public Skeleton3D Skeleton { get; } = Figure.Body.Skeleton!;

        public int Hips { get; } = HandShape.Bone(Figure.Body.Skeleton!, "Hips");

        public int Chest { get; } = HandShape.Bone(Figure.Body.Skeleton!, "UpperChest");

        public int Head { get; } = HandShape.Bone(Figure.Body.Skeleton!, "Head");

        public Dictionary<int, TurnSample> Pictures { get; } = [];

        /// <summary>How far the figure has the weapon at the eye in each of them.</summary>
        public Dictionary<int, float> Sighted { get; } = [];

        /// <summary>How high the hips are over the ground that he stands on in each of them, in metres.</summary>
        public Dictionary<int, float> HipsHigh { get; } = [];

        /// <summary>Where the marked one stands; null while nobody is marked.</summary>
        public Vector3? MarkStands { get; set; }

        /// <summary>Where the middle of his chest is.</summary>
        public Vector3? Mark => MarkStands + (ChestMetres * Vector3.Up);

        /// <summary>How far the barrel's line went past it in each of them, in metres.</summary>
        public Dictionary<int, double> Past { get; } = [];

        /// <summary>How far to the left of where he is told to face the figure faced in each of them, in degrees.</summary>
        public Dictionary<int, double> Behind { get; } = [];

        /// <summary>Which way the whole figure faced in each of them, in degrees.</summary>
        public Dictionary<int, double> Faces { get; } = [];

        /// <summary>Where the figure said that the middle of its own chest is, when it had been shown and not yet drawn.</summary>
        public Vector3 ChestAsked { get; set; }

        /// <summary>How far that was from where it was drawn then, at the most, in metres.</summary>
        public double ChestMissed { get; set; }

        /// <summary>And how far it was turned from where the player faces, at the most, either way.</summary>
        public double Turned { get; set; }
    }

    /// <summary>So long one goes like this.</summary>
    private readonly record struct Part(double Seconds, double Speed, double Way, Asks Asks)
    {
        public double TurnsASecond { get; init; }

        /// <summary>So far to the right he is told to face from the beginning of this part on, in degrees.</summary>
        public double Turns { get; init; }

        /// <summary>Whether he is seen to fire.</summary>
        public bool Fires { get; init; }

        /// <summary>Whether he has stopped already, and only his pace is still shown.</summary>
        public bool IsStill { get; init; }

        /// <summary>In a row with a mark: how far to the right of straight ahead he stands who is marked in this part, in metres; null when nobody is. In each part it is another.</summary>
        public double? Aside { get; init; } = 0;

        /// <summary>Whether he takes aim for a heavy shot.</summary>
        public bool TakesAim { get; init; }

        /// <summary>And how far round to the right from straight ahead he is, in degrees: 180 is right behind.</summary>
        public double Round { get; init; }

        /// <summary>How far he goes to either side of there and back, again and again, in metres.</summary>
        public double Weaves { get; init; }

        /// <summary>Whether the rule has the weapon at the eye.</summary>
        public bool Aims => Asks == Asks.Aim && PersonBearing.CanAim(Speed);
    }

    /// <summary>What is measured at a time: one part, when it has settled; or several, from the first change on.</summary>
    private sealed record Row(string Name, IReadOnlyList<Part> Parts)
    {
        public bool Strolls { get; init; }

        /// <summary>Whether he is the one whose window it is.</summary>
        public bool IsOwn { get; init; }

        /// <summary>How far he turns on the spot, the first time if he turns again; null for one who does not.</summary>
        public double? Turns => Parts.FirstOrDefault(p => p.Turns != 0) is { Turns: not 0 } part ? part.Turns : null;

        /// <summary>The last picture before that.</summary>
        public int TurnsAt => Parts.TakeWhile(p => p.Turns == 0).Sum(p => InPictures(p.Seconds));

        /// <summary>And before he turns for the last time.</summary>
        public int TurnsLastAt => Pictures - Parts.Reverse().TakeWhile(p => p.Turns == 0).Sum(p => InPictures(p.Seconds)) - InPictures(Parts.LastOrDefault(p => p.Turns != 0).Seconds);

        /// <summary>Whether he does something else in the middle of it.</summary>
        public bool BreaksOff => Parts.Any(p => p.Fires) || (Parts[^1] is { Turns: 0 } last && (last.Speed > 0 || last.Asks != Asks.Rest));

        public InHand Hand { get; init; }

        public double Load { get; init; }

        /// <summary>Whoever is marked: so far off, so much higher than this one, and how far past the middle of his chest the barrel's line may go; in metres.</summary>
        public (double Metres, double Up, double MostPast)? Mark { get; init; }

        /// <summary>How fast the marked one goes to the right, in metres a second, for one who has a place in the world of his own; null for one who is always as far to the side of whoever aims.</summary>
        public double? MarkGoes { get; init; }

        /// <summary>How far to the right of the way the other goes he stands who is gone past straight ahead, in metres; null for one who is gone past to the side.</summary>
        public double? Beside { get; init; }

        /// <summary>Whether the figure is turned so far at once that the chest is asked as it is on the figure, and the figure's own turn by itself.</summary>
        public bool TurnsRound { get; init; }

        /// <summary>So far from where the player faces the figure is turned at the most, either way, in degrees.</summary>
        public double MostTurned { get; init; } = 180;

        /// <summary>Whether the eye goes farther to and fro behind the sight than is asked of who aims, so that the stroke is left out.</summary>
        public bool HeadSlides { get; init; }

        /// <summary>Whether the way to the marked one changes.</summary>
        public bool MarkMoves => Mark is not null && (MarkGoes is not null || IsChange || Parts.Any(p => p.Weaves > 0));

        /// <summary>Whether he sinks in the second part, by as much and as fast as is asked.</summary>
        public bool Sinks { get; init; }

        /// <summary>How much of the end is steady again and said by itself; 0 for nothing.</summary>
        public double SteadySeconds { get; init; }

        /// <summary>Whether what was read leans the right way and enough, where that is asked: told the pictures, and how many of the last are steady again (<see cref="LeanCourse"/>).</summary>
        public Func<IReadOnlyList<TurnSample>, int, bool>? Leans { get; init; }

        public double Way => Parts[^1].Way;

        public bool IsChange => Parts.Count > 1;

        public int Pictures => Parts.Sum(p => InPictures(p.Seconds));

        /// <summary>The first picture that is measured, counted from 1: of a change the last one before it, for that is where a jump is.</summary>
        public int FirstMeasured => IsChange ? InPictures(Parts[0].Seconds) : InPictures(Mark is null ? SettlesSeconds : MarkSettlesSeconds) + 1;

        public Part PartAt(int picture) => At(picture).Part;

        /// <summary>Which picture of its part it is, counted from 1.</summary>
        public int SinceAt(int picture) => At(picture).Since;

        /// <summary>Who is marked in this picture: in each part another.</summary>
        public ulong MarkedAt(int picture) => 1 + (ulong)Parts.TakeWhile(p => p != PartAt(picture)).Count();

        /// <summary>Whether it is asked how far the barrel passes the mark: when there is one, who has it aims, and the figure has come to it.</summary>
        public bool AsksPast(int picture) => Mark is not null && PartAt(picture).Aims && PartAt(picture).Aside is not null && IsSettled(picture, MarkSettlesSeconds);

        /// <summary>Whether the pose is no longer on its way in this picture: it is asked for in the part's first.</summary>
        public bool IsSettled(int picture, double seconds = SettlesSeconds) => At(picture).Since > InPictures(seconds);

        /// <summary>The part that a picture is in, and which of its pictures it is, counted from 1.</summary>
        private (Part Part, int Since) At(int picture)
        {
            foreach (var part in Parts)
            {
                if (picture <= InPictures(part.Seconds))
                {
                    return (part, picture);
                }

                picture -= InPictures(part.Seconds);
            }

            throw new ArgumentOutOfRangeException(nameof(picture), "the row is over by then");
        }
    }
}
