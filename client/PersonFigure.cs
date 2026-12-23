using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>Where one works: the point nearest on the thing, and the ground there.</summary>
/// <param name="Near">The nearest place on its wall, on the ground.</param>
internal readonly record struct WorkPlace(Vector3 Near);

/// <summary>What is round all of the people: the wind, and who or what is worth a look near this one.</summary>
internal readonly record struct PersonSurroundings(Vector3 Wind, float Wet, WorkPlace? Work, Vector3? Near);

/// <summary>
/// One of the match's people: the man or the woman by the player's number, dressed (<see cref="PersonDress"/>), with a weapon, and doing what the match knows that the player does (<see cref="PersonSeen"/>). It stands where the
/// player's node stands and says nothing that the rules have not said: the hands are laid on the wall that is there, the legs go as fast as the player does, and who does nothing stands.
/// </summary>
internal sealed partial class PersonFigure : Node3D
{
    // How long the hands take from one thing to another, how long one is down on the ground for what lies there, and how long a press of a finger is.
    private const float HandsSeconds = 0.45f;
    private const float StoopSeconds = 1.15f;
    private const float PressSeconds = 0.75f;

    // How far off a wall can be for the hands to be laid on it, and how near.
    private const float FarthestWall = 1f;
    private const float NearestWall = 0.36f;

    // How far the body turns from the player's own heading toward what is aimed at.
    private const float MostTurned = 1.1f;

    private readonly PersonAir air;
    private readonly PersonTools tools;
    private readonly IPersonDress? dress;
    private readonly PlaceholderBody body;
    private readonly WeaponHands weapon;
    private readonly PersonReach reach;
    private readonly Node3D weaponNode;
    private readonly Dictionary<InHand, Node3D> held = [];
    private readonly float chance;
    private readonly bool isPut;

    private Task<ToolHold>? asked;
    private InHand inHand;
    private float holds = 1;
    private float works;
    private float palms;
    private float fell;
    private float stoop = 1;
    private float press = 1;
    private float flinch;
    private float effort;
    private float stoodFor;
    private float lean;
    private float turned;
    private float worked;
    private float sees;
    private Vector3 seen;
    private PersonSeen now;
    private Transform3D? dropFrom;
    private PersonSurroundings around;

    /// <summary>For Godot, which wants every node to have a constructor without parameters; it is made with <see cref="StandIn"/>.</summary>
    public PersonFigure() => (air, tools, body, weapon, reach, weaponNode) = (null!, null!, null!, null!, null!, null!);

    private PersonFigure(Node parent, int number, IDrawnGround? ground, PersonArmoury armoury, PersonTools tools)
    {
        this.tools = tools;
        Name = "Person";
        chance = number * 0.6180339887f % 1;
        parent.AddChild(this);
        weaponNode = new Node3D { Name = "Weapon", TopLevel = true, Visible = false };
        AddChild(weaponNode);
        body = new PlaceholderBody { Name = "Figure", Who = Of(number), Ground = ground };
        AddChild(body);
        dress = PersonDress.PutOn(body, number);
        weapon = WeaponHands.AddTo(body, weaponNode);
        weapon.BackMetres = dress?.BackMetres ?? weapon.BackMetres;
        reach = PersonReach.AddTo(body, weapon);
        air = new PersonAir(this, chance);
        isPut = true;
        _ = Arm(armoury, number);
    }

    /// <summary>Who the player with this number is: 1 the man, 2 the woman, and so on by turns.</summary>
    public static Figure Of(int number) => Figure.Of(number % 2 == 1 ? "man" : "woman");

    /// <summary>A person where this node stands.</summary>
    public static PersonFigure StandIn(Node parent, int number, IDrawnGround? ground, PersonArmoury armoury, PersonTools tools) => new(parent, number, ground, armoury, tools);

    /// <summary>The body, for whoever dresses it or looks at it.</summary>
    public PlaceholderBody Body => body;

    /// <summary>The middle between the eyes, in the world, as last drawn.</summary>
    public Vector3 Eyes => reach.Drawn.Head * (HandShape.ToGodot(body.Who.Measures.RightEye) with { X = 0 });

    /// <summary>Whether the weapon has come to the hands.</summary>
    public bool IsArmed => weapon.Hold is not null && reach.Hands.Right is not null;

    /// <summary>For how many frames it has moved as it is told.</summary>
    public int FramesShown { get; private set; }

    /// <summary>A finger on the tool or the weapon: an ability was pressed.</summary>
    public void Press() => press = 0;

