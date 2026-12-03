using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Hostpanel.Sdk.Plugins.Certificates;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;

/// <summary>
/// Reads the PEM file of a <c>pem_noroot</c> download (the end-entity certificate and its intermediates) into an
/// <see cref="IssuedCertificate"/>. The reference does not state the order of the blocks, so the leaf is found as the one
/// certificate that is not a CA, and the chain is ordered from the leaf's issuer upwards by subject and issuer. The serial
/// number and validity are read from the leaf itself, never from a separate answer. A file that holds a private key block
/// of any kind is refused whole.
/// </summary>
internal static class DigiCertPemBundle
{
    /// <summary>The label of a certificate block.</summary>
    private const string CertificateLabel = "CERTIFICATE";

    /// <summary>The words every PEM private key block carries in its label.</summary>
    private const string PrivateKeyMarker = "PRIVATE KEY";

    /// <summary>The most certificates a bundle may hold; a real chain is two to four.</summary>
    private const int MaxCertificates = 10;

    /// <summary>Reads a bundle.</summary>
    /// <param name="pem">The PEM text CertCentral answered.</param>
    /// <returns>The certificate, or <see langword="null"/> when the text holds a key, holds no certificate, holds a block that does not parse, or has no single leaf.</returns>
    public static IssuedCertificate? TryRead(string pem)
    {
        if (string.IsNullOrWhiteSpace(pem) || pem.Contains(PrivateKeyMarker, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var certificates = new List<X509Certificate2>();
        try
        {
            if (!TryParseAll(pem, certificates))
            {
                return null;
            }

            var leaves = certificates.Where(certificate => !IsAuthority(certificate)).ToList();
            if (leaves.Count != 1)
            {
                return null;
            }

            var leaf = leaves[0];
            var chain = Chain(leaf, certificates);
            return new IssuedCertificate(
                leaf.ExportCertificatePem(),
                string.Join('\n', chain.Select(certificate => certificate.ExportCertificatePem())),
                leaf.SerialNumber.ToUpperInvariant(),
                new DateTimeOffset(leaf.NotBefore.ToUniversalTime(), TimeSpan.Zero),
                new DateTimeOffset(leaf.NotAfter.ToUniversalTime(), TimeSpan.Zero));
        }
        finally
        {
            foreach (var certificate in certificates)
            {
                certificate.Dispose();
            }
        }
    }

    /// <summary>Parses every PEM block of the text; each must be a certificate.</summary>
    /// <param name="pem">The text.</param>
    /// <param name="certificates">Receives the certificates.</param>
    /// <returns><see langword="false"/> when a block is not a certificate or does not parse, there is none, or there are too many.</returns>
    private static bool TryParseAll(string pem, List<X509Certificate2> certificates)
    {
        var rest = pem.AsSpan();
        while (PemEncoding.TryFind(rest, out var fields))
        {
            if (!rest[fields.Label].SequenceEqual(CertificateLabel) || certificates.Count == MaxCertificates)
            {
                return false;
            }

            var der = new byte[fields.DecodedDataLength];
            if (!Convert.TryFromBase64Chars(rest[fields.Base64Data], der, out _))
            {
                return false;
            }

            try
            {
                certificates.Add(new X509Certificate2(der));
            }
            catch (CryptographicException)
            {
                return false;
            }

            rest = rest[fields.Location.End..];
        }

        return certificates.Count > 0;
    }

    /// <summary>Tells whether a certificate is a certificate authority by its basic constraints.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns><see langword="true"/> for a CA.</returns>
    private static bool IsAuthority(X509Certificate2 certificate)
    {
        return certificate.Extensions.OfType<X509BasicConstraintsExtension>().Any(extension => extension.CertificateAuthority);
    }

    /// <summary>Orders the intermediates from the leaf's issuer upwards; one that is not on the path is left out.</summary>
    /// <param name="leaf">The leaf.</param>
    /// <param name="certificates">Every certificate of the bundle.</param>
    /// <returns>The chain.</returns>
    private static List<X509Certificate2> Chain(X509Certificate2 leaf, List<X509Certificate2> certificates)
    {
        var chain = new List<X509Certificate2>();
        var current = leaf;
        while (chain.Count < certificates.Count)
        {
            var issuer = certificates.FirstOrDefault(candidate =>
                !ReferenceEquals(candidate, current)
                && !chain.Contains(candidate)
                && IsAuthority(candidate)
                && candidate.SubjectName.RawData.AsSpan().SequenceEqual(current.IssuerName.RawData));
            if (issuer is null)
            {
                break;
            }

            chain.Add(issuer);
            current = issuer;
        }

        return chain;
    }
}
