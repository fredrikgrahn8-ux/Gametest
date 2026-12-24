using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The coarse markers the server sends as plain orange labels: each stands <see cref="CoarseLook.DistanceMetres"/> from
/// the own feet along its bearing and <see cref="CoarseLook.HeightMetres"/> up, billboarded, fixed size, without depth
/// test, so it always shows in that direction. It keeps the marks of the last <see cref="CoarseMarks"/> only.
/// </summary>
public partial class CoarseView : Node3D
{
    private readonly List<Label3D> pool = [];
    private CoarseMark[] marks = [];

    /// <summary>The marks shown now.</summary>
    public IReadOnlyList<CoarseMark> Marks => marks;

    /// <summary>Shows exactly these marks; an empty message clears every label.</summary>
    /// <param name="message">The newest message.</param>
    public void ShowMarks(CoarseMarks message)
    {
        marks = message.Marks ?? [];
        while (pool.Count < marks.Length)
        {
            var label = new Label3D
            {
                Name = $"Coarse{pool.Count}",
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FixedSize = true,
                NoDepthTest = true,
                PixelSize = 0.002f,
                OutlineSize = 8,
                Modulate = Colors.Orange,
                Visible = false,
            };
            AddChild(label);
            pool.Add(label);
        }

        for (var i = 0; i < pool.Count; i++)
        {
            pool[i].Visible = i < marks.Length;
            if (i < marks.Length)
            {
                pool[i].Text = $"something working, about {marks[i].DistanceMetres} m";
            }
        }
    }

    /// <summary>Keeps each label at its bearing from the own feet.</summary>
    /// <param name="feet">Where the own feet are drawn.</param>
    public void Refresh(Vector3 feet)
    {
        for (var i = 0; i < marks.Length && i < pool.Count; i++)
        {
            var (dx, dz) = CoarseLook.Offset(marks[i].BearingCentiDegrees);
            pool[i].Position = feet + new Vector3(dx, CoarseLook.HeightMetres, dz);
            pool[i].Visible = true;
        }
    }
}
