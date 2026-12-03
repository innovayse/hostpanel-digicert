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
/// Reads where an order stands and, while it is validated, the steps the client has to take. The status comes from the
/// order status word alone, read by its exact name: a word the plugin does not know is thrown, never guessed, so an order
/// is reported issued only when CertCentral says <c>issued</c>.
/// </summary>
internal sealed class DigiCertStateReader
{
    /// <summary>The label of the order read, for exception messages.</summary>
    private const string ReadOrder = "get order";

    /// <summary>The label of the validation read, for exception messages.</summary>
    private const string ReadValidation = "get order validation";

    /// <summary>Structured logger; it receives order ids and vendor codes only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes the reader.</summary>
    /// <param name="logger">Structured logger.</param>
    public DigiCertStateReader(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Reads the state of an order.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the state, <c>NotFound</c>, or <c>Refused</c>.</returns>
    /// <exception cref="DigiCertApiException">CertCentral could not be read, or answered a status or step word the plugin does not know.</exception>
    public async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> ReadAsync(
        IDigiCertApi api,
        long orderId,
        CancellationToken ct)
    {
        var order = await api.GetOrderAsync(orderId, ct);
        if (order.Value is not { } found)
        {
            return DigiCertOutcomes.Value<CertificateOrderState>(Failure(order.Failure));
        }

        var status = DigiCertOrderStatuses.ToStatus(found.Status)
            ?? throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, ReadOrder, "the order status is not one the plugin knows");
        IReadOnlyList<CertificateValidationStep> steps = status is CertificateStatus.Pending or CertificateStatus.Validating
            ? await StepsAsync(api, orderId, ct)
            : [];
        var reference = DigiCertOrderReference.ToProvisioningRef(found.Id);
        return ValueResult<CertificateOrderState, PanelRefusalReason>.Done(new CertificateOrderState(reference, status, steps));
    }

    /// <summary>Unwraps the failure of an answer that carries no value.</summary>
    /// <param name="failure">The failure, which a result without a value always has.</param>
    /// <returns>The failure.</returns>
    /// <exception cref="InvalidOperationException">The answer has neither a value nor a failure.</exception>
    internal static DigiCertFailure Failure(DigiCertFailure? failure)
    {
        return failure ?? throw new InvalidOperationException("A result without a value carries a failure.");
    }

    /// <summary>Reads the validation steps of an order that is not final.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One step per name; empty when CertCentral refuses the read.</returns>
    /// <exception cref="DigiCertApiException">CertCentral could not be read, or answered a step word the plugin does not know.</exception>
    private async Task<IReadOnlyList<CertificateValidationStep>> StepsAsync(IDigiCertApi api, long orderId, CancellationToken ct)
    {
        var validation = await api.GetValidationAsync(orderId, ct);
        if (validation.Value is not { } state)
        {
            // The status itself is known; a key that may not read the validation still gets a correct, if bare, answer.
            _logger.LogWarning("DigiCert order {OrderId} validation could not be read ({Code}).", orderId, Failure(validation.Failure).Code);
            return [];
        }

        var token = NeedsToken(state) ? await RandomValueAsync(api, orderId, ct) : null;
        var steps = new List<CertificateValidationStep>();
        foreach (var names in state.Names)
        {
            var stepStatus = DigiCertStepStatuses.ToStatus(names.Status)
                ?? throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, ReadValidation, "a validation status is not one the plugin knows");
            var method = DigiCertDcvMethods.FromWire(names.Method ?? state.OrderDcvMethod);
            foreach (var name in names.DnsNames)
            {
                steps.Add(Step(name, names.BaseDomain, method, stepStatus, token));
            }
        }

        return steps;
    }

    /// <summary>Tells whether a step waits for a published random value.</summary>
    /// <param name="state">The validation state.</param>
    /// <returns><see langword="true"/> when a pending name is validated by HTTP file, CNAME or DNS TXT (all three publish the order's random value).</returns>
    private static bool NeedsToken(DigiCertValidation state)
    {
        return state.Names.Any(names =>
            DigiCertStepStatuses.ToStatus(names.Status) == CertificateValidationStepStatus.Pending
            && DigiCertDcvMethods.FromWire(names.Method ?? state.OrderDcvMethod) is CertificateDcvMethod.Http or CertificateDcvMethod.Cname or CertificateDcvMethod.DnsTxt);
    }

    /// <summary>Reads the random value, or answers none when CertCentral refuses it.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    private async Task<string?> RandomValueAsync(IDigiCertApi api, long orderId, CancellationToken ct)
    {
        var token = await api.GetRandomValueAsync(orderId, ct);
        if (token.Value is null)
        {
            _logger.LogWarning("DigiCert order {OrderId} random value could not be read ({Code}).", orderId, Failure(token.Failure).Code);
        }

        return token.Value;
    }

    /// <summary>Builds the step of one name, with what to publish while it is pending.</summary>
    /// <param name="name">The name.</param>
    /// <param name="baseDomain">The base domain CertCentral validates the name under, or <see langword="null"/>.</param>
    /// <param name="method">The method, or <see langword="null"/> for one the SDK does not know.</param>
    /// <param name="status">Where the step stands.</param>
    /// <param name="token">The random value, or <see langword="null"/>.</param>
    /// <returns>The step.</returns>
    private static CertificateValidationStep Step(
        string name,
        string? baseDomain,
        CertificateDcvMethod? method,
        CertificateValidationStepStatus status,
        string? token)
    {
        var step = new CertificateValidationStep(name, method, status);
        if (status != CertificateValidationStepStatus.Pending || token is null)
        {
            return step;
        }

        return method switch
        {
            CertificateDcvMethod.Http => step with { HttpUrl = DigiCertDcvInstructions.HttpUrl(name), HttpContent = token },
            CertificateDcvMethod.Cname => step with
            {
                CnameHost = DigiCertDcvInstructions.CnameHost(baseDomain ?? name),
                CnameTarget = DigiCertDcvInstructions.CnameTarget(token),
            },
            CertificateDcvMethod.DnsTxt => step with
            {
                TxtRecordName = DigiCertDcvInstructions.TxtRecordName(baseDomain ?? name),
                TxtRecordValue = token,
            },
            _ => step,
        };
    }
}
