using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;

/// <summary>
/// Where the CertCentral Services API answers and the API key requests carry. The API has one address,
/// <see cref="DigiCertConnectionDefaults.Host"/> over HTTPS on port <see cref="DigiCertConnectionDefaults.Port"/>, and the
/// key is sent nowhere else: a server record that names another host or port, or is not saved with SSL, gets no endpoint.
/// The key travels only in the <c>X-DC-DEVKEY</c> header, never in an address, and never appears in <see cref="ToString"/>.
/// </summary>
public sealed class DigiCertEndpoint
{
    /// <summary>The header CertCentral reads the API key from.</summary>
    public const string KeyHeader = "X-DC-DEVKEY";

    /// <summary>The separator between two query arguments.</summary>
    private const string ArgumentSeparator = "&";

    /// <summary>The separator between the name and the value of a query argument.</summary>
    private const string ValueSeparator = "=";

    /// <summary>The address of the API: the one host, HTTPS, the standard port.</summary>
    private static readonly Uri ApiAddress =
        new UriBuilder(Uri.UriSchemeHttps, DigiCertConnectionDefaults.Host, DigiCertConnectionDefaults.Port).Uri;

    /// <summary>The API key, private so only <see cref="Sign"/> reads it.</summary>
    private readonly string _key;

    /// <summary>Initializes the endpoint.</summary>
    /// <param name="key">The API key.</param>
    private DigiCertEndpoint(string key)
    {
        _key = key;
    }

    /// <summary>Gets the address of the API, ending at its root.</summary>
    public Uri BaseAddress => ApiAddress;

    /// <summary>Builds the endpoint of a server record the host saved.</summary>
    /// <param name="server">The record: host name, optional port, the SSL setting and the API token that holds the key.</param>
    /// <returns>The endpoint, or <see langword="null"/> when there is no key, the key holds a space or a control character, the record is not saved with SSL, or the host or port is not the API's.</returns>
    public static DigiCertEndpoint? TryCreate(PanelServerConnection server)
    {
        if (!server.UseSsl || string.IsNullOrWhiteSpace(server.ApiToken) || server.ApiToken.Any(IsUnsafeInHeader))
        {
            return null;
        }

        var isApiHost = string.Equals(server.Hostname, DigiCertConnectionDefaults.Host, StringComparison.OrdinalIgnoreCase);
        var isApiPort = server.Port is null || server.Port == DigiCertConnectionDefaults.Port;
        return isApiHost && isApiPort ? new DigiCertEndpoint(server.ApiToken) : null;
    }

    /// <summary>Builds the address of a call.</summary>
    /// <param name="path">The path below <c>services/v2</c>, its segments already escaped, such as <c>order/certificate/42</c>.</param>
    /// <param name="query">The query arguments in clear text.</param>
    /// <returns>The absolute address with the arguments escaped.</returns>
    public Uri Resolve(string path, IEnumerable<KeyValuePair<string, string>> query)
    {
        var text = string.Join(
            ArgumentSeparator,
            query.Select(pair => Uri.EscapeDataString(pair.Key) + ValueSeparator + Uri.EscapeDataString(pair.Value)));
        return new UriBuilder(BaseAddress) { Path = $"/{DigiCertConnectionDefaults.BasePath}/{path}", Query = text }.Uri;
    }

    /// <summary>Puts the API key on a request.</summary>
    /// <param name="message">The request.</param>
    public void Sign(HttpRequestMessage message)
    {
        message.Headers.TryAddWithoutValidation(KeyHeader, _key);
    }

    /// <summary>Describes the endpoint without its key, so a log line or a failed assertion cannot leak it.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"DigiCertEndpoint {{ BaseAddress = {BaseAddress}, Key = *** }}";
    }

    /// <summary>Tells whether a character of a key would break a header: a space or a control character.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a space or a control character.</returns>
    private static bool IsUnsafeInHeader(char character)
    {
        return char.IsWhiteSpace(character) || char.IsControl(character);
    }
}
