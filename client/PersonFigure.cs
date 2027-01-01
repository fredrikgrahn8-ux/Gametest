using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>Where one works: a square thing, as wide both ways.</summary>
/// <param name="Near">The place on its wall that one turns to, on the ground (<see cref="WorkReach.Place"/>).</param>
/// <param name="Middle">Its middle.</param>
/// <param name="Half">Half its width.</param>
internal readonly record struct WorkPlace(Vector3 Near, Vector3 Middle, float Half)
{
    /// <summary>The one that is worked at by who stands here.</summary>
    public static WorkPlace For(Vector3 stands, Vector3 middle, float half)
    {
        var (x, z) = WorkReach.Place(stands.X - middle.X, stands.Z - middle.Z, half);
        return new WorkPlace(middle + new Vector3((float)x, 0, (float)z), middle, half);
    }

    /// <summary>How far it is to its wall from here and this way, or null.</summary>
    public float? Ahead(Vector3 from, Vector3 way) => (float?)WorkReach.Ahead((from.X - Middle.X, from.Z - Middle.Z), (way.X, way.Z), Half);
}

/// <summary>What is round all of the people: the wind, and who or what is worth a look near this one; for one who is down where there is room to lie; the middle of the chest of whoever this one has marked, which the barrel points at; and who that is, by a number that nobody else has.</summary>
internal readonly record struct PersonSurroundings(Vector3 Wind, float Wet, WorkPlace? Work, Vector3? Near, FallenBody? Lies, Vector3? Mark = null, ulong Marked = 0);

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
    private const float AskAgainSeconds = 5;

    // So far from the wall the torch burns; and so far from the body a tool is held that reaches nothing.
    private const float FlameGap = 0.012f;
    private const float HeldMetres = 0.62f;

    // How far the body turns from the player's own heading toward what is aimed at, in degrees: right round, whole and with the feet, and the legs go where the player goes. Whoever runs goes only forward, and turns no farther from that.
    private const double MostTurned = TowardMark.AllTheWayRound;
    private const double MostTurnedRunning = 63;

    // Whose head goes so far before the body, in degrees, looks at nothing else than where it turns.
    private const float LeadsWholly = 20;

    private readonly PersonAir air;
    private readonly PersonTools tools;
    private readonly IPersonDress? dress;
    private readonly PlaceholderBody body;
    private readonly WeaponHands weapon;
    private readonly PersonReach reach;
    private readonly Node3D weaponNode;
    private readonly BodyLean leans = new();
    private readonly HeadLeads leads = new();
    private readonly Dictionary<InHand, Node3D> held = [];
    private readonly float chance;
    private readonly bool isPut;

    private Task<ToolHold>? asked;
    private InHand inHand;
    private float holds = 1;
    private float works;
    private float palms;
    private float fell;
    private FallenBody lying;
    private float fellFrom;
    private Vector3 stood;
    private float walked;
    private float sinceLeap = 1;
    private float stoop = 1;
    private float press = 1;
    private float flinch;
    private float effort;
    private float stoodFor;
    private float lean;
    private float steadied;
    private float braced;
    private double goesTo;
    private float turned;
    private float trails;
    private float headBefore;
    private (ulong Who, Vector3 There, float Own)? aimedAt;
    private float worked;
    private float sees;
    private Vector3 seen;
    private PersonSeen now;
    private Transform3D? dropFrom;
    private PersonSurroundings around;
    private HandsFor hands;
    private float wall;
    private float tube;
    private float failedFor;
    private bool isUnarmed;
    private bool isDown;
    private bool isPlaced;
    private Dictionary<GeometryInstance3D, (GeometryInstance3D.ShadowCastingSetting Casts, uint Layers)>? unseen;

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
        weapon = WeaponHands.AddTo(body, weaponNode, dress?.Stock ?? default);
        weapon.Way = PersonBearing.RestsAs(number);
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

    /// <summary>The hands on the weapon, for whoever measures how it is held.</summary>
    internal WeaponHands Weapon => weapon;

    /// <summary>The middle between the eyes, in the world, as last drawn.</summary>
    public Vector3 Eyes => reach.Drawn.Head * (HandShape.ToGodot(body.Who.Measures.RightEye) with { X = 0 });

    /// <summary>The middle of the chest, in the world: as it was last drawn on the figure, and where the figure is now, as the muzzle is.</summary>
    public Vector3 Chest => (body.Skeleton?.GlobalTransform ?? GlobalTransform) * reach.Chest;

    /// <summary>Where the weapon's muzzle is, in the world; null while the hands do not have it.</summary>
    public Vector3? MuzzleNow => weapon.MuzzleNow;

    /// <summary>Which way the weapon's barrel points, in the world; null while the hands do not have it.</summary>
    public Vector3? BarrelNow => weapon.BarrelNow;

    /// <summary>Whether the weapon has come to the hands, or never will.</summary>
    public bool IsArmed => isUnarmed || weapon.Hold is not null && reach.Hands.Right is not null;

    /// <summary>Whether only the shadow is drawn, of the body and all that it has. Said again in every frame, so that what it takes or puts on meanwhile is not seen either.</summary>
    public bool IsUnseen
    {
        get => unseen is not null;
        set
        {
            if (value)
            {
                unseen ??= [];
                foreach (var part in FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>())
                {
                    Hide(part, unseen);
                }
            }
            else if (unseen is not null)
            {
                foreach (var (part, (casts, layers)) in unseen.Where(p => IsInstanceValid(p.Key)))
                {
                    (part.CastShadow, part.Layers) = (casts, layers);
                }

                unseen = null;
            }
        }
    }

    private static void Hide(GeometryInstance3D part, Dictionary<GeometryInstance3D, (GeometryInstance3D.ShadowCastingSetting Casts, uint Layers)> known)
    {
        if (part.Layers == 0 || part.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)
        {
            return;
        }

        known[part] = (part.CastShadow, part.Layers);
        // What casts no shadow is to cast none now either.
        if (part.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off)
        {
            part.Layers = 0;
        }
        else
        {
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        }
    }

    /// <summary>Whether the head goes first and the body after it when he turns on the spot: so it is of all but the one whose window it is, who turns with the mouse.</summary>
    internal bool LeadsWithHead { get; set; }

    /// <summary>Whether he is seen to fire. Of whoever fires at another than this window's nothing says that he has the weapon up, and the shot comes out of it as it is drawn: so the body comes to where he faces as if he had.</summary>
    internal bool Fires { get; set; }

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
        goesTo = does.Way;
        // The figure turns to what it aims at, and goes where the player goes all the same.
        (now, around) = (does with { Way = does.Way + Mathf.RadToDeg(turned) }, surroundings);
        isDown = PersonBearing.IsDownForARun(does.Speed, isDown);
        now = now with { Aims = now.Aims && !isDown };
        body.Go(now.Goes);
        stoodFor = now.Speed < Gait.IdleBelow && now.Deed == Deed.None && !now.Ready && !now.Aims ? stoodFor + step : 0;
        var strains = Math.Max((float)PersonBearing.Strain(now.Speed, now.Strolls), now.Deed == Deed.Lifts && now.GoesOn ? 1 : 0.35f * (float)now.Load);
        effort = Mathf.Lerp(effort, strains, 1 - Mathf.Exp(-step / (strains > effort ? 4f : 9f)));
        flinch = Mathf.MoveToward(flinch, 0, step / 0.5f);
        stoop = Mathf.MoveToward(stoop, 1, step / StoopSeconds);
        press = Mathf.MoveToward(press, 1, step / PressSeconds);
        worked += now.GoesOn ? step : 0;
        wall = around.Work is { } place ? (place.Near - GlobalPosition).Slide(Vector3.Up).Length() : 0.75f;
        hands = WorkReach.Hands(now, wall);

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
            // Who has left meanwhile has no hands.
            if (IsInstanceValid(this))
            {
                weaponNode.Visible = true;
            }
        }
        catch (Exception e)
        {
            // The hands are then empty.
            isUnarmed = true;
            GD.PrintErr($"match: a weapon could not be put in the hands: {e.GetType().Name}: {e.Message}");
        }
    }

    /// <summary>Who has been carried home has slept there and stands: he does not get up from where he fell.</summary>
    private void Wake(float step, bool lies)
    {
        // The word that he is awake and his new place need not come in the same frame.
        var here = GlobalPosition;
        walked = here.DistanceTo(stood);
        var isLeap = FramesShown > 1 && LooseCloth.IsLeap(walked);
        sinceLeap = isLeap ? 0 : sinceLeap + step;
        stood = here;
        // Come to be seen or put somewhere else in this picture: nobody has started or stopped by it, and nothing is on its way.
        isPlaced = isLeap || FramesShown == 1;
        if (isPlaced)
        {
            leads.Put();
            leans.Stand();
        }

        if (!lies && fell > 0 && sinceLeap < 1)
        {
            // Nor does he turn round from the way he lay.
            (fell, turned) = (0, 0);
            body.PosedLongSince();
        }
    }

    /// <summary>Who is downed falls, lies on the slope as it is, and what he had lies beside.</summary>
    private void Lie(float step, in PersonSeen before)
    {
        var lies = now.Deed == Deed.Lies;
        if (lies != (before.Deed == Deed.Lies))
        {
            body.Posed = lies ? PlaceholderBody.Fall : null;
            // The fall has the body from where it was seen last, also in the middle of a turn on the spot.
            fellFrom = GetParent<Node3D>().GlobalRotation.Y + turned + trails;
            leads.LetTheBodyGo();
        }

        lying = around.Lies ?? lying;

        // Who lay there already when this one came to be seen has not just fallen.
        fell = lies && FramesShown == 1 ? 1 : Mathf.MoveToward(fell, lies ? 1 : 0, step / (lies ? 0.75f : 0.4f));
        Wake(step, lies);
        dropFrom = !lies ? null : dropFrom ?? (weapon.Taken is null ? null : fell < 1 ? weapon.At : OnGround());
        weapon.Dropped = dropFrom is { } from && lies ? (from, OnGround(), fell * fell) : null;
        if (!lies && now.Deed == Deed.Kneels != (body.Posed == PlaceholderBody.Kneel))
        {
            body.Posed = now.Deed == Deed.Kneels ? PlaceholderBody.Kneel : null;
        }

        if (FramesShown == 1 && body.Posed is not null)
        {
            body.PosedLongSince();
        }

        // On its side at the right hand, the muzzle away.
        Transform3D OnGround()
        {
            var there = GetParent<Node3D>().GlobalPosition + Moved();
            var rests = new Basis(new Quaternion(Vector3.Up, body.Ground?.DrawnSurface(there.X, there.Z).Up ?? Vector3.Up)) * new Basis(Vector3.Up, LiesTo);
            var (ahead, right) = (-rests.Z, rests.X);
            var at = there + ((float)lying.WeaponRight * right) - ((float)lying.WeaponBack * ahead);
            var (height, up) = body.Ground?.DrawnSurface(at.X, at.Z) ?? (at.Y, Vector3.Up);
            var along = ((0.9f * ahead) + (Math.Sign(lying.WeaponRight) * 0.35f * right)).Slide(up).Normalized();
            var side = along.Cross(up).Normalized();
            return new Transform3D(new Basis(along, side, along.Cross(side)), new Vector3(at.X, height, at.Z) + (0.035f * up));
        }
    }

    // Which way the body is turned that lies.
    private float LiesTo => -Mathf.DegToRad((float)lying.HeadingDegrees);

    // How far from where the player stands it lies, over the ground there.
    private Vector3 Moved()
    {
        var by = new Vector3((float)lying.XMetres, 0, (float)lying.ZMetres);
        if (by == Vector3.Zero || body.Ground is not { } ground)
        {
            return by;
        }

        var stands = GetParent<Node3D>().GlobalPosition;
        return by with { Y = ground.DrawnSurface(stands.X + by.X, stands.Z + by.Z).Height - ground.DrawnSurface(stands.X, stands.Z).Height };
    }

    /// <summary>The body toward what it works on or aims at; and flat on the ground when it lies, on its feet still turned to where there is room and moved there.</summary>
    private void Turn(float step)
    {
        // To the left and up, in degrees; and what of that is come by movement since the last picture.
        var (wanted, rise, most) = (0.0, 0.0, isDown ? MostTurnedRunning : MostTurned);
        var moved = (Left: 0.0, Up: 0.0);
        (ulong Who, Vector3 There, float Own)? aims = null;
        var parent = GetParent<Node3D>();
        var own = parent.GlobalRotation.Y;
        var share = Mathf.SmoothStep(0, 1, fell);
        if (now.Deed is not (Deed.None or Deed.Lies) && around.Work is { } place)
        {
            var to = place.Near - GlobalPosition;
            (wanted, most) = (ToTheLeft(to, own), MostTurned);
        }
        else if (now.Aims && around.Mark is { } mark)
        {
            (wanted, rise) = ToMark(mark - GlobalPosition, own);
            // How he has moved is read off where he stands: his chest sways with his steps, and the barrel need not.
            var there = (around.Near ?? mark) - GlobalPosition;
            if (aimedAt is { } last && last.Who == around.Marked && there.Slide(Vector3.Up).Length() > TowardMark.NearestMetres && !LooseCloth.IsLeap(there.DistanceTo(last.There)))
            {
                var (goes, went) = (ToMark(there, own), ToMark(last.There, last.Own));
                moved = (Math.IEEERemainder(goes.Left - went.Left, 360), goes.Up - went.Up);
            }

            aims = (around.Marked, there, own);
        }
        else if ((now.Aims || now.Ready) && around.Marked != 0 && around.Near is { } other)
        {
            var to = other - GlobalPosition;
            wanted = ToTheLeft(to, own);
        }

        aimedAt = aims;
        weapon.Raised = (float)TowardMark.Now(weapon.Raised, rise, moved.Up, BarrelToMark.MostUp, step);

        turned = now.Deed == Deed.Lies
            // The mouse turns the player still, and not who lies there.
            ? Mathf.AngleDifference(own, Mathf.LerpAngle(fellFrom, LiesTo, share))
            : Mathf.DegToRad((float)TowardMark.Now(Mathf.RadToDeg(turned), wanted, moved.Left, most, step));
        Lead(own, step);
        var stands = new Quaternion(Vector3.Up, turned + trails);
        var level = parent.GlobalBasis.Orthonormalized().Inverse();
        Position = fell > 0 ? share * (level * Moved()) : Vector3.Zero;
        if (fell > 0 && body.Ground is { } ground)
        {
            var (_, up) = ground.DrawnSurface(GlobalPosition.X, GlobalPosition.Z);
            stands = Quaternion.Identity.Slerp(new Quaternion(Vector3.Up, (level * up).Normalized()), fell) * stands;
        }

        Quaternion = stands;
    }

    /// <summary>How far behind the body is of one who turns on the spot, and how far before it the head: both to the left, the body in radians and the head in degrees. Nothing else than how he is drawn goes by it: the legs of one who walks off go where he faces.</summary>
    private void Lead(float own, float step)
    {
        if (!LeadsWithHead)
        {
            return;
        }

        leads.ChestTurned = body.ChestTurned;
        var stands = leads.Stands(now.Speed, walked, step);
        var turn = leads.Next(-Mathf.RadToDeg(own), stands && now.Deed == Deed.None && fell <= 0, now.Ready || now.Aims || now.TakesAim || Fires, step);
        (trails, headBefore) = (Mathf.DegToRad((float)turn.BodyBehind), -(float)turn.HeadAhead);
    }

    // How far to the left of where the player faces this is that is so far from him.
    private static double ToTheLeft(Vector3 to, float own) => Mathf.RadToDeg(Mathf.AngleDifference(own, Mathf.Atan2(-to.X, -to.Z)));

    /// <summary>How far to the left and up the figure turns for the barrel, as it was last drawn, to point at what is so far from it.</summary>
    private (double Left, double Up) ToMark(Vector3 to, float own)
    {
        if (weapon.MuzzleNow is not { } muzzle)
        {
            return (ToTheLeft(to, own), 0);
        }

        // The figure faces -z. A barrel that is raised already goes past its middle lower than the muzzle is.
        var from = GlobalTransform.AffineInverse() * muzzle;
        var abreast = muzzle.Y + (from.Z * Mathf.Tan(Mathf.DegToRad(weapon.Raised)));
        var barrel = BarrelToMark.Of(from.X, GlobalPosition.Y + to.Y - abreast, to.Slide(Vector3.Up).Length());
        return (ToTheLeft(to, own) + barrel.Left, barrel.Up);
    }

    /// <summary>What the hands have: the weapon, a tool or nothing; and what they no longer have is put away first.</summary>
    private void Take(float step)
    {
        holds = Mathf.MoveToward(holds, hands.PutsWeaponAway ? 0 : 1, step / (now.Deed == Deed.Lies ? 0.2f : HandsSeconds));
        weapon.HoldOn(Mathf.SmoothStep(0, 1, holds));
        weapon.Slung = now.Deed == Deed.Lies ? weapon.Slung : 1 - holds;
        weapon.Pose = now.Aims ? HoldPose.Aiming : now.Ready ? HoldPose.Ready : HoldPose.AtRest;
        // The own speed comes and goes in one picture, and the hips and the chest turn with the feet.
        weapon.Walking = Mathf.Lerp(weapon.Walking, (float)Math.Clamp(now.Speed / 1.5, 0, 1), isPlaced ? 1 : 1 - Mathf.Exp(-9 * step));

        // A tool is taken when the weapon is nearly away, and let go of before it comes back.
        var canHave = hands.Takes != InHand.Weapon && holds < 0.35f;
        if (works <= 0)
        {
            Choose(canHave ? hands.Takes : InHand.Weapon, step);
        }

        var hold = asked is { IsCompletedSuccessfully: true } done ? done.Result : null;
        var has = canHave && hands.Takes == inHand && hold is not null;
        reach.Tool = (has || works > 0) && hold is not null && Held() is { } node ? (node, hold) : null;
        foreach (var (kind, one) in held)
        {
            one.Visible = reach.Tool is not null && kind == inHand;
        }

        GoToWork(has, step);
    }

    /// <summary>Asks how the hands hold what they are to have. What could not be worked out is asked for again after a while, and not at every frame.</summary>
    private void Choose(InHand takes, float step)
    {
        failedFor = asked is { IsFaulted: true } ? failedFor + step : 0;
        if (takes != inHand || failedFor > AskAgainSeconds)
        {
            (inHand, failedFor) = (takes, 0);
            asked = takes == InHand.Weapon ? null : PersonTools.Hold(body.Who.Word, takes, reach.Hands.Right, reach.Hands.Left);
        }
    }

    private void GoToWork(bool hasTool, float step)
    {
        works = Mathf.MoveToward(works, hasTool && hands.Works ? 1 : 0, step / HandsSeconds);
        palms = Mathf.MoveToward(palms, hands.Bare && holds < 0.5f ? 1 : 0, step / HandsSeconds);
    }

    /// <summary>The form of what the hands have, made the first time; null while it is worked out.</summary>
    private Node3D? Held()
    {
        if (held.TryGetValue(inHand, out var known))
        {
            return known;
        }

        var node = new Node3D { Name = $"{inHand}", TopLevel = true };
        if (!tools.Show(node, inHand))
        {
            node.Free();
            return null;
        }

        AddChild(held[inHand] = node);
        return node;
    }

    /// <summary>The back, the hips, the shoulders and the head.</summary>
    private void Bear(float step)
    {
        var rise = 0f;
        foreach (var sole in body.Stance!.Soles)
        {
            rise = Math.Max(rise, new Vector2(sole.Up.X, sole.Up.Z).Length() / Math.Max(sole.Up.Y, 0.1f));
        }

        var down = PersonBearing.HipsDown(now.Speed, now.Creeps, now.Load, now.TakesAim, rise);
        var wanted = (float)PersonBearing.Lean(now.Speed, now.Creeps, now.Load, now.Way);
        var stooped = Mathf.Sin(Mathf.Pi * stoop);
        var free = Math.Max(works, palms);
        if (now.Deed == Deed.Lifts)
        {
            down = PersonBearing.LiftDown(now.Share);
            wanted = 6 + (88 * (float)down);
        }

        down += 0.36 * stooped;
        lean = Mathf.Lerp(lean, wanted, isPlaced ? 1 : 1 - Mathf.Exp(-6 * step));
        if (now.Deed == Deed.None)
        {
            // The way in the world is the player's own: the figure's has its turn toward the mark in it.
            leans.Go(now.Speed, goesTo - Mathf.RadToDeg(GetParent<Node3D>().GlobalRotation.Y), -Mathf.RadToDeg(GlobalRotation.Y), step, now.Aims);
        }
        else
        {
            leans.Rest(step);
        }

        braced = Mathf.Lerp(braced, now.TakesAim ? 1 : 0, isPlaced ? 1 : 1 - Mathf.Exp(-10 * step));
        steadied = Mathf.Lerp(steadied, now.Aims ? 1 : 0, isPlaced ? 1 : 1 - Mathf.Exp(-6 * step));
        (body.Stance.HipsDown, body.Stance.Braces) = ((float)down, now.TakesAim ? (float)PersonBearing.BracesOn(rise) : 0);
        body.Stance.Leans = (float)PersonBearing.Weight(stoodFor, chance);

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

        // Whoever turns on the spot looks where he turns, and at nothing else until the body has nearly come.
        var elsewhere = 1 - Math.Min(Math.Abs(headBefore) / LeadsWholly, 1);
        (left, up) = ((left * elsewhere) + headBefore, up * elsewhere);

        var shrug = (now.Rain ? 9 : 0) + (5 * (float)now.Cold) + (now.Deed == Deed.Lifts ? 6 : 0) + (3 * (float)now.Load);
        var more = lean + (34 * stooped) - (11 * flinch);
        // Who aims leans little for his pace and his load, and comes to that over a moment; for a heavy shot he leans into it. What he leans into a change is held by its own rule, and is added after it. The head goes down between the shoulders in the rain.
        weapon.Bearing = (Mathf.Lerp(more, Math.Min(more, 4) + ((float)PersonBearing.AimsLean * braced), steadied) + (float)leans.Ahead, (float)leans.Right, (float)left, (float)up - (now.Rain ? 7 : 0), shrug);
        weapon.LeansInto = ((float)leans.Ahead, (float)leans.Right);
        reach.Shrug = shrug;
        reach.Looks = ((float)left, (float)up - (now.Rain ? 7 : 0));
        reach.Back = ((now.Deed == Deed.Lies ? 0 : more) + (float)leans.Ahead, (float)leans.Right, 0, 0.85f * free);
        reach.Sees = (reach.Sees.At, free);
        air.Stand(body.Stance, -GlobalBasis.Z, now.Deed != Deed.Lies && body.FeetOnGroundNow);
    }

    /// <summary>The hands on what is worked, by how much of it is done.</summary>
    private void Work()
    {
        reach.Palms[0] = reach.Palms[1] = default;
        var burns = false;
        if (works <= 0)
        {
            reach.Works = (reach.Works.At, 0);
        }
        else if (inHand == InHand.Torch)
        {
            Burn();
            burns = now.GoesOn && works >= 1 && reach.Tool is not null;
        }
        else
        {
            Breach();
        }

        air.Burn(burns ? reach.Tool!.Value.Node.GlobalTransform * PersonTools.TipOf(tube) : default, -GlobalBasis.Z.Normalized(), burns, GetProcessDeltaTime());
        if (palms > 0 && now.Deed == Deed.Kneels)
        {
            Fasten();
        }
        else if (palms > 0)
        {
            Lift();
        }

        if (stoop < 1)
        {
            var part = Mathf.Sin(Mathf.Pi * stoop);
            var (ahead, right) = Ways();
            Lay(0, new PalmAt(GlobalPosition + (0.44f * ahead) + (0.1f * right) + (0.14f * Vector3.Up), (ahead + (0.6f * Vector3.Down)).Normalized(), (Vector3.Down - (0.4f * right)).Normalized()), 0.6f, Math.Min(1.6f * part, 1));
        }
        else if (press < 1)
        {
            // The left forefinger on what the right hand has.
            var hand = reach.Drawn.Right;
            var (ahead, right) = Ways();
            var at = hand.Origin + (0.05f * Vector3.Up) + (0.05f * ahead) + (0.012f * Mathf.Sin(Mathf.Pi * Math.Clamp((press - 0.45f) / 0.2f, 0, 1)) * Vector3.Down);
            Lay(1, new PalmAt(at - (0.09f * right), (right + (0.35f * ahead) - (0.35f * Vector3.Up)).Normalized(), (Vector3.Down - (0.3f * ahead)).Normalized()), 0.3f, Math.Min(2.4f * Mathf.Sin(Mathf.Pi * press), 1));
        }
    }

    private (Vector3 Ahead, Vector3 Right) Ways()
    {
        var frame = GlobalBasis.Orthonormalized();
        return (-frame.Z, frame.X);
    }

    private void Lay(int which, PalmAt at, float bent, float? strength = null) => reach.Palms[which] = (at, strength ?? palms, bent);

    /// <summary>How far it is straight ahead to the wall, from so far to the right of the middle.</summary>
    private float WallAhead(float side)
    {
        var (ahead, right) = Ways();
        return Math.Max(around.Work?.Ahead(GlobalPosition + (side * right), ahead) ?? wall, (float)WorkReach.NearestMetres);
    }

    /// <summary>The torch, down the one side of what is cut out, along the bottom and up the other; a little to the right, where the arm that has the torch does not go across the chest.</summary>
    private void Burn()
    {
        const float from = 0.12f;
        const float to = 0.34f;
        const float top = 1.5f;
        const float bottom = 1.12f;
        var (ahead, right) = Ways();
        var share = (float)Math.Clamp(now.Share, 0, 1);
        var (side, high) = share < 0.4f ? (from, Mathf.Lerp(top, bottom, share / 0.4f)) : share < 0.6f ? (Mathf.Lerp(from, to, (share - 0.4f) / 0.2f), bottom) : (to, Mathf.Lerp(bottom, top, (share - 0.6f) / 0.4f));
        if (now.GoesOn)
        {
            (side, high) = (side + (0.004f * Mathf.Sin(worked * 9.1f)), high + (0.009f * Mathf.Sin(worked * 2.3f)));
        }

        var out_ = WallAhead(side);
        var point = GlobalPosition + (out_ * ahead) + (side * right) + (high * Vector3.Up);
        var (back, down, up, length) = WorkReach.Torch(out_, (PersonTools.Nozzle.X, PersonTools.Nozzle.Y), now.GoesOn ? FlameGap : 2 * FlameGap);
        tube = (float)length * Mathf.SmoothStep(0, 1, works);
        if (reach.Tool is { } torch)
        {
            tools.ShowTube(torch.Node, tube);
        }

        var tool = new Transform3D(new Basis(ahead, Vector3.Up, right) * new Basis(Vector3.Back, (float)up), point - ((float)back * ahead) - ((float)down * Vector3.Up) - (PersonTools.Nozzle.Z * right));
        Hold(tool, point, Math.Min(out_, (float)WorkReach.ArmMetres), 0.36f, Mathf.Lerp(12, 0, (side - from) / (to - from)));
    }

    /// <summary>The breaching tool against the lock; or, where the arm does not reach what is worked, held in both hands before one, turned to the place and touching nothing.</summary>
    private void Breach()
    {
        var (ahead, right) = Ways();
        var lives = now.GoesOn ? 1f : 0f;
        var isFar = wall > WorkReach.ArmMetres;
        var (out_, high) = isFar ? (HeldMetres, now.Deed == Deed.Kneels ? 0.92f : 1.2f) : (WallAhead(0.14f), 1.36f);
        // What touches nothing is not pressed either.
        var (rolls, presses) = isFar ? (0.03f, 0f) : (0.1f, 0.012f);
        var point = GlobalPosition + (out_ * ahead) + (0.14f * right) + (high * Vector3.Up);
        var wave = lives * Mathf.Sin(worked * 2.1f);
        var basis = new Basis(ahead, Vector3.Up, right) * new Basis(Vector3.Back, 0.1f) * new Basis(Vector3.Right, rolls * wave);
        Hold(new Transform3D(basis, point - (basis * PersonTools.Claws) + (presses * Math.Max(wave, 0) * ahead)), isFar ? around.Work?.Near + (high * Vector3.Up) ?? point : point, out_, 0.28f, 12);
    }

    /// <summary>Both hands hold a tool there, the eyes are on the place, and the back goes as far forward as the arms need, once the tool has its length.</summary>
    private void Hold(Transform3D tool, Vector3 sees, float out_, float length, float turns)
    {
        reach.Works = (tool, works);
        var bends = Math.Clamp(Mathf.RadToDeg(Mathf.Asin(Math.Clamp((out_ - length - 0.34f) / 0.5f, -0.1f, 0.75f))), -3, 40);
        reach.Back = (Mathf.Lerp(reach.Back.Lean, bends + 5, works), Mathf.Lerp(reach.Back.Right, 0, works), turns * works, reach.Back.Own);
        reach.Sees = (sees, reach.Sees.Weight);
    }

    /// <summary>On a knee: one bare hand holds, the other turns.</summary>
    private void Fasten()
    {
        var (ahead, right) = Ways();
        var turns = worked * 3.1f;
        var goes = (now.GoesOn ? 1 : 0) * new Vector2(0.035f * Mathf.Cos(turns), 0.045f * Mathf.Sin(turns));
        var there = GlobalPosition + (Math.Clamp(wall, (float)WorkReach.NearestMetres, 0.72f) * ahead);
        Lay(0, new PalmAt(there + ((0.15f + goes.X) * right) + ((0.86f + goes.Y) * Vector3.Up), (ahead + (0.25f * Vector3.Up)).Normalized(), Vector3.Down), 0.85f);
        Lay(1, new PalmAt(there - (0.17f * right) + (0.92f * Vector3.Up), (ahead + (0.35f * right)).Normalized(), Vector3.Down), 0.75f);
        reach.Back = (Mathf.Lerp(reach.Back.Lean, 14, palms), Mathf.Lerp(reach.Back.Right, 0, palms), 0, 0.9f * palms);
        reach.Sees = (there + (0.86f * Vector3.Up), palms);
    }

    /// <summary>Bare hands under the edge of what is lifted, which is as far off as the wall is.</summary>
    private void Lift()
    {
        var (ahead, right) = Ways();
        var share = 1 - (float)(PersonBearing.LiftDown(now.Share) / PersonBearing.LiftDown(0));
        var shakes = now.GoesOn ? 0.004f * Mathf.Sin(worked * 23) : 0;
        var there = GlobalPosition + (Math.Clamp(wall - 0.02f, 0.42f, 0.78f) * ahead) + ((Mathf.Lerp(0.74f, 1.12f, share) + shakes) * Vector3.Up);
        Lay(0, new PalmAt(there + (0.25f * right), (ahead - (0.2f * right)).Normalized(), Vector3.Up), 0.9f);
        Lay(1, new PalmAt(there - (0.25f * right), (ahead + (0.2f * right)).Normalized(), Vector3.Up), 0.9f);
        reach.Sees = (GlobalPosition + (1.6f * ahead) + (1.25f * Vector3.Up), palms);
    }

    private void Breathe(double delta)
    {
        dress?.Feel(around.Wet, around.Wind);
        dress?.Tell(now.IsLampLit, now.Charge);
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
        air.Breathe(Eyes - (0.065f * face.Y.Normalized()) + (0.01f * face.Z.Normalized()), face.Z.Normalized(), dress?.MouthMetres ?? 0, (float)now.Cold, effort, around.Wind, delta);
    }
}
