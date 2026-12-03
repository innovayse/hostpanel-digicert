namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The details of one product, as CertCentral's product info answers them.</summary>
/// <param name="NameId">The product id.</param>
/// <param name="Name">The display name.</param>
/// <param name="ValidationType">The <c>validation_type</c> word (<c>DV</c>, <c>OV</c>, <c>EV</c> and others), or <see langword="null"/>.</param>
/// <param name="OrderValidityYears">The order validity periods the product is sold for, in years.</param>
/// <param name="AdditionalNamesAllowed">Whether a certificate may carry names besides the common name.</param>
/// <param name="WildcardsAllowed">Whether the product secures wildcard names.</param>
public sealed record DigiCertProductInfo(
    string NameId,
    string Name,
    string? ValidationType,
    IReadOnlyList<int> OrderValidityYears,
    bool AdditionalNamesAllowed,
    bool WildcardsAllowed);
