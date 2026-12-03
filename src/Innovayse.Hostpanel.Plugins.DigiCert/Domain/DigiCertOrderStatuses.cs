using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// The order status words of CertCentral (Glossary, Order status) and what each means for the host. A word is read by its
/// exact name; a word not listed here is never guessed at, least of all as issued.
/// </summary>
public static class DigiCertOrderStatuses
{
    /// <summary>The order waits for an administrator of the CertCentral account to approve it.</summary>
    public const string NeedsApproval = "needs_approval";

    /// <summary>The order is submitted and validation runs.</summary>
    public const string Pending = "pending";

    /// <summary>CertCentral is processing the order.</summary>
    public const string Processing = "processing";

    /// <summary>Validation is complete and the certificate waits to be collected.</summary>
    public const string WaitingPickup = "waiting_pickup";

    /// <summary>A reissue of an issued certificate is in progress.</summary>
    public const string ReissuePending = "reissue_pending";

    /// <summary>The certificate is issued.</summary>
    public const string Issued = "issued";

    /// <summary>CertCentral rejected the order.</summary>
    public const string Rejected = "rejected";

    /// <summary>The certificate was revoked.</summary>
    public const string Revoked = "revoked";

    /// <summary>The order was cancelled.</summary>
    public const string Canceled = "canceled";

    /// <summary>The certificate is past its validity.</summary>
    public const string Expired = "expired";

    /// <summary>Reads a status word as an SDK status.</summary>
    /// <param name="word">The word CertCentral answered.</param>
    /// <returns>The status, or <see langword="null"/> for a word that is not known, which the caller must not guess at.</returns>
    public static CertificateStatus? ToStatus(string? word)
    {
        return word switch
        {
            NeedsApproval => CertificateStatus.Pending,
            Pending or Processing or WaitingPickup => CertificateStatus.Validating,

            // The earlier certificate stays valid during a reissue, but the order is only reported issued once the new
            // one is, so the host never downloads a certificate that is about to be replaced.
            ReissuePending => CertificateStatus.Validating,
            Issued => CertificateStatus.Issued,
            Rejected => CertificateStatus.Rejected,
            Revoked => CertificateStatus.Revoked,
            Canceled => CertificateStatus.Cancelled,
            Expired => CertificateStatus.Expired,
            _ => null,
        };
    }

    /// <summary>Tells whether CertCentral cancels an order in this state: a new or renewed order that is not issued.</summary>
    /// <param name="word">The status word.</param>
    /// <returns><see langword="true"/> for an order that can still be cancelled.</returns>
    public static bool IsCancellable(string word)
    {
        return word is NeedsApproval or Pending or Processing or WaitingPickup;
    }
}
