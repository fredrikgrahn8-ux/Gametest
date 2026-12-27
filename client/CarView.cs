using Gametest.Logic.Places;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The fallen car drawn as plainly as can be: a grey box for each of its things (<see cref="TheCar"/>), the same boxes that stop
/// a body, darker where nothing is to go through. Nothing is written on them. Place-holders until the car has its form.
/// </summary>
public partial class CarView : Node3D
{
    // So deep in the ground each stands, so that no gap shows under it where the ground slopes.
    private const float SunkMetres = 1f;

    private bool stands;

    /// <summary>Told once, when the boxes stand on the ground: the two corners of each, as they are drawn.</summary>
    public Action<IReadOnlyList<(Vector3 Least, Vector3 Most)>>? Standing { get; init; }

    /// <summary>Stands the boxes on the ground, each by the ground under its middle; there are none before the ground is there.</summary>
    /// <param name="onGround">The drawn point on the ground for a place in centimetres.</param>
    public void Place(Func<int, int, Vector3> onGround)
    {
        if (stands)
        {
            return;
        }

        var things = TheCar.Place.Things;
        var feet = things.Select(t => onGround((t.Solid.On.MinXCm + t.Solid.On.MaxXCm) / 2, (t.Solid.On.MinZCm + t.Solid.On.MaxZCm) / 2)).ToArray();
        if (!feet.All(f => f.IsFinite()))
        {
            return;
        }

        stands = true;
        var (solid, thin) = (Grey(0.42f), Grey(0.52f));
        var corners = new List<(Vector3 Least, Vector3 Most)>();
        foreach (var (thing, foot) in things.Zip(feet))
        {
            var (on, high) = (thing.Solid.On, thing.Solid.HeightCm / 100f);
            var size = new Vector3((on.MaxXCm - on.MinXCm) / 100f, high + SunkMetres, (on.MaxZCm - on.MinZCm) / 100f);
            var middle = foot + (Vector3.Up * ((high - SunkMetres) / 2));
            AddChild(new MeshInstance3D
            {
                Name = thing.Name,
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = thing.Cover == Cover.Solid ? solid : thin,
                Position = middle,
            });
            corners.Add((middle - (size / 2), middle + (size / 2)));
        }

        Standing?.Invoke(corners);
    }

    private static StandardMaterial3D Grey(float bright) => new() { AlbedoColor = new Color(bright, bright, bright) };
}
