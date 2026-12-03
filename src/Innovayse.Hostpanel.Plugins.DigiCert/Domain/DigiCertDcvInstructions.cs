namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// What a client publishes to prove control of a name with a CertCentral random value, as the DV certificate lifecycle
/// documentation states it: the value in <c>/.well-known/pki-validation/fileauth.txt</c> on each name over HTTP, or a
/// CNAME at <c>_dnsauth</c> pointing to the value below <c>dcv.digicert.com</c>, or (for <c>dns-txt-token</c>) a TXT record
/// at <c>_dnsauth</c> holding the value itself; DigiCert accepts the TXT record at the name or at <c>_dnsauth.</c>name, and the
/// dedicated label keeps it apart from other TXT records of the zone apex. These are published anyway, so they are
/// not secrets.
/// </summary>
public static class DigiCertDcvInstructions
{
    /// <summary>The path of the HTTP validation file.</summary>
    public const string HttpPath = "/.well-known/pki-validation/fileauth.txt";

    /// <summary>The label of the CNAME validation record.</summary>
    public const string CnameLabel = "_dnsauth";

    /// <summary>The zone the CNAME validation record points into.</summary>
    public const string CnameZone = "dcv.digicert.com";

    /// <summary>Builds the address the validation file must be served at.</summary>
    /// <param name="name">The exact name being validated.</param>
    /// <returns>The <c>http</c> address; CertCentral checks it on port 80.</returns>
    public static string HttpUrl(string name)
    {
        return $"http://{name}{HttpPath}";
    }

    /// <summary>Builds the host name of the CNAME record.</summary>
    /// <param name="domain">The domain being validated (the base domain when CertCentral names one).</param>
    /// <returns>The record's host name.</returns>
    public static string CnameHost(string domain)
    {
        return $"{CnameLabel}.{Bare(domain)}";
    }

    /// <summary>Builds the name of the TXT record; its value is the random value of the order itself.</summary>
    /// <param name="domain">The domain being validated (the base domain when CertCentral names one).</param>
    /// <returns>The record's fully qualified name.</returns>
    public static string TxtRecordName(string domain)
    {
        return $"{CnameLabel}.{Bare(domain)}";
    }

    /// <summary>Builds the target of the CNAME record.</summary>
    /// <param name="randomValue">The random value of the order.</param>
    /// <returns>The record's target.</returns>
    public static string CnameTarget(string randomValue)
    {
        return $"{randomValue}.{CnameZone}";
    }

    /// <summary>Drops a wildcard label: a record for <c>*.example.com</c> is published at <c>example.com</c>.</summary>
    /// <param name="domain">The domain, possibly a wildcard name.</param>
    /// <returns>The domain without a leading <c>*.</c>.</returns>
    private static string Bare(string domain)
    {
        return domain.StartsWith("*.", StringComparison.Ordinal) ? domain[2..] : domain;
    }
}
