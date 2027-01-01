using Gametest.Logic.Fights;
using Gametest.Rules.Fights;
using Godot;

namespace Gametest.Client;

/// <summary>What the shots' picture asks of those who stand there; it is asked anew for each round, since they go on moving.</summary>
/// <param name="Muzzle">Where a player's muzzle is, in the world; null for one with no weapon in the hands.</param>
/// <param name="Chest">Where a player's chest is, in the world; null for one who is not there.</param>
/// <param name="Ends">Where one round of a shot ends on its way from the muzzle to the chest: in what stands between; null when it gets there.</param>
/// <param name="IsSpent">Whether a player's suit is spent.</param>
internal sealed record ShotStage(Func<int, Vector3?> Muzzle, Func<int, Vector3?> Chest, Func<ShotSeenNow, int, Vector3, Vector3, RoundEnds?> Ends, Func<int, bool> IsSpent)
{
    /// <summary>Which way a player's barrel points, in the world; null for one with no weapon in the hands.</summary>
    public Func<int, Vector3?> Barrel { get; init; } = _ => null;
}

/// <summary>Where a round ends that does not get to the one it was fired at.</summary>
/// <param name="At">The place, in the world.</param>
/// <param name="Strikes">Whether it strikes a thing there, and sparks: the ground does not.</param>
internal readonly record struct RoundEnds(Vector3 At, bool Strikes);

/// <summary>
/// How a shot of a fight looks, the same whoever fires it: a flash at the muzzle for each round, a thin pale line that crosses to the
/// target, or to what stands between and is struck, and what comes of it there. It draws and decides nothing: <see cref="ShotsShown"/> says what and when. All of it is made at
/// the start and used again, and is what it is by the time alone, so nothing is made and nothing is remembered of a shot but where it went.
/// </summary>
internal sealed partial class ShotView : Node3D
{
    // The tracer, in metres; and nothing is thinner than so many points of the picture, or it would be gone at a distance.
    private const float TracerMetres = 2.5f;
    private const float TracerThick = 0.01f;
    private const float TracerPoints = 1.6f;
    private const float SparkPoints = 1.2f;
    private const float ChipPoints = 3;

    // The light of a flash reaches so far, and is so strong.
    private const float LightMetres = 4;
    private const float LightEnergy = 1.1f;
    private const float FlashMetres = 0.34f;

    // The own flash beside the body, which hides the half of it: a wide warm glow, and a brighter one in it that is not much less wide.
    private const float OwnGlowMetres = 1.1f;
    private const float OwnFlashMetres = 0.8f;

    // From the middle of the chest to its front.
    private const float ChestMetres = 0.17f;

    // And to where a graze goes past it: outside the arm, so that the shooter sees it too.
    private const float PastMetres = 0.27f;

    private const int BackSparks = 7;
    private const int GrazeSparks = 4;
    private const int StruckSparks = 6;
    private const int Chips = 6;
    private const int Puffs = 3;

    // So many rounds may spark on what they strike at a time.
    private const int StruckAtATime = (ShotsShown.StruckMs / ShotsShown.RoundMs) + 1;
    private const int StreaksEach = (2 * ShotsShown.MostRounds) + BackSparks + (StruckAtATime * StruckSparks);

    // As they are to be on the screen, with the eye's opening taken away (Light): over 1 is brighter than white paper.
    private static readonly Color Pale = new(2.6f, 2.75f, 2.9f);
    private static readonly Color Warm = new(3.2f, 1.9f, 0.9f);
    private static readonly Color Glow = new(2.6f, 1.1f, 0.3f);
    private static readonly Color Sparking = new(4f, 2.3f, 0.9f);
    private static readonly Color Dull = new(0.17f, 0.17f, 0.18f);
    private static readonly Color Dark = new(0.012f, 0.012f, 0.013f);
    private static readonly Vector3 Falls = 9.8f * Vector3.Down;

    private readonly Dictionary<long, Place> places = [];
    private readonly Stack<Place> free = new();
    private Bulk streaks = null!;
    private Bulk flashes = null!;
    private Bulk chips = null!;
    private Bulk puffs = null!;
    private Camera3D? camera;
    private float point;
    private float eye = 1;
    private int lit;

