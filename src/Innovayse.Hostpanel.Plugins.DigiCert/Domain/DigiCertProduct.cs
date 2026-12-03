namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>One product of the account's product list.</summary>
/// <param name="NameId">The product id, such as <c>ssl_dv_geotrust</c>.</param>
/// <param name="Name">The display name.</param>
/// <param name="Group">The product group, such as <c>dv_ssl_certificate</c>.</param>
public sealed record DigiCertProduct(string NameId, string Name, string Group);
