using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The price of one order validity period. CertCentral documents the cost as an integer without stating its unit; it is read as whole currency units.</summary>
/// <param name="Lifetime">The order validity in years.</param>
/// <param name="Cost">The cost.</param>
/// <param name="Currency">The currency code, in either case.</param>
internal sealed record DigiCertPriceWire(
    [property: JsonPropertyName("lifetime")] int Lifetime,
    [property: JsonPropertyName("cost")] decimal Cost,
    [property: JsonPropertyName("currency")] string? Currency);
