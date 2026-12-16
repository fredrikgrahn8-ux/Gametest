using System.Net;

namespace Gametest.Rules.Tests;

public class AddressPreferenceTests
{
    [Theory]
    [InlineData("192.168.50.55", "fe80::1%12")]
    [InlineData("192.168.50.55", "2001:db8::5")]
    [InlineData("::ffff:192.168.50.55", "fe80::1%12")]
    [InlineData("2001:db8::5", "fe80::1%12")]
    public void TheFirstIsPreferredInEitherOrder(string better, string worse)
    {
        var (b, w) = (IPAddress.Parse(better), IPAddress.Parse(worse));
        Assert.True(AddressPreference.IsBetter(b, w));
        Assert.False(AddressPreference.IsBetter(w, b));
    }

    [Fact]
    public void TwoIPv4AddressesAreEqualSoTheFirstStays() =>
        Assert.False(AddressPreference.IsBetter(IPAddress.Parse("10.0.0.2"), IPAddress.Parse("10.0.0.3")));

    [Theory]
    [InlineData("10.0.0.2", true)]
    [InlineData("::ffff:10.0.0.2", true)]
    [InlineData("2001:db8::5", false)]
    [InlineData("fe80::1%12", false)]
    public void OnlyIPv4IsBestAtOnce(string address, bool best) =>
        Assert.Equal(best, AddressPreference.IsBest(IPAddress.Parse(address)));
}
