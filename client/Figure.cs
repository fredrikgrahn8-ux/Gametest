using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Who stands there: today's figure, which is the match's too, or one of the two people of the bench. All have the same bones by Godot's humanoid
/// profile, so the same movements and holds fit them; what differs is in each one's own file of measures.
/// </summary>
/// <param name="Word">Its name on the bench and on the command line, and its file's.</param>
/// <param name="Body">The form with its skeleton.</param>
internal sealed record Figure(string Word, string Body)
{
    private const string Folder = "res://people/";

    private BodyMeasures? measures;

    private readonly Figure? size;

    /// <summary>The game's figure as it is.</summary>
    public static Figure Today { get; } = new("today", PlaceholderBody.BodyPath);

    /// <summary>All of them, today's first.</summary>
    public static IReadOnlyList<Figure> All { get; } = [Today, new("woman", Folder + "woman.glb"), new("man", Folder + "man.glb")];

    /// <summary>Who stands behind the outpost's counter. Nobody chooses her, so she is not among all of them; she has the woman's height and joints, and her clothes.</summary>
    public static Figure Seller { get; } = new("seller", Folder + "seller.glb") { Size = All[1] };

    /// <summary>The one whose clothes fit: this one, where they are cut for this one.</summary>
    public Figure Size
    {
        get => size ?? this;
        private init => size = value;
    }

    /// <summary>Whether it is one of the two people, with a face and an undersuit of its own.</summary>
    public bool IsPerson => this != Today;

    /// <summary>What the holds need to know of it, read once.</summary>
    public BodyMeasures Measures => measures ??= BodyMeasures.Read(Godot.FileAccess.GetFileAsString($"{Folder}{Word}.json"));

    /// <summary>The one with this name.</summary>
    /// <exception cref="FormatException">There is none.</exception>
    public static Figure Of(string word) => All.FirstOrDefault(f => f.Word == word) ?? throw new FormatException($"there is no figure '{word}'; there are {string.Join(", ", All.Select(f => f.Word))}");

    /// <summary>One of its own files, such as a picture.</summary>
    public string File(string end) => Folder + Word + end;
}
