using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The body of <c>POST order/certificate/{id}/reissue</c>. It holds the CSR, so it prints without it.</summary>
/// <param name="Certificate">The names, the CSR and the signature hash.</param>
/// <param name="DcvMethod">The DCV method word.</param>
/// <param name="SkipApproval">Whether the reissue skips the approval step of the account.</param>
internal sealed record DigiCertReissueBodyWire(
    [property: JsonPropertyName("certificate")] DigiCertCertificateBodyWire Certificate,
    [property: JsonPropertyName("dcv_method")] string DcvMethod,
    [property: JsonPropertyName("skip_approval")] bool SkipApproval)
{
    /// <summary>Describes the body without the CSR.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "DigiCertReissueBodyWire { *** }";
    }
}
