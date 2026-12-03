using System.Net;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Application;

/// <summary>The product catalogue with prices, and the connection test.</summary>
public sealed class DigiCertCatalogTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>The TLS products are listed with level, coverage, terms and the shortest term price; code signing is not.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ListProducts_ListsTheTlsProductsWithPrices()
    {
        var result = await Harness.Provider.ListProductsAsync(new CertificateCatalogContext(ProviderHarness.Server), CancellationToken.None);

        var products = result.Value!.ToDictionary(product => product.Id);
        Assert.DoesNotContain(DigiCertSamples.CodeSigningProduct, products.Keys);
        var dv = products[DigiCertSamples.DvProduct];
        Assert.Equal(CertificateValidationLevel.Domain, dv.ValidationLevel);
        Assert.Equal(CertificateCoverage.Single, dv.Coverage);
        Assert.Equal(0, dv.MaxSans);
        Assert.Equal(new[] { 12, 24, 36 }, dv.TermsMonths);
        Assert.Equal(198m, dv.Cost);
        Assert.Equal("USD", dv.Currency);
        var wildcard = products[DigiCertSamples.WildcardProduct];
        Assert.Equal(CertificateCoverage.Wildcard, wildcard.Coverage);
        Assert.Null(wildcard.Cost);
        Assert.Null(wildcard.Currency);
        var ov = products[DigiCertSamples.OvProduct];
        Assert.Equal(CertificateValidationLevel.Organization, ov.ValidationLevel);
        Assert.Equal(CertificateCoverage.MultiDomain, ov.Coverage);
        Assert.Equal(250, ov.MaxSans);
        Assert.Equal(175m, ov.Cost);
    }

    /// <summary>A key that may not read the price list still lists the products, without a cost.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ListProducts_WhenPricesAreRefused_ListsWithoutCost()
    {
        Harness.DigiCert.RefusePricing = true;

        var result = await Harness.Provider.ListProductsAsync(new CertificateCatalogContext(ProviderHarness.Server), CancellationToken.None);

        Assert.Equal(3, result.Value!.Count);
        Assert.All(result.Value, product => Assert.Null(product.Cost));
    }

    /// <summary>The connection test reads the key's user and answers Connected.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_ValidKey_IsConnected()
    {
        var result = await Harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Get, "user/me"));
    }

    /// <summary>A key CertCentral rejects is AuthenticationFailed.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_RejectedKey_IsAuthenticationFailed()
    {
        Harness.DigiCert.Script(HttpStatusCode.Unauthorized, DigiCertSamples.Error("invalid_api_key"));

        var result = await Harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>An API that cannot be reached is Unreachable, not an exception.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_Unreachable_IsUnreachable()
    {
        Harness.DigiCert.Unreachable = true;

        var result = await Harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }

    /// <summary>A server record that names another host gets nothing sent and answers NotConfigured or AccessDenied.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task AnotherHost_SendsNothing()
    {
        var elsewhere = ProviderHarness.Server with { Hostname = "api.example.test" };

        var test = await Harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(elsewhere), CancellationToken.None);
        var list = await Harness.Provider.ListProductsAsync(new CertificateCatalogContext(elsewhere), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, test.Outcome);
        Assert.Equal(PanelRefusalReason.AccessDenied, list.Reason);
        Assert.Empty(Harness.DigiCert.Requests);
        Assert.Equal(0, Harness.Transport.ClientsCreated);
    }
}
