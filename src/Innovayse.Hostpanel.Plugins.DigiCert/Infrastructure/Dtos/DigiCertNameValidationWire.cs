using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>One entry of <c>dns_name_validations</c>.</summary>
/// <param name="Status">The status word.</param>
/// <param name="Method">The method word, present while the names are not approved.</param>
/// <param name="DnsNames">The names.</param>
/// <param name="BaseDomain">The base domain.</param>
internal sealed record DigiCertNameValidationWire(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("method")] string? Method,
    [property: JsonPropertyName("dns_names")] IReadOnlyList<string>? DnsNames,
    [property: JsonPropertyName("base_domain")] string? BaseDomain);
