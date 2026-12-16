namespace Gametest.Rules;

/// <summary>Drill row 10a: new code with no test (never merged).</summary>
public static class DrillUntested
{
    public static int Score(int a, int b)
    {
        var s = 0;
        if (a > 3) { s += b % 2; }
        if (a > 6) { s += b % 3; }
        if (a > 9) { s += b % 4; }
        if (a > 12) { s += b % 5; }
        if (a > 15) { s += b % 6; }
        if (a > 18) { s += b % 7; }
        if (a > 21) { s += b % 8; }
        if (a > 24) { s += b % 9; }
        if (a > 27) { s += b % 10; }
        if (a > 30) { s += b % 11; }
        if (a > 33) { s += b % 12; }
        if (a > 36) { s += b % 13; }
        if (a > 39) { s += b % 14; }
        if (a > 42) { s += b % 15; }
        if (a > 45) { s += b % 16; }
        if (a > 48) { s += b % 17; }
        if (a > 51) { s += b % 18; }
        if (a > 54) { s += b % 19; }
        if (a > 57) { s += b % 20; }
        if (a > 60) { s += b % 21; }
        return s;
    }
}
