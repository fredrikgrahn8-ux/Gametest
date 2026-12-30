using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>What the bench draws behind the interface.</summary>
internal enum GuiBehind
{
    /// <summary>The picture that fits the moment.</summary>
    Moment,

    /// <summary>Nothing but sand at noon.</summary>
    Sand,

    /// <summary>Nothing but sky at noon.</summary>
    Sky,

    /// <summary>Nothing but sand at dusk.</summary>
    Dusk,

    /// <summary>Nothing but white: the sun's disc at its lightest, larger than it ever is.</summary>
    Sun,
}

/// <summary>
/// The world behind the interface on the bench: stills drawn from the game. The plain grounds are parts of the same
/// stills (the sky is one of theirs, made large and smooth), so that every word can be tried on every ground, wherever
/// it stands.
/// </summary>
public partial class GuiBackdrop : Control
{
    private const string Folder = "res://gui-bench/";

    // The stills' own size, and the plain part of each, in its pixels.
    private static readonly Vector2 StillSize = new(1600, 900);
    private static readonly Rect2 SandPart = new(900, 330, 640, 360);
    private static readonly Rect2 DuskPart = new(700, 330, 720, 405);

    // Which still each of the twelve moments stands on, in their order.
    private static readonly string[] Stills =
        ["walk", "hands", "readydusk", "torch", "hole", "hole", "hole", "hole", "dusk", "aim", "dusk", "aim"];

    // Where the target stands in "aim": feet and height, as shares of the picture.
    private static readonly Vector2 TargetFeet = new(0.654f, 0.324f);
    private const float TargetHeight = 0.096f;

    // Where the torch lies in "torch", as shares of the picture.
    private static readonly Rect2 TorchLies = new(0.632f, 0.741f, 0.078f, 0.034f);

    private Texture2D? still;
    private Texture2D? target;
    private Rect2 part;

    /// <summary>Where the target is seen, in this control's pixels.</summary>
    internal Rect2 TargetAt
    {
        get
        {
            var height = TargetHeight * Size.Y;
            var feet = Seen(new Rect2(Vector2.Zero, StillSize)) * TargetFeet;
            return new Rect2(feet - new Vector2(height * 0.375f, height), new Vector2(height * 0.75f, height)).Grow(height * 0.12f);
        }
    }

    /// <summary>Where the marked thing is seen, in this control's pixels: round the torch that lies in one of the stills, and in the same place on the others.</summary>
    internal Rect2 MarkedAt => (Seen(new Rect2(Vector2.Zero, StillSize)) * TorchLies).Grow(TargetHeight * 0.05f * Size.Y);

    /// <summary>Shows what is behind one of the twelve moments, or behind one that stands on its still.</summary>
    /// <param name="moment">The moment's place in <see cref="GuiStates.All"/>.</param>
    /// <param name="behind">What to draw.</param>
    internal void Show(int moment, GuiBehind behind)
    {
        var (name, plain) = behind switch
        {
            GuiBehind.Sand => ("walk", SandPart),
            GuiBehind.Sky => ("sky", new Rect2(Vector2.Zero, StillSize)),
            GuiBehind.Dusk => ("readydusk", DuskPart),
            _ => (Stills[moment], new Rect2(Vector2.Zero, StillSize)),
        };
        still = behind == GuiBehind.Sun ? null : GD.Load<Texture2D>($"{Folder}{name}.jpg");
        part = plain;
        target = GuiStates.All[moment].State.Target is null ? null : GD.Load<Texture2D>(Folder + "target.png");
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (still is null)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), GuiStyle.Plain(light: true));
            return;
        }

        DrawTextureRectRegion(still, Cover(part.Size), part);
        if (target is not null)
        {
            var box = TargetAt.Grow(-0.12f * TargetHeight * Size.Y);
            var width = box.Size.Y * target.GetWidth() / target.GetHeight();
            DrawTextureRect(target, new Rect2(box.GetCenter().X - (width / 2), box.Position.Y, width, box.Size.Y), false);
        }
    }

    // The picture fills the control and keeps its shape.
    private Rect2 Cover(Vector2 picture)
    {
        var scale = Math.Max(Size.X / picture.X, Size.Y / picture.Y);
        return new Rect2((Size - (picture * scale)) / 2, picture * scale);
    }

    private Transform2D Seen(Rect2 whole)
    {
        var cover = Cover(whole.Size);
        return new Transform2D(0, cover.Size, 0, cover.Position);
    }
}
