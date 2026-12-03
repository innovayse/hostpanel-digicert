using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Application;

/// <summary>
/// Status, download, cancel and revoke of an order the host already knows by its provisioning reference. Each reads the
/// order first and decides from its status word, so a repeat answers <c>AlreadyApplied</c> instead of acting twice.
/// </summary>
internal sealed class DigiCertCertificateOperations
{
    /// <summary>The note sent with a cancellation when the host gave no reason; CertCentral requires one.</summary>
    private const string DefaultCancelNote = "Cancelled by the reseller.";

    /// <summary>The longest cancellation note the plugin sends, in characters.</summary>
    private const int MaxNoteLength = 500;

    /// <summary>Structured logger; it receives order ids and vendor codes only.</summary>
    private readonly ILogger _logger;

    /// <summary>Reads the state of an order.</summary>
    private readonly DigiCertStateReader _states;

    /// <summary>Remembers revoke requests that wait for approval.</summary>
    private readonly IDigiCertMarks _marks;

    /// <summary>Initializes the operations.</summary>
    /// <param name="logger">Structured logger.</param>
    /// <param name="states">Reads the state of an order.</param>
    /// <param name="marks">Remembers revoke requests that wait for approval.</param>
    public DigiCertCertificateOperations(ILogger logger, DigiCertStateReader states, IDigiCertMarks marks)
    {
        _logger = logger;
        _states = states;
        _marks = marks;
    }

    /// <summary>Reads where an order stands.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="service">The service; its provisioning reference is the order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the state, <c>NotFound</c>, or <c>Refused</c>.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> StatusAsync(IDigiCertApi api, PanelService service, CancellationToken ct)
    {
        return DigiCertOrderReference.TryParseOrderId(service.ProvisioningRef) is { } orderId
            ? _states.ReadAsync(api, orderId, ct)
            : Task.FromResult(ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound());
    }

