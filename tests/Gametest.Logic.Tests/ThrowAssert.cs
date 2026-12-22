namespace Gametest.Logic.Tests;

// What the tests of the argument checks share.
internal static class ThrowAssert
{
    // The exception names the parameter and says why.
    public static void Named(string parameter, ArgumentException thrown)
    {
        ArgumentNullException.ThrowIfNull(thrown);
        Assert.Equal(parameter, thrown.ParamName);
        var reason = thrown.Message.Split(" (Parameter", StringSplitOptions.None)[0].Trim();
        Assert.NotEmpty(reason);
    }
}
