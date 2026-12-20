namespace Gametest.Logic;

/// <summary>One footstep left on the ground: where, which way, how hot and how hard, and when.</summary>
/// <param name="XCm">The x place in centimetres.</param>
/// <param name="ZCm">The z place in centimetres.</param>
/// <param name="HeadingCentiDegrees">The heading in hundredths of a degree.</param>
/// <param name="Heat">The heat strength of the runner at the moment, clamped to 255.</param>
/// <param name="Pressure">The vibration strength of the runner at the moment, clamped to 255.</param>
/// <param name="LaidAtWear">The wear clock of the field when the trace was laid.</param>
public readonly record struct Trace(
    int XCm,
    int ZCm,
    short HeadingCentiDegrees,
    byte Heat,
    byte Pressure,
    long LaidAtWear);
