using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The <c>organization</c> object of an order that creates a new organization (Create organization). Personal data, so it prints masked.</summary>
/// <param name="Name">The registered name.</param>
/// <param name="Address">The street address.</param>
/// <param name="City">The city.</param>
/// <param name="State">The state or region.</param>
/// <param name="Zip">The postal code.</param>
/// <param name="Country">The ISO 3166-1 alpha-2 country code, lower case as the reference example writes it.</param>
/// <param name="Telephone">The organization phone number.</param>
/// <param name="OrganizationContact">The contact CertCentral verifies the organization with.</param>
internal sealed record DigiCertOrganizationWire(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("address")] string Address,
    [property: JsonPropertyName("city")] string City,
    [property: JsonPropertyName("state")] string State,
    [property: JsonPropertyName("zip")] string Zip,
    [property: JsonPropertyName("country")] string Country,
    [property: JsonPropertyName("telephone")] string Telephone,
    [property: JsonPropertyName("organization_contact")] DigiCertContactWire OrganizationContact)
{
    /// <summary>Describes the organization without its address or contact.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "DigiCertOrganizationWire { *** }";
    }
}
