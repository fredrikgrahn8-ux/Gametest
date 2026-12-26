namespace Gametest.Generators.Tests;

/// <summary>The outpost on the match's own ground: nothing grows or lies in what was built, and the ear hears what was poured.</summary>
public class OutpostSiteTests
{
    private static readonly (double X, double Z) Middle = (-1_851, 329);
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly LandGround World = LandGroundTests.World;
    private static readonly LandPlace Place = OutpostSite.On(Chance, Middle);
    private static readonly HighlandCover Cover = new(World, Chance, Place.Among(new LandHappened(new HighlandMarks(Chance, HighlandYard.Match), Chance)), knollsRise: true);

    [Fact]
    public void NothingHasRoomInAWallNorOnWhatWasPoured()
    {
        Assert.All(OutpostPlan.Solids, s => Assert.True(OutpostSite.Away((s.On.WestCm + s.On.EastCm) / 200.0, (s.On.SouthCm + s.On.NorthCm) / 200.0) <= 0, s.Of));
        Assert.True(OutpostSite.Away(-12, -20) <= 0);
        Assert.True(OutpostSite.Away(36, 7) <= 0);
        // North of the houses is the open land again.
        Assert.InRange(OutpostSite.Away(-6, 45), 5, 40);
    }

    [Theory]
    [InlineData(47, -23.3)]
    [InlineData(54, -24)]
    [InlineData(-5, 15)]
    [InlineData(-15, -20)]
    [InlineData(30, -15)]
    public void WhereOneGoesAndStandsNoStoneLies(double x, double z) => Assert.True(OutpostSite.Away(x, z) <= 0.2, $"{OutpostSite.Away(x, z)}");

    [Fact]
    public void NoStoneAndNoTuftOfTheLandIsInTheOutpost()
    {
        var growth = new LandGrowth(World, Cover, Chance, HighlandGround.TrialSeed, [Place]);
        const double stones = LandGrowth.StoneCellMetres;
        const double tufts = HighlandGrass.CellMetres;
        var (lies, stands) = (0, 0);
        foreach (var (east, north) in Cells(stones))
        {
            foreach (var rock in growth.Stones(east, north).All.Where(r => IsWithin(r.X, r.Z)))
            {
                lies++;
                Assert.True(OutpostSite.Away(rock.X - Middle.X, rock.Z - Middle.Z) > 0, $"{rock.X - Middle.X} {rock.Z - Middle.Z}");
            }
        }

        foreach (var (east, north) in Cells(tufts))
        {
            if (growth.Grass(east, north, true, new LandRichness(0.2, 0.62)) is not { } grown)
            {
                continue;
            }

            for (var i = 0; i < grown.Count; i++)
            {
                var (x, z) = ((double)grown.Numbers[(i * HighlandTufts.NumbersEach) + 3], (double)grown.Numbers[(i * HighlandTufts.NumbersEach) + 11]);
                if (IsWithin(x, z))
                {
                    stands++;
                    Assert.True(OutpostSite.Away(x - Middle.X, z - Middle.Z) > 0, $"tuft {x - Middle.X} {z - Middle.Z}");
                }
            }
        }

        // And there is something of both beside it.
        Assert.True(lies > 10 && stands > 200, $"{lies} {stands}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void OneTreadsOnSomethingHardInTheYardAndNotBesideIt(double wet)
    {
        var (feet, bare) = (new LandFeet(World, Cover, Chance, [Place]), new LandFeet(World, Cover, Chance));
        Assert.Equal(LandTread.Rock, feet.At(Middle.X - 12, Middle.Z - 20, wet));
        Assert.Equal(LandTread.Rock, feet.At(Middle.X + 5, Middle.Z - 12, wet));
        for (var i = 0; i < 40; i++)
        {
            Assert.Equal(bare.At(Middle.X - 30 + i, Middle.Z + 45, wet), feet.At(Middle.X - 30 + i, Middle.Z + 45, wet));
        }
    }

    private static bool IsWithin(double x, double z) => Math.Max(Math.Abs(x - Middle.X), Math.Abs(z - Middle.Z)) < OutpostSite.ReachMetres;

    private static IEnumerable<(int East, int North)> Cells(double metres)
    {
        const double reach = OutpostSite.ReachMetres;
        for (var east = (int)Math.Floor((Middle.X - reach) / metres); east * metres < Middle.X + reach; east++)
        {
            for (var north = (int)Math.Floor((Middle.Z - reach) / metres); north * metres < Middle.Z + reach; north++)
            {
                yield return (east, north);
            }
        }
    }
}
