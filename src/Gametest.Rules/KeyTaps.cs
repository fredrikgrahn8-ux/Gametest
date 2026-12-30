namespace Gametest.Rules;

/// <summary>
/// The keys that are touched and not held. The state of a key is only read once a frame, and a touch of a tenth of a
/// second can begin and end between two reads when the frames are long; so each press is taken from its event, and stands
/// for the whole of the next frame. A key that no event told of, as a timeline's, is pressed when it is read as down and
/// was not before. Not thread-safe.
/// </summary>
public sealed class KeyTaps
{
    private readonly HashSet<string> wasDown = [];
    private HashSet<string> told = [];
    private HashSet<string> tapped = [];

    /// <summary>An event tells that a key went down.</summary>
    /// <param name="key">The key's name.</param>
    public void WentDown(string key) => told.Add(key);

    /// <summary>
    /// Whether an event since the last frame told of the key, asked before the next one by a key that must come after it. It is taken: the frame does not hear of it again, also when the key is still down there.
    /// </summary>
    /// <param name="key">The key's name.</param>
    public bool Takes(string key)
    {
        if (!told.Remove(key))
        {
            return false;
        }

        wasDown.Add(key);
        return true;
    }

    /// <summary>A new frame: what was told since the last one is for this one alone.</summary>
    public void NextFrame()
    {
        (tapped, told) = (told, tapped);
        told.Clear();
    }

    /// <summary>Whether the key is down in this frame, or was at some moment since the last.</summary>
    /// <param name="key">The key's name.</param>
    /// <param name="down">Whether it is read as down now.</param>
    public bool IsDown(string key, bool down) => down || tapped.Contains(key);

    /// <summary>Whether the key was pressed since the last frame. To be asked once a frame for each key.</summary>
    /// <param name="key">The key's name.</param>
    /// <param name="down">Whether it is read as down now.</param>
    public bool Pressed(string key, bool down)
    {
        var before = down ? !wasDown.Add(key) : wasDown.Remove(key);
        return tapped.Contains(key) || (down && !before);
    }
}
