using System.Numerics;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Bodies;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Gui;

// The words beside the pointer: a name, and nothing that is not seen.
public class GuiPointedTests
{
    private const int Far = 9_000;
    private static readonly int Pack = Backpacks.IdOf(2, 1);

    [Fact]
    public void APersonIsSaidAsOverTheHead()
    {
        Assert.Equal("Player 2", Says(Seen(new OtherSeen(7, 2, 500, 0)), PointedKind.Player, 7));
        Assert.Equal("another player", Says(Seen(new OtherSeen(7, 0, 500, 0)), PointedKind.Player, 7));

        // As the place was last told, also when it is not told now.
        var places = new PlacesTold();
        places.Take(7, 3);
        Assert.Equal("Player 3", Says(Seen(new OtherSeen(7, 0, 500, 0)) with { Places = places }, PointedKind.Player, 7));

        foreach (var other in new[]
        {
            new OtherSeen(7, 2, 500, 0) { LiesDown = true, Hands = HandsHold.Nothing },
            new OtherSeen(7, 2, 500, 0) { LiesDown = true, Hands = HandsHold.Signal },
            new OtherSeen(7, 2, 500, 0) { Leaves = true },
        })
        {
            var says = Says(Seen(other), PointedKind.Player, 7)!;
            Assert.Equal(NamesOver.Of(Seen(other), 7, 2), says);
            Assert.StartsWith("Player 2\n", says, StringComparison.Ordinal);
        }

        Assert.Equal("Player 2\nis down", Says(Seen(new OtherSeen(7, 2, 500, 0) { LiesDown = true, Hands = HandsHold.Nothing }), PointedKind.Player, 7));
    }

    // Not whether it is a friend, how far off, how it is with them, what they carry or do, nor what they know of the player.
    [Fact]
    public void NothingMoreIsSaidOfAPerson()
    {
        var other = new OtherSeen(7, 2, 500, 0);
        foreach (var more in new[]
        {
            other with { XCm = Far },
            other with { AimPercent = 90 },
            other with { AtStep = 1, Hands = HandsHold.Signal },
            other with { Hands = Enum.GetValues<HandsHold>()[^1] },
            other with { LiesDown = true, Hands = HandsHold.NotTold },
        })
        {
            Assert.Equal("Player 2", Says(Seen(more) with { TargetId = 7, AimPercent = 60 }, PointedKind.Player, 7));
        }
    }

    [Fact]
    public void EachThingHasTheNameTheCardHas()
    {
        var said = new List<string>();
        foreach (var kind in Enum.GetValues<ThingKind>())
        {
            var sees = Seen() with { Things = [new(41, 500, 0, CrateRecipeWire.Of(RecipeOf(kind)))] };
            Assert.Equal(GuiWords.Thing(kind), Says(sees, PointedKind.Thing, 41));
            said.Add(Says(sees, PointedKind.Thing, 41)!);

            // At arm's length the card has the same name.
            var near = sees with { Things = [new(41, 100, 0, CrateRecipeWire.Of(RecipeOf(kind)))] };
            Assert.Contains(GuiNow.Of(GuiMatch.StateOf(near), Learned.Nothing, false), i => i.Title.Contains(GuiWords.Thing(kind), StringComparison.OrdinalIgnoreCase));
        }

        Assert.Equal(said.Count, said.Distinct().Count());

        // Whose it is stands on the card, for the one who is at it.
        Assert.Equal("Backpack", Says(Seen() with { Things = [new(Pack, 500, 0, CrateRecipeWire.Of(CrateRecipe.First))] }, PointedKind.Thing, Pack));
        Assert.Null(Says(Seen() with { Things = [new(41, 500, 0, default)] }, PointedKind.Thing, 41));
    }

    [Fact]
    public void TheSiloThePlacesAndTheBuoysHaveTheirNames()
    {
        var sees = Seen() with { XCm = Outpost.XCm, ZCm = Outpost.ZCm };
        Assert.Equal("The silo", Says(sees, PointedKind.Silo, 0));
        Assert.Equal(
            ["The board", "The buyer", "Your locker", null, "The bank"],
            Outpost.Spots.Select(s => Says(sees, PointedKind.Place, (int)s.Place)));
        Assert.Equal(["The valley buoy", "The ridge buoy", "Line buoy 1", "Line buoy 14"], new[] { 1, 2, BuoyLine.FirstId, BuoyLine.FirstId + 13 }.Select(id => Says(sees, PointedKind.Buoy, id)));
    }

