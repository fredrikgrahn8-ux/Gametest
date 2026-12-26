namespace Gametest.Generators;

/// <summary>
/// A piece of the outpost as triangles, with what its shader needs to know at each point.
/// </summary>
/// <param name="Mesh">Its form, in metres from the outpost's middle.</param>
/// <param name="Along">Three numbers a point: the way that U goes, of length one.</param>
/// <param name="Laid">Two numbers a point: U and V, in metres on the surface.</param>
/// <param name="Weather">Two numbers a point: how high it is over the ground, and how far under the edge that water runs down from, in metres.</param>
/// <param name="Traits">Four bytes a point: what it is made of (<see cref="OutpostStuff"/>), its number of chance, how much it has been worn and which lamp it is lit with.</param>
public sealed record OutpostMesh(Mesh Mesh, float[] Along, float[] Laid, float[] Weather, byte[] Traits)
{
    /// <summary>How many triangles it has.</summary>
    public int Triangles => Mesh.Indices.Length / 3;
}
