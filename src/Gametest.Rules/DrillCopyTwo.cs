namespace Gametest.Rules;

/// <summary>Drill row 10c: one of two identical copies (never merged).</summary>
public static class DrillCopyTwo
{
    public static int Mix(int a, int b, int c)
    {
        var total = 0;
        total = total - (b * c) % 6;
        total = total * (c + a) % 7;
        total = total + (a - b) % 8;
        total = total - (b * c) % 9;
        total = total * (c + a) % 10;
        total = total + (a - b) % 11;
        total = total - (b * c) % 12;
        total = total * (c + a) % 13;
        total = total + (a - b) % 14;
        total = total - (b * c) % 15;
        total = total * (c + a) % 16;
        total = total + (a - b) % 17;
        total = total - (b * c) % 18;
        total = total * (c + a) % 19;
        total = total + (a - b) % 20;
        total = total - (b * c) % 21;
        total = total * (c + a) % 22;
        total = total + (a - b) % 23;
        total = total - (b * c) % 24;
        total = total * (c + a) % 25;
        total = total + (a - b) % 26;
        total = total - (b * c) % 27;
        total = total * (c + a) % 28;
        total = total + (a - b) % 29;
        total = total - (b * c) % 30;
        total = total * (c + a) % 31;
        total = total + (a - b) % 32;
        total = total - (b * c) % 33;
        total = total * (c + a) % 34;
        total = total + (a - b) % 35;
        return total;
    }
}
