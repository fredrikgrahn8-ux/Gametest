namespace Gametest.Rules.Fights;

/// <summary>
/// Which of its two forms one own shot has, beside the body or at the muzzle (<see cref="OwnShot.Beside"/>): as it is seen when it is known at whom it goes, so it is to the end. The steps and the mouse take the camera over the edge
/// between the two in the middle of a shot, and they are some four tenths of a metre apart. Until then the barrel says it, once: after a click from one to another it is still on the first.
/// </summary>
public sealed class OwnShotForm
{
    private bool isSettled;
    private bool hasBarrels;
    private float? besideMetres;

    /// <summary>How far to the camera's left of the middle of the own chest this shot comes out, in metres; null for at the muzzle.</summary>
    /// <param name="cameraAside">From how far aside the camera sees it go now (<see cref="OwnShot.CameraAside"/>). While that is not known, nothing is settled.</param>
    /// <param name="isMarkedKnown">Whether it is known where the marked one is, so that the angle is to that one; else it is the barrel's.</param>
    public float? Of(float? cameraAside, bool isMarkedKnown)
    {
        if (!isSettled && cameraAside is { } aside && (isMarkedKnown || !hasBarrels))
        {
            (isSettled, hasBarrels, besideMetres) = (isMarkedKnown, true, OwnShot.Beside(aside));
        }

        return besideMetres;
    }

    /// <summary>Another shot has its own.</summary>
    public void Forget() => (isSettled, hasBarrels, besideMetres) = (false, false, null);
}
