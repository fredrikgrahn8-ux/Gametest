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

    // For so long in a frame what grows is put in while something stands before it: the picture there is to go on moving.
    private const double CoveredMs = 60;

    // So high over a player's feet the camera looks.
    private const float LooksAtMetres = 1.2f;

    // Half the side of the rules' small world.
    private const float HalfWorldMetres = 2_000;

    private readonly CancellationTokenSource closed = new();
    private readonly LandLook asked;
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
    private LandThings? things;
    private LandPeople? crowd;
    private Shader? dress;
    private bool isBeingMade;
    private bool hasNoPeople;
    private bool mayGoOn;
    private SiloState silo = SiloState.Closed;
    private IReadOnlyList<Resource> read = [];
    private byte[]? heights;
    private uint dayMs;
    private byte weather;
    private double waited;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public LandView()
        : this(LandLook.Rich)
    {
    }

    /// <summary>The highland in this look, once the ground is there.</summary>
    public LandView(LandLook look) => (asked, Look, Name) = (look, look, "Land");

    /// <summary>The look that is wanted; it is what is seen when <see cref="IsShown"/> says so.</summary>
    public LandLook Look { get; private set; }

    /// <summary>Whether the highland is what is seen now, and not the old look.</summary>
    public bool IsShown { get; private set; }

    /// <summary>Whether all that was asked for is there and seen.</summary>
    public bool IsReady => Look == LandLook.Old ? !IsShown : IsShown && plants!.IsReady && things is { IsReady: true } && crowd?.IsReady != false;

    /// <summary>Whether something stands before all of it (<see cref="LandStart"/>): then it is put there at once, for nobody sees what is not done.</summary>
    public bool IsCovered { get; set; }

    /// <summary>What is put there while something stands before it comes in parts: the next of them may come now.</summary>
    public void GoOn() => mayGoOn = true;

    /// <summary>Whether the match has told of an hour, which it knows when the cluster has answered.</summary>
    public bool IsMet { get; private set; }

    /// <summary>How many of the parts it comes in are there, of <see cref="StartSteps.AllParts"/>: its ground, its things, and those who are there as persons.</summary>
    public int Parts => (IsShown ? 1 : 0) + (things is null ? 0 : 1) + (hasNoPeople || crowd is { IsSeen: true } ? 1 : 0);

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

    /// <summary>Everything made for it goes with it, also what is on its way.</summary>
    public override void _ExitTree()
    {
        closed.Cancel();
        crowd?.Dispose();
        things?.Dispose();
        air?.Dispose();
        plants?.Dispose();
        surface?.Dispose();
        light?.Dispose();
        maps?.Dispose();
        (crowd, things, air, plants, surface, light, maps) = (null, null, null, null, null, null, null);
        read = [];
        prints?.Dispose();
        dress?.Dispose();
        dress = null;
        closed.Dispose();
    }

    /// <summary>F4 goes round among the looks, in this window alone.</summary>
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.F4 })
        {
            Show(LandLooks.Next(Look));
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>The ground is drawn: works out what is to lie on it, and shows it when it is done. With the old look nothing is made before another is asked for.</summary>
    /// <param name="heights">The heights that the ground was given.</param>
    public async Task GroundIsThere(byte[] heights)
    {
        this.heights = heights;
        if (asked != LandLook.Old)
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
            plants!.ShowLow(light.Low);
            things?.ShowHour(light.Weather.Wet, light.Night);
            air!.Show(light.Weather, light.Haze, light.Misty);
        }
    }

    /// <summary>The weather is all of what it is to be at once, and clouds and wind stand still: for pictures.</summary>
    internal void Hurry(uint day, byte rulesWeather)
    {
        (dayMs, weather) = (day, rulesWeather);
        light?.Hurry();
    }

    /// <summary>The silo is in this state of the job, as far as this player has been told.</summary>
    public void ShowSilo(SiloState state)
    {
        silo = state;
        things?.ShowSilo(state);
    }

    /// <summary>Whoever is seen where the highland is to be is clothed: from the first frame, and also while it is made. In the old look nobody is dressed otherwise than ever.</summary>
    public void Clothe(Player player) => player.IsClothed = Look != LandLook.Old;

    /// <summary>One frame more, after the match has placed its people and its camera.</summary>
    /// <param name="people">The people who are drawn, the own player first.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Follow(IReadOnlyList<Player> people, double delta)
    {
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
        plants.LookFrom(camera.GlobalPosition, pixel, IsCovered ? CoveredMs : IsShown ? LandPlants.PutsInMs : double.PositiveInfinity);
        if (!IsPutOn(delta))
        {
            return;
        }

        // The camera goes round the own player.
        light!.Follow(people[0].Position + (LooksAtMetres * Vector3.Up), delta);
        plants.Part(surface!.Shade(people.Where(p => p.Visible).Select(p => new StandsOn(p.Position, 0.42f, 0.55f))));
        things!.Follow();
        air!.Follow(camera.GlobalPosition, pixel);
        if (crowd is not null || IsTurn())
        {
            ShowPeople(people, surface.Gathered, things.Stead, light, delta);
        }
    }

    /// <summary>Puts the highland there when it is time, and says whether it is: in one piece, or its ground first and then its things while something stands before it.</summary>
    private bool IsPutOn(double delta)
    {
        if (!IsShown)
        {
            waited += delta;
            if (!IsCovered && !plants!.IsReady && waited < WaitsForPlantsSeconds)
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
        if (hasNoPeople)
        {
            return;
        }

        try
        {
            crowd ??= new LandPeople(this, ground);
            crowd.Follow(people, stead, light.Weather, PersonBearing.Cold(light.Night, light.Low, weather != 0), delta);
        }
        catch (Exception e)
        {
            GD.PrintErr($"match: the people could not be drawn: {e.GetType().Name}: {e.Message}");
            hasNoPeople = true;
            crowd?.Dispose();
            crowd = null;
        }
    }

    /// <summary>Whether another part may come: always, when nothing stands before it.</summary>
    private bool IsTurn()
    {
        var may = !IsCovered || mayGoOn;
        mayGoOn = false;
        return may;
    }

    private void MakeThings()
    {
        if (things is null && surface is not null)
        {
            things = new LandThings(this, work!, surface, ground, plain.Silo, plain.Crates, plain.Buoys);
            things.ShowSilo(silo);
        }
    }

    private async Task Prepare()
    {
        // Another look may be asked for meanwhile: that is no reason to work all of it out twice.
        if (heights is null || work is not null || isBeingMade)
        {
            return;
        }

        isBeingMade = true;

        var given = closed.Token;
        try
        {
            var clock = Stopwatch.StartNew();
            var (step, west) = (GroundView.MatchSpacingCm / 100.0, ground.Drawn(-HalfWorldMetres, 0, 0).X);
            var bytes = heights;
            var working = Task.Run(
                () =>
                {
                    var field = new HighlandField(LandWork.Seed);
                    return (field, LandWork.Of(bytes, step, west, field, given));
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
            light = new LandLight(this, world, sun, camera, maps);
            surface = new LandSurface(this, ground, work, maps, Dress);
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
            isBeingMade = false;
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
        light.Show(IsShown ? LandQuality.Of(Look) : null);
        if (lying.Traces is not null)
        {
            prints ??= new ShaderMaterial { Shader = WornSurfaces.ShaderAt("res://materials/land_trace.gdshader") };
            lying.Traces.Dress = IsShown ? prints : null;
            lying.Border.SeeOver(IsShown ? (float)LandGrowth.HighestMetres : 0);
        }

        if (!IsShown)
        {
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

            light.Light(dayMs, weather, 0);
        }
    }
}
