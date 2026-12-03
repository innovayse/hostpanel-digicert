using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The answer CertCentral gave to a revoke request.</summary>
/// <param name="Outcome">Whether the certificate is revoked or a request waits for approval.</param>
public sealed record DigiCertRevocation(DigiCertRevokeOutcome Outcome);