    // They are no kinds of what is pointed at, and a place that has no name says nothing.
    [Fact]
    public void TheGateAndTheCarAreNotPointedAt()
    {
        Assert.Null(Says(Seen(), PointedKind.Place, (int)OutpostPlace.Gate));
        Assert.Null(Says(Seen(), PointedKind.Place, (int)OutpostPlace.None));
        Assert.Null(Says(Seen(), PointedKind.Nothing, 0));
        Assert.Equal(["Nothing", "Player", "Thing", "Silo", "Place", "Buoy"], Enum.GetNames<PointedKind>());
        Assert.DoesNotContain(PointedTown.Boxes((_, _) => default), b => b.What.Id == (int)OutpostPlace.Gate);
    }

    // Somebody or something that has gone since the pointer was on it, and what the world has not.
    [Fact]
    public void WhoIsNotDrawnIsNotSaid()
    {
        var sees = Seen(new OtherSeen(7, 2, 500, 0)) with { Things = [new(41, 500, 0, CrateRecipeWire.Of(CrateRecipe.First))] };
        Assert.Null(Says(sees, PointedKind.Player, 8));
        Assert.Null(Says(sees, PointedKind.Player, 0));
        Assert.Null(Says(sees, PointedKind.Thing, 42));
        Assert.Null(Says(sees with { HasSilo = false }, PointedKind.Silo, 0));
        Assert.Null(Says(sees with { HasOutpost = false }, PointedKind.Place, (int)OutpostPlace.Board));
        Assert.Null(Says(sees, PointedKind.Buoy, 99));
    }

    // Farther off a thing has no name over it, and what grows is higher than most things are: the pointer would find what nobody sees. A person and the silo stand over it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThingIsSaidOnlyAsFarAsItsOwnNameAtAnyHour(bool night)
    {
        ClientSees At(int cm) => Seen(new OtherSeen(7, 2, cm, 0)) with { Night = night, Things = [new(41, cm, 0, CrateRecipeWire.Of(CrateRecipe.First))] };
        Assert.Equal("Crate", Says(At(2_990), PointedKind.Thing, 41));
        Assert.Null(Says(At(3_010), PointedKind.Thing, 41));
        Assert.Equal("Player 2", Says(At(6_000), PointedKind.Player, 7));
        Assert.Equal("The silo", Says(At(6_000) with { XCm = Silo.XCm + 6_000, ZCm = Silo.ZCm }, PointedKind.Silo, 0));
    }

    // By day one sees what it is. In the dark and in fog what has no name over it is said only where it can be made out, and a thing never farther off than that; who has a name over the head is said.
    [Fact]
    public void InTheDarkAndInFogOnlyWhatIsNearHasAName()
    {
        ClientSees At(int cm) => Seen(new OtherSeen(7, 2, cm, 0)) with
        {
            Things = [new(41, cm, 0, CrateRecipeWire.Of(CrateRecipe.First))],
        };
        var board = Outpost.Of(OutpostPlace.Board);
        var buoy = BuoyLine.Buoys[0];
        ClientSees By(int xCm, int zCm, int cm) => Seen() with { XCm = xCm - cm, ZCm = zCm };
        foreach (var (night, weather, isDim) in new[] { (false, Weather.Clear, false), (false, Weather.Rain, false), (true, Weather.Clear, true), (false, Weather.Fog, true), (true, Weather.Fog, true) })
        {
            foreach (var cm in new[] { 3_000, 3_001, Far })
            {
                var isSaid = !isDim || cm == 3_000;
                ClientSees Now(ClientSees sees) => sees with { Night = night, Weather = weather };
                Assert.Equal(cm == 3_000 ? "Crate" : null, Says(Now(At(cm)), PointedKind.Thing, 41));
                Assert.Equal(isSaid ? "The board" : null, Says(Now(By(board.XCm, board.ZCm, cm)), PointedKind.Place, (int)OutpostPlace.Board));
                Assert.Equal(isSaid ? "Line buoy 1" : null, Says(Now(By(buoy.XCm, buoy.ZCm, cm)), PointedKind.Buoy, buoy.Id));
                Assert.Equal("Player 2", Says(Now(At(cm)), PointedKind.Player, 7));
                Assert.Equal("The silo", Says(Now(At(cm)), PointedKind.Silo, 0));
            }
        }
    }

