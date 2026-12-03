namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The account's price of one product for one order validity period.</summary>
/// <param name="NameId">The product id.</param>
/// <param name="Years">The order validity in years (<c>lifetime</c>).</param>
/// <param name="Cost">The cost in whole units of <paramref name="Currency"/>, as CertCentral states it.</param>
/// <param name="Currency">The ISO 4217 code, upper case.</param>
public sealed record DigiCertPrice(string NameId, int Years, decimal Cost, string Currency);
