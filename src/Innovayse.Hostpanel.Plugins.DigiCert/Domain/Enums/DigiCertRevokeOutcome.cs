namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

/// <summary>What CertCentral did with a revoke request. The values start at 1 and are never renumbered.</summary>
public enum DigiCertRevokeOutcome
{
    /// <summary>The certificate was revoked (HTTP 204).</summary>
    Revoked = 1,

    /// <summary>A revoke request was created and waits for an administrator of the account (HTTP 201).</summary>
    Requested = 2,
}
