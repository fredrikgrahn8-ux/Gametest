using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A figure in the highland place with the hunter's rifle in its hands: on the rise, at the silo, or walking down the path between them with its feet on the
/// ground. It is the game's own in its work suit, or one of the two people of the bench.
/// </summary>
internal sealed class PlaceFigure : IDisposable
{
    private const string First = "hunter's";

    // As fast as one walks downhill with a rifle, and how fast it gets there.
    private const float WalkSpeed = 1.5f;
    private const float SpeedingUp = 1.8f;

    // How much of the path is one metre of it, near enough: it is 60 m long.
    private const double PathShareToLook = 0.02;

    private readonly PlaceGround ground;
    private readonly Func<double, (double X, double Z)> path;
    private readonly HandsCarbine carbine = new();
    private readonly Node3D weapon = new() { TopLevel = true };
    private PlaceholderBody body;
    private WeaponHands hands;
    private Figure who;
    private Outfit outfit;
    private string carried = First;
    private double share;
    private float speed;
    private float turn;
    private bool isGone;

    /// <summary>The figure in a 3D view; it is not seen before <see cref="Prepare"/> is done.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="ground">What it stands on.</param>
    /// <param name="path">Another path than the highland place's own, some 60 m long.</param>
    /// <exception cref="InvalidOperationException">The body is another than this is made for.</exception>
    public PlaceFigure(Node parent, PlaceGround ground, Figure who, Outfit outfit, Func<double, (double X, double Z)>? path = null)
    {
        (this.ground, this.who, this.outfit, this.path) = (ground, who, outfit, path ?? HighlandPath.At);
        Node = new Node3D { Name = "Figure", Visible = false };
        parent.AddChild(Node);
        Node.AddChild(weapon);
        (body, hands) = Make();
    }

    /// <summary>The figure's node; it stands on the ground, and is the parent's.</summary>
    public Node3D Node { get; }

    /// <summary>Whether it walks down the path.</summary>
    public bool Walks { get; private set; }

    /// <summary>Which way it faces: a turn round the upright, as a node has it.</summary>
    public float Turn => turn;

    /// <summary>How fast it walks or runs where it stands, in metres a second, for the album.</summary>
    public float OnSpot { get; set; }

    /// <summary>The middle between the eyes, in the world, as last drawn.</summary>
    public Vector3 Face => hands.Drawn.Head * (HandShape.ToGodot(who.Measures.RightEye) with { X = 0 });

    /// <summary>The palm of a hand, in the world, as last drawn.</summary>
    public Vector3 Hand(string side) => side == "Right" ? hands.Drawn.Right : hands.Drawn.Left;

    /// <summary>Another figure in the place of this one, which stands, walks and holds as it did.</summary>
    public async Task Become(Figure asked)
    {
        if (asked == who)
        {
            return;
        }

        who = asked;
        var pose = hands.Pose;
        body.Free();
        (body, hands) = Make();
        Hold(pose);
        hands.Hurry();
        if (carbine.Held is { } held)
        {
            Node.Visible = false;
            await Close(held);
        }
    }

    /// <summary>Something else on it. Nobody is changed for that, and it goes on with what it does.</summary>
    public void Dress(Outfit asked)
    {
        outfit = asked;
        Worn = outfit.PutOn(body, Worn);
    }

    /// <summary>What it has on, if anything over its undersuit.</summary>
    public WornSuit? Worn { get; private set; }

    /// <summary>Another of the library's examples in its hands, for the album.</summary>
    public async Task Carry(string example)
    {
        if (example != carried)
        {
            carried = example;
            await Prepare();
        }
    }

    /// <summary>Works out the weapon beside the frames and puts it in the hands.</summary>
    public async Task Prepare()
    {
        var example = CarbineLibrary.Examples.First(e => e.Name == carried);
        var made = await Task.Run(() => HandsCarbine.WorkOut(CarbineBench.Middle(), CarbineMix.Of(example)));
        if (isGone)
        {
            return;
        }

        carbine.Put(weapon, made, new Wear(Wear.Marks[1].Condition, 1));
        await Close(made.Held);
    }

    private async Task Close(HeldForm held)
    {
        await hands.Take(held);
        // Not when another figure has taken its place meanwhile: that one's hands close by themselves.
        if (!isGone && hands.Hold is not null)
        {
            Node.Visible = true;
        }
    }

    private (PlaceholderBody Body, WeaponHands Hands) Make()
    {
        var made = new PlaceholderBody { Who = who };
        Node.AddChild(made);
        WorkSuit.Dress(made);
        Worn = outfit.PutOn(made, null);
        var holds = WeaponHands.AddTo(made, weapon);
        made.Ground = ground;
        return (made, holds);
    }

    /// <summary>Puts it on the path, as far along it as this, facing where that goes.</summary>
    public void StandOnPath(double at, HoldPose pose)
    {
        share = at;
        var (from, to) = (OnPath(at), OnPath(Math.Min(at + PathShareToLook, 1)));
        Stand(from, at < 1 ? to - from : from - OnPath(1 - PathShareToLook), pose);
    }

    /// <summary>Puts it anywhere, facing any way.</summary>
    public void Stand(Vector3 at, Vector3 facing, HoldPose pose)
    {
        (Walks, speed, OnSpot) = (false, 0, 0);
        Node.Position = ground.OnGround(at);
        turn = Mathf.Atan2(-facing.X, -facing.Z);
        Hold(pose);
        hands.Hurry();
    }

    /// <summary>Starts to walk down from here, or stops.</summary>
    public void Walk(bool on)
    {
        Walks = on;
        if (on)
        {
            Hold(HoldPose.AtRest);
        }
    }

    /// <summary>One frame more of what it does.</summary>
    public void Move(double delta)
    {
        speed = Mathf.MoveToward(speed, Walks ? WalkSpeed : 0, SpeedingUp * (float)delta);
        if (speed > 0)
        {
            var (here, next) = (OnPath(share), OnPath(Math.Min(share + 0.001, 1)));
            share = Math.Min(share + (0.001 * speed * delta / Math.Max(here.DistanceTo(next), 1e-4)), 1);
            Node.Position = ground.OnGround(OnPath(share));
            var ahead = OnPath(Math.Min(share + PathShareToLook, 1)) - Node.Position;
            if (ahead.Length() > 0.05f)
            {
                turn = Mathf.LerpAngle(turn, Mathf.Atan2(-ahead.X, -ahead.Z), Math.Min(4 * (float)delta, 1));
            }

            // It slows down before the end, so that it does not stop on one foot.
            Walks &= share < 0.985;
        }

        Node.Rotation = new Vector3(0, turn, 0);
        body.ShownSpeed = OnSpot > 0 ? OnSpot : speed;
        hands.Walking = speed / WalkSpeed;
    }

    public void Dispose()
    {
        isGone = true;
        carbine.Dispose();
        Node.Free();
    }

    private void Hold(HoldPose pose) => hands.Pose = pose;

    private Vector3 OnPath(double share)
    {
        var (x, z) = path(share);
        return new Vector3((float)x, 0, (float)z);
    }
}
