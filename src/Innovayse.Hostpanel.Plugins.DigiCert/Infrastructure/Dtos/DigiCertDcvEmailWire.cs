using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>One entry of <c>dcv_emails</c>: where the approval e-mail of a name goes. Personal data, so it prints masked.</summary>
/// <param name="DnsName">The name the entry applies to.</param>
/// <param name="EmailDomain">The base domain of the approver address.</param>
/// <param name="Email">The approver address.</param>
internal sealed record DigiCertDcvEmailWire(
    [property: JsonPropertyName("dns_name")] string DnsName,
    [property: JsonPropertyName("email_domain")] string EmailDomain,
    [property: JsonPropertyName("email")] string Email)
{
    /// <summary>Describes the entry without the address.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"DigiCertDcvEmailWire {{ DnsName = {DnsName}, Email = *** }}";
    }
}
