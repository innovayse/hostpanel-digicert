using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The <c>order_validity</c> object of an order.</summary>
/// <param name="Years">The order validity in years.</param>
internal sealed record DigiCertOrderValidityWire(
    [property: JsonPropertyName("years")] int Years);
