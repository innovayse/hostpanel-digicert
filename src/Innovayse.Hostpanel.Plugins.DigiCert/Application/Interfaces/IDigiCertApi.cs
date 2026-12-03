using Hostpanel.Sdk.Plugins.Certificates;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to the CertCentral Services API for one account. Every call answers a value or a clear,
/// final <see cref="DigiCertFailure"/>, and throws <see cref="DigiCertApiException"/> when the outcome is unknown.
/// </summary>
public interface IDigiCertApi
{
    /// <summary>Lists the products of the account (<c>GET product</c>).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The products, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<IReadOnlyList<DigiCertProduct>>> ListProductsAsync(CancellationToken ct);

    /// <summary>Reads the details of one product (<c>GET product/{name_id}</c>).</summary>
    /// <param name="nameId">The product id, well formed.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The details, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<DigiCertProductInfo>> GetProductAsync(string nameId, CancellationToken ct);

    /// <summary>Lists the prices of the account (<c>GET product/pricing</c>).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The prices, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<IReadOnlyList<DigiCertPrice>>> ListPricesAsync(CancellationToken ct);

    /// <summary>Finds the orders placed under an alternative order id (<c>GET order/alternate/{id}</c>).</summary>
    /// <param name="alternativeOrderId">The alternative order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order ids, lowest first; empty when there is none.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<IReadOnlyList<long>>> FindOrderIdsAsync(string alternativeOrderId, CancellationToken ct);

    /// <summary>Reads an order (<c>GET order/certificate/{id}</c>).</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, or a failure; a missing order is a failure of kind <c>NotFound</c>.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<DigiCertOrder>> GetOrderAsync(long orderId, CancellationToken ct);

    /// <summary>Reads the validation state of an order (<c>GET order/certificate/{id}/validation</c>).</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The validation state, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<DigiCertValidation>> GetValidationAsync(long orderId, CancellationToken ct);

    /// <summary>
    /// Reads the DCV random value of an order (<c>PUT order/certificate/{id}/dcv-random-value</c>). CertCentral answers
    /// the value it holds and creates a new one only when the old one expired, so a repeat changes nothing the client has
    /// already published.
    /// </summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The random value, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<string>> GetRandomValueAsync(long orderId, CancellationToken ct);

    /// <summary>Places an order (<c>POST order/certificate/{product}</c>). It buys a certificate, so the caller looks the key up first.</summary>
    /// <param name="order">The order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order id, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<DigiCertPlacedOrder>> PlaceOrderAsync(DigiCertNewOrder order, CancellationToken ct);

    /// <summary>Reissues the certificate of an order (<c>POST order/certificate/{id}/reissue</c>).</summary>
    /// <param name="reissue">The reissue.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order id, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<DigiCertPlacedOrder>> ReissueAsync(DigiCertReissue reissue, CancellationToken ct);

    /// <summary>Cancels an order (<c>PUT order/certificate/{id}/status</c> with the status <c>canceled</c>).</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="note">The note CertCentral requires with a cancellation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult> CancelOrderAsync(long orderId, string note, CancellationToken ct);

    /// <summary>Revokes a certificate (<c>PUT certificate/{id}/revoke</c>).</summary>
    /// <param name="certificateId">The certificate id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Whether it was revoked or a request was filed, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult<DigiCertRevocation>> RevokeAsync(long certificateId, CancellationToken ct);

    /// <summary>Downloads a certificate and its intermediates (<c>GET certificate/{id}/download/format/pem_noroot</c>).</summary>
    /// <param name="certificateId">The certificate id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The certificate, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown, or the answer is not a certificate bundle without a key.</exception>
    Task<DigiCertResult<IssuedCertificate>> DownloadAsync(long certificateId, CancellationToken ct);

    /// <summary>Checks that CertCentral accepts the key (<c>GET user/me</c>).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or a failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    Task<DigiCertResult> CheckAccessAsync(CancellationToken ct);
}