    /// <summary>Down to the ground with a hand, and up again: something was taken or put down.</summary>
    public void Stoop() => stoop = 0;

    /// <summary>Something struck.</summary>
    public void Flinch() => flinch = 1;

    /// <summary>One frame more of what the player does.</summary>
    public void Show(in PersonSeen does, in PersonSurroundings surroundings, double delta)
    {
        if (!isPut)
        {
            return;
        }

        FramesShown++;
        var (step, before) = ((float)delta, now);
        (now, around) = (does, surroundings);
        body.ShownSpeed = now.Speed;
        stoodFor = now.Speed < Gait.IdleBelow && now.Deed == Deed.None && !now.Ready && !now.Aims ? stoodFor + step : 0;
        var strains = Math.Max(Math.Clamp(((float)now.Speed - 3) / 5, 0, 1), now.Deed == Deed.Lifts && now.GoesOn ? 1 : 0.35f * (float)now.Load);
        effort = Mathf.Lerp(effort, strains, 1 - Mathf.Exp(-step / (strains > effort ? 4f : 9f)));
        flinch = Mathf.MoveToward(flinch, 0, step / 0.5f);
        stoop = Mathf.MoveToward(stoop, 1, step / StoopSeconds);
        press = Mathf.MoveToward(press, 1, step / PressSeconds);
        worked += now.GoesOn ? step : 0;

        Lie(step, before);
        Turn(step);
        Take(step);
        Bear(step);
        Work();
        Breathe(delta);
    }

    private async Task Arm(PersonArmoury armoury, int number)
    {
        var example = PersonArmoury.Of(number);
        try
        {
            var form = await armoury.Put(example, weaponNode, number);
            if (form is null || !IsInstanceValid(this))
            {
                return;
            }

            await weapon.Take(form, example);
            weaponNode.Visible = true;
        }
        catch (Exception e)
        {
            // The hands are then empty.
            GD.PrintErr($"match: a weapon could not be put in the hands: {e.GetType().Name}: {e.Message}");
        }
    }

    /// <summary>Who is downed falls, lies on the slope as it is, and what he had lies beside.</summary>
    private void Lie(float step, in PersonSeen before)
    {
        var lies = now.Deed == Deed.Lies;
        if (lies != (before.Deed == Deed.Lies))
        {
            body.Posed = lies ? PlaceholderBody.Fall : null;
            dropFrom = lies && weapon.Taken is not null ? weapon.At : null;
        }

        fell = Mathf.MoveToward(fell, lies ? 1 : 0, step / (lies ? 0.75f : 0.4f));
        weapon.Dropped = dropFrom is { } from && lies ? (from, OnGround(), fell * fell) : null;
        if (!lies && now.Deed == Deed.Kneels != (body.Posed == PlaceholderBody.Kneel))
        {
            body.Posed = now.Deed == Deed.Kneels ? PlaceholderBody.Kneel : null;
        }

        // On its side at the right hand, the muzzle away.
        Transform3D OnGround()
        {
            var (ahead, right) = (-GlobalBasis.Z.Normalized(), GlobalBasis.X.Normalized());
            var at = GlobalPosition + (0.62f * right) - (0.25f * ahead);
            var (height, up) = body.Ground?.DrawnSurface(at.X, at.Z) ?? (at.Y, Vector3.Up);
            var along = ((0.9f * ahead) + (0.35f * right)).Slide(up).Normalized();
            var side = along.Cross(up).Normalized();
            return new Transform3D(new Basis(along, side, along.Cross(side)), new Vector3(at.X, height, at.Z) + (0.035f * up));
        }
    }

    /// <summary>The body toward what it works on or aims at; and flat on the ground when it lies.</summary>
    private void Turn(float step)
    {
        var wanted = 0f;
        var own = GetParent<Node3D>().GlobalRotation.Y;
        if (now.Deed is not (Deed.None or Deed.Lies) && around.Work is { } place)
        {
            var to = place.Near - GlobalPosition;
            wanted = Mathf.AngleDifference(own, Mathf.Atan2(-to.X, -to.Z));
        }
        else if ((now.Aims || now.Ready) && around.Near is { } other)
        {
            var to = other - GlobalPosition;
            wanted = Math.Clamp(Mathf.AngleDifference(own, Mathf.Atan2(-to.X, -to.Z)), -MostTurned, MostTurned);
        }

        turned += Mathf.AngleDifference(turned, wanted) * (1 - Mathf.Exp(-7 * step));
        var stands = new Quaternion(Vector3.Up, turned);
        if (fell > 0 && body.Ground is { } ground)
        {
            var (_, up) = ground.DrawnSurface(GlobalPosition.X, GlobalPosition.Z);
            var level = GetParent<Node3D>().GlobalBasis.Orthonormalized().Inverse() * up;
            stands = Quaternion.Identity.Slerp(new Quaternion(Vector3.Up, level.Normalized()), fell) * stands;
        }

        Quaternion = stands;
    }

