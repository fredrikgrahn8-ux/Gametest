using Gametest.Rules.Protocol;
using Godot;
using FileAccess = Godot.FileAccess;

namespace Gametest.Client.Net;

/// <summary>
/// The window's own key, by which the gateway knows it for the same player when it is closed and opened again. Made once
/// for each window of a test match, from the system's random source, and kept in the user's own folder. It is a secret:
/// it goes to the gateway and nowhere else, and is never printed.
/// </summary>
public static class PersonKey
{
    /// <summary>The key of a window, made now if there is none.</summary>
    /// <param name="slot">The window of a test match, or null for a single one.</param>
    /// <returns>The key; empty when the user's folder cannot be written, and then each start is a new player.</returns>
    public static byte[] Of(int? slot)
    {
        var path = FormattableString.Invariant($"user://person-{slot ?? 0}.key");
        if (FileAccess.FileExists(path) && FileAccess.GetFileAsBytes(path) is { Length: Admission.PersonKeyLength } kept)
        {
            return kept;
        }

        var key = System.Security.Cryptography.RandomNumberGenerator.GetBytes(Admission.PersonKeyLength);
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PrintErr($"match: this window's key could not be kept ({FileAccess.GetOpenError()}); it is a new player each time");
            return [];
        }

        file.StoreBuffer(key);
        return key;
    }
}
