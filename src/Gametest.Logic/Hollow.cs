namespace Gametest.Logic;

/// <summary>A small rule with a few branches, planted for the mutation drill.</summary>
public static class Hollow
{
    /// <summary>The value held to the range from <paramref name="low"/> to <paramref name="high"/>.</summary>
    public static int Clamp(int value, int low, int high)
    {
        if (low > high)
        {
            throw new ArgumentException("low is above high");
        }

        if (value < low)
        {
            return low;
        }

        if (value > high)
        {
            return high;
        }

        return value;
    }
}
