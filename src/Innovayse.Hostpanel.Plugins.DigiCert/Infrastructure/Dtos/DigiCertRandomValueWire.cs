using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of <c>PUT order/certificate/{id}/dcv-random-value</c>.</summary>
/// <param name="DcvRandomValue">The random value.</param>
internal sealed record DigiCertRandomValueWire(
    [property: JsonPropertyName("dcv_random_value")] string? DcvRandomValue);
