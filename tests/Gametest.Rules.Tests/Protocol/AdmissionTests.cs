using System.Text;
using Gametest.Rules.Protocol;
using WireProtocol = Gametest.Rules.Protocol.Protocol;

namespace Gametest.Rules.Tests.Protocol;

public class AdmissionTests
{
    [Fact]
    public void TheRightVersionIsAccepted() =>
        Assert.Equal(AdmissionResult.Accept, Admission.Check(Admission.ConnectKey(WireProtocol.Version)));

    [Fact]
    public void AnotherVersionIsRefused()
    {
        var key = Admission.ConnectKey(WireProtocol.Version + 1);

        Assert.Equal(AdmissionResult.WrongVersion, Admission.Check(key));
        Assert.Equal(WireProtocol.Version + 1, Admission.ClientVersion(key));
    }

    [Fact]
    public void GarbageIsMalformed()
    {
        var valid = Admission.ConnectKey(WireProtocol.Version);

        Assert.Equal(AdmissionResult.Malformed, Admission.Check([]));
        Assert.Equal(AdmissionResult.Malformed, Admission.Check([1, 2, 3]));
        Assert.Equal(AdmissionResult.Malformed, Admission.Check(valid.AsSpan(0, valid.Length - 1)));
        Assert.Equal(AdmissionResult.Malformed, Admission.Check([.. valid, 0]));
        Assert.Equal(AdmissionResult.Malformed, Admission.Check(Admission.DiscoveryRequest()));
        Assert.Null(Admission.ClientVersion([1, 2, 3]));
    }

    [Fact]
    public void ADiscoveryRequestIsKnown() => Assert.True(Admission.IsDiscovery(Admission.DiscoveryRequest()));

    [Fact]
    public void OtherBytesAreNot()
    {
        Assert.False(Admission.IsDiscovery([]));
        Assert.False(Admission.IsDiscovery(Encoding.UTF8.GetBytes("hello")));
        Assert.False(Admission.IsDiscovery(Admission.ConnectKey(WireProtocol.Version)));
    }

    [Fact]
    public void AConnectKeyMayCarryThePlayersOwnKey()
    {
        byte[] own = [.. Enumerable.Range(1, Admission.PersonKeyLength).Select(i => (byte)i)];
        var key = Admission.ConnectKey(WireProtocol.Version, own);

        Assert.Equal(AdmissionResult.Accept, Admission.Check(key));
        Assert.Equal(own, Admission.PersonKey(key).ToArray());
        Assert.True(Admission.PersonKey(Admission.ConnectKey(WireProtocol.Version)).IsEmpty);
        Assert.True(Admission.PersonKey([1, 2, 3]).IsEmpty);
        Assert.Equal(AdmissionResult.Malformed, Admission.Check(key.AsSpan(0, key.Length - 1)));
        Assert.Equal(AdmissionResult.Malformed, Admission.Check([.. key, 0]));
        Assert.Throws<ArgumentException>(() => Admission.ConnectKey(WireProtocol.Version, new byte[5]));
    }
}
