using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of <c>GET product</c>.</summary>
/// <param name="Products">The products.</param>
internal sealed record DigiCertProductsWire(
    [property: JsonPropertyName("products")] IReadOnlyList<DigiCertProductWire>? Products);
