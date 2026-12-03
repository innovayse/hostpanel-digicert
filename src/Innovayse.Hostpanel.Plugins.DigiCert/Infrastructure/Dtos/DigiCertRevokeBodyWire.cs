using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The body of <c>PUT certificate/{id}/revoke</c>. No comment is sent: the reference names it both <c>comment</c> and <c>comments</c>.</summary>
/// <param name="RevocationReason">The revocation reason word.</param>
internal sealed record DigiCertRevokeBodyWire(
    [property: JsonPropertyName("revocation_reason")] string RevocationReason);
