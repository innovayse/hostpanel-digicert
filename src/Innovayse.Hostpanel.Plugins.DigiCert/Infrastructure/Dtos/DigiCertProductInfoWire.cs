using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of <c>GET product/{name_id}</c>, reduced to what the catalogue needs.</summary>
/// <param name="NameId">The product id.</param>
/// <param name="Name">The display name.</param>
/// <param name="ValidationType">The validation type word.</param>
/// <param name="AllowedOrderValidityYears">The order validity periods in years.</param>
/// <param name="AdditionalDnsNamesAllowed">Whether names besides the common name are allowed.</param>
/// <param name="AllowedWildcards">Whether wildcard names are allowed.</param>
internal sealed record DigiCertProductInfoWire(
    [property: JsonPropertyName("name_id")] string? NameId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("validation_type")] string? ValidationType,
    [property: JsonPropertyName("allowed_order_validity_years")] IReadOnlyList<int>? AllowedOrderValidityYears,
    [property: JsonPropertyName("additional_dns_names_allowed")] bool? AdditionalDnsNamesAllowed,
    [property: JsonPropertyName("allowed_wildcards")] bool? AllowedWildcards);
