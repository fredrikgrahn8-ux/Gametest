using System.Diagnostics;
using System.Globalization;
using Gametest.Generators;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The match in the highland's look: the rules' own ground with grass, gravel, moss and rock on it, mountains and a fjord where it ends, the hour and the weather that the rules have, and the silo and the things in their
/// new forms. It is laid over what the match draws by itself and can be taken off again at any time (<see cref="LandLook.Old"/>); nothing of the rules, of what one stands on or of who is seen depends on it.
/// </summary>
/// <remarks>It is worked out beside the frames, and the old look is what is seen until all of it is there.</remarks>
internal sealed partial class LandView : Node3D
{
    // Nothing of the game is waited for longer than this: then what grows comes in while one looks.
    private const double WaitsForPlantsSeconds = 6;

    // And no longer than this for the outpost, when one stands in it.
    private const double WaitsForOutpostSeconds = 20;

    // For so long in a frame what grows is put in while something stands before it: the picture there is to go on moving.
    private const double CoveredMs = 60;

    // So high over a player's feet the camera looks.
    private const float LooksAtMetres = 1.2f;

    // Half the side of the rules' small world.
    private const float HalfWorldMetres = 2_000;

    // So often a window that is not in front asks what the other has kept.
    private const double AskedEverySeconds = 1;

    private readonly CancellationTokenSource closed = new();
    private GroundView ground = null!;
    private Camera3D camera = null!;
    private WorldEnvironment world = null!;
    private (SiloView Silo, CrateView Crates, BuoyView Buoys) plain;
    private (TraceView Traces, BorderView Border) lying;
    private ShaderMaterial? prints;
    private DirectionalLight3D sun = null!;
    private HighlandField chance = null!;
    private PlaceMaps? maps;
    private LandWork? work;
    private LandLight? light;
    private LandSurface? surface;
    private LandPlants? plants;
    private LandAir? air;
    private LandFeet? feet;
    private LandThings? things;
    private LandWreckage? wreckage;
    private (OutpostView? Outpost, bool HasCar, bool IsKnown) told;
    private OutpostSight? car;
    private LandOutpost? outpost;
    private LandPeople? crowd;
    private Shader? dress;
    private bool hasNoPeople;
    private IReadOnlyList<Player> followed = [];
    private ClothesWatcher? clothes;
    private bool mayGoOn;
    private SiloState silo = SiloState.Closed;
    private IReadOnlyList<Resource> read = [];
    private byte[]? heights;
    private uint dayMs;
    private byte weather;
    private double waited;
    private bool prepares;
    private bool hasLeftovers;
    private LookChoice? choice;
    private bool wasInFront = true;
    private double sinceAsked;

    /// <summary>Told of the look that F4 has gone over to, so that it can be said.</summary>
    public Action<LandLook>? Pressed { get; init; }

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public LandView()
        : this(LandLook.Rich)
    {
    }

    /// <summary>The highland in this look, once the ground is there.</summary>
    public LandView(LandLook look) => (Look, Name) = (look, "Land");

    /// <summary>The highland in the look of this choice, which F4 and slow pictures change (<see cref="Drawn"/>).</summary>
    public LandView(LookChoice choice)
        : this(choice.Look) => this.choice = choice;

    /// <summary>The look that is wanted; it is what is seen when <see cref="IsShown"/> says so.</summary>
    public LandLook Look { get; private set; }

    /// <summary>Whether the highland is what is seen now, and not the old look.</summary>
    public bool IsShown { get; private set; }

    /// <summary>Whether all that was asked for is there and seen.</summary>
    public bool IsReady => Look == LandLook.Old ? !IsShown : IsShown && plants!.IsReady && things is { IsReady: true } && outpost?.IsReady != false && crowd?.IsReady != false && IsPeopled;

    /// <summary>Whether the silo is seen in its form and surfaces (<see cref="LandThings.HasSilo"/>).</summary>
    public bool HasSilo => things?.HasSilo == true;

    /// <summary>How many of the things that lie there are not seen in their form (<see cref="LandThings.Unformed"/>).</summary>
    public int Unformed => things?.Unformed ?? 0;

    /// <summary>Whether something stands before all of it (<see cref="LandStart"/>): then it is put there at once, for nobody sees what is not done.</summary>
    public bool IsCovered { get; set; }

    public override void _Ready() => AddChild(clothes = new ClothesWatcher { Name = "Clothes", Bare = WhoIsBare });

    /// <summary>What is put there while something stands before it comes in parts: the next of them may come now.</summary>
    public void GoOn() => mayGoOn = true;

