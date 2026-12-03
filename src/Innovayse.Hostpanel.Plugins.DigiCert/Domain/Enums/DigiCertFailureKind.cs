namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

/// <summary>What a clear, final error answer of CertCentral means. The values start at 1 and are never renumbered.</summary>
public enum DigiCertFailureKind
{
    /// <summary>CertCentral does not hold the order (HTTP 404 with a <c>not_found</c> code).</summary>
    NotFound = 1,

    /// <summary>CertCentral refused the request; the failure carries the SDK refusal reason.</summary>
    Refused = 2,
}
