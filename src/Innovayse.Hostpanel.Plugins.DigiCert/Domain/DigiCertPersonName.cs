using Hostpanel.Sdk.Plugins.Certificates;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// A contact name in the two parts CertCentral requires (<c>first_name</c>, <c>last_name</c>). The host's given and family
/// names are used when both are set. Otherwise the one-part contact name is split at its first space: the first word is the
/// given name and the rest the family name. A name of one word cannot be split without inventing a part, so it is refused.
/// Personal data: it prints masked.
/// </summary>
/// <param name="First">The given name.</param>
/// <param name="Last">The family name.</param>
public sealed record DigiCertPersonName(string First, string Last)
{
    /// <summary>Reads the name of an organization contact: its given and family names when both are set, else its split contact name.</summary>
    /// <param name="contact">The organization contact.</param>
    /// <returns>The two parts, or <see langword="null"/> when neither form gives both.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="contact"/> is <see langword="null"/>.</exception>
    public static DigiCertPersonName? Of(CertificateOrganizationContact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        var given = contact.GivenName?.Trim();
        var family = contact.FamilyName?.Trim();
        return !string.IsNullOrEmpty(given) && !string.IsNullOrEmpty(family)
            ? new DigiCertPersonName(given, family)
            : TrySplit(contact.ContactName);
    }

    /// <summary>Splits a full name.</summary>
    /// <param name="fullName">The name as the host collected it.</param>
    /// <returns>The two parts, or <see langword="null"/> when the name has fewer than two words.</returns>
    public static DigiCertPersonName? TrySplit(string? fullName)
    {
        var text = fullName?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var space = text.IndexOf(' ', StringComparison.Ordinal);
        if (space < 0)
        {
            return null;
        }

        var last = text[(space + 1)..].Trim();
        return last.Length == 0 ? null : new DigiCertPersonName(text[..space], last);
    }

    /// <summary>Describes the name without its parts, so a log line or an assertion cannot leak them.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "DigiCertPersonName { *** }";
    }
}
