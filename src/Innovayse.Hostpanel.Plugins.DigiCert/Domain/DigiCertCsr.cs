namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// Prepares a CSR for CertCentral, which wants the PEM text, header and footer included, without line breaks. The host has
/// already parsed the CSR and checked its key and names; this is the last guard before it leaves: text that holds a
/// private key block is never sent, and the CSR itself is never logged or put into a message.
/// </summary>
public static class DigiCertCsr
{
    /// <summary>The header of a PKCS #10 request in PEM form.</summary>
    private const string Header = "-----BEGIN CERTIFICATE REQUEST-----";

    /// <summary>The footer of a PKCS #10 request in PEM form.</summary>
    private const string Footer = "-----END CERTIFICATE REQUEST-----";

    /// <summary>The words every PEM private key block carries in its header, whatever the algorithm.</summary>
    private const string PrivateKeyMarker = "PRIVATE KEY";

    /// <summary>The most characters of a CSR the plugin sends (64 KiB); a request a CA accepts is a few kilobytes.</summary>
    private const int MaxLength = 64 * 1024;

    /// <summary>Turns a PEM CSR into the one-line form CertCentral reads.</summary>
    /// <param name="pem">The CSR in PEM form.</param>
    /// <returns>The CSR without line breaks, or <see langword="null"/> when the text is not exactly one CSR block, is too long, or holds a private key.</returns>
    public static string? TryFlatten(string? pem)
    {
        if (string.IsNullOrWhiteSpace(pem) || pem.Length > MaxLength)
        {
            return null;
        }

        if (pem.Contains(PrivateKeyMarker, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var text = pem.Trim();
        var isOneBlock = text.Length >= Header.Length + Footer.Length
            && text.StartsWith(Header, StringComparison.Ordinal)
            && text.EndsWith(Footer, StringComparison.Ordinal)
            && text.IndexOf(Header, 1, StringComparison.Ordinal) < 0;
        if (!isOneBlock)
        {
            return null;
        }

        var body = text[Header.Length..^Footer.Length];
        if (!body.All(character => char.IsWhiteSpace(character) || IsBase64Character(character)))
        {
            return null;
        }

        return string.Concat(text.Where(character => character is not ('\r' or '\n')));
    }

    /// <summary>Tells whether a character belongs to the standard base64 alphabet, padding included.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a letter, digit, <c>+</c>, <c>/</c> or <c>=</c>.</returns>
    private static bool IsBase64Character(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character is '+' or '/' or '=';
    }
}
