using Gametest.Client.Gui;
using Gametest.Logic;
using Gametest.Rules.Bodies;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>What somebody does once, and is done with.</summary>
[Flags]
internal enum PersonAct
{
    None = 0,

    /// <summary>Presses one of the abilities.</summary>
    Press = 1,

    /// <summary>Takes something up from the ground, or puts it there.</summary>
    Stoop = 2,

    /// <summary>Is struck.</summary>
    Flinch = 4,
}

/// <summary>A player on the ground: a person (<see cref="PlaceholderBody"/>) with its player id above it.</summary>
public partial class Player : Node3D
{
    private PlaceholderBody? body;

    private PersonAct acts;
    private Action? undress;
    private Label3D? label;
    private NameLook? look;
    private string doing = "";
    private string? named;
    private bool isWorthAName;
    private bool isPointedAt;
    private (string? Named, string Doing, int Number)? said;

    public void ShowId(int playerId)
    {
        Number = playerId;
        SayName();
    }

    /// <summary>Shows what the player is seen to do under its id; an empty text shows the id alone.</summary>
    public void ShowDoing(string doing)
    {
        this.doing = doing;
        SayName();
    }

    /// <summary>The name as the quiet screen has it, or as it was made.</summary>
    /// <param name="name">What the quiet screen calls the player, alone over the head; null while the old screen is up.</param>
    /// <param name="shows">Whether the player is worth a name from there.</param>
    /// <param name="seenBy">The camera.</param>
    internal void ShowName(string? name, bool shows, Camera3D seenBy)
    {
        (look ??= new NameLook(Label)).Be(name is not null, seenBy);
        isWorthAName = shows;
        Label.Visible = shows && !isPointedAt;
        named = name;
        SayName();
        KeepNameClear(seenBy, false);
    }

    /// <summary>Whether the player's name stands beside the pointer: then it is not over the head as well.</summary>
    internal bool IsPointedAt
    {
        set
        {
            if (isPointedAt != value)
            {
                isPointedAt = value;
                Label.Visible = isWorthAName && !value;
            }
        }
    }

    /// <summary>The box round the player for the pointer, as the player is drawn: only in the highland's look does one lie down, and the plain body stands on.</summary>
    /// <param name="groundAt">The height of the drawn ground, by x and z.</param>
    internal PointedBox Pointed(Func<float, float, float> groundAt)
    {
        var feet = new System.Numerics.Vector3(Position.X, Position.Y, Position.Z);
        return Lies is { } lies && !IsPlain ? GuiPointed.Lying(Number, feet, lies, groundAt) : GuiPointed.Standing(Number, feet);
    }

    /// <summary>
    /// A name with words under it stands wholly over the frame of one who aims, and not half in it. A name alone is moved only while
    /// there is a frame, and only when that would cross it: seen from above it would. It goes with the camera, every picture.
    /// </summary>
    /// <param name="seenBy">The camera, where it stands for this picture.</param>
    /// <param name="isFramed">Whether the frame stands round this player.</param>
    internal void KeepNameClear(Camera3D seenBy, bool isFramed)
    {
        Label.Offset = look is null || named is null ? Vector2.Zero
            : named.Contains('\n') ? look.Above(Math.Max(0, AimFrame.Lift(seenBy, GlobalPosition, Label.GlobalPosition)), 2)
            : isFramed ? look.Above(AimFrame.Lift(seenBy, GlobalPosition, Label.GlobalPosition), 1).Max(Vector2.Zero)
            : Vector2.Zero;
    }

    // It is asked in every picture, and written only when it says something else than it did.
    private void SayName()
    {
        if (said == (named, doing, Number))
        {
            return;
        }

        said = (named, doing, Number);
        Label.Text = named ?? NamesOver.OnTheOldScreen(Number) + (doing.Length == 0 ? string.Empty : $"\n{doing}");
    }

    // Found once: it is asked for in every picture.
    private Label3D Label => label ??= GetNode<Label3D>("Id");

    /// <summary>The player's number.</summary>
    internal int Number { get; private set; }

    /// <summary>What the match knows that the player does. The plain body shows nothing of it: it is for the person that stands in its place in the highland's look.</summary>
    internal PersonSeen Seen { get; set; }

