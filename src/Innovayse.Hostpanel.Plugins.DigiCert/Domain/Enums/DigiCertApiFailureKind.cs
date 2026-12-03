namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

/// <summary>
/// Why a call to CertCentral ended with an unknown outcome and was thrown as a
/// <see cref="Exceptions.DigiCertApiException"/>. A caller decides from the kind, never from the message. The values start
/// at 1 and are never renumbered.
/// </summary>
public enum DigiCertApiFailureKind
{
    /// <summary>An answer the plugin cannot act on: a client error without CertCentral's error body, a redirect, a body that is not the expected JSON or PEM, or an answer from another host.</summary>
    Unexpected = 1,

    /// <summary>CertCentral answered HTTP 429 (<c>request_limit_exceeded</c>).</summary>
    RateLimited = 2,

    /// <summary>CertCentral answered HTTP 500 or above.</summary>
    ServerError = 3,

    /// <summary>CertCentral could not be reached or the connection broke before the answer was complete.</summary>
    Unreachable = 4,

    /// <summary>CertCentral did not answer within the deadline of one call.</summary>
    TimedOut = 5,
}
