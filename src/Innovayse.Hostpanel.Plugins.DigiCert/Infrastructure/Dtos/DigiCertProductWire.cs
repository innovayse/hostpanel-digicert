using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>One product of the product list.</summary>
/// <param name="GroupName">The product group.</param>
/// <param name="NameId">The product id.</param>
/// <param name="Name">The display name.</param>
internal sealed record DigiCertProductWire(
    [property: JsonPropertyName("group_name")] string? GroupName,
    [property: JsonPropertyName("name_id")] string? NameId,
    [property: JsonPropertyName("name")] string? Name);
