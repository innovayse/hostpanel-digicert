using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>
/// The <c>certificate</c> object of an order or a reissue. It holds the CSR, so it prints without it. It never carries
/// <c>organization_units</c>: the CA/Browser Forum Baseline Requirements forbid the OU subject attribute in publicly-trusted
/// TLS certificates (Ballot SC47), and this plugin sells TLS certificates only.
/// </summary>
/// <param name="CommonName">The common name.</param>
/// <param name="DnsNames">The names besides the common name, or <see langword="null"/> for none.</param>
/// <param name="Csr">The CSR in one-line PEM form.</param>
/// <param name="SignatureHash">The signature hash, such as <c>sha256</c>.</param>
internal sealed record DigiCertCertificateBodyWire(
    [property: JsonPropertyName("common_name")] string CommonName,
    [property: JsonPropertyName("dns_names"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? DnsNames,
    [property: JsonPropertyName("csr")] string Csr,
    [property: JsonPropertyName("signature_hash")] string SignatureHash)
{
    /// <summary>Describes the object without the CSR.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"DigiCertCertificateBodyWire {{ CommonName = {CommonName}, Csr = *** }}";
    }
}
