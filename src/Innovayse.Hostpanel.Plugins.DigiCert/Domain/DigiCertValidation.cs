namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The validation state of an order. Organization validations are not read: their status words are not documented.</summary>
/// <param name="OrderDcvMethod">The DCV method word of the order, or <see langword="null"/>.</param>
/// <param name="Names">The validations of the order's names.</param>
public sealed record DigiCertValidation(string? OrderDcvMethod, IReadOnlyList<DigiCertNameValidation> Names);
