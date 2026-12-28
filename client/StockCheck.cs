using System.Globalization;
using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>
/// The start option <c>--stock-check</c>, headless and with <c>--fixed-fps 60</c>: how deep the weapon's stock is in what each of the two people has on, in every suit that is worn in a match, with each weapon that the match hands
/// out, and in each of the ways that they let it down. They are the match's own (<see cref="PersonFigure"/>), and are read as they are drawn, after the skeleton's last modifier; what they wear is bent by the bones as the graphics
/// card bends it. What is stiff and what is soft are measured by themselves: a stock may be pressed into cloth, and into a plate it may not. It prints a line for each, then <c>stock-check: ok</c> and quits with 0 if no stock is
/// farther behind a plate than <see cref="MostInPlate"/> and none deeper in what is soft than in the hunter's coat, the measure that was approved by eye; or it says which are and quits with 1.
/// <para><c>--stock-check=medium</c> asks that suit alone, beside the coat.</para>
/// </summary>
internal sealed partial class StockCheck : Node
{
    private const string Option = "--stock-check";
    private const double PictureSeconds = 1.0 / 60;

    // A row is measured when the step and the pose have been gone over to, and then every so many pictures: some of each part of a step.
    private const int FirstMeasured = 50;
    private const int Pictures = 100;
    private const int Every = 7;

    // Points on the stock are so far apart.
    private const float Apart = 0.008f;

    // So much of a stock may be behind a plate: two forms of so few triangles do not lie closer to each other.
    private const float MostInPlate = 0.005f;

    // What is no deeper in cloth than a butt is meant to be pressed in is right in any suit.
    private const float PressedMetres = 0.01f;

    // The stuffs that do not give way: steel, brass and shell, in the order that client/materials/suit.gdshader has them.
    private static readonly int[] Stiff = [8, 9, 14];

    // The two weapons that two players have; the others are measured, and not judged.
    private const int Judged = 2;

    private const ulong MostWaitMs = 300_000;
    private static readonly string[] Weapons = ["standard", "cell", "heavy", "smooth"];

    // The man's and the woman's in each way of letting the weapon down: see PersonBearing.RestsAs.
    private static readonly int[] Numbers = [5, 1, 11, 14, 8, 2];
    private static readonly Row[] Rows =
    [
        new("stand-rest", 0, false, false, false), new("stroll-rest", 1.7, true, false, false), new("jog-rest", 5, false, false, false),
        new("stand-ready", 0, false, true, false), new("jog-ready", 5, false, true, false), new("stand-aim", 0, false, true, true), new("creep-aim", 1.5, false, true, true),
    ];

    // What goes in front of the weapon and not under it, and what is over it.
    private static readonly string[] Aside = ["Head", "Neck", "LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little", "Eye", "Lid", "Jaw", "UpperLeg", "LowerLeg", "Foot", "Toes"];

    private readonly List<Person> people = [];
    private readonly Dictionary<(string Suit, string Who, string Weapon, int Way, string Row), Found> found = [];
    private readonly Dictionary<Mesh, Shell> shells = [];
    private PersonArmoury armoury = null!;
    private PersonTools tools = null!;
    private int at;
    private int picture;
    private ulong waitsSince;

    private readonly record struct Row(string Name, double Speed, bool Strolls, bool Ready, bool Aims);

    /// <summary>What was found in a row at its worst.</summary>
    private readonly record struct Found(Deep Plate, Deep Soft, Vector3 Muzzle, WeaponHeld Held);

    /// <summary>The deepest place of a stock: how deep, how much of the stock is in, what bone holds what it is in, and where that is on the body at rest.</summary>
    private readonly record struct Deep(float Metres, float Share, string Bone, Num.Vector3 At);

    /// <summary>Whether the command line asks for the check.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Any(a => a == Option || a.StartsWith(Option + "=", StringComparison.Ordinal));

