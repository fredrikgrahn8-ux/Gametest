namespace Gametest.Generators;

/// <summary>
/// Which cells of a grid are to be there round somebody who walks: those that come within a reach, the nearest first, and each until it is a little farther off than that, so that one who walks to and fro does not have
/// them made again and again.
/// </summary>
/// <param name="side">The side of a cell, in metres.</param>
/// <param name="reach">So near the nearest of a cell has to be for it to be wanted.</param>
public sealed class LandCells(double side, double reach)
{
    private readonly double keeps = reach + side;
    private readonly HashSet<(int East, int North)> there = [];
    private readonly HashSet<(int East, int North)> made = [];

    /// <summary>The cells that are there, or on their way.</summary>
    public IReadOnlyCollection<(int East, int North)> There => there;

    /// <summary>Somebody is now at this place.</summary>
    /// <returns>The cells that are to be made, the nearest first; and those that are to go.</returns>
    public (IReadOnlyList<(int East, int North)> Come, IReadOnlyList<(int East, int North)> Go) Follow(double x, double z)
    {
        var go = there.Where(c => Away(c, x, z) > keeps).ToArray();
        there.ExceptWith(go);
        made.ExceptWith(go);
        var (east, north, half) = ((int)Math.Floor(x / side), (int)Math.Floor(z / side), (int)Math.Ceiling(reach / side));
        var come = new List<(double Away, (int East, int North) Cell)>();
        for (var i = east - half; i <= east + half; i++)
        {
            for (var k = north - half; k <= north + half; k++)
            {
                var away = Away((i, k), x, z);
                if (away <= reach && there.Add((i, k)))
                {
                    come.Add((away, (i, k)));
                }
            }
        }

        return ([.. come.OrderBy(c => c.Away).ThenBy(c => c.Cell).Select(c => c.Cell)], go);
    }

    /// <summary>
    /// What is in a cell has been made. A cell that was left and came back while it was being made is made twice; both times it is the same, and the second is of no use.
    /// </summary>
    /// <returns>Whether it is to be put there: no when the cell has been left meanwhile, or has been given it already.</returns>
    public bool Take((int East, int North) cell) => there.Contains(cell) && made.Add(cell);

    /// <summary>All of them are gone.</summary>
    public void Forget()
    {
        there.Clear();
        made.Clear();
    }

    /// <summary>How far it is from a place to the nearest of a cell.</summary>
    internal double Away((int East, int North) cell, double x, double z)
    {
        var (dx, dz) = (Math.Max(Math.Max((cell.East * side) - x, x - ((cell.East + 1) * side)), 0), Math.Max(Math.Max((cell.North * side) - z, z - ((cell.North + 1) * side)), 0));
        return Math.Sqrt((dx * dx) + (dz * dz));
    }
}
