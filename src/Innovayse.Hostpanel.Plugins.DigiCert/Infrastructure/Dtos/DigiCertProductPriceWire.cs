using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The prices of one product.</summary>
/// <param name="NameId">The product id.</param>
/// <param name="Prices">The price per order validity period.</param>
internal sealed record DigiCertProductPriceWire(
    [property: JsonPropertyName("name_id")] string? NameId,
    [property: JsonPropertyName("prices")] IReadOnlyList<DigiCertPriceWire>? Prices);
