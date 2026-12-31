using System.Globalization;
using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>
/// The start option <c>--stock-check</c>, headless and with <c>--fixed-fps 60</c>: how deep the weapon's stock is in what each of the two people has on, in every suit that is worn in a match, with each weapon that the match hands
/// out, and in each of the ways that they let it down; and with the weapon ready when they start and when they stop, and at the eye when the mark is high up or far down, and when they brace for a heavy shot. They are the match's own (<see cref="PersonFigure"/>), and are read as they are drawn, after the skeleton's last modifier; what they wear is bent by the bones as the graphics
/// card bends it. What is stiff and what is soft are measured by themselves: a stock may be pressed into cloth, and into a plate it may not. On the trunk it is asked how deep the stock is (<see cref="PlateDepth"/>,
/// <see cref="StockDepth"/>); and of the plates, the forearms and the head, which the stock has beside it and not before it, how far the one goes on behind what it cuts of the other (<see cref="StockCut"/>). A cheek is meant to lie on the
/// stock: there it is asked how deep its cloth is in it, and whether it comes out on the stock's right side; how the cheek looks is for the eye. It prints a line for each, then <c>stock-check: ok</c> and quits with 0 if nothing is deeper in
/// than <see cref="StockLimits"/> has it; or it says which are and quits with 1.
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

    // The weapon is on its way up or down for less than so many pictures, and is measured all the way.
    private const int Moving = 45;
    private const int EveryMoving = 3;

    // Whoever is marked is so far off, and in the rows that ask it so much higher or lower that the barrel is raised as far as it goes; in metres.
    private const float MarkMetres = 20;
    private const float Steep = 10;

    // Whoever starts or stops leans into it for less than so many pictures, and is measured all the way. Before a start he has stood for so long; and he stops after so many pictures at a jog, and then so many more each time: together they are a step of both feet.
    private const int Changing = 48;
    private const int Stands = 60;
    private const int Jogs = 120;
    private const int Later = 7;
    private const int StopsInAStep = 6;

    // Points on the stock are so far apart.
    private const float Apart = 0.008f;

    // The stuffs that do not give way: steel, brass and shell, in the order that client/materials/suit.gdshader has them.
    private static readonly int[] Stiff = [8, 9, 14];

    // The two weapons that two players have; the others are measured, and not judged.
    private const int Judged = 2;

    private const ulong MostWaitMs = 300_000;
    private static readonly string[] Weapons = ["standard", "cell", "heavy", "smooth"];

    // The man's and the woman's in each way of letting the weapon down: see PersonBearing.RestsAs.
    private static readonly int[] Numbers = [5, 1, 11, 14, 8, 2];
    private static readonly Row[] Rows = [.. Lasting, .. Changes()];

    // Each of these begins with the one before it.
    private static Row[] Lasting =>
    [
        new("stand-rest", 0, false, false, false), new("raising", 0, false, true, true, true), new("lowering", 0, false, false, false, true), new("stroll-rest", 1.7, true, false, false), new("jog-rest", 5, false, false, false),
        new("stand-ready", 0, false, true, false), new("jog-ready", 5, false, true, false), new("stand-aim", 0, false, true, true), new("creep-aim", 1.5, false, true, true),
        new("jog-aim", 5, false, true, true), new("stand-aim-up", 0, false, true, true) { Up = Steep }, new("stand-aim-down", 0, false, true, true) { Up = -Steep }, new("jog-aim-up", 5, false, true, true) { Up = Steep }, new("jog-aim-down", 5, false, true, true) { Up = -Steep },
        new("take-aim", 0, false, true, true) { TakesAim = true }, new("take-aim-up", 0, false, true, true) { TakesAim = true, Up = Steep }, new("take-aim-down", 0, false, true, true) { TakesAim = true, Up = -Steep },
    ];

    // Whoever has the weapon ready starts, and stops in each part of a step: ahead, to both sides and backward.
    private static IEnumerable<Row> Changes()
    {
        foreach (var (word, way) in new[] { ("ahead", 0.0), ("right", 90), ("back", 180), ("left", -90) })
        {
            yield return new($"start-{word}", 5, false, true, false) { Way = way, After = (0, Stands) };
            for (var part = 0; part < StopsInAStep; part++)
            {
                yield return new($"stop-{word}-{part + 1}", 0, false, true, false) { Way = way, After = (5, Jogs + (Later * part)) };
            }
        }
    }

    // What holds the weapon, and what never comes near its stock; the forearm; and what is over the stock.
    private static readonly string[] Aside = ["Hand", "Thumb", "Index", "Middle", "Ring", "Little", "UpperLeg", "LowerLeg", "Foot", "Toes"];
    private static readonly string[] Forearm = ["LowerArm"];
    private static readonly string[] UpperArm = ["UpperArm"];
    private static readonly string[] Head = ["Head", "Neck", "Eye", "Lid", "Jaw"];

    // What is measured of each, in the order that it is found in.
    private static readonly (StockPart Part, string Name)[] Parts =
    [
        (StockPart.Plate, "plate"), (StockPart.Soft, "soft"), (StockPart.PlatesCut, "plate's cut"), (StockPart.ForearmsPlate, "forearm's plate"), (StockPart.Forearm, "forearm"), (StockPart.HeadsPlate, "head's plate"),
        (StockPart.Cheek, "cheek"), (StockPart.CheekOver, "cheek beyond"),
    ];

    private static readonly int Cheek = Array.FindIndex(Parts, p => p.Part == StockPart.Cheek);

    private readonly List<Person> people = [];
    private readonly Dictionary<Key, Found> found = [];
    private readonly Dictionary<Mesh, Shell> shells = [];

    // What is being worked out of the picture that was last drawn, a person each.
    private readonly List<(Key Key, Task<Found> Found)> asked = [];
    private PersonArmoury armoury = null!;
    private PersonTools tools = null!;
    private int at;
    private int picture;
    private ulong waitsSince;

    private readonly record struct Key(string Suit, string Who, string Weapon, int Way, string Row);

    private readonly record struct Row(string Name, double Speed, bool Strolls, bool Ready, bool Aims, bool Moves = false)
    {
        /// <summary>How much higher than this one the one is who is marked, in metres; null for nobody.</summary>
        public float? Up { get; init; }

        /// <summary>Which way he goes, in degrees to the right of where he faces.</summary>
        public double Way { get; init; }

        /// <summary>Whether he takes aim for a heavy shot, and braces for it.</summary>
        public bool TakesAim { get; init; }

        /// <summary>How fast he went before, and for how many pictures, which are not measured. A row that has this is a start or a stop.</summary>
        public (double Speed, int Pictures)? After { get; init; }

        public double SpeedAt(int picture) => After is { } before && picture <= before.Pictures ? before.Speed : Speed;

        // How he lets the weapon down is of no account when it is ready.
        public bool Asks(Person person) => After is null || (person.Way == 0 && Array.IndexOf(Weapons, person.Weapon) < Judged);

        public int Lasts => After is { } before ? before.Pictures + Changing : Moves ? Moving : Pictures;

        public bool Measures(int picture) => After is { } before ? picture >= before.Pictures && (picture - before.Pictures) % EveryMoving == 0 : Moves ? picture % EveryMoving == 0 : picture >= FirstMeasured && picture % Every == 0;
    }

    /// <summary>What was found in a row at its worst.</summary>
    private readonly record struct Found(Deep[] Parts, Vector3 Muzzle, WeaponHeld Held);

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
        foreach (var (key, one) in asked)
        {
            var now = one.GetAwaiter().GetResult();
            found[key] = found.TryGetValue(key, out var before) ? before with { Parts = [.. before.Parts.Zip(now.Parts, Deeper)], Held = Looser(before.Held, now.Held) } : now;
        }

        asked.Clear();
        if (!people.TrueForAll(p => p.Figure.IsArmed))
        {
            if (Time.GetTicksMsec() - waitsSince > MostWaitMs)
            {
                throw new InvalidOperationException("the weapons did not come to the hands");
            }

            // All begin to stand and to step together, however long the forms took: then the same pictures are measured every time.
            return;
        }
        else if (++picture > Rows[at].Lasts)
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
        var speed = row.SpeedAt(picture);
        var seen = new PersonSeen
        {
            Speed = speed,
            Way = row.Way,
            Strolls = row.Strolls,
            Creeps = PersonBearing.SeemsToCreep(speed, row.Strolls),
            Ready = row.Ready,
            Aims = row.Aims,
            TakesAim = row.TakesAim,
            Hand = InHand.Weapon,
        };
        foreach (var person in people)
        {
            person.Stands.Position += (float)(speed * PictureSeconds) * Vector3.Forward.Rotated(Vector3.Up, -Mathf.DegToRad((float)row.Way));
            Vector3? mark = row.Up is { } up ? person.Stands.Position + new Vector3(0, up, -MarkMetres) : null;
            person.Figure.Show(seen, new PersonSurroundings(default, 0, null, mark, null, mark), PictureSeconds);
        }
    }

    /// <summary>Reads a person whose last modifier has just moved the bones.</summary>
    private void Take(Person person)
    {
        if (at == Rows.Length || !Rows[at].Measures(picture) || !Rows[at].Asks(person) || person.Figure.Weapon.Taken is not { } taken)
        {
            return;
        }

        person.Stock ??= new Stock(taken);
        var skeleton = person.Skeleton;
        var chest = skeleton.GetBoneGlobalPose(person.Chest);
        var weapon = skeleton.GlobalTransform.AffineInverse() * person.Figure.Weapon.At;
        Num.Vector3 Now(Num.Vector3 p) => HandShape.ToNum(weapon * HandShape.ToGodot(p));
        var stock = person.Stock.Points.Select(Now).ToList();
        var (least, most) = (stock.Aggregate(Num.Vector3.Min) - new Num.Vector3(StockDepth.MostMetres), stock.Aggregate(Num.Vector3.Max) + new Num.Vector3(StockDepth.MostMetres));
        var worn = new Worn([], [], [], []);
        var bodies = person.Stock.Bodies;
        foreach (var part in skeleton.GetChildren().OfType<MeshInstance3D>().Where(m => m.Visible && m.VisibilityRangeBegin <= 0))
        {
            ShellOf(part, skeleton).Put(skeleton, least, most, worn);
        }

        // Godot's triangles are seen clockwise from outside.
        var slope = HandShape.ToNum((chest.Basis * HandShape.ToGodot(person.Figure.Body.Who.Measures.ShoulderSlope)).Normalized());
        var ahead = HandShape.ToNum((chest.Basis * Vector3.Back).Normalized());
        var aside = HandShape.ToNum((chest.Basis * Vector3.Left).Normalized());
        var atRest = worn.Bones.Distinct().ToDictionary(b => b, b => skeleton.GetBoneGlobalRest(skeleton.FindBone(b)) * skeleton.GetBoneGlobalPose(skeleton.FindBone(b)).AffineInverse());
        var right = HandShape.ToNum(weapon.Basis.Z.Normalized());
        var farSide = person.Stock.FarSide.Select(Now).ToList();
        var (corners, lines) = (person.Stock.Corners.Select(Now).ToList(), person.Stock.Lines.Select(l => (Now(l.From), Now(l.To))).ToList());
        var (muzzle, held) = (person.Stands.GlobalTransform.AffineInverse() * person.Figure.Weapon.At * new Vector3(taken.Muzzle, 0, 0), person.Figure.Weapon.Held);
        asked.Add((new(person.Suit, person.Figure.Body.Who.Word, person.Weapon, person.Way, Rows[at].Name), Task.Run(() => new Found(Measure(), muzzle, held))));

        Deep[] Measure()
        {
            var trunk = worn.Of(b => !IsOf(b, Forearm) && !IsOf(b, Head));
            var (onTrunk, onArm, soft) = (trunk.Of(b => !IsOf(b, UpperArm), stiff: true), trunk.Of(b => IsOf(b, UpperArm), stiff: true), trunk.Of(_ => true, stiff: false));
            Deep Cut(Worn part) => CutBy(corners, bodies, lines, part);
            var face = worn.Of(b => IsOf(b, Head), stiff: false);
            Deep[] parts =
            [
                // An arm that is raised holds its plates out before the chest and before whatever is in the shoulder: that is in them only when it cannot be seen from the arm's side either, and no deeper than it is far from their edges.
                Deeper(
                    Deepest(stock, new PlateDepth(onTrunk.Corners, [slope, ahead], turned: -1).Of, onTrunk),
                    Deepest(stock, new PlateDepth(onArm.Corners, [slope, ahead, aside], free: true, turned: -1).Of, onArm)),
                Deepest(stock, new StockDepth(soft.Corners, slope, -1).Of, soft),
                Cut(trunk.Of(_ => true, stiff: true)),
                Cut(worn.Of(b => IsOf(b, Forearm), stiff: true)), Cut(worn.Of(b => IsOf(b, Forearm), stiff: false)),
                Cut(worn.Of(b => IsOf(b, Head), stiff: true)),

                // A cheek is pressed on the stock, and is in it by no more than half of what the cheek piece is high though it had swallowed it: then it comes out on the right.
                Into(corners, bodies, face), Deepest(farSide, new PlateDepth(face.Corners, [right], turned: -1).Of, face),
            ];
            return Array.ConvertAll(parts, p => p with { At = p.Bone is { } bone ? HandShape.ToNum(atRest[bone] * HandShape.ToGodot(p.At)) : default });
        }
    }

    private static bool IsOf(string bone, string[] words) => words.Any(w => bone.Contains(w, StringComparison.Ordinal));

    /// <summary>How far the stock's edges go on behind what is worn, or the edges of what is worn into the stock.</summary>
    private static Deep CutBy(List<Num.Vector3> stock, IReadOnlyList<int> bodies, List<(Num.Vector3 From, Num.Vector3 To)> lines, Worn worn)
    {
        if (worn.Bones.Count == 0)
        {
            return default;
        }

        var deep = default(Deep);
        var there = new StockCut(worn.Corners, worn.Pieces, turned: -1);
        foreach (var (from, to) in lines)
        {
            var (metres, triangle, at) = there.Of(from, to);
            deep = metres > deep.Metres ? new Deep(metres, 0, worn.Bones[triangle], at) : deep;
        }

        return Deeper(deep, Into(stock, bodies, worn));
    }

    /// <summary>How deep the edges of what is worn are in the stock.</summary>
    private static Deep Into(List<Num.Vector3> stock, IReadOnlyList<int> bodies, Worn worn)
    {
        var deep = default(Deep);
        var here = new StockCut(stock, bodies, goesOn: false);
        for (var i = 0; i < worn.Corners.Count; i++)
        {
            var (metres, _, at) = here.Of(worn.Corners[i], worn.Corners[i % 3 == 2 ? i - 2 : i + 1]);
            deep = metres > deep.Metres ? new Deep(metres, 0, worn.Bones[i / 3], at) : deep;
        }

        return deep;
    }

    private static WeaponHeld Looser(WeaponHeld one, WeaponHeld other) =>
        Math.Max(other.Right.FromPointMm, other.Left.FromPointMm) > Math.Max(one.Right.FromPointMm, one.Left.FromPointMm) ? other : one;

    private static Deep Deeper(Deep one, Deep other) => other.Metres > one.Metres ? other : one;

    private static Deep Deepest(List<Num.Vector3> stock, Func<Num.Vector3, float> depth, Worn worn)
    {
        var deep = stock.ConvertAll(p => depth(p));
        var (most, at) = (deep.Max(), deep.IndexOf(deep.Max()));
        return most <= 0
            ? default
            : new Deep(
                most, (float)deep.Count(d => d > 0) / deep.Count, worn.Bones[Enumerable.Range(0, worn.Bones.Count).MinBy(i => HandClosing.Distance(stock[at], worn.Corners.GetRange(3 * i, 3)))], stock[at]);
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
            // At the cheek it is the deeper of the two coats': he has his collar up at the cheek, and she has hers down.
            var coat = found[key with { Suit = Suit.Hunter.Word }].Parts.ToArray();
            coat[Cheek] = found.Where(f => f.Key.Suit == Suit.Hunter.Word && f.Key with { Who = key.Who } == key with { Suit = Suit.Hunter.Word }).Select(f => f.Value.Parts[Cheek]).Aggregate(Deeper);
            var name = $"{key.Suit} {key.Who} {key.Weapon} {key.Way} {key.Row}";
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"stock-check: {name}: {string.Join("; ", Parts.Select((p, i) => p.Part is not (StockPart.Soft or StockPart.Cheek) ? $"{p.Name} {Said(was.Parts[i])}" : string.Create(CultureInfo.InvariantCulture, $"{p.Name} {Said(was.Parts[i])} coat {coat[i].Metres * 1000:0.0} mm")))}; muzzle {was.Muzzle.X:0.000} {was.Muzzle.Y:0.000} {was.Muzzle.Z:0.000}; palms {was.Held.Right.FromPointMm:0} {was.Held.Left.FromPointMm:0} mm, arms {was.Held.Right.ArmUsed:0.00} {was.Held.Left.ArmUsed:0.00}, wrists {was.Held.Right.WristDegrees:0} {was.Held.Left.WristDegrees:0}, eye {was.Held.EyeMm:0} mm"));
            if (key.Suit != Suit.Hunter.Word && Array.IndexOf(Weapons, key.Weapon) < Judged && Parts.Where((p, i) => was.Parts[i].Metres > StockLimits.MostOf(p.Part, coat[i].Metres)).Any())
            {
                wrong.Add(name);
            }
        }

        var all = Rows.Sum(r => people.Count(r.Asks));
        if (found.Count == all && wrong.Count == 0)
        {
            GD.Print("stock-check: ok");
            GetTree().Quit(0);
            return;
        }

        GD.PrintErr($"stock-check: {wrong.Count} of {found.Count} are too deep in, {all - found.Count} were not measured: {string.Join("; ", wrong.Take(8))}");
        GetTree().Quit(1);

        static string Said(Deep deep) => string.Create(CultureInfo.InvariantCulture, $"{deep.Metres * 1000:0.0} mm {deep.Share * 100:0} % {deep.Bone ?? "-"} {deep.At.X:0.000} {deep.At.Y:0.000} {deep.At.Z:0.000}");
    }

    /// <summary>Triangles, three corners for each; and for each the bone that holds it, the piece that it is of, and whether that is stiff.</summary>
    private readonly record struct Worn(List<Num.Vector3> Corners, List<string> Bones, List<int> Pieces, List<bool> Stiffs)
    {
        public Worn Of(Func<string, bool> bone, bool? stiff = null)
        {
            var part = new Worn([], [], [], []);
            for (var i = 0; i < Bones.Count; i++)
            {
                if (bone(Bones[i]) && Stiffs[i] == (stiff ?? Stiffs[i]))
                {
                    part.Corners.AddRange(Corners.GetRange(3 * i, 3));
                    part.Bones.Add(Bones[i]);
                    part.Pieces.Add(Pieces[i]);
                    part.Stiffs.Add(Stiffs[i]);
                }
            }

            return part;
        }
    }

    /// <summary>What of a weapon is behind its grip: points on it, its triangles and which of its bodies each is of, and its edges.</summary>
    private sealed class Stock
    {
        public Stock(HeldForm weapon)
        {
            Points = weapon.PointsBehind(weapon.Grip.X, Apart);
            (Corners, Bodies) = weapon.TrianglesBehind(weapon.Grip.X);
            FarSide = StockLimits.FarSide(Points, Corners, Num.Vector3.UnitZ);
            Lines = [.. Enumerable.Range(0, Corners.Count).Select(i => (From: Corners[i], To: Corners[i % 3 == 2 ? i - 2 : i + 1])).DistinctBy(l => (l.From + l.To, Num.Vector3.Min(l.From, l.To)))];
        }

        public IReadOnlyList<Num.Vector3> Points { get; }

        /// <summary>The points on its right side, where the cheek is not: in the weapon's own measures right is along z.</summary>
        public IReadOnlyList<Num.Vector3> FarSide { get; }

        public IReadOnlyList<Num.Vector3> Corners { get; }

        public IReadOnlyList<int> Bodies { get; }

        public IReadOnlyList<(Num.Vector3 From, Num.Vector3 To)> Lines { get; }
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

        public Stock? Stock { get; set; }
    }

    /// <summary>A form that hangs on bones, as it is made: what of it can come near a stock.</summary>
    private sealed record Shell(Vector3[] Corners, int[] Triangles, int[] Pieces, bool[] IsStiff, int[] Bones, float[] Weights, int Each, (string Bone, Transform3D Bind)[] Binds)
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
            var shell = new Shell(corners, given[(int)Mesh.ArrayType.Index].AsInt32Array(), PiecesOf(corners, given[(int)Mesh.ArrayType.Index].AsInt32Array()), stiff.Length == corners.Length ? stiff : new bool[corners.Length], bones, weights, corners.Length == 0 ? 4 : bones.Length / corners.Length, binds);
            return shell with { Triangles = [.. shell.Triangles.Chunk(3).Where(t => t.All(c => !Aside.Any(word => shell.Holder(c).Contains(word, StringComparison.Ordinal)))).SelectMany(t => t)] };
        }

        /// <summary>For each corner which piece it is of: all that hangs together is one, and corners in the same place do, for the picture's seams part them.</summary>
        private static int[] PiecesOf(Vector3[] corners, int[] triangles)
        {
            var places = new Dictionary<Vector3I, int>();
            var first = Enumerable.Range(0, corners.Length).Select(i => places.TryAdd((Vector3I)(corners[i] * 1e5f).Round(), i) ? i : places[(Vector3I)(corners[i] * 1e5f).Round()]).ToArray();
            int Root(int corner)
            {
                while (first[corner] != corner)
                {
                    corner = first[corner] = first[first[corner]];
                }

                return corner;
            }

            for (var i = 0; i < triangles.Length; i += 3)
            {
                first[Root(triangles[i + 1])] = Root(triangles[i]);
                first[Root(triangles[i + 2])] = Root(triangles[i]);
            }

            return [.. Enumerable.Range(0, corners.Length).Select(Root)];
        }

        /// <summary>The bone that holds a corner the most.</summary>
        public string Holder(int corner) => Binds[Bones[Enumerable.Range(corner * Each, Each).MaxBy(i => Weights[i])]].Bone;

        /// <summary>Adds the triangles that are within the box as the skeleton stands now.</summary>
        public void Put(Skeleton3D skeleton, Num.Vector3 least, Num.Vector3 most, Worn worn)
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
                    worn.Corners.AddRange([a, b, c]);
                    worn.Bones.Add(Holder(Triangles[i]));
                    worn.Pieces.Add(HashCode.Combine(Corners.Length, Pieces[Triangles[i]]));
                    worn.Stiffs.Add(IsStiff[Triangles[i]]);
                }
            }
        }
    }
}