    /// <summary>Whether the match has told of an hour, which it knows when the cluster has answered.</summary>
    public bool IsMet { get; private set; }

    /// <summary>How many have been drawn without clothes (<see cref="ClothesWatcher"/>).</summary>
    public int Bare => clothes?.Found ?? 0;

    /// <summary>Whether those who are there have been given their persons.</summary>
    public bool IsPeopled => hasNoPeople || crowd is { IsSeen: true };

    /// <summary>How many of the parts it comes in are there, of <see cref="StartSteps.AllParts"/>: its ground, its things, and those who are there as persons.</summary>
    public int Parts => (IsShown ? 1 : 0) + (things is null ? 0 : 1) + (IsPeopled ? 1 : 0);

    /// <summary>What the ground is to be drawn with. Given to it from the first, it need not be made ready to be drawn otherwise before.</summary>
    public Shader Dress => dress ??= LandSurface.NewDress();

    /// <summary>Nothing stands before it any more. If the highland has not come by then the ground is seen as it always was.</summary>
    public void Uncover()
    {
        IsCovered = false;
        if (!IsShown && IsInstanceValid(ground) && ground.IsInsideTree())
        {
            ground.Dress(null);
        }
    }

    /// <summary>Gives back the memory that the work took, while something stands before it: the program stands still for that.</summary>
    public void GiveBack()
    {
        hasLeftovers = false;
        WorkMemory.GiveBack();
    }

    /// <summary>The light, for trials.</summary>
    internal LandLight? Light => light;

    /// <summary>The people, for trials.</summary>
    internal LandPeople? People => crowd;

    /// <summary>The ground's surfaces, for trials.</summary>
    internal LandSurface? Surface => surface;

    /// <summary>The match's own nodes that it goes by; called once, before the ground is there.</summary>
    public void Meet(GroundView itsGround, Camera3D itsCamera, WorldEnvironment itsWorld, DirectionalLight3D itsSun, SiloView itsSilo, CrateView itsCrates, BuoyView itsBuoys) =>
        (ground, camera, world, sun, plain) = (itsGround, itsCamera, itsWorld, itsSun, (itsSilo, itsCrates, itsBuoys));

    /// <summary>And what the match draws on the ground, which is to be seen where grass grows too.</summary>
    public void Meet(TraceView traces, BorderView border) => lying = (traces, border);

    /// <summary>
    /// The server has said what is there in this world besides the silo: the outpost, or null for none, and whether the fallen car is. The land is not worked out before, for grass, gravel and stones keep out of what is built, and the ground shows what has happened
    /// round it. What is told first is what is built, for a window stays with its server.
    /// </summary>
    /// <param name="itsOutpost">The outpost's plain boxes.</param>
    /// <param name="hasCar">Whether the fallen car is there.</param>
    public void Know(OutpostView? itsOutpost, bool hasCar = false)
    {
        if (told.IsKnown)
        {
            return;
        }

        told = (itsOutpost, hasCar, true);
        if (Look != LandLook.Old)
        {
            _ = Prepare();
        }
    }

    /// <summary>Everything made for it goes with it, also what is on its way.</summary>
    public override void _ExitTree()
    {
        closed.Cancel();
        feet?.Dispose();
        outpost?.Dispose();
        crowd?.Dispose();
        things?.Dispose();
        air?.Dispose();
        wreckage?.Dispose();
        plants?.Dispose();
        surface?.Dispose();
        light?.Dispose();
        maps?.Dispose();
        (feet, crowd, outpost, things, air, wreckage, plants, surface, light, maps) = (null, null, null, null, null, null, null, null, null, null);
        read = [];
        prints?.Dispose();
        dress?.Dispose();
        dress = null;
        closed.Dispose();
    }

