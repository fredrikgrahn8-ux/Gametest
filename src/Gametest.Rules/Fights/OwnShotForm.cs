namespace Gametest.Rules.Fights;

/// <summary>
/// Which of its two forms one own shot has, beside the body or at the muzzle (<see cref="OwnShot.Beside"/>): as its first round is seen, so are the others to the end. The steps and the mouse take the camera over the edge between
/// the two in the middle of a shot, and they are some four tenths of a metre apart.
/// </summary>
public sealed class OwnShotForm
{
    private bool isSettled;
    private float? besideMetres;

    /// <summary>How far to the camera's left of the middle of the own chest this shot comes out, in metres; null for at the muzzle.</summary>
    /// <param name="cameraAside">From how far aside the camera sees it go now (<see cref="OwnShot.CameraAside"/>). While that is not known, nothing is settled.</param>
    public float? Of(float? cameraAside)
    {
        if (!isSettled && cameraAside is { } aside)
        {
            (isSettled, besideMetres) = (true, OwnShot.Beside(aside));
        }

        return besideMetres;
    }

    /// <summary>Another shot has its own.</summary>
    public void Forget() => (isSettled, besideMetres) = (false, null);
}
