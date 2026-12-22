using System.Numerics;

namespace Gametest.Generators.Tests;

public class WearFieldTests
{
    private const float Cell = 0.0041f;
    private const float Radius = 0.012f;

    private static readonly WearCause?[] Channels = [WearCause.Hands, null, WearCause.PowderGas, WearCause.Dirt];

    [Fact]
    public void EveryCellHasTheStrongestPlaceOfEachCauseAskedFor()
    {
        var places = CarbineTarget.WearPlaces(CarbineFormTests.Recipe(6), CarbineLibrary.Standard);
        var grid = Grid(6);
        var field = WearField.Of(places, grid, Channels);
        Assert.Equal(grid.Filled.Length * Channels.Length, field.Length);
        var most = new byte[Channels.Length];
        for (var i = 0; i < field.Length; i++)
        {
            var (cell, channel) = (i / Channels.Length, i % Channels.Length);
            most[channel] = Math.Max(most[channel], field[i]);
            if (Channels[channel] is not { } cause)
            {
                Assert.Equal(grid.Filled[cell], field[i]);
                continue;
            }

            var (x, y, z) = (cell % grid.CountX, cell / grid.CountX % grid.CountY, cell / grid.CountX / grid.CountY);
            var middle = grid.Origin + grid.Cell * new Vector3(x + 0.5f, y + 0.5f, z + 0.5f);
            var expected = places.Where(p => p.Cause == cause).Max(p =>
            {
                var part = Math.Min(p.Distance(middle) / p.Radius, 1);
                return p.Strength * (1 - part * part) * (1 - part * part);
            });
            Assert.InRange(field[i], 255 * expected - 0.6f, 255 * expected + 0.6f);
        }

        // Each cause is somewhere almost all it can be.
        Assert.All(most, m => Assert.True(m > 200));
    }

    [Fact]
    public void APlaceOutsideTheGridOrOfAnotherCauseDoesNothing()
    {
        var far = new WearPlace("far", WearCause.Hands, new Vector3(9), new Vector3(9), 0.05f, 1);
        var other = new WearPlace("other", WearCause.Edges, default, default, 0.05f, 1);
        Assert.All(WearField.Of([far, other], Grid(6), WearCause.Hands), b => Assert.Equal(0, b));
    }

    [Fact]
    public void ANullIsRefused()
    {
        var grid = Grid(6);
        Assert.Throws<ArgumentNullException>(() => WearField.Of(null!, grid, Channels));
        Assert.Throws<ArgumentNullException>(() => WearField.Of([], null!, Channels));
        Assert.Throws<ArgumentNullException>(() => WearField.Of([], grid, null!));
    }

    /// <summary>With the client's cells the longest carbine has room in what every graphics card takes.</summary>
    [Fact]
    public void TheLongestCarbineHasAGrid()
    {
        var recipe = new Gametest.Logic.CarbineRecipe(440, 260, 300, 80, 280, 250, 240, 70, seed: 1);
        var grid = CavityVolume.Of([.. CarbineTarget.Build(recipe).Select(p => p.Mesh)], Cell, Radius);
        Assert.InRange(grid.CountX, 200, 256);
    }

    private static CavityVolume Grid(int i) =>
        CavityVolume.Of([.. CarbineTarget.Build(CarbineFormTests.Recipe(i)).Select(p => p.Mesh)], Cell, Radius);
}
