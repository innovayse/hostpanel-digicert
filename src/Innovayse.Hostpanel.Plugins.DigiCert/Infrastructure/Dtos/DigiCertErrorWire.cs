using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>One error of an error answer. Only the code is mapped; the message is not part of the shape, so it is never read.</summary>
/// <param name="Code">The short error code, such as <c>not_found|order</c>.</param>
internal sealed record DigiCertErrorWire(
    [property: JsonPropertyName("code")] string? Code);
