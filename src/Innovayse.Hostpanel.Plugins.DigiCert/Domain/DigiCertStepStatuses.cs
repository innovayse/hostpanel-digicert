using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// The status words of one name's domain validation (Glossary, Domain validation status, and the <c>unapproved</c> word
/// the order validation answer uses), read by their exact names.
/// </summary>
public static class DigiCertStepStatuses
{
    /// <summary>Validation of the name has not finished.</summary>
    public const string Pending = "pending";

    /// <summary>The name is not validated yet; the answer then names the method.</summary>
    public const string Unapproved = "unapproved";

    /// <summary>Control of the name is proven.</summary>
    public const string Approved = "approved";

    /// <summary>Validation of the name was rejected.</summary>
    public const string Rejected = "rejected";

    /// <summary>An earlier validation of the name has expired.</summary>
    public const string Expired = "expired";

    /// <summary>Reads a step word as an SDK step status.</summary>
    /// <param name="word">The word CertCentral answered.</param>
    /// <returns>The status, or <see langword="null"/> for a word that is not known.</returns>
    public static CertificateValidationStepStatus? ToStatus(string? word)
    {
        return word switch
        {
            Pending or Unapproved => CertificateValidationStepStatus.Pending,
            Approved => CertificateValidationStepStatus.Passed,
            Rejected or Expired => CertificateValidationStepStatus.Failed,
            _ => null,
        };
    }
}