    /// <summary>What the hands have: the weapon, a tool or nothing; and what they no longer have is put away first.</summary>
    private void Take(float step)
    {
        var up = now.Aims || now.Ready;
        var tool = now.Deed switch { Deed.Cuts => InHand.Torch, Deed.Unlocks => InHand.Tool, Deed.None when !up => now.Hand, _ => InHand.Weapon };
        var bare = now.Deed is Deed.Kneels or Deed.Lifts;
        var free = now.Deed != Deed.None || tool != InHand.Weapon;
        holds = Mathf.MoveToward(holds, free ? 0 : 1, step / (now.Deed == Deed.Lies ? 0.2f : HandsSeconds));
        weapon.HoldOn(Mathf.SmoothStep(0, 1, holds));
        weapon.Slung = now.Deed == Deed.Lies ? weapon.Slung : 1 - holds;
        weapon.Pose = now.Aims ? HoldPose.Aiming : now.Ready ? HoldPose.Ready : HoldPose.AtRest;
        weapon.Walking = (float)Math.Clamp(now.Speed / 1.5, 0, 1);

        // A tool is taken when the weapon is nearly away, and let go of before it comes back.
        var canHave = tool != InHand.Weapon && holds < 0.35f;
        if (canHave && tool != inHand && works <= 0)
        {
            (inHand, asked) = (tool, PersonTools.Hold(body.Who.Word, tool, reach.Hands.Right, reach.Hands.Left));
        }

        var has = canHave && tool == inHand && asked is { IsCompletedSuccessfully: true };
        foreach (var (kind, node) in held)
        {
            node.Visible = (has || works > 0) && kind == inHand;
        }

        if ((has || works > 0) && asked is { IsCompletedSuccessfully: true })
        {
            if (!held.TryGetValue(inHand, out var node))
            {
                node = new Node3D { Name = $"{inHand}", TopLevel = true };
                if (tools.Show(node, inHand))
                {
                    AddChild(held[inHand] = node);
                }
                else
                {
                    node.Free();
                    node = null;
                }
            }

            reach.Tool = node is null ? null : (node, asked.Result);
        }
        else
        {
            reach.Tool = null;
        }

        works = Mathf.MoveToward(works, has && now.Deed is Deed.Cuts or Deed.Unlocks ? 1 : 0, step / HandsSeconds);
        palms = Mathf.MoveToward(palms, bare && holds < 0.5f ? 1 : 0, step / HandsSeconds);
    }

    /// <summary>The back, the hips, the shoulders and the head.</summary>
    private void Bear(float step)
    {
        var down = PersonBearing.HipsDown(now.Speed, now.Creeps, now.Load);
        var wanted = (float)PersonBearing.Lean(now.Speed, now.Creeps, now.Load);
        var stooped = Mathf.Sin(Mathf.Pi * stoop);
        var free = Math.Max(works, palms);
        if (now.Deed == Deed.Lifts)
        {
            down = PersonBearing.LiftDown(now.Share);
            wanted = 6 + (88 * (float)down);
        }

        down += 0.36 * stooped;
        lean = Mathf.Lerp(lean, wanted, 1 - Mathf.Exp(-6 * step));
        body.Stance!.HipsDown = (float)down;

        // Who stands for long looks about; who sees somebody near looks there for a while; and who works looks at the work.
        var (left, up) = PersonBearing.LooksAbout(stoodFor, chance);
        var near = around.Near is not null && stoodFor > 0.8f && (stoodFor + (chance * 9)) % 9 < 5.5f;
        sees = Mathf.MoveToward(sees, near ? 1 : 0, step / 0.7f);
        if (around.Near is { } place)
        {
            seen = sees > 0 ? seen.Lerp(place, 1 - Mathf.Exp(-5 * step)) : place;
        }

        if (sees > 0)
        {
            var to = GlobalTransform.AffineInverse() * seen - new Vector3(0, 1.6f, 0);
            var part = Mathf.SmoothStep(0, 1, sees);
            left = Mathf.Lerp((float)left, Math.Clamp(Mathf.RadToDeg(Mathf.Atan2(-to.X, -to.Z)), -62, 62), part);
            up = Mathf.Lerp((float)up, Math.Clamp(Mathf.RadToDeg(Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length())), -28, 22), part);
        }

