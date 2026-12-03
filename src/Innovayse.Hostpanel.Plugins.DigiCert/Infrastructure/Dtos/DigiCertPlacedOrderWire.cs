using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

/// <summary>The answer of a new order or a reissue: the order id, with fields the plugin does not need left unread.</summary>
/// <param name="Id">The order id.</param>
internal sealed record DigiCertPlacedOrderWire(
    [property: JsonPropertyName("id")] long Id);
