namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>An order as CertCentral's order info answers it, reduced to what the plugin acts on.</summary>
/// <param name="Id">The CertCentral order id.</param>
/// <param name="Status">The order status word, one of <see cref="DigiCertOrderStatuses"/> or a word the plugin does not know.</param>
/// <param name="CertificateId">The id of the order's current certificate, or <see langword="null"/> when CertCentral named none.</param>
public sealed record DigiCertOrder(long Id, string Status, long? CertificateId);