    /// <summary>F4 goes round among the three of the highland (<see cref="LandLooks.Round"/>); a window behind goes by it too, unless its own player has chosen.</summary>
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.F4 })
        {
            Show(choice?.Press() ?? LandLooks.Next(Look));
            LookSettings.Keep(choice?.ToKeep);
            Pressed?.Invoke(Look);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>One picture more of a match, in a window that is in front or not. What the other window has chosen is taken when this one comes to the front, and within a second while it is not: both draw on the same card.</summary>
    /// <returns>Whether the pictures have come so slowly that the game has gone over to a plainer look with this one.</returns>
    public bool Drawn(double took, bool isInFront)
    {
        if (choice is null)
        {
            return false;
        }

        sinceAsked += took;
        if (isInFront ? !wasInFront : sinceAsked >= AskedEverySeconds)
        {
            sinceAsked = 0;
            if (choice.TakeKept(LookSettings.Load()))
            {
                GD.Print("match: the look is the other window's");
                Show(choice.Look);
            }
        }

        wasInFront = isInFront;
        if (!choice.Drawn(took, isInFront && IsReady && !IsCovered))
        {
            return false;
        }

        Show(choice.Look);
        LookSettings.Keep(choice.ToKeep);
        return true;
    }

    /// <summary>The ground is drawn: works out what is to lie on it, and shows it when it is done. With the old look nothing is made before another is asked for.</summary>
    /// <param name="heights">The heights that the ground was given.</param>
    public async Task GroundIsThere(byte[] heights)
    {
        this.heights = heights;
        // F4 may have been pressed already.
        if (Look != LandLook.Old)
        {
            await Prepare();
        }
    }

    /// <summary>Another look, at once or as soon as it is worked out.</summary>
    public void Show(LandLook look)
    {
        Look = look;
        GD.Print($"match: the look is {LandLooks.Word(look)}");
        if (look != LandLook.Old && work is null)
        {
            _ = Prepare();
            return;
        }

        Renew();
        if (IsShown || look == LandLook.Old)
        {
            PutOn();
        }
    }

    /// <summary>The hour and the weather of the rules; the match has set its own light for them just before.</summary>
    public void Tell(uint day, byte rulesWeather, double delta)
    {
        (dayMs, weather, IsMet) = (day, rulesWeather, true);
        if (light is { IsOn: true })
        {
            light.Light(day, rulesWeather, delta);
            surface!.LitFrom(light.ShinesFrom);
            plants!.ShowLow(light.Low);
            things?.ShowHour(light.Weather.Wet, light.Night);
            air!.Show(light.Weather, light.Haze, light.Misty);
            outpost?.Tell(light);
        }
    }

    /// <summary>The weather is all of what it is to be at once, and clouds and wind stand still: for pictures.</summary>
    internal void Hurry(uint day, byte rulesWeather)
    {
        (dayMs, weather) = (day, rulesWeather);
        light?.Hurry();
    }

    /// <summary>The fallen car's boxes stand on the ground: the camera goes by them from now on, in every look, for they are what is seen in all of them.</summary>
    /// <param name="boxes">The two corners of each, as they are drawn.</param>
    public void StandAmong(IReadOnlyList<(Vector3 Least, Vector3 Most)> boxes) => car = OutpostSight.Of([.. boxes.Select(b => (Plain(b.Least), Plain(b.Most)))]);

    /// <summary>How much of the way from a player's head to the camera is free, 0 to 1: a house, a roof, the silo or the fallen car that is seen would hide the player from it.</summary>
    public float Free(Vector3 head, Vector3 behind)
    {
        var free = car?.Free(Plain(head), Plain(behind)) ?? 1;
        return IsShown ? Math.Min(free, Math.Min(outpost?.Free(head, behind) ?? 1, things?.Free(head, behind) ?? 1)) : free;
    }

    /// <summary>Whether a drawn place is inside something solid; in the old look only the fallen car is asked.</summary>
    public bool IsIn(Vector3 at) => car?.IsIn(Plain(at)) == true || (IsShown && (outpost?.IsIn(at) == true || things?.IsIn(at) == true));

    /// <summary>What is under a foot at a drawn place, as it is seen there; null while the old look is what is seen, which knows no more than the rules.</summary>
    public LandTread? TreadAt(Vector3 at) => IsShown && light is not null ? work!.Feet.At(at.X, at.Z, light.Weather.Wet) : null;

    /// <summary>The silo is in this state of the job, as far as this player has been told.</summary>
    public void ShowSilo(SiloState state)
    {
        silo = state;
        things?.ShowSilo(state);
    }

    /// <summary>The own player's ore was sold at the outpost's counter.</summary>
    public void Weigh() => outpost?.Weigh();

    /// <summary>Whoever is seen where the highland is to be is clothed: from the first frame, and also while it is made. In the old look nobody is dressed otherwise than ever.</summary>
    public void Clothe(Player player) => player.IsClothed = Look != LandLook.Old;

    /// <summary>One frame more, after the match has placed its people and its camera.</summary>
    /// <param name="people">The people who are drawn, the own player first.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Follow(IReadOnlyList<Player> people, double delta)
    {
        followed = people;
        foreach (var player in people)
        {
            Clothe(player);
        }

        if (plants is null || Look == LandLook.Old)
        {
            return;
        }

        var view = GetViewport();
        var pixel = 2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2) / (view.GetVisibleRect().Size.Y * view.Scaling3DScale);
        outpost?.Hurry(IsCovered);
        plants.LookFrom(camera.GlobalPosition, pixel, IsCovered ? CoveredMs : IsShown ? LandPlants.PutsInMs : double.PositiveInfinity);
        if (!IsPutOn(delta))
        {
            return;
        }

        // The camera goes round the own player.
        light!.Follow(people[0].Position + (LooksAtMetres * Vector3.Up), delta);
        plants.Part(surface!.Shade(people.Where(p => p.Visible).Select(p => new StandsOn(p.Position, 0.42f, 0.55f)), camera.GlobalPosition));
        things!.Follow(IsCovered);
        outpost?.Follow();
        outpost?.Shelter(air!);
        outpost?.Look(people.Where(p => p.Visible).Select(p => crowd?.Of(p)?.Eyes ?? (p.GlobalPosition + (1.6f * Vector3.Up))), delta);
        air!.Follow(camera.GlobalPosition, pixel, light.IsStill ? 0 : delta);
        if (crowd is not null || IsTurn())
        {
            ShowPeople(people, surface.Gathered, things.Stead, light, delta);
        }

        if (hasLeftovers && IsReady && !IsCovered)
        {
            // The look was chosen in the middle of the match, or the screen went early: one plays on.
            hasLeftovers = false;
            WorkMemory.GiveBackBeside();
        }

        feet!.Follow(people, (x, z) => ground.DrawnSurface(x, z).Up, light.Weather.Underfoot(light.Night), light.Weather.FogDensity);
    }

    /// <summary>Puts the highland there when it is time, and says whether it is: in one piece, or its ground first and then its things while something stands before it.</summary>
    private bool IsPutOn(double delta)
    {
        if (!IsShown)
        {
            waited += delta;
            // Nor is it shown before those who stand there have something to put on.
            if (!IsCovered && (((!plants!.IsReady || !PersonDress.HasCome) && waited < WaitsForPlantsSeconds) || (outpost is { IsReady: false } && outpost.IsNear(camera.GlobalPosition) && waited < WaitsForOutpostSeconds)))
            {
                return false;
            }

            if (IsTurn())
            {
                PutOn();
            }
        }
        else if (things is null && IsTurn())
        {
            PutOn(MakeThings);
        }

        return IsShown && things is not null;
    }

    /// <summary>The people. If they cannot be drawn the plain bodies are what is left, and the game with them.</summary>
    private void ShowPeople(IReadOnlyList<Player> people, Material ground, Vector3 stead, LandLight light, double delta)
    {
        // What they have on is read beside the frames, and nobody is dressed before it has come.
        if (hasNoPeople || (crowd is null && !PersonDress.HasCome))
        {
            return;
        }

        try
        {
            crowd ??= new LandPeople(this, ground);
            crowd.Follow(people, stead, light.Weather, PersonBearing.Cold(light.Night, light.Low, weather != 0), delta);
            crowd.LeaveRoom(camera.GlobalPosition);
        }
        catch (Exception e)
        {
            GD.PrintErr($"match: the people could not be drawn: {e.GetType().Name}: {e.Message}");
            hasNoPeople = true;
            crowd?.Dispose();
            crowd = null;
        }
    }

    // Where the people cannot be drawn the plain bodies stand in their undersuits, and that is as it should be.
    private IEnumerable<int> WhoIsBare() => !IsShown || IsCovered ? [] : followed
        .Where(p => IsInstanceValid(p) && p.IsVisibleInTree() && (crowd?.IsBare(p) ?? !(p.IsClothed && hasNoPeople))).Select(p => p.Number);

    /// <summary>Whether another part may come: always, when nothing stands before it.</summary>
    private bool IsTurn()
    {
        var may = !IsCovered || mayGoOn;
        mayGoOn = false;
        return may;
    }

    private static System.Numerics.Vector3 Plain(Vector3 at) => new(at.X, at.Y, at.Z);

    private void MakeThings()
    {
        if (things is null && surface is not null)
        {
            things = new LandThings(this, work!, surface, ground, plain.Silo, plain.Crates, plain.Buoys);
            things.ShowSilo(silo);
            hasLeftovers = true;
        }
    }

    private async Task Prepare()
    {
        if (heights is null || !told.IsKnown || work is not null || prepares)
        {
            return;
        }

        prepares = true;
        var given = closed.Token;
        try
        {
            PersonDress.Ask();
            var clock = Stopwatch.StartNew();
            var (step, west) = (GroundView.MatchSpacingCm / 100.0, ground.Drawn(-HalfWorldMetres, 0, 0).X);
            var bytes = heights;
            (double X, double Z)? middle = told.Outpost is null ? null : LandOutpost.Middle;
            LandPlace[] beside = told.HasCar ? [CarSite.On()] : [];
            var working = Task.Run(
                () =>
                {
                    var field = new HighlandField(LandWork.Seed);
                    return (field, LandWork.Of(bytes, step, west, field, middle is { } m ? [OutpostSite.On(field, m), .. beside] : beside, middle, given));
                }, given);
            read = await PlaceRocks.Read(GetTree(), given);
            var (made, all) = await working;
            if (given.IsCancellationRequested || work is not null)
            {
                return;
            }

            (chance, work) = (made, all);
            maps = new PlaceMaps(chance, work.Hills.Points);
            var land = work.Ground;
            maps.TellAll("land", new Vector3((float)land.Middle, (float)land.Middle, (float)land.Half));
            maps.TellAll("stead", new Vector2((float)LandWay.Silo.X, (float)LandWay.Silo.Z));
            maps.Take(work.Marks, work.Traces, work.Hills, land.Heights);
            maps.TakeScars(work.Scars);
            if (work.Place is { } place)
            {
                maps.TakePlace(new Vector2((float)place.Middle.X, (float)place.Middle.Z), place.Marks);
            }

            light = new LandLight(this, world, sun, camera, maps, new LandHorizon(work.Ground));
            surface = new LandSurface(this, ground, work, maps, Dress);
            wreckage = new LandWreckage(this, work.Wrecks);
            wreckage.Show(false);
            outpost = told.Outpost is null ? null : new LandOutpost(this, work, chance, told.Outpost);
            (work, heights) = (work.HandedOn(), null);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the highland was worked out in {clock.Elapsed.TotalSeconds:0.0} s"));
            Renew();
        }
        catch (Exception) when (given.IsCancellationRequested)
        {
            // The match was left meanwhile.
        }
        catch (Exception e)
        {
            // The old look stays, and the game with it.
            GD.PrintErr($"match: the highland could not be made: {e.GetType().Name}: {e.Message}");
            Look = LandLook.Old;
        }
        finally
        {
            prepares = false;
        }
    }

    /// <summary>What grows, as much as this look has of it. When the old look is what is seen, that stays until enough of it is there (<see cref="Follow"/>).</summary>
    private void Renew()
    {
        plants?.Dispose();
        air?.Dispose();
        (plants, air) = Look == LandLook.Old ? (null, null) : (new LandPlants(this, work!.Growth, maps!, LandQuality.Of(Look)), new LandAir(this, maps!, LandQuality.Of(Look).Drops));
        plants?.Show(IsShown);
        waited = 0;
    }

    /// <summary>What is wanted is what is seen, from the next frame on. If it cannot be drawn the old look is what is left, and the game with it.</summary>
    private void PutOn()
    {
        if (light is not null && surface is not null)
        {
            PutOn(() => PutOn(light, surface));
        }
    }

    private void PutOn(Action part)
    {
        try
        {
            part();
        }
        catch (InvalidOperationException e) when (Look != LandLook.Old)
        {
            GD.PrintErr($"match: the highland could not be drawn: {e.Message}");
            Look = LandLook.Old;
            Renew();
            PutOn(light!, surface!);
        }
    }

    private void PutOn(LandLight light, LandSurface surface)
    {
        IsShown = Look != LandLook.Old;
        plants?.Show(IsShown);
        surface.Show(IsShown);
        wreckage!.Show(IsShown);
        light.Show(IsShown ? LandQuality.Of(Look) : null);
        outpost?.Show(IsShown ? LandQuality.Of(Look) : null);
        if (lying.Traces is not null)
        {
            prints ??= new ShaderMaterial { Shader = WornSurfaces.ShaderAt("res://materials/land_trace.gdshader") };
            lying.Traces.Dress = IsShown ? prints : null;
            lying.Border.SeeOver(IsShown ? (float)LandGrowth.HighestMetres : 0);
        }

        if (!IsShown)
        {
            feet?.Hide();
            crowd?.Dispose();
            crowd = null;
            things?.Dispose();
            things = null;
        }
        else
        {
            if (!IsCovered)
            {
                MakeThings();
            }

            feet ??= new LandFeet(this);
            light.Light(dayMs, weather, 0);
        }
    }
}
