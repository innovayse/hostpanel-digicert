namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>A reissue the plugin requests, in CertCentral's terms. It holds the CSR, so it prints without it.</summary>
/// <param name="OrderId">The order whose certificate is reissued.</param>
/// <param name="Csr">The new CSR in one-line form. Never logged.</param>
/// <param name="CommonName">The common name.</param>
/// <param name="Sans">The names besides the common name.</param>
/// <param name="DcvMethod">The DCV method word.</param>
public sealed record DigiCertReissue(long OrderId, string Csr, string CommonName, IReadOnlyList<string> Sans, string DcvMethod)
{
    /// <summary>Describes the reissue without its CSR.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"DigiCertReissue {{ OrderId = {OrderId}, Csr = *** }}";
    }
}
