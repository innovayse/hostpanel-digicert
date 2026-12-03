using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Infrastructure;

/// <summary>The endpoint that keeps the key on the API host, and the reading of a downloaded PEM bundle.</summary>
public sealed class DigiCertInfrastructureTests
{
    /// <summary>Only a record of the API host, over SSL, on the default or standard port, with a clean key gets an endpoint.</summary>
    [Fact]
    public void Endpoint_OnlyForTheApiHost()
    {
        var server = ProviderHarness.Server;

        Assert.NotNull(DigiCertEndpoint.TryCreate(server));
        Assert.NotNull(DigiCertEndpoint.TryCreate(server with { Hostname = "WWW.DIGICERT.COM", Port = 443 }));
        Assert.Null(DigiCertEndpoint.TryCreate(server with { Hostname = "evil.example.test" }));
        Assert.Null(DigiCertEndpoint.TryCreate(server with { Hostname = "www.digicert.com.example.test" }));
        Assert.Null(DigiCertEndpoint.TryCreate(server with { Port = 8443 }));
        Assert.Null(DigiCertEndpoint.TryCreate(server with { UseSsl = false }));
        Assert.Null(DigiCertEndpoint.TryCreate(server with { ApiToken = null }));
        Assert.Null(DigiCertEndpoint.TryCreate(server with { ApiToken = "key\r\nX-Other: 1" }));
    }

    /// <summary>The endpoint builds addresses below services/v2 and never prints the key.</summary>
    [Fact]
    public void Endpoint_ResolvesAndHidesTheKey()
    {
        var endpoint = DigiCertEndpoint.TryCreate(ProviderHarness.Server)!;

        Assert.Equal("https://www.digicert.com/services/v2/order/certificate/42", endpoint.Resolve(DigiCertPaths.Order(42), []).ToString());
        Assert.Equal("https://www.digicert.com/services/v2/order/alternate/a%2Fb", endpoint.Resolve(DigiCertPaths.Alternate("a/b"), []).AbsoluteUri);
        Assert.DoesNotContain(ProviderHarness.ApiKey, endpoint.ToString(), StringComparison.Ordinal);
    }

    /// <summary>A bundle is read whatever the order of its blocks.</summary>
    [Fact]
    public void PemBundle_FindsTheLeafInAnyOrder()
    {
        var forward = DigiCertPemBundle.TryRead(TestCertificates.LeafPem + "\n" + TestCertificates.IntermediatePem);
        var backward = DigiCertPemBundle.TryRead(TestCertificates.NoRootBundle);

        Assert.NotNull(forward);
        Assert.Equal(forward, backward);
        Assert.Equal(TestCertificates.LeafSerial, forward.SerialNumber);
    }

    /// <summary>A bundle that holds a key, holds no certificate, or holds two leaves is refused.</summary>
    [Fact]
    public void PemBundle_RefusesKeysAndMalformedText()
    {
        Assert.Null(DigiCertPemBundle.TryRead(TestCertificates.NoRootBundle + "\n-----BEGIN EC PRIVATE KEY-----\nAAAA\n-----END EC PRIVATE KEY-----\n"));
        Assert.Null(DigiCertPemBundle.TryRead("{\"errors\":[]}"));
        Assert.Null(DigiCertPemBundle.TryRead("-----BEGIN CERTIFICATE-----\nbm90IGEgY2VydA==\n-----END CERTIFICATE-----\n"));
        Assert.Null(DigiCertPemBundle.TryRead(TestCertificates.LeafPem + TestCertificates.LeafPem));
    }
}
