using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>A contact of an order or an organization. Personal data, so it prints masked.</summary>
/// <param name="FirstName">The given name.</param>
/// <param name="LastName">The family name.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="Telephone">The phone number.</param>
internal sealed record DigiCertContactWire(
    [property: JsonPropertyName("first_name")] string FirstName,
    [property: JsonPropertyName("last_name")] string LastName,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("telephone")] string Telephone)
{
    /// <summary>Describes the contact without its details.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "DigiCertContactWire { *** }";
    }
}
