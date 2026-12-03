using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The body of every CertCentral error answer: <c>{"errors":[{"code":...,"message":...}]}</c>. The message is never read.</summary>
/// <param name="Errors">The errors; the first code decides.</param>
internal sealed record DigiCertErrorsWire(
    [property: JsonPropertyName("errors")] IReadOnlyList<DigiCertErrorWire>? Errors);
