using System.Globalization;

namespace Gametest.Rules;

/// <summary>
/// The client's own command-line arguments (Godot passes them after <c>--</c>): the test-match slot, the
/// cluster's address, the smoke flag (and how long a smoke client stays), the renderer-measurement flag and
/// the timeline file a client plays. Unknown arguments are ignored.
/// </summary>
public sealed record ClientOptions(int? TestMatchSlot, string? Address, bool Smoke, bool MeasureRenderer, string? Timeline = null, int SmokeSeconds = ClientOptions.DefaultSmokeSeconds)
{
    public const int DefaultSmokeSeconds = 10;
    private const int MaxSmokeSeconds = 600;
    private const string TimelinePrefix = "--timeline=";
    private const string SmokeSecondsPrefix = "--smoke-seconds=";
    private const string SlotPrefix = "--test-match-slot=";
    private const string AddressPrefix = "--address=";
    private const string SmokeFlag = "--smoke";
    private const string MeasureRendererFlag = "--measure-renderer";

    public static ClientOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        int? slot = null;
        string? address = null;
        var smoke = false;
        var measureRenderer = false;
        string? timeline = null;
        var smokeSeconds = DefaultSmokeSeconds;
        foreach (var arg in args)
        {
            if (arg.StartsWith(SlotPrefix, StringComparison.Ordinal))
            {
                slot = int.TryParse(arg.AsSpan(SlotPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is 1 or 2
                    ? n
                    : null;
            }
            else if (arg.StartsWith(AddressPrefix, StringComparison.Ordinal))
            {
                var value = arg[AddressPrefix.Length..].Trim();
                address = value.Length > 0 ? value : null;
            }
            else if (arg.StartsWith(TimelinePrefix, StringComparison.Ordinal))
            {
                var value = arg[TimelinePrefix.Length..].Trim();
                timeline = value.Length > 0 ? value : null;
            }
            else if (arg.StartsWith(SmokeSecondsPrefix, StringComparison.Ordinal))
            {
                smokeSeconds = int.TryParse(arg.AsSpan(SmokeSecondsPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var s)
                    && s is >= 1 and <= MaxSmokeSeconds
                    ? s
                    : DefaultSmokeSeconds;
            }
            else if (arg == SmokeFlag)
            {
                smoke = true;
            }
            else if (arg == MeasureRendererFlag)
            {
                measureRenderer = true;
            }
        }

        return new ClientOptions(slot, address, smoke, measureRenderer, timeline, smokeSeconds);
    }
}
