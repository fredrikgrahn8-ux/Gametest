namespace Gametest.Rules.Tests;

public class RoutesTests
{
    [Fact]
    public void ARouteIsSetAndChanged()
    {
        var routes = new Routes();
        Assert.Null(routes.ServerOf(1));

        routes.Set(1, 1);
        routes.Set(2, 2);
        Assert.Equal(1, routes.ServerOf(1));
        Assert.Equal(2, routes.ServerOf(2));

        routes.Set(1, 2);
        Assert.Equal(2, routes.ServerOf(1));
        Assert.Equal(2, routes.ServerOf(2));
    }

    [Fact]
    public void ARemovedRouteIsGone()
    {
        var routes = new Routes();
        routes.Set(1, 2);
        routes.Set(2, 1);

        Assert.True(routes.Remove(1));
        Assert.Null(routes.ServerOf(1));
        Assert.Equal(1, routes.ServerOf(2));
        Assert.False(routes.Remove(1));
    }

    [Fact]
    public void MoveRoutesEveryPlayerOfTheServer()
    {
        var routes = new Routes();
        routes.Set(3, 2);
        routes.Set(2, 1);
        routes.Set(1, 2);

        Assert.Equal([1, 3], routes.Move(2, 1));
        Assert.Equal(1, routes.ServerOf(1));
        Assert.Equal(1, routes.ServerOf(2));
        Assert.Equal(1, routes.ServerOf(3));
    }

    [Fact]
    public void MoveOfAnEmptyServerIsEmpty()
    {
        var routes = new Routes();
        routes.Set(1, 1);

        Assert.Empty(routes.Move(2, 1));
        Assert.Equal(1, routes.ServerOf(1));
    }
}
