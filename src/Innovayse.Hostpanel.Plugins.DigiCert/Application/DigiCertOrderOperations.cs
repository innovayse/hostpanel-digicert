using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Application;

/// <summary>
/// Order, find, renew and reissue. An order is keyed by the host's service reference, sent to CertCentral as the
/// <c>alternative_order_id</c> (<see cref="DigiCertOrderReference"/>): every order and renewal first looks that key up,
/// and an order found under it is answered <see cref="PanelOperationOutcome.AlreadyApplied"/> and never bought again.
/// When the answer to the purchase itself is lost, the call throws, the host retries, and the lookup finds the order.
/// </summary>
internal sealed class DigiCertOrderOperations
{
    /// <summary>Structured logger; it receives order ids, product ids and vendor codes only.</summary>
    private readonly ILogger _logger;

    /// <summary>Reads the state of an order that was found.</summary>
    private readonly DigiCertStateReader _states;

    /// <summary>Initializes the operations.</summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="states">Reads the state of an order.</param>
    public DigiCertOrderOperations(ILogger logger, DigiCertStateReader states)
    {
        _logger = logger;
        _states = states;
    }

    /// <summary>Places an order, or answers the one already placed under the service reference.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="context">The order.</param>
    /// <param name="renewalOfOrderId">The order this one renews, or <see langword="null"/> for a new order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the new order, <c>AlreadyApplied</c> with the earlier one, or <c>Refused</c>.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown; the host retries and the lookup decides.</exception>
    public async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> OrderAsync(
        IDigiCertApi api,
        CertificateOrderContext context,
        long? renewalOfOrderId,
        CancellationToken ct)
    {
        var alternativeOrderId = DigiCertOrderReference.AlternativeOrderId(context.ServiceReference);
        var earlier = await FindAsync(api, alternativeOrderId, ct);
        if (earlier.Outcome != PanelOperationOutcome.NotFound)
        {
            return earlier.Value is { } state
                ? ValueResult<CertificateOrderState, PanelRefusalReason>.AlreadyDone(state)
                : earlier;
        }

        var refusal = Check(context, alternativeOrderId, renewalOfOrderId, out var order);
        if (refusal is not null || order is null)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(refusal ?? PanelRefusalReason.Other);
        }

        var placed = await api.PlaceOrderAsync(order, ct);
        if (placed.Value is not { } created)
        {
            var failure = DigiCertStateReader.Failure(placed.Failure);
            _logger.LogWarning("DigiCert refused an order for product {ProductId} ({Code}).", order.ProductId, failure.Code);

            // A missing resource on a purchase can only be the product: the order does not exist yet.
            return failure.Kind == DigiCertFailureKind.NotFound
                ? ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(PanelRefusalReason.ProductUnknown)
                : DigiCertOutcomes.Value<CertificateOrderState>(failure);
        }

        _logger.LogInformation("DigiCert order {OrderId} placed for product {ProductId}.", created.OrderId, order.ProductId);

