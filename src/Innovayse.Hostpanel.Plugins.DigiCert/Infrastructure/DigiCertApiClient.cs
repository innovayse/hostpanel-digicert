using System.Net;
using Hostpanel.Sdk.Plugins.Certificates;
using Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;

/// <summary>
/// The CertCentral Services API for one account, on the client the host's transport created for one operation. It
/// describes each call, lets <see cref="DigiCertSender"/> send it, and maps the answer to Domain types.
/// </summary>
internal sealed class DigiCertApiClient : IDigiCertApi
{
    /// <summary>Sends the calls and classifies their answers.</summary>
    private readonly DigiCertSender _sender;

    /// <summary>Initializes the client.</summary>
    /// <param name="http">The client created by the host's transport.</param>
    /// <param name="endpoint">Where the API answers and the key.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    public DigiCertApiClient(HttpClient http, DigiCertEndpoint endpoint, TimeProvider time, ILogger logger, DigiCertLimits limits)
    {
        _sender = new DigiCertSender(http, endpoint, logger, limits, time);
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<IReadOnlyList<DigiCertProduct>>> ListProductsAsync(CancellationToken ct)
    {
        var answer = await _sender.SendAsync<DigiCertProductsWire>(DigiCertCall.Get(DigiCertWireWords.ListProducts, DigiCertPaths.Products), ct);
        return Map(answer, DigiCertWireMapper.ToProducts);
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<DigiCertProductInfo>> GetProductAsync(string nameId, CancellationToken ct)
    {
        var answer = await _sender.SendAsync<DigiCertProductInfoWire>(DigiCertCall.Get(DigiCertWireWords.GetProduct, DigiCertPaths.Product(nameId)), ct);
        return Map(answer, wire => DigiCertWireMapper.ToProductInfo(nameId, wire));
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<IReadOnlyList<DigiCertPrice>>> ListPricesAsync(CancellationToken ct)
    {
        var answer = await _sender.SendAsync<DigiCertPricingWire>(DigiCertCall.Get(DigiCertWireWords.ListPrices, DigiCertPaths.Pricing), ct);
        return Map(answer, DigiCertWireMapper.ToPrices);
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<IReadOnlyList<long>>> FindOrderIdsAsync(string alternativeOrderId, CancellationToken ct)
    {
        var answer = await _sender.SendAsync<DigiCertAlternateOrdersWire>(
            DigiCertCall.Get(DigiCertWireWords.FindOrders, DigiCertPaths.Alternate(alternativeOrderId)),
            ct);

        // A 404 on a lookup means no order carries the id; nothing is missing that the caller asked for by id.
        if (answer.Failure is { Kind: DigiCertFailureKind.NotFound })
        {
            return DigiCertResult<IReadOnlyList<long>>.Accept(Array.Empty<long>());
        }

        return Map(answer, wire => (IReadOnlyList<long>)(wire.Orders ?? []).Select(order => order.OrderId).Where(id => id > 0).Distinct().Order().ToList());
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<DigiCertOrder>> GetOrderAsync(long orderId, CancellationToken ct)
    {
        var answer = await _sender.SendAsync<DigiCertOrderWire>(DigiCertCall.Get(DigiCertWireWords.GetOrder, DigiCertPaths.Order(orderId)), ct);
        return Map(answer, DigiCertWireMapper.ToOrder);
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<DigiCertValidation>> GetValidationAsync(long orderId, CancellationToken ct)
    {
        var answer = await _sender.SendAsync<DigiCertValidationWire>(
            DigiCertCall.Get(DigiCertWireWords.GetValidation, DigiCertPaths.Order(orderId, DigiCertWireWords.Validation)),
            ct);
        return Map(answer, DigiCertWireMapper.ToValidation);
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<string>> GetRandomValueAsync(long orderId, CancellationToken ct)
    {
        var call = DigiCertCall.Put(DigiCertWireWords.GetRandomValue, DigiCertPaths.Order(orderId, DigiCertWireWords.RandomValue));
        var answer = await _sender.SendAsync<DigiCertRandomValueWire>(call, ct);
        if (answer.Value is { } wire && string.IsNullOrWhiteSpace(wire.DcvRandomValue))
        {
            throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, "the answer holds no random value");
        }

        return Map(answer, value => value.DcvRandomValue ?? string.Empty);
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<DigiCertPlacedOrder>> PlaceOrderAsync(DigiCertNewOrder order, CancellationToken ct)
    {
        var call = DigiCertCall.Send(HttpMethod.Post, DigiCertWireWords.PlaceOrder, DigiCertPaths.NewOrder(order.ProductId), DigiCertWireMapper.ToBody(order));
        return Placed(call, await _sender.SendAsync<DigiCertPlacedOrderWire>(call, ct));
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<DigiCertPlacedOrder>> ReissueAsync(DigiCertReissue reissue, CancellationToken ct)
    {
        var path = DigiCertPaths.Order(reissue.OrderId, DigiCertWireWords.Reissue);
        var call = DigiCertCall.Send(HttpMethod.Post, DigiCertWireWords.ReissueOrder, path, DigiCertWireMapper.ToBody(reissue));
        return Placed(call, await _sender.SendAsync<DigiCertPlacedOrderWire>(call, ct));
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult> CancelOrderAsync(long orderId, string note, CancellationToken ct)
    {
        var body = new DigiCertStatusBodyWire(DigiCertWireWords.Canceled, note);
        var call = DigiCertCall.Send(HttpMethod.Put, DigiCertWireWords.CancelOrder, DigiCertPaths.Order(orderId, DigiCertWireWords.Status), body);
        var answer = await _sender.SendForReplyAsync(call, ct);
        return answer.Failure is { } failure ? DigiCertResult.Fail(failure) : DigiCertResult.Accept();
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<DigiCertRevocation>> RevokeAsync(long certificateId, CancellationToken ct)
    {
        var body = new DigiCertRevokeBodyWire(DigiCertWireWords.CessationOfOperation);
        var call = DigiCertCall.Send(HttpMethod.Put, DigiCertWireWords.RevokeCertificate, DigiCertPaths.Revoke(certificateId), body);
        var answer = await _sender.SendForReplyAsync(call, ct);
        if (answer.Value is not { } reply)
        {
            return DigiCertResult<DigiCertRevocation>.Fail(answer.Failure ?? throw new InvalidOperationException("A result without a value carries a failure."));
        }

        // The reference documents two answers: 204 when the certificate is revoked, 201 when a request was filed.
        return reply.Status switch
        {
            HttpStatusCode.NoContent => DigiCertResult<DigiCertRevocation>.Accept(new DigiCertRevocation(DigiCertRevokeOutcome.Revoked)),
            HttpStatusCode.Created => DigiCertResult<DigiCertRevocation>.Accept(new DigiCertRevocation(DigiCertRevokeOutcome.Requested)),
            _ => throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, reply.Status, "the answer is not one the reference documents"),
        };
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult<IssuedCertificate>> DownloadAsync(long certificateId, CancellationToken ct)
    {
        var call = DigiCertCall.GetText(DigiCertWireWords.DownloadCertificate, DigiCertPaths.Download(certificateId));
        var answer = await _sender.SendForReplyAsync(call, ct);
        if (answer.Value is not { } reply)
        {
            return DigiCertResult<IssuedCertificate>.Fail(answer.Failure ?? throw new InvalidOperationException("A result without a value carries a failure."));
        }

        var certificate = DigiCertPemBundle.TryRead(reply.Text)
            ?? throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, reply.Status, "the answer is not a certificate bundle without a key");
        return DigiCertResult<IssuedCertificate>.Accept(certificate);
    }

    /// <inheritdoc/>
    public async Task<DigiCertResult> CheckAccessAsync(CancellationToken ct)
    {
        var answer = await _sender.SendForReplyAsync(DigiCertCall.Get(DigiCertWireWords.CheckAccess, DigiCertPaths.Me), ct);
        return answer.Failure is { } failure ? DigiCertResult.Fail(failure) : DigiCertResult.Accept();
    }

    /// <summary>Maps the value of an answer, keeping its failure.</summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <typeparam name="T">The Domain type.</typeparam>
    /// <param name="answer">The answer.</param>
    /// <param name="map">The mapping.</param>
    /// <returns>The mapped answer.</returns>
    private static DigiCertResult<T> Map<TWire, T>(DigiCertResult<TWire> answer, Func<TWire, T> map)
        where TWire : class
        where T : class
    {
        if (answer.Value is { } wire)
        {
            return DigiCertResult<T>.Accept(map(wire));
        }

        return DigiCertResult<T>.Fail(answer.Failure ?? throw new InvalidOperationException("A result without a value carries a failure."));
    }

    /// <summary>Maps the answer of an order or a reissue; an answer without a positive order id leaves the outcome unknown.</summary>
    /// <param name="call">The call.</param>
    /// <param name="answer">The answer.</param>
    /// <returns>The placed order, or the failure.</returns>
    /// <exception cref="DigiCertApiException">The answer names no order.</exception>
    private static DigiCertResult<DigiCertPlacedOrder> Placed(DigiCertCall call, DigiCertResult<DigiCertPlacedOrderWire> answer)
    {
        if (answer.Value is { Id: <= 0 })
        {
            throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, "the answer names no order");
        }

        return Map(answer, wire => new DigiCertPlacedOrder(wire.Id));
    }
}
