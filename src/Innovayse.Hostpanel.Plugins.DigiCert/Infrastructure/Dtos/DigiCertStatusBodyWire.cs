using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The body of <c>PUT order/certificate/{id}/status</c>.</summary>
/// <param name="Status">The new status.</param>
/// <param name="Note">The note CertCentral requires for a cancellation.</param>
internal sealed record DigiCertStatusBodyWire(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("note")] string Note);