    [Fact]
    public void WhoLiesThereHasABoxWhereTheBodyLies()
    {
        // Facing north one falls on one's back, the head to the south of the feet.
        var lies = FallenBody.Of(new State(0, 0, 0), 1, []);
        var box = GuiPointed.Lying(7, new(10, 0, 20), lies, (_, z) => z / 10);
        Assert.Equal((0.7f, 0.5f, 1.9f), (box.WideMetres, box.HighMetres, box.DeepMetres));
        Assert.Equal(10, box.Foot.X, 3);
        Assert.InRange(box.Foot.Z, 20.5f, 20.8f);
        Assert.Equal(box.Foot.Z / 10, box.Foot.Y, 3);
        var east = GuiPointed.Lying(7, default, lies with { HeadingDegrees = 90 }, (_, _) => 0);
        Assert.InRange(east.Foot.X, -0.8f, -0.5f);
        Assert.Equal(90, east.TurnDegrees);
        Assert.Equal((0.7f, 1.9f, 0.7f), GuiPointed.Standing(7, default) is var stands ? (stands.WideMetres, stands.HighMetres, stands.DeepMetres) : default);
    }

    [Fact]
    public void AThingsBoxIsItsOwnMeasures()
    {
        var box = GuiPointed.Thing(41, CrateRecipe.Heavy, new(1, 2, 3), 10);
        Assert.Equal(new PointedBox(new(PointedKind.Thing, 41), new(1, 2, 3), 0.9f, 0.18f, 0.4f, 10), box);
    }

    // The highland's silo stands on four legs, and the plain one is a box to the ground. Both are the silo, and as large.
    [Fact]
    public void TheSiloHasLegsWhereItIsDrawnWithThem()
    {
        var foot = new Vector3(10, 2, 30);
        var plain = Assert.Single(GuiPointed.Silo(foot, hasLegs: false));
        Assert.Equal(new PointedBox(new(PointedKind.Silo), foot, 3, 6, 3), plain);

        var legged = GuiPointed.Silo(foot, hasLegs: true);
        Assert.Equal(5, legged.Count);
        Assert.All(legged, b => Assert.Equal(PointedKind.Silo, b.What.Kind));
        Assert.Equal((3f, 3f, 8f), legged.MaxBy(b => b.HighMetres) is { } casing ? (casing.WideMetres, casing.DeepMetres, casing.Foot.Y + casing.HighMetres) : default);

        // Whoever stands beside it sees all of it, as the server has it.
        var solids = SolidWorld.Of(true, true, true);
        foreach (var box in GuiPointed.Silo(new(Silo.XCm / 100f, 0, Silo.ZCm / 100f), hasLegs: true))
        {
            Assert.True(Pointing.IsInSight(solids, null, (Silo.XCm + 700, Silo.ZCm + 500), Pointing.SeenAt(box.What, ((int)(box.Foot.X * 100), (int)(box.Foot.Z * 100)))));
        }
    }

    // Whoever stands where a place is used sees it: no wall of the rules is in the way of what one points at.
    [Fact]
    public void EachPlaceIsSeenFromWhereItIsUsed()
    {
        var solids = SolidWorld.Of(true, true, true);
        var boxes = PointedTown.Boxes((x, z) => new(x / 100f, 0, z / 100f));
        Assert.Equal([OutpostPlace.Board, OutpostPlace.Counter, OutpostPlace.Locker, OutpostPlace.Bank], boxes.Select(b => (OutpostPlace)b.What.Id).Distinct());
        foreach (var box in boxes)
        {
            var spot = Outpost.Of((OutpostPlace)box.What.Id);
            Assert.InRange(new Vector2(box.Foot.X - (spot.XCm / 100f), box.Foot.Z - (spot.ZCm / 100f)).Length(), 0, 5);
            // From a step away too, over the open square and not through a house.
            foreach (var own in new[] { (spot.XCm, spot.ZCm), (spot.XCm, spot.ZCm - 100), (spot.XCm + 100, spot.ZCm) })
            {
                Assert.True(Pointing.IsInSight(solids, Ground.SmallWorld, own, Pointing.SeenAt(box.What, ((int)(box.Foot.X * 100), (int)(box.Foot.Z * 100)))), $"{(OutpostPlace)box.What.Id} at {box.Foot} from {own}");
            }
        }
    }

    private static CrateRecipe RecipeOf(ThingKind kind) => kind switch
    {
        ThingKind.Pack => CellThings.Pack,
        ThingKind.Cassette => CellThings.Cassette,
        ThingKind.Tool => GearThings.TestTool,
        ThingKind.Suit => GearThings.TestSuit,
        ThingKind.Torch => GearThings.CuttingTorch,
        _ => CrateRecipe.First,
    };

    private static ClientSees Seen(params OtherSeen[] others)
    {
        var distress = new DistressFacts();
        distress.Take(new DistressNow((byte)DistressState.Up), 0);
        return new() { WorldAtMs = null, E = EHeld.No, HasSilo = true, HasOutpost = true, Distress = distress, Others = others };
    }

    private static string? Says(ClientSees sees, PointedKind kind, int id) => GuiPointed.Says(sees, new(kind, id));
}
