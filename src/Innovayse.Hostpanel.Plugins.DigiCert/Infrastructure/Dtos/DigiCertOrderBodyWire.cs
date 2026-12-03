using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>
/// The body of <c>POST order/certificate/{product}</c> (Order DV SSL, Order OV/EV SSL). Members that are
/// <see langword="null"/> are left out. It holds the CSR and contacts, so it prints without them and is never logged.
/// </summary>
/// <param name="Certificate">The names, the CSR and the signature hash.</param>
/// <param name="OrderValidity">The order validity.</param>
/// <param name="DcvMethod">The DCV method word.</param>
/// <param name="DcvEmails">The approver address per name for e-mail validation, or <see langword="null"/>.</param>
/// <param name="Organization">The organization to create for an OV or EV order, or <see langword="null"/>.</param>
/// <param name="OrganizationContact">The organization contact of the order, or <see langword="null"/>.</param>
/// <param name="AlternativeOrderId">The key the plugin finds the order by again.</param>
/// <param name="PaymentMethod">How the order is paid.</param>
/// <param name="SkipApproval">Whether the order skips the approval step of the account.</param>
/// <param name="RenewalOfOrderId">The order renewed, or <see langword="null"/>.</param>
internal sealed record DigiCertOrderBodyWire(
    [property: JsonPropertyName("certificate")] DigiCertCertificateBodyWire Certificate,
    [property: JsonPropertyName("order_validity")] DigiCertOrderValidityWire OrderValidity,
    [property: JsonPropertyName("dcv_method")] string DcvMethod,
    [property: JsonPropertyName("dcv_emails"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<DigiCertDcvEmailWire>? DcvEmails,
    [property: JsonPropertyName("organization"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DigiCertOrganizationWire? Organization,
    [property: JsonPropertyName("organization_contact"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DigiCertContactWire? OrganizationContact,
    [property: JsonPropertyName("alternative_order_id")] string AlternativeOrderId,
    [property: JsonPropertyName("payment_method")] string PaymentMethod,
    [property: JsonPropertyName("skip_approval")] bool SkipApproval,
    [property: JsonPropertyName("renewal_of_order_id"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? RenewalOfOrderId)
{
    /// <summary>Describes the body without the CSR or the contacts.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "DigiCertOrderBodyWire { *** }";
    }
}
