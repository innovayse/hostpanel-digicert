using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// The domain control validation words of CertCentral (Glossary, DCV methods) the plugin uses, and their meaning in the
/// SDK. Only the four methods the SDK knows are sent; any other word read back is not guessed at.
/// </summary>
public static class DigiCertDcvMethods
{
    /// <summary>An approval e-mail to an address of the domain.</summary>
    public const string Email = "email";

    /// <summary>A random value served at <c>/.well-known/pki-validation/fileauth.txt</c> over HTTP.</summary>
    public const string HttpToken = "http-token";

    /// <summary>A CNAME record at <c>_dnsauth</c> pointing to the random value below <c>dcv.digicert.com</c>.</summary>
    public const string DnsCnameToken = "dns-cname-token";

    /// <summary>A TXT record holding the random value, at the domain or at <c>_dnsauth</c> below it.</summary>
    public const string DnsTxtToken = "dns-txt-token";

    /// <summary>Writes the CertCentral word of an SDK method.</summary>
    /// <param name="method">The method the client chose.</param>
    /// <returns>The word.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The method is not one the SDK defines.</exception>
    public static string ToWire(CertificateDcvMethod method)
    {
        return method switch
        {
            CertificateDcvMethod.Email => Email,
            CertificateDcvMethod.Http => HttpToken,
            CertificateDcvMethod.Cname => DnsCnameToken,
            CertificateDcvMethod.DnsTxt => DnsTxtToken,
            _ => throw new ArgumentOutOfRangeException(nameof(method), method, "Unknown validation method."),
        };
    }

    /// <summary>Reads a CertCentral word as an SDK method, by its exact name.</summary>
    /// <param name="word">The word CertCentral answered, or <see langword="null"/>.</param>
    /// <returns>The method, or <see langword="null"/> for a word the SDK has no method for.</returns>
    public static CertificateDcvMethod? FromWire(string? word)
    {
        return word switch
        {
            Email => CertificateDcvMethod.Email,
            HttpToken => CertificateDcvMethod.Http,
            DnsCnameToken => CertificateDcvMethod.Cname,
            DnsTxtToken => CertificateDcvMethod.DnsTxt,
            _ => null,
        };
    }
}
