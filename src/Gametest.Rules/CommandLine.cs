using System.Globalization;

namespace Gametest.Rules;

/// <summary>
/// The client's own command-line arguments (Godot passes them after <c>--</c>): the test-match slot, the
/// cluster's address and the smoke flag. Unknown arguments are ignored.
/// </summary>
public sealed record ClientOptions(int? TestMatchSlot, string? Address, bool Smoke)
{
    private const string SlotPrefix = "--test-match-slot=";
    private const string AddressPrefix = "--address=";
    private const string SmokeFlag = "--smoke";

    public static ClientOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        int? slot = null;
        string? address = null;
        var smoke = false;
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
            else if (arg == SmokeFlag)
            {
                smoke = true;
            }
        }

        return new ClientOptions(slot, address, smoke);
    }
}