    /// <summary>Downloads the issued certificate and its intermediates.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="service">The service.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the certificate, <c>NotFound</c>, or <c>Refused</c> with <see cref="PanelRefusalReason.NotIssuedYet"/>.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<IssuedCertificate, PanelRefusalReason>> DownloadAsync(IDigiCertApi api, PanelService service, CancellationToken ct)
    {
        var order = await ReadOrderAsync(api, service, ct);
        if (order.Value is not { } found)
        {
            return order.Failure is { } failure
                ? DigiCertOutcomes.Value<IssuedCertificate>(failure)
                : ValueResult<IssuedCertificate, PanelRefusalReason>.NotFound();
        }

        if (found.Status != DigiCertOrderStatuses.Issued)
        {
            return ValueResult<IssuedCertificate, PanelRefusalReason>.Refused(PanelRefusalReason.NotIssuedYet);
        }

        var certificateId = found.CertificateId
            ?? throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, "get order", "an issued order names no certificate");
        var download = await api.DownloadAsync(certificateId, ct);
        return download.Value is { } certificate
            ? ValueResult<IssuedCertificate, PanelRefusalReason>.Done(certificate)
            : DigiCertOutcomes.Value<IssuedCertificate>(DigiCertStateReader.Failure(download.Failure));
    }

    /// <summary>Cancels an order that is not issued.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="context">The order and the host's reason.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> for an order cancelled or rejected, <c>NotFound</c>, or <c>Refused</c> for an issued certificate.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public async Task<PanelActionResult> CancelAsync(IDigiCertApi api, CertificateActionContext context, CancellationToken ct)
    {
        var order = await ReadOrderAsync(api, context.Service, ct);
        if (order.Value is not { } found)
        {
            return order.Failure is { } failure ? DigiCertOutcomes.Action(failure) : PanelActionResult.NotFound();
        }

        if (found.Status is DigiCertOrderStatuses.Canceled or DigiCertOrderStatuses.Rejected)
        {
            return PanelActionResult.AlreadyDone();
        }

        if (!DigiCertOrderStatuses.IsCancellable(found.Status))
        {
            // Issued, revoked, expired or reissuing: the host decides whether to revoke.
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        var cancelled = await api.CancelOrderAsync(found.Id, Note(context.Reason), ct);
        if (cancelled.Failure is { } refused)
        {
            _logger.LogWarning("DigiCert refused to cancel order {OrderId} ({Code}).", found.Id, refused.Code);
            return DigiCertOutcomes.Action(refused);
        }

        _logger.LogInformation("DigiCert order {OrderId} cancelled.", found.Id);
        return PanelActionResult.Done();
    }

    /// <summary>
    /// Revokes an issued certificate. A mark is stored before the request is sent and removed only when CertCentral
    /// refuses it, so a repeat after a lost answer, a crash, or while a request waits for an administrator of the account
    /// answers <c>Pending</c> instead of filing a second request.
    /// </summary>
    /// <param name="api">The account's API.</param>
    /// <param name="context">The order and the host's reason.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>Pending</c>, <c>AlreadyApplied</c>, <c>NotFound</c>, or <c>Refused</c> (<see cref="PanelRefusalReason.NotIssuedYet"/> among others).</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public async Task<PanelActionResult> RevokeAsync(IDigiCertApi api, CertificateActionContext context, CancellationToken ct)
    {
        var order = await ReadOrderAsync(api, context.Service, ct);
        if (order.Value is not { } found)
        {
            return order.Failure is { } failure ? DigiCertOutcomes.Action(failure) : PanelActionResult.NotFound();
        }

        switch (found.Status)
        {
            case DigiCertOrderStatuses.Revoked:
                return PanelActionResult.AlreadyDone();
            case DigiCertOrderStatuses.Expired:
                return PanelActionResult.Refused(PanelRefusalReason.Other);
            case DigiCertOrderStatuses.Issued:
                break;
            default:
                return PanelActionResult.Refused(PanelRefusalReason.NotIssuedYet);
        }

        if (await _marks.HasRevokeRequestAsync(found.Id, ct))
        {
            // A request was sent before, or may have been: its answer was lost or it waits for approval. CertCentral
            // still reports the certificate issued, so the request stands and is not sent again.
            return PanelActionResult.Pending();
        }

        var certificateId = found.CertificateId
            ?? throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, "get order", "an issued order names no certificate");

        // The mark is stored before the request is sent: if the answer is lost or the process stops after CertCentral
        // acted, a repeat finds the mark and does not file a second request.
        await _marks.MarkRevokeRequestedAsync(found.Id, ct);
        var revoked = await api.RevokeAsync(certificateId, ct);
        if (revoked.Value is not { } revocation)
        {
            // CertCentral answered with a refusal, so nothing was filed and a later revoke may try again.
            await _marks.ClearRevokeRequestAsync(found.Id, ct);
            var refused = DigiCertStateReader.Failure(revoked.Failure);
            _logger.LogWarning("DigiCert refused to revoke the certificate of order {OrderId} ({Code}).", found.Id, refused.Code);
            return DigiCertOutcomes.Action(refused);
        }

        if (revocation.Outcome == DigiCertRevokeOutcome.Requested)
        {
            _logger.LogInformation("DigiCert filed a revoke request for order {OrderId}; it waits for approval in CertCentral.", found.Id);
            return PanelActionResult.Pending();
        }

        _logger.LogInformation("DigiCert revoked the certificate of order {OrderId}.", found.Id);
        return PanelActionResult.Done();
    }

    /// <summary>Builds the cancellation note from the host's reason.</summary>
    /// <param name="reason">The host's reason; may be empty.</param>
    /// <returns>A note of at most <see cref="MaxNoteLength"/> characters.</returns>
    private static string Note(string? reason)
    {
        var text = string.IsNullOrWhiteSpace(reason) ? DefaultCancelNote : reason.Trim();
        return text.Length > MaxNoteLength ? text[..MaxNoteLength] : text;
    }

    /// <summary>Reads the order of a service.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="service">The service.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order; a reference that is not an order id of ours is an answer with neither value nor failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    private static async Task<DigiCertResult<DigiCertOrder>> ReadOrderAsync(IDigiCertApi api, PanelService service, CancellationToken ct)
    {
        if (DigiCertOrderReference.TryParseOrderId(service.ProvisioningRef) is not { } orderId)
        {
            return new DigiCertResult<DigiCertOrder>(null, null);
        }

        return await api.GetOrderAsync(orderId, ct);
    }
}