    public override void _Ready()
    {
        armoury = new PersonArmoury();
        tools = new PersonTools(this, new StandardMaterial3D());
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(Option + "=", StringComparison.Ordinal))?[(Option.Length + 1)..];
        var ground = new Flat();
        foreach (var suit in only is null ? [Suit.Hunter, Suit.Light, Suit.Medium, Suit.Heavy] : new[] { Suit.Hunter, Suit.Of(only) }.Distinct())
        {
            PersonDress.Wear([.. Enumerable.Repeat(suit.Word, Numbers.Max())]);
            foreach (var weapon in Weapons)
            {
                PersonArmoury.All = weapon;
                foreach (var number in Numbers)
                {
                    var stands = new Node3D { Position = new Vector3(3 * people.Count, 0, 0) };
                    AddChild(stands);
                    var person = new Person(suit.Word, weapon, number, stands, PersonFigure.StandIn(stands, number, ground, armoury, tools));
                    person.Figure.Weapon.Watched = true;
                    person.Skeleton.SkeletonUpdated += () => Take(person);
                    people.Add(person);
                }
            }
        }

        waitsSince = Time.GetTicksMsec();
    }

    public override void _Process(double delta)
    {
        try
        {
            GoOn();
        }
        catch (Exception e)
        {
            GD.PrintErr($"stock-check: it stopped: {e.GetType().Name}: {e.Message}");
            SetProcess(false);
            GetTree().Quit(1);
        }
    }

    public override void _ExitTree() => armoury.Dispose();

    private void GoOn()
    {
        if (!people.TrueForAll(p => p.Figure.IsArmed))
        {
            if (Time.GetTicksMsec() - waitsSince > MostWaitMs)
            {
                throw new InvalidOperationException("the weapons did not come to the hands");
            }

            // All begin to stand and to step together, however long the forms took: then the same pictures are measured every time.
            return;
        }
        else if (++picture > Pictures)
        {
            GD.Print($"stock-check: {Rows[at].Name} is measured after {(Time.GetTicksMsec() - waitsSince) / 1000} s");
            (at, picture) = (at + 1, 0);
            if (at == Rows.Length)
            {
                SetProcess(false);
                Tell();
                return;
            }
        }

        var row = Rows[at];
        var seen = new PersonSeen
        {
            Speed = row.Speed, Strolls = row.Strolls, Creeps = PersonBearing.SeemsToCreep(row.Speed, row.Strolls), Ready = row.Ready, Aims = row.Aims, Hand = InHand.Weapon,
        };
        foreach (var person in people)
        {
            person.Stands.Position += (float)(row.Speed * PictureSeconds) * Vector3.Forward;
            person.Figure.Show(seen, default, PictureSeconds);
        }
    }

    /// <summary>Reads a person whose last modifier has just moved the bones.</summary>
    private void Take(Person person)
    {
        if (at == Rows.Length || picture < FirstMeasured || picture % Every != 0 || person.Figure.Weapon.Taken is not { } taken)
        {
            return;
        }

        person.Stock ??= taken.PointsBehind(taken.Grip.X, Apart);
        var skeleton = person.Skeleton;
        var chest = skeleton.GetBoneGlobalPose(person.Chest);
        var weapon = skeleton.GlobalTransform.AffineInverse() * person.Figure.Weapon.At;
        var stock = person.Stock.Select(p => HandShape.ToNum(weapon * HandShape.ToGodot(p))).ToList();
        var (least, most) = (stock.Aggregate(Num.Vector3.Min) - new Num.Vector3(StockDepth.MostMetres), stock.Aggregate(Num.Vector3.Max) + new Num.Vector3(StockDepth.MostMetres));
        var (stiff, soft) = (new Worn([], []), new Worn([], []));
        foreach (var part in skeleton.GetChildren().OfType<MeshInstance3D>().Where(m => m.Visible && m.VisibilityRangeBegin <= 0))
        {
            ShellOf(part, skeleton).Put(skeleton, least, most, stiff, soft);
        }

        // Godot's triangles are seen clockwise from outside.
        var slope = HandShape.ToNum((chest.Basis * HandShape.ToGodot(person.Figure.Body.Who.Measures.ShoulderSlope)).Normalized());
        var ahead = HandShape.ToNum((chest.Basis * Vector3.Back).Normalized());
        var aside = HandShape.ToNum((chest.Basis * Vector3.Left).Normalized());
        var asAtRest = skeleton.GetBoneGlobalRest(person.Chest) * chest.AffineInverse();
        var now = new Found(
            // An arm that is raised holds its plates out before the chest and before whatever is in the shoulder: that is in them only when it cannot be seen from the arm's side either, and no deeper than it is far from their edges.
            Deeper(
                Deepest(stock, new PlateDepth(stiff.Of(arm: false).Corners, [slope, ahead], turned: -1).Of, stiff, asAtRest),
                Deepest(stock, new PlateDepth(stiff.Of(arm: true).Corners, [slope, ahead, aside], free: true, turned: -1).Of, stiff, asAtRest)),
            Deepest(stock, new StockDepth(soft.Corners, slope, -1).Of, soft, asAtRest),
            person.Stands.GlobalTransform.AffineInverse() * person.Figure.Weapon.At * new Vector3(taken.Muzzle, 0, 0), person.Figure.Weapon.Held);
        var key = (person.Suit, person.Figure.Body.Who.Word, person.Weapon, person.Way, Rows[at].Name);
        found[key] = found.TryGetValue(key, out var before) ? before with { Plate = Deeper(before.Plate, now.Plate), Soft = Deeper(before.Soft, now.Soft) } : now;
    }

    private static Deep Deeper(Deep one, Deep other) => other.Metres > one.Metres ? other : one;

    private static Deep Deepest(List<Num.Vector3> stock, Func<Num.Vector3, float> depth, Worn worn, Transform3D asAtRest)
    {
        var deep = stock.ConvertAll(p => depth(p));
        var (most, at) = (deep.Max(), deep.IndexOf(deep.Max()));
        return most <= 0
            ? default
            : new Deep(
                most, (float)deep.Count(d => d > 0) / deep.Count, worn.Bones[Enumerable.Range(0, worn.Bones.Count).MinBy(i => HandClosing.Distance(stock[at], worn.Corners.GetRange(3 * i, 3)))],
                HandShape.ToNum(asAtRest * HandShape.ToGodot(stock[at])));
    }

    private Shell ShellOf(MeshInstance3D part, Skeleton3D skeleton)
    {
        if (!shells.TryGetValue(part.Mesh, out var shell))
        {
            shells[part.Mesh] = shell = Shell.Of(part, skeleton);
        }

        return shell;
    }

    private void Tell()
    {
        var wrong = new List<string>();
        foreach (var (key, was) in found.OrderBy(f => (f.Key.Suit, f.Key.Who, f.Key.Weapon, f.Key.Way, f.Key.Row)))
        {
            var coat = found[key with { Suit = Suit.Hunter.Word }].Soft.Metres;
            var name = $"{key.Suit} {key.Who} {key.Weapon} {key.Way} {key.Row}";
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"stock-check: {name}: plate {Said(was.Plate)}; soft {Said(was.Soft)}; coat {coat * 1000:0.0} mm; muzzle {was.Muzzle.X:0.000} {was.Muzzle.Y:0.000} {was.Muzzle.Z:0.000}; palms {was.Held.Right.FromPointMm:0} {was.Held.Left.FromPointMm:0} mm, arms {was.Held.Right.ArmUsed:0.00} {was.Held.Left.ArmUsed:0.00}, wrists {was.Held.Right.WristDegrees:0} {was.Held.Left.WristDegrees:0}, eye {was.Held.EyeMm:0} mm"));
            if (key.Suit != Suit.Hunter.Word && Array.IndexOf(Weapons, key.Weapon) < Judged && (was.Plate.Metres > MostInPlate || was.Soft.Metres > Math.Max(coat, PressedMetres)))
            {
                wrong.Add(name);
            }
        }

        var asked = people.Count * Rows.Length;
        if (found.Count == asked && wrong.Count == 0)
        {
            GD.Print("stock-check: ok");
            GetTree().Quit(0);
            return;
        }

        GD.PrintErr($"stock-check: {wrong.Count} of {found.Count} are too deep in, {asked - found.Count} were not measured: {string.Join("; ", wrong.Take(8))}");
        GetTree().Quit(1);

        static string Said(Deep deep) => string.Create(CultureInfo.InvariantCulture, $"{deep.Metres * 1000:0.0} mm {deep.Share * 100:0} % {deep.Bone ?? "-"} {deep.At.X:0.000} {deep.At.Y:0.000} {deep.At.Z:0.000}");
    }

    /// <summary>Triangles, three corners for each, and the bone that holds each.</summary>
    private readonly record struct Worn(List<Num.Vector3> Corners, List<string> Bones)
    {
        /// <summary>What of it an upper arm holds, or what the trunk does.</summary>
        public Worn Of(bool arm)
        {
            var part = new Worn([], []);
            for (var i = 0; i < Bones.Count; i++)
            {
                if (Bones[i].Contains("UpperArm", StringComparison.Ordinal) == arm)
                {
                    part.Corners.AddRange(Corners.GetRange(3 * i, 3));
                    part.Bones.Add(Bones[i]);
                }
            }

            return part;
        }
    }

    private sealed class Flat : IDrawnGround
    {
        public (float Height, Vector3 Up) DrawnSurface(float xMetres, float zMetres) => (0, Vector3.Up);
    }

    private sealed record Person(string Suit, string Weapon, int Number, Node3D Stands, PersonFigure Figure)
    {
        public Skeleton3D Skeleton { get; } = Figure.Body.Skeleton!;

        public int Chest { get; } = HandShape.Bone(Figure.Body.Skeleton!, "UpperChest");

        public int Way { get; } = PersonBearing.RestsAs(Number);

        public IReadOnlyList<Num.Vector3>? Stock { get; set; }
    }

    /// <summary>A form that hangs on bones, as it is made: what of it is on the trunk and the upper arms.</summary>
    private sealed record Shell(Vector3[] Corners, int[] Triangles, bool[] IsStiff, int[] Bones, float[] Weights, int Each, (string Bone, Transform3D Bind)[] Binds)
    {
        public static Shell Of(MeshInstance3D part, Skeleton3D skeleton)
        {
            var given = part.Mesh.SurfaceGetArrays(0);
            var corners = given[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var (bones, weights) = (given[(int)Mesh.ArrayType.Bones].AsInt32Array(), given[(int)Mesh.ArrayType.Weights].AsFloat32Array());
            var binds = Enumerable.Range(0, part.Skin.GetBindCount())
                .Select(i => (part.Skin.GetBindName(i).ToString() is { Length: > 0 } name ? name : skeleton.GetBoneName(part.Skin.GetBindBone(i)), part.Skin.GetBindPose(i))).ToArray();
            // Which stuff a corner is of is in the first part of its colour.
            var stiff = Array.ConvertAll(given[(int)Mesh.ArrayType.Color].AsColorArray(), c => Stiff.Contains((int)(c.R * SuitDyes.Stuffs)));
            var shell = new Shell(corners, given[(int)Mesh.ArrayType.Index].AsInt32Array(), stiff.Length == corners.Length ? stiff : new bool[corners.Length], bones, weights, corners.Length == 0 ? 4 : bones.Length / corners.Length, binds);
            return shell with { Triangles = [.. shell.Triangles.Chunk(3).Where(t => t.All(c => !Aside.Any(word => shell.Holder(c).Contains(word, StringComparison.Ordinal)))).SelectMany(t => t)] };
        }

        /// <summary>The bone that holds a corner the most.</summary>
        public string Holder(int corner) => Binds[Bones[Enumerable.Range(corner * Each, Each).MaxBy(i => Weights[i])]].Bone;

        /// <summary>Adds the triangles that are within the box as the skeleton stands now, and which bone holds each.</summary>
        public void Put(Skeleton3D skeleton, Num.Vector3 least, Num.Vector3 most, Worn stiff, Worn soft)
        {
            var poses = Array.ConvertAll(Binds, b => skeleton.GetBoneGlobalPose(skeleton.FindBone(b.Bone)) * b.Bind);
            var known = new Dictionary<int, Num.Vector3>();
            Num.Vector3 Now(int corner)
            {
                if (!known.TryGetValue(corner, out var place))
                {
                    var sum = Vector3.Zero;
                    for (var i = corner * Each; i < (corner + 1) * Each; i++)
                    {
                        sum += Weights[i] > 0 ? Weights[i] * (poses[Bones[i]] * Corners[corner]) : Vector3.Zero;
                    }

                    known[corner] = place = HandShape.ToNum(sum);
                }

                return place;
            }

            for (var i = 0; i < Triangles.Length; i += 3)
            {
                var (a, b, c) = (Now(Triangles[i]), Now(Triangles[i + 1]), Now(Triangles[i + 2]));
                var (low, high) = (Num.Vector3.Min(a, Num.Vector3.Min(b, c)), Num.Vector3.Max(a, Num.Vector3.Max(b, c)));
                if (low.X < most.X && low.Y < most.Y && low.Z < most.Z && high.X > least.X && high.Y > least.Y && high.Z > least.Z)
                {
                    var worn = IsStiff[Triangles[i]] ? stiff : soft;
                    worn.Corners.AddRange([a, b, c]);
                    worn.Bones.Add(Holder(Triangles[i]));
                }
            }
        }
    }
}
