using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>One order of an alternative order id lookup.</summary>
/// <param name="OrderId">The order id.</param>
internal sealed record DigiCertAlternateOrderWire(
    [property: JsonPropertyName("order_id")] long OrderId);