        var shrug = (now.Rain ? 9 : 0) + (5 * (float)now.Cold) + (now.Deed == Deed.Lifts ? 6 : 0) + (3 * (float)now.Load);
        var more = lean + (34 * stooped) - (11 * flinch);
        // Aiming stays as it is; the head goes down between the shoulders in the rain.
        weapon.Bearing = (now.Aims ? Math.Min(more, 4) : more, (float)left, (float)up - (now.Rain ? 7 : 0), shrug);
        reach.Shrug = shrug;
        reach.Looks = ((float)left, (float)up - (now.Rain ? 7 : 0));
        reach.Back = (now.Deed == Deed.Lies ? 0 : more, 0, 0.85f * free);
        reach.Sees = (reach.Sees.At, free);
        air.Stand(body.Stance, -GlobalBasis.Z, now.Deed != Deed.Lies && body.FeetOnGroundNow);
    }

    /// <summary>The hands on what is worked, by how much of it is done.</summary>
    private void Work()
    {
        var frame = GlobalBasis.Orthonormalized();
        var (ahead, right) = (-frame.Z, frame.X);
        var feet = GlobalPosition;
        var wall = around.Work is { } place ? Math.Clamp((place.Near - feet).Slide(Vector3.Up).Length(), NearestWall, FarthestWall) : 0.75f;
        var lives = now.GoesOn ? 1f : 0f;
        reach.Palms[0] = reach.Palms[1] = default;
        if (works > 0)
        {
            var share = (float)Math.Clamp(now.Share, 0, 1);
            Vector3 point;
            Transform3D tool;
            float needs;
            float turns;
            if (inHand == InHand.Torch)
            {
                // Down the one side of what is cut out, along the bottom and up the other; a little to the right, where the arm that has the torch does not go across the chest.
                const float from = 0.12f;
                const float to = 0.34f;
                var (side, high) = share < 0.4f ? (from, Mathf.Lerp(1.5f, 1.12f, share / 0.4f)) : share < 0.6f ? (Mathf.Lerp(from, to, (share - 0.4f) / 0.2f), 1.12f) : (to, Mathf.Lerp(1.12f, 1.5f, (share - 0.6f) / 0.4f));
                var trembles = lives * new Vector2(0.004f * Mathf.Sin(worked * 9.1f), 0.009f * Mathf.Sin(worked * 2.3f));
                point = feet + (wall * ahead) + ((side + trembles.X) * right) + ((high + trembles.Y) * Vector3.Up);
                tool = Held(0.6f, 0, PersonTools.Nozzle, 0.012f + (0.012f * (1 - lives)));
                needs = 0.36f;
                turns = Mathf.Lerp(12, 0, (side - from) / (to - from));
                air.Burn(Burning(), ahead, now.GoesOn && works >= 1 && reach.Tool is not null, GetProcessDeltaTime());
            }
            else
            {
                point = feet + (wall * ahead) + (0.14f * right) + (1.36f * Vector3.Up);
                tool = Held(0.1f, lives * 0.1f * Mathf.Sin(worked * 2.1f), PersonTools.Claws, -0.012f * lives * Mathf.Max(Mathf.Sin(worked * 2.1f), 0));
                needs = 0.28f;
                turns = 12;
            }

            reach.Works = (tool, works);
            Lean(needs);
            reach.Sees = (point, reach.Sees.Weight);

            Transform3D Held(float pitch, float roll, Vector3 tip, float back)
            {
                var basis = new Basis(ahead, Vector3.Up, right) * new Basis(Vector3.Back, pitch) * new Basis(Vector3.Right, roll);
                return new Transform3D(basis, point - (basis * tip) - (back * ahead));
            }

            Vector3 Burning() => reach.Tool is { } has ? has.Node.GlobalTransform * PersonTools.Nozzle : point;

            // The back goes as far forward as the arms need, once the tool has its length.
            void Lean(float length)
            {
                var short_ = wall - length - 0.34f;
                var bends = Math.Clamp(Mathf.RadToDeg(Mathf.Asin(Math.Clamp(short_ / 0.5f, -0.1f, 0.75f))), -3, 40);
                reach.Back = (Mathf.Lerp(reach.Back.Lean, bends + 5, works), turns * works, reach.Back.Own);
            }
        }
        else
        {
            reach.Works = (reach.Works.At, 0);
            air.Burn(default, default, false, 0);
        }

        if (palms > 0 && now.Deed == Deed.Kneels)
        {
            // One hand holds, the other turns.
            var turns = worked * 3.1f;
            var goes = lives * new Vector2(0.035f * Mathf.Cos(turns), 0.045f * Mathf.Sin(turns));
            var out_ = Math.Min(wall, 0.72f) * ahead;
            Lay(0, new PalmAt(feet + out_ + ((0.15f + goes.X) * right) + ((0.86f + goes.Y) * Vector3.Up), (ahead + (0.25f * Vector3.Up)).Normalized(), Vector3.Down), 0.85f);
            Lay(1, new PalmAt(feet + out_ - (0.17f * right) + (0.92f * Vector3.Up), (ahead + (0.35f * right)).Normalized(), Vector3.Down), 0.75f);
            reach.Back = (Mathf.Lerp(reach.Back.Lean, 14, palms), 0, 0.9f * palms);
            reach.Sees = (feet + out_ + (0.86f * Vector3.Up), palms);
        }
        else if (palms > 0)
        {
            var share = 1 - (float)(PersonBearing.LiftDown(now.Share) / PersonBearing.LiftDown(0));
            var shakes = lives * 0.004f * Mathf.Sin(worked * 23);
            // Under the edge of what is lifted, which is as far off as the wall is.
            var out_ = Math.Clamp(wall - 0.02f, 0.42f, 0.78f) * ahead;
            var high = (Mathf.Lerp(0.74f, 1.12f, share) + shakes) * Vector3.Up;
            Lay(0, new PalmAt(feet + out_ + (0.25f * right) + high, (ahead - (0.2f * right)).Normalized(), Vector3.Up), 0.9f);
            Lay(1, new PalmAt(feet + out_ - (0.25f * right) + high, (ahead + (0.2f * right)).Normalized(), Vector3.Up), 0.9f);
            reach.Sees = (feet + (1.6f * ahead) + (1.25f * Vector3.Up), palms);
        }

        if (stoop < 1)
        {
            var part = Mathf.Sin(Mathf.Pi * stoop);
            Lay(0, new PalmAt(feet + (0.44f * ahead) + (0.1f * right) + (0.14f * Vector3.Up), (ahead + (0.6f * Vector3.Down)).Normalized(), (Vector3.Down - (0.4f * right)).Normalized()), 0.6f, Math.Min(1.6f * part, 1));
        }
        else if (press < 1)
        {
            // The left forefinger on what the right hand has.
            var hand = reach.Drawn.Right;
            var at = hand.Origin + (0.05f * Vector3.Up) + (0.05f * ahead) + (0.012f * Mathf.Sin(Mathf.Pi * Math.Clamp((press - 0.45f) / 0.2f, 0, 1)) * Vector3.Down);
            Lay(1, new PalmAt(at - (0.09f * right), (right + (0.35f * ahead) - (0.35f * Vector3.Up)).Normalized(), (Vector3.Down - (0.3f * ahead)).Normalized()), 0.3f, Math.Min(2.4f * Mathf.Sin(Mathf.Pi * press), 1));
        }

        void Lay(int which, PalmAt at, float bent, float? strength = null) => reach.Palms[which] = (at, strength ?? palms, bent);
    }

    private void Breathe(double delta)
    {
        dress?.Feel(around.Wet, around.Wind);
        if (body.Face is { } looks)
        {
            looks.Near = works > 0.5f || palms > 0.5f ? reach.Sees.At : sees > 0.5f ? seen : null;
            looks.Feels = (Math.Max(0.75f * effort, (now.Deed is Deed.Cuts or Deed.Unlocks or Deed.Kneels && now.GoesOn ? 0.35f : 0) + (0.8f * flinch)), Math.Clamp((0.55f * (float)now.Cold) + (now.Rain ? 0.6f : 0), 0, 1));
        }

        var face = reach.Drawn.Head.Basis;
        if (face == default)
        {
            return;
        }

        // The mouth is some way under the eyes.
        air.Breathe(Eyes - (0.065f * face.Y.Normalized()) + (0.01f * face.Z.Normalized()), face.Z.Normalized(), (float)now.Cold, effort, around.Wind, delta);
    }
}
