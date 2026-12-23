namespace Gametest.Generators;

/// <summary>How a highland's ground lies, as it is drawn: what grows on it, lies on it and is seen of it is worked out from this alone, whether it is the bench's own place or the rules' ground in the match.</summary>
public interface IHighlandLie
{
    /// <summary>The drawn ground at a point: its height, and its slope along x and z.</summary>
    (float Height, float RiseX, float RiseZ) Drawn(double x, double z);

    /// <summary>What the ground's shader knows of a point: how much of a hollow it is, -1 to 1; how steep it is taken to be, 0 on the level and 1 on an upright side; how much of the red rock is bare; and how much of its gravel lies there.</summary>
    (float Hollow, float Steep, float Red, float Scree) Lie(double x, double z);
}

/// <summary>What has happened on a highland's ground.</summary>
public interface IHighlandHappened
{
    /// <summary>What has happened at a point.</summary>
    HighlandMark At(double x, double z);
}
