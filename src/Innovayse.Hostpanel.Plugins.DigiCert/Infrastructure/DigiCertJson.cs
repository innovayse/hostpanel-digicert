using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;

/// <summary>
/// How the plugin reads and writes CertCentral's JSON: the plain defaults. Member names match exactly, as the Wire records
/// pin them, and a number is read from a number only, so an answer that only looks like CertCentral's is not taken for it.
/// </summary>
internal static class DigiCertJson
{
    /// <summary>The options every read and write uses.</summary>
    public static readonly JsonSerializerOptions Options = new();
}
