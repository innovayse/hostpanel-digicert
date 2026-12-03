namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

/// <summary>One request the plugin sent to the fake CertCentral, captured for assertions.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Scheme">The scheme of the address.</param>
/// <param name="Host">The host the request was addressed to.</param>
/// <param name="Port">The port the request was addressed to.</param>
/// <param name="Path">The absolute path, with <c>/services/v2</c>.</param>
/// <param name="Query">The query exactly as sent; empty for none.</param>
/// <param name="Body">The body as sent; empty when there was none.</param>
/// <param name="DevKey">The <c>X-DC-DEVKEY</c> header as sent; empty when the request carried none.</param>
/// <param name="Authorization">The <c>Authorization</c> header as sent; empty when the request carried none.</param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    string Scheme,
    string Host,
    int Port,
    string Path,
    string Query,
    string Body,
    string DevKey,
    string Authorization);