    public override void _Ready()
    {
        var glow = Round(new Gradient { Offsets = [0, 0.12f, 0.3f, 0.6f, 1], Colors = [Colors.White, new Color(1, 1, 1, 0.3f), new Color(1, 1, 1, 0.06f), new Color(1, 1, 1, 0.01f), new Color(1, 1, 1, 0)] });
        var smoke = Round(new Gradient { Offsets = [0, 0.4f, 1], Colors = [Colors.White, new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0)] });
        var box = new BoxMesh { Size = Vector3.One };
        streaks = Bulk.In(this, "Streaks", box, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, DisableFog = true }, StreaksEach);
        chips = Bulk.In(this, "Chips", box, new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.8f }, Chips);
        flashes = Bulk.In(this, "Flashes", new QuadMesh(), Soft(glow, BaseMaterial3D.BlendModeEnum.Add), 2);
        puffs = Bulk.In(this, "Puffs", new QuadMesh(), Soft(smoke, BaseMaterial3D.BlendModeEnum.Mix), Puffs);
        for (var i = 0; i < ShotsShown.MostAtATime; i++)
        {
            var light = new OmniLight3D { Name = $"Light{i}", LightColor = new Color(1f, 0.72f, 0.42f), OmniRange = LightMetres, OmniAttenuation = 1.4f, LightSpecular = 0.3f, ShadowEnabled = false, Visible = false };
            AddChild(light);
            free.Push(new Place(light));
        }

        static GradientTexture2D Round(Gradient fades) => new()
        {
            Gradient = fades,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1, 0.5f),
            Width = 64,
            Height = 64,
        };

        static StandardMaterial3D Soft(Texture2D form, BaseMaterial3D.BlendModeEnum blends) => new()
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            AlbedoTexture = form,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = blends,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            BillboardKeepScale = true,
            DisableFog = true,
        };
    }

    /// <summary>One picture more, after all have been placed.</summary>
    /// <param name="shots">What is shown now.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <param name="stage">Those who stand there.</param>
    /// <param name="ownId">The player's own number: the own shots are drawn however many there are.</param>
    public void Show(IReadOnlyList<ShotSeenNow> shots, long nowMs, ShotStage stage, int ownId)
    {
        if (shots.Count == 0 && places.Count == 0)
        {
            return;
        }

        var view = GetViewport();
        camera = view.GetCamera3D();
        if (camera is null)
        {
            return;
        }

        point = 2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2) / view.GetVisibleRect().Size.Y;

        // The eye opens at night, and what shines by itself is not to shine more for it.
        eye = GetWorld3D().Environment?.TonemapExposure ?? 1;
        shots = ShotsShown.Drawn(
            shots, nowMs, ownId, id => stage.Muzzle(id)?.DistanceTo(camera.GlobalPosition), id => stage.Chest(id)?.DistanceTo(camera.GlobalPosition),
            s => places.TryGetValue(s.Number, out var place) && place.Struck is { IsSpent: true });

        foreach (var (number, place) in places.Where(p => !shots.Any(s => s.Number == p.Key)).ToArray())
        {
            places.Remove(number);
            place.Clear();
            free.Push(place);
        }

        lit = 0;
        foreach (var shot in shots)
        {
            if (!places.TryGetValue(shot.Number, out var place))
            {
                places[shot.Number] = place = free.Pop();
            }

            Show(shot, place, nowMs - shot.AtMs, stage, ownId);
        }

        streaks.Write();
        flashes.Write();
        chips.Write();
        puffs.Write();
    }

    private void Show(ShotSeenNow shot, Place place, long ageMs, ShotStage stage, int ownId)
    {
        place.Light.Visible = false;
        for (var round = 0; shot.Fires && round < ShotsShown.RoundsOf(shot.Ability); round++)
        {
            var since = ageMs - (round * ShotsShown.RoundMs);
            if (since < 0)
            {
                break;
            }

            // Whoever fires at once at one whom he has just marked fires at nobody until the server has answered.
            if (place.Ways[round].To is null)
            {
                place.Ways[round] = WayOf(shot, stage, round);
            }

            var way = place.Ways[round];
            if (way.From is not { } from)
            {
                continue;
            }

            var (flash, tracer) = ShotWay.Round(since, hasMuzzle: true, way.To is not null);
            var muzzle = stage.Muzzle(shot.Shooter) ?? from;
            var beside = shot.Shooter == ownId ? BesideOwn(place, stage.Chest(ownId), muzzle, way, stage.Barrel(ownId)) : null;
            if (flash)
            {
                Flash(muzzle, way.Chest, place.Light, since, beside);
            }

            if (beside is { } own && way.To is { } end)
            {
                FlyOwn(own, end, since);
            }
            else if (tracer)
            {
                Fly(from, way.To!.Value, since);
            }

            if (way is { Strikes: true, To: { } struckAt } && since >= ShotsShown.FlightMs)
            {
                StrikeThing(struckAt, struckAt.DirectionTo(from), shot.Number + round, (since - ShotsShown.FlightMs) / 1_000f);
            }
        }

        var landed = ageMs - (shot.Fires ? ShotsShown.LandsMs : 0);
        if (shot.Heft is not { } heft || landed < 0)
        {
            return;
        }

        // It is seen as the third round lands, also of a burst that goes on.
        if (place.Struck is null && stage.Chest(shot.Target) is { } chest)
        {
            // Of one whom nobody sees it is not said from where he fired either: then it flies up, and not away from him.
            var from = shot.Shooter == 0 ? null : place.Ways[ShotsShown.Rounds - 1].From ?? stage.Muzzle(shot.Shooter);
            Vector3? ahead = from is { } muzzle && !muzzle.IsEqualApprox(chest) ? muzzle.DirectionTo(chest) : null;
            place.Struck = (chest - (ChestMetres * (ahead ?? camera!.GlobalPosition.DirectionTo(chest))), ahead, stage.IsSpent(shot.Target), Beside(shot, chest, ahead, ownId));
        }

        if (place.Struck is { } struck)
        {
            if (struck is { IsSpent: false, Beside: { } beside })
            {
                StrikeOwn(beside.At, beside.Out, heft, shot.Number, landed / 1_000f);
            }
            else
            {
                Strike(struck.At, struck.Ahead, heft, struck.IsSpent, shot.Number, landed / 1_000f);
            }
        }
    }

    // Where the sparks of the own body come out, and which way: straight out to the side, as the camera sees it when they begin.
    private (Vector3 At, Vector3 Out)? Beside(ShotSeenNow shot, Vector3 chest, Vector3? ahead, int ownId)
    {
        var right = camera!.GlobalBasis.X.Normalized();
        return shot.Target != ownId ? null : (chest, OwnSparks.SideOf(ahead?.Dot(right)) * right);
    }

    private static Way WayOf(ShotSeenNow shot, ShotStage stage, int round)
    {
        if (stage.Muzzle(shot.Shooter) is not { } from)
        {
            return default;
        }

        if (stage.Chest(shot.Target) is not { } chest)
        {
            return new(from, null, null);
        }

        // No two rounds go through the same hole.
        var to = chest + (0.07f * new Vector3(Chance(shot.Number, round) - 0.5f, Chance(shot.Number, round + 7) - 0.5f, Chance(shot.Number, round + 13) - 0.5f));
        var ends = stage.Ends(shot, round, from, to);
        return new(from, ends?.At ?? to, to, ends?.Strikes ?? false);
    }

    // Where the own flash and line come out past the own body; null when the camera sees the muzzle, or saw it as the shot began.
    private Vector3? BesideOwn(Place place, Vector3? chest, Vector3 muzzle, in Way way, Vector3? barrel)
    {
        if (chest is not { } middle)
        {
            return null;
        }

        var stands = camera!.GlobalPosition;
        if (place.Form.Of(OwnShot.CameraAside(HandShape.ToNum(stands), HandShape.ToNum(middle), HandShape.ToNum(muzzle), Num(way.Chest), Num(barrel)), way.Chest is not null) is not { } metres)
        {
            return null;
        }

        var looks = ((middle - stands) with { Y = 0 }).Normalized();
        var at = middle + (looks.Dot(muzzle - middle) * looks) + (metres * Vector3.Up.Cross(looks));
        return at with { Y = muzzle.Y };

        static System.Numerics.Vector3? Num(Vector3? at) => at is { } there ? HandShape.ToNum(there) : null;
    }

    // Where it is not known which way it goes, the flash is only round the muzzle. What it lights is round the muzzle wherever it is seen.
    private void Flash(Vector3 muzzle, Vector3? to, OmniLight3D light, long sinceMs, Vector3? beside)
    {
        var left = 1 - (sinceMs / (float)ShotsShown.FlashMs);
        var ahead = to is { } there ? muzzle.DirectionTo(there) : Vector3.Zero;
        if (beside is { } own)
        {
            FlashOwn(own, left);
        }
        else
        {
            flashes.Add(new Transform3D(Basis.FromScale(FlashMetres * (0.6f + (0.4f * left)) * Vector3.One), muzzle + (0.05f * ahead)), Light(Warm, left));
            Streak(muzzle, muzzle + (0.2f * ahead), 0.018f, SparkPoints, Light(Warm, left));
        }

        if (lit++ < ShotsShown.MostLit)
        {
            (light.Visible, light.Position, light.LightEnergy) = (true, muzzle + (0.12f * ahead), LightEnergy * left / eye);
        }
    }

    // Soft and round, and never paler than half: it is gone at once, not dimmed away.
    private void FlashOwn(Vector3 at, float left)
    {
        var (size, shines) = (0.7f + (0.3f * left), 0.5f + (0.5f * left));
        flashes.Add(new Transform3D(Basis.FromScale(OwnGlowMetres * size * Vector3.One), at), Light(Glow, shines));
        flashes.Add(new Transform3D(Basis.FromScale(OwnFlashMetres * size * Vector3.One), at), Light(Warm, shines));
    }

    // The own line holds on to the glow while there is one.
    private void FlyOwn(Vector3 from, Vector3 to, long sinceMs)
    {
        var (near, far) = OwnShot.Line(from.DistanceTo(to), sinceMs);
        var ahead = from.DirectionTo(to);
        Streak(from + (near * ahead), from + (far * ahead), TracerThick, TracerPoints, Light(Pale));
    }

    // The line is as long as its way lets it: it comes out of the muzzle and goes in where it ends.
    private void Fly(Vector3 from, Vector3 to, long sinceMs)
    {
        var length = from.DistanceTo(to);
        var tip = length * sinceMs / ShotsShown.FlightMs;
        if (tip - TracerMetres >= length)
        {
            return;
        }

        var ahead = from.DirectionTo(to);
        Streak(from + (Math.Max(tip - TracerMetres, 0) * ahead), from + (tip * ahead), TracerThick, TracerPoints, Light(Pale));
    }

    /// <summary>What comes of it at the target.</summary>
    /// <param name="at">The chest, on the side that was struck.</param>
    /// <param name="ahead">Which way the shot went; null when nobody sees from where.</param>
    /// <param name="heft">Whether it was a graze, a hit or a bite.</param>
    /// <param name="isSpent">Whether there is no suit left to spark.</param>
    /// <param name="number">Which shot it is: no two spark quite alike.</param>
    /// <param name="t">For how long, in seconds.</param>
    private void Strike(Vector3 at, Vector3? ahead, FightHeft heft, bool isSpent, long number, float t)
    {
        if (isSpent)
        {
            Puff(at, ahead ?? camera!.GlobalPosition.DirectionTo(at), number, t);
            return;
        }

        if (heft == FightHeft.Graze)
        {
            // Past him, over the shoulder's side: long and thin.
            var past = ahead ?? Vector3.Up;
            var side = Side(past) * ShotsShown.SideOf(number);
            for (var i = 0; i < GrazeSparks; i++)
            {
                var way = (past + (0.34f * (Chance(number, 20 + i) + 0.3f) * side) + (0.3f * (Chance(number, 30 + i) - 0.35f) * Side(past, side))).Normalized();
                Spark(at + (PastMetres * side), way * (9 + (4 * Chance(number, 40 + i))), 0.34f, 0.0045f, t, ShotsShown.GrazeMs / 1_000f);
            }

            return;
        }

        var back = ahead is { } went ? -went : Vector3.Up;
        for (var i = 0; i < BackSparks; i++)
        {
            Spark(at, Round(back, 0.55f, number, 50 + (3 * i)) * (3 + (3 * Chance(number, 90 + i))), 0.13f, 0.006f, t, ShotsShown.HitMs / 1_000f);
        }

        if (heft == FightHeft.Bite)
        {
            for (var i = 0; i < Chips; i++)
            {
                Chip(at, (Round(back, 1.6f, number, 120 + (3 * i)) * (1.5f + (1.3f * Chance(number, 150 + i)))) + (1.2f * Vector3.Up), number + i, t);
            }
        }
    }

    // What strikes a thing: back from it towards where it came from, and up a little, so that it is seen over the thing's edge too.
    private void StrikeThing(Vector3 at, Vector3 back, long number, float t)
    {
        var goes = (back + (0.3f * Vector3.Up)).Normalized();
        for (var i = 0; i < StruckSparks; i++)
        {
            Spark(at, Round(goes, 0.7f, number, 200 + (3 * i)) * (3 + (3 * Chance(number, 230 + i))), 0.16f, 0.006f, t, ShotsShown.StruckMs / 1_000f);
        }
    }

    // What strikes the own body, which hides its chest from its own camera, and where they begin. They go out to the side, up and down and a little away: never towards the camera.
    private void StrikeOwn(Vector3 chest, Vector3 beside, FightHeft heft, long number, float t)
    {
        var sparks = OwnSparks.Of(heft);
        var (from, lasts) = (chest + (OwnSparks.RootMetres * beside), sparks.LastsMs / 1_000f);
        var away = beside.Cross(Vector3.Up) is var level && level.Dot(chest - camera!.GlobalPosition) < 0 ? -level : level;
        for (var i = 0; i < sparks.Sparks && t < lasts; i++)
        {
            // Spread evenly from the lowest to the highest, each a little off its place, and no two as long.
            var turned = Mathf.DegToRad(sparks.WideDegrees) * ((2 * (i + Chance(number, 20 + i)) / sparks.Sparks) - 1);
            var way = ((Mathf.Cos(turned) * beside) + (Mathf.Sin(turned) * Vector3.Up) + (0.2f * Chance(number, 40 + i) * away)).Normalized();
            var (near, far) = sparks.Line(0.65f + (0.35f * Chance(number, 60 + i)), t * 1_000);
            Streak(from + (near * way), from + (far * way), 0.006f, sparks.Points, Light(Sparking, 1 - (0.6f * t / lasts)));
        }

        for (var i = 0; heft == FightHeft.Bite && i < Chips; i++)
        {
            Chip(from, (Round(beside, 0.9f, number, 120 + (3 * i)) * (1.5f + (1.3f * Chance(number, 150 + i)))) + (1.2f * Vector3.Up), number + i, t);
        }
    }

    // A line that a spark has just gone, shorter and paler until it is out.
    private void Spark(Vector3 from, Vector3 speed, float length, float thick, float t, float lasts)
    {
        if (t >= lasts)
        {
            return;
        }

        var tip = Gone(from, speed, t);
        var left = 1 - (t / lasts);
        Streak(tip - (Math.Min(length * (0.4f + (0.6f * left)), from.DistanceTo(tip)) * speed.Normalized()), tip, thick, SparkPoints, Light(Sparking, 0.35f + (0.65f * left)));
    }

    private void Chip(Vector3 from, Vector3 speed, long number, float t)
    {
        const float lasts = ShotsShown.BiteMs / 1_000f;
        if (t >= lasts)
        {
            return;
        }

        var at = Gone(from, speed, t);
        var size = Math.Max(0.035f + (0.035f * Chance(number, 3)), ChipPoints * point * at.DistanceTo(camera!.GlobalPosition)) * new Vector3(1, 0.35f, 0.7f) * Math.Min(1, 6 * (1 - (t / lasts)));
        var turned = new Basis(new Vector3(Chance(number, 4), Chance(number, 5) + 0.1f, Chance(number, 6)).Normalized(), t * (12 + (14 * Chance(number, 8))));
        chips.Add(new Transform3D(turned.ScaledLocal(size), at), Dull);
    }

    // It comes out beside the arm and rises past the shoulder: before dark clothes nobody would see it.
    private void Puff(Vector3 at, Vector3 ahead, long number, float t)
    {
        const float lasts = ShotsShown.PuffMs / 1_000f;
        if (t >= lasts)
        {
            return;
        }

        var part = t / lasts;
        var side = Side(ahead) * ShotsShown.SideOf(number);
        for (var i = 0; i < Puffs; i++)
        {
            var goes = ((PastMetres + (0.25f * Mathf.Sqrt(part) * (0.4f + Chance(number, 170 + i)))) * side) + (((0.17f * i) + (0.6f * Mathf.Sqrt(part)) - 0.05f) * Vector3.Up);
            puffs.Add(new Transform3D(Basis.FromScale((0.36f + (0.5f * Mathf.Sqrt(part))) * Vector3.One), at + goes), Light(Dark) with { A = 0.95f * (1 - (part * part)) });
        }
    }

    private static Vector3 Gone(Vector3 from, Vector3 speed, float t) => from + (t * speed) + (0.5f * t * t * Falls);

    private void Streak(Vector3 from, Vector3 to, float thick, float points, Color colour)
    {
        var (middle, along) = (from.Lerp(to, 0.5f), to - from);
        var length = along.Length();
        if (length < 1e-3f)
        {
            return;
        }

        var wide = Math.Max(thick, points * point * middle.DistanceTo(camera!.GlobalPosition));
        var (z, x) = (along / length, Side(along));
        streaks.Add(new Transform3D(new Basis(wide * x, wide * z.Cross(x), length * z), middle), colour);
    }

    private Color Light(Color colour, float share = 1) => new(colour.R * share / eye, colour.G * share / eye, colour.B * share / eye);

    // Straight out to the side of a way; and what is square to both.
    private static Vector3 Side(Vector3 way) => way.Cross(Math.Abs(way.Normalized().Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized();

    private static Vector3 Side(Vector3 way, Vector3 side) => way.Cross(side).Normalized();

    // Somewhere round a way, within so much of it.
    private static Vector3 Round(Vector3 way, float within, long number, int which)
    {
        var side = Side(way);
        var (turned, out_) = (Mathf.Tau * Chance(number, which), within * Mathf.Sqrt(Chance(number, which + 1)));
        return (way + (out_ * ((Mathf.Cos(turned) * side) + (Mathf.Sin(turned) * Side(way, side))))).Normalized();
    }

    // The same number for the same shot in every picture, 0 to 1.
    private static float Chance(long number, int which) => (float)(((number * 0.6180339887) + (which * 0.7548776662) + (which * number * 0.3819660113)) % 1);

    // Where a round goes, and to where in the marked one's chest it would with nothing between; without a muzzle it is not drawn, and without a target only its flash is.
    private readonly record struct Way(Vector3? From, Vector3? To, Vector3? Chest, bool Strikes = false);

    /// <summary>What is remembered of one shot while it is drawn.</summary>
    private sealed class Place(OmniLight3D light)
    {
        public OmniLight3D Light => light;

        public Way[] Ways { get; } = new Way[ShotsShown.MostRounds];

        public OwnShotForm Form { get; } = new();

        public (Vector3 At, Vector3? Ahead, bool IsSpent, (Vector3 At, Vector3 Out)? Beside)? Struck { get; set; }

        public void Clear()
        {
            Light.Visible = false;
            Array.Clear(Ways);
            Form.Forget();
            Struck = null;
        }
    }

    /// <summary>Many of one form, drawn at once: as many as are added in a picture.</summary>
    private sealed class Bulk(MultiMesh many)
    {
        // It is anywhere, so it is never left out for where its form is.
        private static readonly Aabb Anywhere = new(-10_000 * Vector3.One, 20_000 * Vector3.One);

        private int count;

        public static Bulk In(Node parent, string name, Mesh form, Material material, int each)
        {
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = form, InstanceCount = each * ShotsShown.MostAtATime, VisibleInstanceCount = 0 };
            parent.AddChild(new MultiMeshInstance3D { Name = name, Multimesh = many, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, CustomAabb = Anywhere });
            return new Bulk(many);
        }

        public void Add(Transform3D at, Color colour)
        {
            if (count < many.InstanceCount)
            {
                many.SetInstanceTransform(count, at);
                many.SetInstanceColor(count++, colour);
            }
        }

        public void Write()
        {
            many.VisibleInstanceCount = count;
            count = 0;
        }
    }
}
