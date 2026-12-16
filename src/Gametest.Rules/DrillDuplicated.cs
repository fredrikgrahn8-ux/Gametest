namespace Gametest.Rules;

/// <summary>Drill row 10b: a long duplicated block (never merged).</summary>
public static class DrillDuplicated
{
    public static int First(int a, int b, int c)
    {
        var total = 0;
        total += (a * 1 + b * 2 - c * 3) % 8;
        total += (a * 2 + b * 3 - c * 4) % 9;
        total += (a * 3 + b * 4 - c * 5) % 10;
        total += (a * 4 + b * 5 - c * 6) % 11;
        total += (a * 5 + b * 6 - c * 7) % 12;
        total += (a * 6 + b * 7 - c * 8) % 13;
        total += (a * 7 + b * 8 - c * 9) % 14;
        total += (a * 8 + b * 9 - c * 10) % 15;
        total += (a * 9 + b * 10 - c * 11) % 16;
        total += (a * 10 + b * 11 - c * 12) % 17;
        total += (a * 11 + b * 12 - c * 13) % 18;
        total += (a * 12 + b * 13 - c * 14) % 19;
        return total;
    }

    public static int Second(int a, int b, int c)
    {
        var total = 0;
        total += (a * 1 + b * 2 - c * 3) % 8;
        total += (a * 2 + b * 3 - c * 4) % 9;
        total += (a * 3 + b * 4 - c * 5) % 10;
        total += (a * 4 + b * 5 - c * 6) % 11;
        total += (a * 5 + b * 6 - c * 7) % 12;
        total += (a * 6 + b * 7 - c * 8) % 13;
        total += (a * 7 + b * 8 - c * 9) % 14;
        total += (a * 8 + b * 9 - c * 10) % 15;
        total += (a * 9 + b * 10 - c * 11) % 16;
        total += (a * 10 + b * 11 - c * 12) % 17;
        total += (a * 11 + b * 12 - c * 13) % 18;
        total += (a * 12 + b * 13 - c * 14) % 19;
        return total;
    }
}