    /// <summary>The person that stands in the plain body's place in the highland's look; null while the plain body is what is seen.</summary>
    internal PersonFigure? Person { get; set; }

    /// <summary>Where the muzzle of the weapon in the hands is, in the world; null while there is none in them, and the plain body never has one.</summary>
    internal Vector3? MuzzleNow => Person?.MuzzleNow;

    /// <summary>Which way its barrel points, in the world; null while there is none.</summary>
    internal Vector3? BarrelNow => Person?.BarrelNow;

    /// <summary>The middle of the chest, in the world, wherever the body has it.</summary>
    internal Vector3 ChestNow => Person is { FramesShown: > 1 } person ? person.Chest : Body.Chest;

    /// <summary>Whom the player has marked, where this window knows it.</summary>
    internal Player? Marks { get; set; }

    /// <summary>How the player lies who is down, in the highland's look; null for one who is not.</summary>
    internal FallenBody? Lies { get; private set; }

    /// <summary>Whether the player is down. How one lies is settled when one falls, and stays so until one is up: from then on the mouse turns no more than one's own camera.</summary>
    /// <param name="isDown">Whether he is.</param>
    /// <param name="stood">Where the server has him, as all are told it.</param>
    /// <param name="solids">All that is solid in the world.</param>
    internal void IsDown(bool isDown, State stood, IReadOnlyList<Obstacle> solids) => Lies = isDown ? Lies ?? FallenBody.Of(stood, Number, solids) : null;

    /// <summary>The player does something once: it is shown at the next frame.</summary>
    internal void Does(PersonAct act) => acts |= act;

    /// <summary>Whether this was done since it was last asked.</summary>
    internal bool Take(PersonAct act)
    {
        var has = acts.HasFlag(act);
        acts &= ~act;
        return has;
    }

    /// <summary>What was done and not shown is forgotten.</summary>
    internal void Forget() => acts = PersonAct.None;

    /// <summary>Whether the plain body has an undersuit on (<see cref="PlainDress"/>); from the beginning it has not. Taken off, it is as it was.</summary>
    internal bool IsClothed
    {
        get => undress is not null;
        set
        {
            if (value && undress is null)
            {
                undress = PlainDress.PutOn(Body);
            }
            else if (!value && undress is not null)
            {
                undress();
                undress = null;
            }
        }
    }

    /// <summary>Whether the plain body is what is seen, and lives; it is so from the beginning.</summary>
    internal bool IsPlain
    {
        get => Body.Visible;
        set
        {
            Body.Visible = GetNode<Node3D>("Nose").Visible = value;
            Body.ProcessMode = value ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        }
    }

    /// <summary>Whether the name stands over the head: the own one says nothing with the quiet screen.</summary>
    public bool ShowsName
    {
        set => Label.Visible = value;
    }

    /// <summary>The speed the body is shown at, in metres per second: its movement and pace follow it.</summary>
    public double ShownSpeed
    {
        get => Body.ShownSpeed;
        set => Body.ShownSpeed = value;
    }

    /// <summary>Which way the player goes, in degrees to the right of where it faces. The plain body goes straight ahead whatever this says; the highland's people do not.</summary>
    internal double ShownWay { get; set; }

    /// <summary>The ground the feet stand on (<see cref="PlaceholderBody.Ground"/>).</summary>
    public IDrawnGround? Ground
    {
        get => Body.Ground;
        set => Body.Ground = value;
    }

    // Found once: it is set every frame.
    private PlaceholderBody Body => body ??= GetNode<PlaceholderBody>("Body");

    /// <summary>Puts the player at a ground position (metres) facing a heading in degrees.</summary>
    public void Place(float xMetres, float zMetres, double headingDegrees) =>
        Place(new Vector3(xMetres, 0, zMetres), headingDegrees);

    /// <summary>Puts the player's feet at a drawn point (metres) facing a heading in degrees.</summary>
    public void Place(Vector3 feet, double headingDegrees)
    {
        Position = feet;
        // Heading h faces (sin h, -cos h); Godot's forward for rotation.y = θ is (-sin θ, -cos θ), so θ = -h.
        Rotation = new Vector3(0, (float)-Mathf.DegToRad(headingDegrees), 0);
    }

    public void Place(State state) => Place(state.XCm / 100f, state.ZCm / 100f, state.HeadingCentiDegrees / 100.0);
}
