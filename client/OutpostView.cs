using Gametest.Generators;
using Gametest.Logic.Outposts;
using Gametest.Rules;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The outpost drawn as plainly as can be: one box for each of its places, one grey box for each thing that is
/// solid there (<see cref="OutpostSolids"/>), and a thin white line on the ground round the town. Place-holders until the
/// outpost is built.
/// </summary>
public partial class OutpostView : Node3D
{
    private const float WorldHalfMetres = 2_000f;
    private const float LiftMetres = 0.04f;
    private const int RingPieces = 96;

    private static readonly Dictionary<OutpostPlace, Vector3> Sizes = new()
    {
        [OutpostPlace.Board] = new(0.2f, 1.8f, 1.6f),
        [OutpostPlace.Counter] = new(1f, 1.1f, 2.4f),
        [OutpostPlace.Locker] = new(0.8f, 2f, 1.2f),
        [OutpostPlace.Gate] = new(0.3f, 3f, 0.3f),
        [OutpostPlace.Bank] = new(0.8f, 1.5f, 0.6f),
    };

    private readonly Dictionary<OutpostPlace, MeshInstance3D> boxes = [];
    private readonly List<MeshInstance3D> walls = [];
    private OutpostSight? plainWalls;
    private uint layers = 1;
    private BorderView line = null!;
    private bool lineLaid;
    private LineLook lineLook = new(0, 1);

    /// <summary>Builds the boxes and the line; the boxes are hidden until they stand on the ground.</summary>
    public override void _Ready()
    {
        foreach (var spot in Outpost.Spots)
        {
            var size = Sizes[spot.Place];
            var box = new MeshInstance3D
            {
                Name = spot.Place.ToString(),
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.52f, 0.48f) },
                Visible = false,
            };
            AddChild(box);
            boxes[spot.Place] = box;
        }

        line = new BorderView { Name = "TownLine", Colour = Colors.White };
        AddChild(line);
    }

    /// <summary>
    /// The places have their forms and the boxes are not seen; and the line round the town is seen past grass that is so high, only near by where any grows, and lit by so much.
    /// </summary>
    internal void ShowForms(bool have, float grassMetres, float lit)
    {
        var wanted = have ? 0u : 1u;
        if (layers != wanted)
        {
            layers = wanted;
            foreach (var box in boxes.Values.Concat(walls))
            {
                box.Layers = layers;
            }
        }

        var look = new LineLook(grassMetres, lit);
        if (look != lineLook)
        {
            lineLook = look;
            line.SeeOver(grassMetres);
            line.OnlyNear(grassMetres > 0);
            line.Light(lit);
        }
    }

    /// <summary>
    /// The boxes round its places for the pointer: round the plain ones while those are what is seen, else round what stands there in the houses' forms. The gate has none.
    /// </summary>
    /// <param name="onGround">The drawn point on the ground for a place in centimetres.</param>
    internal IEnumerable<PointedBox> Pointed(Func<int, int, Vector3> onGround)
    {
        if (!Visible)
        {
            return [];
        }

        return layers == 0
            ? PointedTown.Boxes((xCm, zCm) => Plain(onGround(xCm, zCm)))
            : Outpost.Spots.Where(s => s.Place != OutpostPlace.Gate && boxes[s.Place].Visible)
                .Select(s => (s.Place, Size: Sizes[s.Place], At: boxes[s.Place].Position))
                .Select(s => new PointedBox(new(PointedKind.Place, (int)s.Place), Plain(s.At - (s.Size.Y / 2 * Vector3.Up)), s.Size.X, s.Size.Y, s.Size.Z));
    }

    /// <summary>
    /// How much of the way between two drawn places the plain walls leave free, 0 to 1; all of it while the houses' forms are what is seen, which have a sight of their own. It is for the pointer alone: the camera goes through these walls, as it always has.
    /// </summary>
    internal float Free(System.Numerics.Vector3 from, System.Numerics.Vector3 to) => Visible && layers != 0 && plainWalls is { } there ? there.Free(from, to) : 1;

    private static System.Numerics.Vector3 Plain(Vector3 at) => new(at.X, at.Y, at.Z);

    /// <summary>What the line was told last: past how high grass it is seen, and how much it is lit.</summary>
    private readonly record struct LineLook(float GrassMetres, float Lit);

    /// <summary>Stands the boxes on the ground, and lays the town's line on it once the ground is there.</summary>
    /// <param name="onGround">The drawn point on the ground for a place in centimetres.</param>
    /// <param name="groundReady">Whether the drawn ground is there.</param>
    public void Place(Func<int, int, Vector3> onGround, bool groundReady)
    {
        foreach (var spot in Outpost.Spots)
        {
            var at = onGround(spot.XCm, spot.ZCm);
            boxes[spot.Place].Visible = float.IsFinite(at.Y);
            boxes[spot.Place].Position = at + (Vector3.Up * (Sizes[spot.Place].Y / 2));
        }

        if (groundReady && !lineLaid)
        {
            lineLaid = true;
            Wall(onGround);
            line.Replace(
                [.. Enumerable.Range(0, RingPieces).Select(Piece)],
                WorldHalfMetres,
                (xMetres, zMetres) => onGround((int)Math.Round(xMetres * 100f), (int)Math.Round(zMetres * 100f)) + (Vector3.Up * LiftMetres));
        }
    }

    private static BorderSegment Piece(int i)
    {
        var (x1, z1) = OnRing(i);
        var (x2, z2) = OnRing(i + 1);
        return new BorderSegment(x1, z1, x2, z2);
    }

    private static (int XCm, int ZCm) OnRing(int i)
    {
        var angle = 2 * Math.PI * i / RingPieces;
        return (Outpost.XCm + (int)Math.Round(Outpost.RadiusCm * Math.Cos(angle)), Outpost.ZCm + (int)Math.Round(Outpost.RadiusCm * Math.Sin(angle)));
    }

    // A box for each solid, sunk half a metre so that none stands in the air where the ground slopes.
    private void Wall(Func<int, int, Vector3> onGround)
    {
        const float sunk = 0.5f;
        var grey = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.42f, 0.41f) };
        foreach (var solid in OutpostSolids.All)
        {
            var (on, high) = (solid.On, solid.HeightCm / 100f);
            var wall = new MeshInstance3D
            {
                Layers = layers,
                Mesh = new BoxMesh { Size = new Vector3((on.MaxXCm - on.MinXCm) / 100f, high + sunk, (on.MaxZCm - on.MinZCm) / 100f) },
                MaterialOverride = grey,
                Position = onGround((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2) + (Vector3.Up * ((high - sunk) / 2)),
            };
            AddChild(wall);
            walls.Add(wall);
        }

        plainWalls = OutpostSight.Of([.. walls.Select(w => (At: w.Position, Half: ((BoxMesh)w.Mesh).Size / 2)).Select(w => (Plain(w.At - w.Half), Plain(w.At + w.Half)))]);
    }
}
