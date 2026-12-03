namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// Where the CertCentral Services API answers. The API has one address, so a saved server record may only repeat it; the
/// key is never sent anywhere else.
/// </summary>
public static class DigiCertConnectionDefaults
{
    /// <summary>The host name of the CertCentral Services API.</summary>
    public const string Host = "www.digicert.com";

    /// <summary>The HTTPS port of the API.</summary>
    public const int Port = 443;

    /// <summary>The path every Services API v2 call starts with, without slashes at either end.</summary>
    public const string BasePath = "services/v2";
}
