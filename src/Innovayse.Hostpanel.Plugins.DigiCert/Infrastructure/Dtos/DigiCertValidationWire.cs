using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of <c>GET order/certificate/{id}/validation</c>, reduced to the domain validations.</summary>
/// <param name="OrderDcvMethod">The DCV method word of the order.</param>
/// <param name="DnsNameValidations">The validations of the names.</param>
internal sealed record DigiCertValidationWire(
    [property: JsonPropertyName("order_dcv_method")] string? OrderDcvMethod,
    [property: JsonPropertyName("dns_name_validations")] IReadOnlyList<DigiCertNameValidationWire>? DnsNameValidations);
