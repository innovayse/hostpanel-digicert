using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.DigiCert.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

/// <summary>The provider wired to the fake CertCentral, a recording logger, an in-memory store and a fake clock, with builders for its inputs.</summary>
internal sealed class ProviderHarness
{
    /// <summary>The synthetic API key of the test account.</summary>
    public const string ApiKey = "test-devkey-7f3a9c";

    /// <summary>The service reference of the test order.</summary>
    public const string ServiceReference = "svc-0042-a";

    /// <summary>The synthetic approver address.</summary>
    public const string Approver = "admin@example.test";

    /// <summary>Initializes the harness.</summary>
    public ProviderHarness()
    {
        Transport = new FakePanelTransport(DigiCert);
        Provider = new DigiCertProvisioningProvider(
            new ConfigurationBuilder().Build(),
            Logger,
            Transport,
            Store,
            new FakeTimeProvider(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)));
    }

    /// <summary>Gets the fake CertCentral.</summary>
    public FakeDigiCert DigiCert { get; } = new();

    /// <summary>Gets the transport the provider sends on.</summary>
    public FakePanelTransport Transport { get; }

    /// <summary>Gets the logger the provider writes to.</summary>
    public RecordingLogger<DigiCertProvisioningProvider> Logger { get; } = new();

    /// <summary>Gets the plugin store.</summary>
    public InMemoryPluginStore Store { get; } = new();

    /// <summary>Gets the provider under test.</summary>
    public DigiCertProvisioningProvider Provider { get; }

    /// <summary>Gets the saved server record of the test account.</summary>
    public static PanelServerConnection Server { get; } =
        new(1, "DigiCert", "www.digicert.com", null, null, true, null, null, ApiKey);

    /// <summary>Builds a DV order validated by HTTP file.</summary>
    /// <param name="serviceReference">The service reference.</param>
    /// <param name="productId">The product id.</param>
    /// <param name="termMonths">The term.</param>
    /// <returns>The context.</returns>
    public static CertificateOrderContext Order(string serviceReference = ServiceReference, string productId = DigiCertSamples.DvProduct, int termMonths = 12)
    {
        return new CertificateOrderContext(
            Server,
            new PanelService(42, null),
            serviceReference,
            new PanelClientRef("client-7", "client@example.test", "Client Seven"),
            productId,
            termMonths,
            TestCertificates.Csr(),
            TestCertificates.CommonName,
            [],
            new CertificateDcvChoice(CertificateDcvMethod.Http, null),
            null);
    }

    /// <summary>Builds an OV order validated by e-mail, with an organization.</summary>
    /// <returns>The context.</returns>
    public static CertificateOrderContext OrganizationOrder()
    {
        return Order(productId: DigiCertSamples.OvProduct) with
        {
            Sans = ["www.shop.example.test"],
            Dcv = new CertificateDcvChoice(CertificateDcvMethod.Email, Approver),
            Organization = new CertificateOrganizationContact(
                "Example Test Ltd",
                "1 Test Street",
                "Testville",
                "Test Region",
                "00000",
                "AM",
                "+000 0000 0001",
                "Jane Q Tester",
                "jane@example.test",
                "+000 0000 0002"),
        };
    }

    /// <summary>Builds the account context of an order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext On(FakeOrder order)
    {
        return new PanelAccountContext(Server, new PanelService(42, order.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>Builds the cancel or revoke context of an order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The context.</returns>
    public static CertificateActionContext Action(FakeOrder order)
    {
        return new CertificateActionContext(Server, On(order).Service, "service terminated");
    }

    /// <summary>Builds a reissue of an order with a fresh CSR.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The context.</returns>
    public static CertificateReissueContext Reissue(FakeOrder order)
    {
        return new CertificateReissueContext(
            Server,
            On(order).Service,
            TestCertificates.Csr(),
            TestCertificates.CommonName,
            [],
            new CertificateDcvChoice(CertificateDcvMethod.Cname, null));
    }

    /// <summary>Gets every text that left the plugin towards the host or a log: the log lines.</summary>
    /// <returns>The texts.</returns>
    public IEnumerable<string> LoggedText()
    {
        return Logger.Lines;
    }
}
