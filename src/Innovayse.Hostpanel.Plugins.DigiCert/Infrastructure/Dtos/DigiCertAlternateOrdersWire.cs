using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of <c>GET order/alternate/{id}</c>.</summary>
/// <param name="Orders">The orders under the alternative order id.</param>
internal sealed record DigiCertAlternateOrdersWire(
    [property: JsonPropertyName("orders")] IReadOnlyList<DigiCertAlternateOrderWire>? Orders);
