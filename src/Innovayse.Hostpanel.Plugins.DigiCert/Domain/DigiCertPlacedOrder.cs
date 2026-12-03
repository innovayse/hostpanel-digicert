namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The answer CertCentral gives to a new order or a reissue: the order it is part of.</summary>
/// <param name="OrderId">The CertCentral order id.</param>
public sealed record DigiCertPlacedOrder(long OrderId);
