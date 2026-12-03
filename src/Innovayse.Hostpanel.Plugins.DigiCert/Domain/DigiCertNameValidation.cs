namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The domain validation of one or more names of an order, as the order validation answer lists it.</summary>
/// <param name="Status">The status word, one of <see cref="DigiCertStepStatuses"/> or a word the plugin does not know.</param>
/// <param name="Method">The DCV method word CertCentral names while the names are not approved, otherwise <see langword="null"/>.</param>
/// <param name="DnsNames">The names this validation covers; empty when CertCentral listed none.</param>
/// <param name="BaseDomain">The base domain of the names, or <see langword="null"/>.</param>
public sealed record DigiCertNameValidation(string Status, string? Method, IReadOnlyList<string> DnsNames, string? BaseDomain);
