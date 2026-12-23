using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// One who visits the highland place: where the figure stands and what the camera looks at from each of the places that have a button, and
/// the walk between them. On the rise and on the way down the camera goes with the figure, as a player's does.
/// </summary>
internal sealed class PlaceVisit(PlaceFigure figure, PlaceCamera camera)
{
    private const float ShouldersMetres = 1.55f;

    private bool follows;

    /// <summary>Puts the figure anywhere on the path, for the album.</summary>
    public void OnPath(double share)
    {
        FromRise();
        figure.StandOnPath(share, HoldPose.AtRest);
    }

    /// <summary>Looks from somewhere else, and stays there: see <see cref="PlaceCamera.Look"/>.</summary>
    public void Look(Vector3 at, float round, float up, float metres)
    {
        follows = false;
        camera.Look(at, round, up, metres);
    }

    /// <summary>One frame more.</summary>
    public void Move(double delta)
    {
        figure.Move(delta);
        if (follows)
        {
            camera.Follow(Shoulders(), figure.Walks ? Behind() : null, delta);
        }
    }

    /// <summary>On the rise, where one comes over it: behind the figure's right shoulder, with the silo in the hollow below.</summary>
    public void FromRise()
    {
        figure.StandOnPath(HighlandPath.TopOfRise, HoldPose.AtRest);
        follows = true;
        camera.Look(Shoulders(), Behind() - 17, 11, 4.3f);
    }

    /// <summary>At the silo, with the figure before it and all of it in the picture.</summary>
    public void AtSilo()
    {
        figure.Stand(new Vector3(-2.35f, 0, -3.1f), new Vector3(0.15f, 0, -1), HoldPose.AtRest);
        follows = false;
        camera.Look(new Vector3(-0.35f, 2.3f, -0.6f), 172, 1, 8.2f);
    }

    /// <summary>At the hatch, as near as one stands to work on it.</summary>
    public void AtHatch()
    {
        figure.Stand(new Vector3(-1.8f, 0, -2.45f), new Vector3(1.25f, 0, 1), HoldPose.AtRest);
        follows = false;
        camera.Look(new Vector3(-0.62f, 1.35f, -1.4f), 172, 5, 2.9f);
    }

    /// <summary>Walks from behind the rise down to the hatch, the camera behind.</summary>
    public void WalkDown()
    {
        if (figure.Walks)
        {
            figure.Walk(false);
            return;
        }

        figure.StandOnPath(0.06, HoldPose.AtRest);
        follows = true;
        camera.Look(Shoulders(), Behind() - 12, 13, 4.3f);
        figure.Walk(true);
    }

    private Vector3 Shoulders() => figure.Node.Position + (ShouldersMetres * Vector3.Up);

    /// <summary>The way that is behind the figure, in degrees from north towards east.</summary>
    private float Behind() => Mathf.RadToDeg(figure.Turn);
}
