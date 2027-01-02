using Gametest.Generators;
using Gametest.Logic.Things;
using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Who buys ore at the outpost's counter: a woman of about sixty, in the shirt that all wear under their gear and a stiff front cut from a hull's quilt, and nothing of what one wears out of doors. She stands behind the counter with her hands on it for the most part, puts
/// her weight now on one foot and now on the other, and looks at whoever steps up. She is in the picture only: the rules know nothing of her, she has no name over her, and nobody can aim at her.
/// <para>
/// She stands where the outpost says, in the node that she is hung under: feet in its origin, and the counter before her along -z.
/// </para>
/// </summary>
internal sealed partial class OutpostSeller : Node3D
{
    /// <summary>Farther off than this she is not drawn, nor moved.</summary>
    public const float SeenMetres = 40;

    // The counter's plate over the floor that she stands on, and how far before her its edge is.
    private const float PlateHigh = 1.05f;
    private const float PlateFrom = 0.38f;

    // What she has on: trousers and boots, and the front that keeps off what comes out of the casks that she weighs. No hat, no long coat and no cape: those are how one knows a comrade from afar, and they are against cold and wind,
    // which she is out of.
    private static readonly Dictionary<GearSlot, Suit> Wears = new() { [GearSlot.LegGuards] = Suit.Hunter, [GearSlot.Boots] = Suit.Hunter, [GearSlot.Harness] = Suit.Counter };

    // Her files: the body with its pictures, and those of each suit that she has something of. The players may have on another.
    private static readonly string[] files =
    [
        Figure.Seller.Body, .. new[] { "_skin.webp", "_skin_form.webp", "_hair.webp", "_hair_form.webp", "_eye.webp" }.Select(Figure.Seller.File), .. Wears.Values.Distinct().SelectMany(suit => SuitFiles.Ends.Select(end => suit.File(Figure.Seller.Size, end))),
    ];

    private static readonly List<Resource> read = [];
    private static bool hasAsked;

    private readonly PlaceholderBody body;
    private readonly WeaponHands empty;
    private readonly PersonReach reach;
    private double time;
    private float sees;
    private Vector3 seen;
    private float stood;
    private float weighs;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public OutpostSeller() => (body, empty, reach) = (null!, null!, null!);

    /// <summary>Behind the counter.</summary>
    /// <param name="place">The node that is where she stands.</param>
    public OutpostSeller(Node3D place)
    {
        Name = "Seller";
        place.AddChild(this);
        body = new PlaceholderBody { Name = "Figure", Who = Figure.Seller, Ground = new Floor(place) };
        AddChild(body);
        var worn = WornSuit.On(body);
        worn.Wear(Wears);
        worn.State = SuitState.Untold;
        var nothing = new Node3D { Name = "Nothing", Visible = false };
        AddChild(nothing);
        empty = WeaponHands.AddTo(body, nothing);
        reach = PersonReach.AddTo(body, empty);
        seen = ToGlobal(new Vector3(0, 1.6f, -2));
    }

    /// <summary>Reads what she is drawn with beside the frames: whether all of it has come. To be asked in each frame before she is made, or whoever makes her waits for the files.</summary>
    public static bool HasCome()
    {
        // Her trousers and boots are the players', and she may be the first who puts them on.
        if (!hasAsked)
        {
            hasAsked = true;
            PersonDress.Ask();
        }

        // One after the other. With all of them at once the engine said, now and then, that it had waited for a load that was over: it tidies up after itself then, and what is read is whole. Whether this is what stopped it is not proven.
        while (read.Count < files.Length)
        {
            var file = files[read.Count];
            var how = ResourceLoader.LoadThreadedGetStatus(file);
            if (how == ResourceLoader.ThreadLoadStatus.InvalidResource && ResourceLoader.LoadThreadedRequest(file) != Error.Ok)
            {
                throw new FileNotFoundException($"{file} is not there");
            }

            if (how is ResourceLoader.ThreadLoadStatus.InvalidResource or ResourceLoader.ThreadLoadStatus.InProgress)
            {
                return false;
            }

            // Kept, so that whoever asks for one of them finds it.
            read.Add(ResourceLoader.LoadThreadedGet(file) ?? throw new FileNotFoundException($"{file} could not be read"));
        }

        return PersonDress.HasCome;
    }

    /// <summary>Something has been weighed: she looks down at it for a moment.</summary>
    public void Weigh() => weighs = 2.6f;

    /// <summary>She is not seen, whoever looks, and stands still.</summary>
    public void Leave() => (Visible, body.ProcessMode) = (false, ProcessModeEnum.Disabled);

    /// <summary>One frame more.</summary>
    /// <param name="customer">The eyes of whoever stands at the counter, in the world, or null.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Show(Vector3? customer, double delta)
    {
        Visible = GetViewport().GetCamera3D() is not { } camera || camera.GlobalPosition.DistanceTo(GlobalPosition) < SeenMetres;
        body.ProcessMode = Visible ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        if (!Visible)
        {
            return;
        }

        var step = (float)delta;
        time += delta;
        weighs = Math.Max(weighs - step, 0);
        stood = customer is null ? stood + step : 0;
        // The feet stay where they were set down, and what carries is the one that she is over.
        Position = new Vector3((float)SellerManner.Sway(time), 0, 0);
        Look(customer, step);
        Rest();
    }

    /// <summary>At the customer, now and then away as one does; at what is weighed; and without a customer at the yard and at what lies on the counter.</summary>
    private void Look(Vector3? customer, float step)
    {
        var place = weighs > 0 ? ToGlobal(new Vector3(0, PlateHigh, -0.85f)) : SellerManner.Glances(time) ? null : customer;
        sees = Mathf.MoveToward(sees, place is null ? 0 : 1, step / 0.6f);
        if (place is { } at)
        {
            seen = seen.Lerp(at, 1 - Mathf.Exp(-6 * step));
        }

        var (left, up) = PersonBearing.LooksAbout(stood + 5, 0.3);
        reach.Looks = ((float)left, (float)up - 3);
        reach.Sees = (seen, 0.85f * Mathf.SmoothStep(0, 1, sees));
        reach.Back = (4 + (weighs > 0 ? 5 : 0), 0, 0, 0.5f);
        if (body.Face is { } face)
        {
            face.Near = sees > 0.5f ? seen : null;
        }
    }

    /// <summary>Both hands on the plate, or one of them, or none.</summary>
    private void Rest()
    {
        for (var i = 0; i < 2; i++)
        {
            var laid = (float)SellerManner.Lies(i == 1, time);
            if (laid <= 0)
            {
                reach.Palms[i] = default;
                continue;
            }

            // The right hand and then the left: where they lie does not go along with the swaying body.
            var side = i == 0 ? 1 : -1;
            var home = GetParent<Node3D>().GlobalTransform;
            var up = 0.012f + (0.10f * Mathf.Sin(Mathf.Pi * laid));
            var at = home * new Vector3(0.27f * side, PlateHigh + up, -PlateFrom - 0.09f);
            reach.Palms[i] = (new PalmAt(at, home.Basis * new Vector3(-0.35f * side, -0.12f, -1).Normalized(), home.Basis * Vector3.Down), laid, 0.12f);
        }
    }

    /// <summary>The floor behind the counter, level all over.</summary>
    private sealed class Floor(Node3D place) : IDrawnGround
    {
        public (float Height, Vector3 Up) DrawnSurface(float xMetres, float zMetres) => (place.GlobalPosition.Y, Vector3.Up);
    }
}