        // The state is not read back here: a failed read after a purchase would throw and make the host think nothing
        // was bought. The host polls the status next.
        var reference = DigiCertOrderReference.ToProvisioningRef(created.OrderId);
        return ValueResult<CertificateOrderState, PanelRefusalReason>.Done(new CertificateOrderState(reference, CertificateStatus.Pending, []));
    }

    /// <summary>Finds the order placed under a service reference.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="context">The reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the order, <c>NotFound</c>, or <c>Refused</c>.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> FindAsync(
        IDigiCertApi api,
        CertificateFindContext context,
        CancellationToken ct)
    {
        return FindAsync(api, DigiCertOrderReference.AlternativeOrderId(context.ServiceReference), ct);
    }

    /// <summary>Reissues the certificate of an issued order with a new CSR.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="context">The reissue.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the order, <c>NotFound</c>, or <c>Refused</c> (<see cref="PanelRefusalReason.NotIssuedYet"/>, <see cref="PanelRefusalReason.CsrInvalid"/> among others).</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> ReissueAsync(
        IDigiCertApi api,
        CertificateReissueContext context,
        CancellationToken ct)
    {
        if (DigiCertOrderReference.TryParseOrderId(context.Service.ProvisioningRef) is not { } orderId)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound();
        }

        var order = await api.GetOrderAsync(orderId, ct);
        if (order.Value is not { } found)
        {
            return DigiCertOutcomes.Value<CertificateOrderState>(DigiCertStateReader.Failure(order.Failure));
        }

        if (found.Status != DigiCertOrderStatuses.Issued)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(PanelRefusalReason.NotIssuedYet);
        }

        if (DigiCertCsr.TryFlatten(context.CsrPem) is not { } csr)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(PanelRefusalReason.CsrInvalid);
        }

        var reissue = new DigiCertReissue(orderId, csr, context.CommonName, context.Sans, DigiCertDcvMethods.ToWire(context.Dcv.Method));
        var placed = await api.ReissueAsync(reissue, ct);
        if (placed.Value is null)
        {
            var failure = DigiCertStateReader.Failure(placed.Failure);
            _logger.LogWarning("DigiCert refused a reissue of order {OrderId} ({Code}).", orderId, failure.Code);
            return DigiCertOutcomes.Value<CertificateOrderState>(failure);
        }

        _logger.LogInformation("DigiCert order {OrderId} reissue requested.", orderId);
        var reference = DigiCertOrderReference.ToProvisioningRef(orderId);
        return ValueResult<CertificateOrderState, PanelRefusalReason>.Done(new CertificateOrderState(reference, CertificateStatus.Validating, []));
    }

    /// <summary>Finds the order placed under an alternative order id. When more than one is found, the first placed wins.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="alternativeOrderId">The alternative order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the order, <c>NotFound</c>, or <c>Refused</c>.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    private async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> FindAsync(
        IDigiCertApi api,
        string alternativeOrderId,
        CancellationToken ct)
    {
        var ids = await api.FindOrderIdsAsync(alternativeOrderId, ct);
        if (ids.Value is not { } found)
        {
            return DigiCertOutcomes.Value<CertificateOrderState>(DigiCertStateReader.Failure(ids.Failure));
        }

        if (found.Count == 0)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound();
        }

        if (found.Count > 1)
        {
            _logger.LogWarning("DigiCert holds {Count} orders under one service reference; the first, {OrderId}, is used.", found.Count, found[0]);
        }

        var state = await _states.ReadAsync(api, found[0], ct);

        // The lookup listed the order, so a read that says it is missing leaves the outcome unknown rather than absent.
        return state.Outcome == PanelOperationOutcome.NotFound
            ? throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, "get order", "a listed order could not be read")
            : state;
    }

    /// <summary>Checks an order and puts it in CertCentral's terms.</summary>
    /// <param name="context">The order.</param>
    /// <param name="alternativeOrderId">The alternative order id.</param>
    /// <param name="renewalOfOrderId">The order renewed, or <see langword="null"/>.</param>
    /// <param name="order">The order in CertCentral terms, or <see langword="null"/> when it is refused.</param>
    /// <returns>The refusal, or <see langword="null"/> when the order may be placed.</returns>
    private static PanelRefusalReason? Check(
        CertificateOrderContext context,
        string alternativeOrderId,
        long? renewalOfOrderId,
        out DigiCertNewOrder? order)
    {
        order = null;
        if (!DigiCertProductRules.IsWellFormedId(context.ProductId) || DigiCertProductRules.YearsOf(context.TermMonths) is not { } years)
        {
            return PanelRefusalReason.ProductUnknown;
        }

        if (DigiCertCsr.TryFlatten(context.CsrPem) is not { } csr)
        {
            return PanelRefusalReason.CsrInvalid;
        }

        DigiCertPersonName? contactName = null;
        if (context.Organization is { } organization)
        {
            // CertCentral requires a state, a postal code and a contact name in two parts for a new organization: the
            // host's given and family names when both are set, otherwise its one-part name split in two.
            contactName = DigiCertPersonName.Of(organization);
            if (contactName is null || string.IsNullOrWhiteSpace(organization.Region) || string.IsNullOrWhiteSpace(organization.PostalCode))
            {
                return PanelRefusalReason.Other;
            }
        }

        var approvers = Approvers(context);
        order = new DigiCertNewOrder(
            context.ProductId,
            years,
            csr,
            context.CommonName,
            context.Sans,
            DigiCertDcvMethods.ToWire(context.Dcv.Method),
            approvers,
            context.Organization,
            contactName,
            alternativeOrderId,
            renewalOfOrderId);
        return null;
    }

    /// <summary>
    /// Picks the approver of every name of an e-mail validated order: the name's own approver, otherwise the order's. A name
    /// without an approver is left out, so CertCentral offers its own addresses for it.
    /// </summary>
    /// <param name="context">The order.</param>
    /// <returns>The approvers in name order, the common name first; empty for another method.</returns>
    private static IReadOnlyList<DigiCertApprover> Approvers(CertificateOrderContext context)
    {
        if (context.Dcv.Method != CertificateDcvMethod.Email)
        {
            return [];
        }

        var approvers = new List<DigiCertApprover>();
        foreach (var name in context.Sans.Prepend(context.CommonName))
        {
            if (context.Dcv.ApproverEmailFor(name) is { } email && !string.IsNullOrWhiteSpace(email))
            {
                approvers.Add(new DigiCertApprover(name, email.Trim()));
            }
        }

        return approvers;
    }
}
