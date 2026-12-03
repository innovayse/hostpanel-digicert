using System.Security.Cryptography;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// The two references of an order. The host's service reference travels to CertCentral as the order's
/// <c>alternative_order_id</c>, which CertCentral can search by, so a retry after a lost answer finds the order instead of
/// buying a second one. CertCentral accepts an alphanumeric value of at most 64 characters there, and the host's reference
/// has no such promise, so the plugin sends the lower case hexadecimal SHA-256 of it: always 64 characters, always
/// alphanumeric, and the same for the same reference. The provisioning reference the host keeps is CertCentral's numeric
/// order id.
/// </summary>
public static class DigiCertOrderReference
{
    /// <summary>The longest numeric order id the plugin accepts, in digits; a longer one is not an order id of ours.</summary>
    private const int MaxOrderIdDigits = 18;

    /// <summary>Builds the alternative order id CertCentral stores for a service reference.</summary>
    /// <param name="serviceReference">The host's reference of the order; not empty.</param>
    /// <returns>64 lower case hexadecimal characters.</returns>
    /// <exception cref="ArgumentException">The reference is empty or white space.</exception>
    public static string AlternativeOrderId(string serviceReference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceReference);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(serviceReference));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>Reads the CertCentral order id out of a provisioning reference.</summary>
    /// <param name="provisioningRef">The reference the host kept, or <see langword="null"/>.</param>
    /// <returns>The order id, or <see langword="null"/> when the reference is not a positive decimal number of ours.</returns>
    public static long? TryParseOrderId(string? provisioningRef)
    {
        if (string.IsNullOrEmpty(provisioningRef)
            || provisioningRef.Length > MaxOrderIdDigits
            || !provisioningRef.All(char.IsAsciiDigit))
        {
            return null;
        }

        var id = long.Parse(provisioningRef, System.Globalization.CultureInfo.InvariantCulture);
        return id > 0 ? id : null;
    }

    /// <summary>Writes an order id as the provisioning reference the host keeps.</summary>
    /// <param name="orderId">The CertCentral order id.</param>
    /// <returns>The id in invariant decimal digits.</returns>
    public static string ToProvisioningRef(long orderId)
    {
        return orderId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
