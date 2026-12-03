using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of <c>GET product/pricing</c>.</summary>
/// <param name="StandardPrices">The prices per product.</param>
internal sealed record DigiCertPricingWire(
    [property: JsonPropertyName("standard_prices")] IReadOnlyList<DigiCertProductPriceWire>? StandardPrices);
