using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

/// <summary>
/// Synthetic key material made at run time, so no real certificate or key is in the repository: a CSR, and a small chain
/// (root, intermediate, leaf) whose PEM text the fake CertCentral answers to a download. The keys never leave this class.
/// </summary>
internal static class TestCertificates
{
    /// <summary>The common name the test certificates and the CSR carry.</summary>
    public const string CommonName = "shop.example.test";

    /// <summary>The start of validity of the test leaf.</summary>
    public static readonly DateTimeOffset LeafNotBefore = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>The end of validity of the test leaf.</summary>
    public static readonly DateTimeOffset LeafNotAfter = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>The bundle a <c>pem_noroot</c> download answers, made once: the leaf first, then the intermediate.</summary>
    private static readonly Lazy<(string LeafPem, string IntermediatePem, string LeafSerial)> Made = new(Make);

    /// <summary>Gets the PEM of the leaf.</summary>
    public static string LeafPem => Made.Value.LeafPem;

    /// <summary>Gets the PEM of the intermediate.</summary>
    public static string IntermediatePem => Made.Value.IntermediatePem;

    /// <summary>Gets the serial number of the leaf, upper case hexadecimal.</summary>
    public static string LeafSerial => Made.Value.LeafSerial;

    /// <summary>Gets the text CertCentral answers to a <c>pem_noroot</c> download: intermediate first, so the plugin has to find the leaf.</summary>
    public static string NoRootBundle => IntermediatePem + "\n" + LeafPem;

    /// <summary>Makes a CSR in PEM form for the common name.</summary>
    /// <returns>The CSR.</returns>
    public static string Csr()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=" + CommonName, key, HashAlgorithmName.SHA256);
        return request.CreateSigningRequestPem();
    }

    /// <summary>Makes the chain.</summary>
    /// <returns>The PEM texts.</returns>
    private static (string LeafPem, string IntermediatePem, string LeafSerial) Make()
    {
        using var rootKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var rootRequest = new CertificateRequest("CN=Test Root", rootKey, HashAlgorithmName.SHA256);
        rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var root = rootRequest.CreateSelfSigned(LeafNotBefore.AddYears(-5), LeafNotAfter.AddYears(5));

        using var intermediateKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var intermediateRequest = new CertificateRequest("CN=Test Intermediate", intermediateKey, HashAlgorithmName.SHA256);
        intermediateRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var intermediate = intermediateRequest.Create(root, LeafNotBefore.AddYears(-1), LeafNotAfter.AddYears(1), [1, 2, 3, 4]);
        using var intermediateWithKey = intermediate.CopyWithPrivateKey(intermediateKey);

        using var leafKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var leafRequest = new CertificateRequest("CN=" + CommonName, leafKey, HashAlgorithmName.SHA256);
        leafRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        using var leaf = leafRequest.Create(intermediateWithKey, LeafNotBefore, LeafNotAfter, [0x0A, 0x1B, 0x2C, 0x3D]);

        return (leaf.ExportCertificatePem(), intermediate.ExportCertificatePem(), leaf.SerialNumber);
    }
}
