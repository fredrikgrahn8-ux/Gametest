using System.Numerics;

namespace Gametest.Generators.Tests;

public class WearFieldTests
{
    private const float Cell = 0.0041f;
    private const float Radius = 0.012f;

    [Fact]
    public void EveryCellHasTheStrongestPlaceOfEachCause()
    {
        var recipe = CarbineFormTests.Recipe(6);
        var places = CarbineTarget.WearPlaces(recipe);
        var grid = Grid(6);
        var field = WearField.Of(places, grid);
        Assert.Equal(grid.Filled.Length * WearField.Channels, field.Length);
        WearCause[] causes = [WearCause.Edges, WearCause.Hands, WearCause.MovingParts, WearCause.PowderGas];
        var most = new byte[WearField.Channels];
        for (var i = 0; i < field.Length; i++)
        {
            var cell = i / WearField.Channels;
            var (x, y, z) = (cell % grid.CountX, cell / grid.CountX % grid.CountY, cell / grid.CountX / grid.CountY);
            var middle = grid.Origin + grid.Cell * new Vector3(x + 0.5f, y + 0.5f, z + 0.5f);
            var expected = places.Where(p => p.Cause == causes[i % WearField.Channels]).Max(p =>
            {
                var part = Math.Min(p.Distance(middle) / p.Radius, 1);
                return p.Strength * (1 - part * part) * (1 - part * part);
            });
            Assert.InRange(field[i], 255 * expected - 0.6f, 255 * expected + 0.6f);
            most[i % WearField.Channels] = Math.Max(most[i % WearField.Channels], field[i]);
        }

        // Each cause is somewhere almost all it can be.
        Assert.All(most, m => Assert.True(m > 220));
    }

    [Fact]
    public void APlaceOutsideTheGridDoesNothing()
    {
        var far = new WearPlace("far", WearCause.Hands, new Vector3(9), new Vector3(9), 0.05f, 1);
        Assert.All(WearField.Of([far], Grid(6)), b => Assert.Equal(0, b));
    }

    [Fact]
    public void WhatHasNoPlacesIsRefused()
    {
        var grid = Grid(6);
        Assert.Throws<ArgumentNullException>(() => WearField.Of(null!, grid));
        Assert.Throws<ArgumentNullException>(() => WearField.Of([], null!));
        Assert.Throws<ArgumentException>(() => WearField.Of([new WearPlace("x", WearCause.Dirt, default, default, 1, 1)], grid));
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
