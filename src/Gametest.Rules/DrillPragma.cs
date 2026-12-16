namespace Gametest.Rules;

/// <summary>Drill row 9b: a compiler warning silenced in the code (never merged).</summary>
public static class DrillPragma
{
    public static int Value()
    {
#pragma warning disable CS0219
        int unused = 1;
#pragma warning restore CS0219
        return 2;
    }
}
