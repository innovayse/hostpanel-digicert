using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Application;

/// <summary>
/// DigiCert CertCentral as a Hostpanel certificate plugin (<see cref="IProvisioningCertificatePlugin"/>). One instance
/// serves every CertCentral account: each call carries its server record, whose API token is the CertCentral API key sent
/// in the <c>X-DC-DEVKEY</c> header to <c>www.digicert.com</c> and nowhere else. The provisioning reference of a
/// certificate is its CertCentral order id.
/// </summary>
/// <remarks>
/// An order is keyed by the host's service reference, sent as the order's <c>alternative_order_id</c> and looked up
/// before every order and renewal, so a retry never buys a second certificate. Only the CSR is sent; the plugin has no
/// way to accept a private key and refuses a CSR text that holds one. A refusal of CertCentral is an outcome decided
/// from its HTTP status and error code alone; an answer that leaves the outcome unknown (an API that cannot be reached,
/// a rate limit, a server error, a status word the plugin does not know) is thrown, so the host retries and never reports
/// a certificate issued on a guess.
/// </remarks>
public sealed class DigiCertProvisioningProvider : ProvisioningProviderBase, IProvisioningCertificatePlugin
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "digicert";

    /// <summary>The host's transport, the only way the plugin reaches CertCentral.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The clock the deadline of a call is measured on.</summary>
    private readonly TimeProvider _time;

    /// <summary>The catalogue and the connection test.</summary>
    private readonly DigiCertCatalogOperations _catalog;

    /// <summary>Order, find, renew and reissue.</summary>
    private readonly DigiCertOrderOperations _orders;

    /// <summary>Status, download, cancel and revoke.</summary>
    private readonly DigiCertCertificateOperations _certificates;

    /// <summary>Initializes the provider; called by the plugin activator through its one public constructor.</summary>
    /// <param name="configuration">The configuration the host composed for this plugin; it holds no account data.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every request is sent on.</param>
    /// <param name="store">The host's plugin-wide store, where revoke requests waiting for approval are remembered.</param>
    public DigiCertProvisioningProvider(
        IConfiguration configuration,
        ILogger<DigiCertProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store)
        : this(configuration, logger, transport, store, TimeProvider.System)
    {
    }

    /// <summary>Test seam: initializes the provider with a clock the test controls. Internal, so the activator never sees it.</summary>
    /// <param name="configuration">The configuration the host composed for this plugin.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport.</param>
    /// <param name="store">The host's plugin-wide store.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    internal DigiCertProvisioningProvider(
        IConfiguration configuration,
        ILogger<DigiCertProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        _transport = transport;
        _time = time;
        var states = new DigiCertStateReader(logger);
        _catalog = new DigiCertCatalogOperations(logger);
        _orders = new DigiCertOrderOperations(logger, states);
        _certificates = new DigiCertCertificateOperations(logger, states, new DigiCertMarkStore(store));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>> ListProductsAsync(CertificateCatalogContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<IReadOnlyList<CertificateProduct>>(), api => _catalog.ListAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> OrderAsync(CertificateOrderContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _orders.OrderAsync(api, context, null, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> FindOrderAsync(CertificateFindContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _orders.FindAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> GetStatusAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _certificates.StatusAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IssuedCertificate, PanelRefusalReason>> DownloadAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<IssuedCertificate>(), api => _certificates.DownloadAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> ReissueAsync(CertificateReissueContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _orders.ReissueAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> RenewAsync(CertificateRenewContext context, CancellationToken ct)
    {
        if (DigiCertOrderReference.TryParseOrderId(context.PreviousProvisioningRef) is not { } previous)
        {
            return Task.FromResult(ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound());
        }

        return OnAccountAsync(context.Order.Server, Denied<CertificateOrderState>(), api => _orders.OrderAsync(api, context.Order, previous, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> CancelAsync(CertificateActionContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _certificates.CancelAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> RevokeAsync(CertificateActionContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _certificates.RevokeAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestServerConnectionAsync(PanelTestConnectionContext context, CancellationToken ct)
    {
        return OnAccountAsync(
            context.Server,
            PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured),
            api => _catalog.TestConnectionAsync(api, ct));
    }

    /// <summary>Builds the answer of an operation without a value when the saved server cannot be called.</summary>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static PanelActionResult DeniedAction()
    {
        return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>Builds the answer of an operation with a value when the saved server cannot be called.</summary>
    /// <typeparam name="T">The kind of value.</typeparam>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static ValueResult<T, PanelRefusalReason> Denied<T>()
        where T : class
    {
        return ValueResult<T, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>Runs an operation against the account a saved server points to.</summary>
    /// <typeparam name="TResult">The kind of answer.</typeparam>
    /// <param name="server">The server record the host saved.</param>
    /// <param name="unusable">The answer when the record cannot be called (no key, no SSL, another host or port). Nothing is sent then.</param>
    /// <param name="run">The operation.</param>
    /// <returns>The answer of the operation, or <paramref name="unusable"/>.</returns>
    private Task<TResult> OnAccountAsync<TResult>(PanelServerConnection server, TResult unusable, Func<IDigiCertApi, Task<TResult>> run)
    {
        var endpoint = DigiCertEndpoint.TryCreate(server);
        return endpoint is null
            ? Task.FromResult(unusable)
            : run(new DigiCertApiClient(_transport.CreateClient(), endpoint, _time, Logger, DigiCertLimits.Default));
    }
}
