namespace Gametest.Generators;

/// <summary>One named part of a built form: its own closed mesh.</summary>
public sealed record Part(string Name, Mesh Mesh);
