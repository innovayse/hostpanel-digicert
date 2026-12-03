using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The certificate object of an order info answer.</summary>
/// <param name="Id">The certificate id, or <see langword="null"/>.</param>
internal sealed record DigiCertOrderCertificateWire(
    [property: JsonPropertyName("id")] long? Id);
