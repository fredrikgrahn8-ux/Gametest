using Godot;

namespace Gametest.Client;

/// <summary>
/// The match's people in the bench's work suit, while the highland is shown: only what they are drawn with is changed, and not how they stand or move, and it is given back. A figure that is no longer the one that the suit is
/// cut for is left as it is.
/// </summary>
internal sealed class LandClothes
{
    private readonly Dictionary<Node, List<(MeshInstance3D Part, Mesh Mesh, Material? Material)>> before = [];
    private bool isCutForThem = true;

    /// <summary>Dresses those who have come since, and forgets those who have gone.</summary>
    public void Dress(IEnumerable<Node3D> people)
    {
        if (!isCutForThem)
        {
            return;
        }

        foreach (var gone in before.Keys.Where(p => !GodotObject.IsInstanceValid(p)).ToArray())
        {
            before.Remove(gone);
        }

        foreach (var one in people.Where(p => !before.ContainsKey(p)))
        {
            var body = one.GetNodeOrNull<PlaceholderBody>("Body");
            var parts = body?.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().Select(m => (m, m.Mesh, m.MaterialOverride)).ToList() ?? [];
            try
            {
                if (body is not null)
                {
                    WorkSuit.Dress(body);
                    before[one] = parts!;
                }
            }
            catch (InvalidOperationException)
            {
                // It is another body than the suit is cut for.
                isCutForThem = false;
                return;
            }
        }
    }

    /// <summary>All of them are as they were.</summary>
    public void Undress()
    {
        foreach (var (part, mesh, material) in before.Where(p => GodotObject.IsInstanceValid(p.Key)).SelectMany(p => p.Value))
        {
            (part.Mesh, part.MaterialOverride) = (mesh, material);
        }

        before.Clear();
    }
}
