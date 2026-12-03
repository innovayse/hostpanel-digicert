using System.Net;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Application;

/// <summary>
/// The promises of <see cref="IProvisioningCertificatePlugin"/> that the compiler cannot see, checked with the SDK's own
/// <see cref="CertificateContract"/> against the fake CertCentral.
/// </summary>
public sealed class DigiCertContractTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>A repeated order buys once and answers the same reference every time.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Order_Repeated_BuysOnceAndKeepsTheReference()
    {
        var first = await CertificateContract.AssertOrderIsIdempotentAsync(Harness.Provider, ProviderHarness.Order(), 3, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Post, "order/certificate/"));
        var order = Assert.Single(Harness.DigiCert.Orders.Values);
        Assert.Equal(DigiCertOrderReference.ToProvisioningRef(order.Id), first.Value!.ProvisioningRef);
    }

    /// <summary>A repeated renewal buys one new order linked to the old one.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Renew_Repeated_BuysOnceAndLinksTheOldOrder()
    {
        var previous = Harness.DigiCert.AddOrder("issued");
        var renewal = new CertificateRenewContext(ProviderHarness.Order("svc-0042-b"), DigiCertOrderReference.ToProvisioningRef(previous.Id));

        var first = await CertificateContract.AssertRenewIsIdempotentAsync(Harness.Provider, renewal, 3, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Post, "order/certificate/"));
        var created = Harness.DigiCert.Orders.Values.Single(order => order.Id != previous.Id);
        Assert.Equal(previous.Id, created.RenewalOfOrderId);
    }

    /// <summary>An order is found again by its service reference.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task FindOrder_AfterAnOrder_FindsItByTheServiceReference()
    {
        await CertificateContract.AssertOrderIsFoundByServiceReferenceAsync(Harness.Provider, ProviderHarness.Order(), CancellationToken.None);
    }

    /// <summary>An unknown reference and an unknown order are NotFound for every read and for a cancel.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task UnknownOrder_IsNotFoundEverywhere()
    {
        await CertificateContract.AssertUnknownOrderIsNotFoundAsync(
            Harness.Provider,
            ProviderHarness.Server,
            "svc-never-ordered",
            new PanelService(9, "999999"),
            CancellationToken.None);
    }

    /// <summary>A repeated cancel of a pending order cancels once and then answers AlreadyApplied.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Cancel_Repeated_CancelsOnce()
    {
        var order = Harness.DigiCert.AddOrder("pending");

        var first = await CertificateContract.AssertCancelIsIdempotentAsync(Harness.Provider, ProviderHarness.Action(order), 3, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal("canceled", order.Status);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Put, $"order/certificate/{order.Id}/status"));
    }

    /// <summary>
    /// A repeated revoke of an issued certificate matches the manifest: it declares <c>certificateRevoke</c>, so the
    /// certificate is revoked once and every repeat answers AlreadyApplied.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Revoke_Repeated_MatchesTheManifestAndRevokesOnce()
    {
        var order = Harness.DigiCert.AddOrder("issued");

        await CertificateContract.AssertRevokeMatchesCapabilityAsync(Harness.Provider, ProviderHarness.Action(order), RevokeDeclared(), 3, CancellationToken.None);

        Assert.Equal("revoked", order.Status);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Put, $"certificate/{order.CertificateId}/revoke"));
    }

    /// <summary>A repeated revoke that CertCentral turns into an approval request files one request and stays Pending.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Revoke_WhenApprovalIsNeeded_FilesOneRequestAndStaysPending()
    {
        var order = Harness.DigiCert.AddOrder("issued");
        Harness.DigiCert.RevokeStatus = HttpStatusCode.Created;

        await CertificateContract.AssertRevokeMatchesCapabilityAsync(Harness.Provider, ProviderHarness.Action(order), RevokeDeclared(), 3, CancellationToken.None);

        var repeat = await Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None);
        Assert.Equal(PanelOperationOutcome.Pending, repeat.Outcome);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Put, $"certificate/{order.CertificateId}/revoke"));
    }

    /// <summary>Tells whether the shipped manifest declares the revoke capability.</summary>
    /// <returns><see langword="true"/> when <c>plugin.json</c> lists <c>certificateRevoke</c>.</returns>
    private static bool RevokeDeclared()
    {
        using var manifest = RepositoryFiles.ReadManifest();
        return manifest.RootElement.GetProperty("capabilities").EnumerateArray()
            .Any(capability => capability.GetString() == PluginCapabilities.CertificateRevoke);
    }

    /// <summary>The catalogue is well formed.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Catalog_IsWellFormed()
    {
        var products = await CertificateContract.AssertCatalogIsWellFormedAsync(Harness.Provider, new CertificateCatalogContext(ProviderHarness.Server), CancellationToken.None);

        Assert.Equal(3, products.Count);
    }

    /// <summary>The download of an issued certificate is well formed and holds no key.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Download_OfAnIssuedCertificate_IsWellFormed()
    {
        var order = Harness.DigiCert.AddOrder("issued");

        var certificate = await CertificateContract.AssertDownloadIsWellFormedAsync(Harness.Provider, ProviderHarness.On(order), CancellationToken.None);

        Assert.Equal(TestCertificates.LeafSerial, certificate.SerialNumber);
    }

    /// <summary>A download before issuance is refused with NotIssuedYet.</summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Download_BeforeIssue_IsRefused()
    {
        var order = Harness.DigiCert.AddOrder("pending");

        await CertificateContract.AssertDownloadBeforeIssueIsRefusedAsync(Harness.Provider, ProviderHarness.On(order), CancellationToken.None);
    }

    /// <summary>The printed contexts hide the CSR, the approver and the organization contact.</summary>
    [Fact]
    public void Contexts_HidePersonalData()
    {
        CertificateContract.AssertContextsHidePersonalData(ProviderHarness.OrganizationOrder());
    }
}
