using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of <c>GET order/certificate/{id}</c>, reduced to what the plugin reads.</summary>
/// <param name="Id">The order id.</param>
/// <param name="Status">The order status word.</param>
/// <param name="Certificate">The current certificate of the order.</param>
internal sealed record DigiCertOrderWire(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("certificate")] DigiCertOrderCertificateWire? Certificate);
