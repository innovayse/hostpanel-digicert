using System.Net;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;

/// <summary>The successful answer to a call, read completely within the limits.</summary>
/// <param name="Status">The HTTP status, always a success.</param>
/// <param name="Text">The body; empty for an answer without one.</param>
internal sealed record DigiCertReply(HttpStatusCode Status, string Text);
