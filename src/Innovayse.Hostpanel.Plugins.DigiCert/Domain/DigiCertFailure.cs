using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>A clear, final error answer of CertCentral, classified. It holds CertCentral's short error code and never its message.</summary>
/// <param name="Kind">Whether the order is missing or the request was refused.</param>
/// <param name="Reason">The SDK refusal reason; <see cref="PanelRefusalReason.Other"/> for a missing order, where it is not used.</param>
/// <param name="Code">CertCentral's short error code, such as <c>csr_invalid_key_size</c>, or an empty text when the answer had none. Safe to log: it is a fixed vendor word, never caller data.</param>
public sealed record DigiCertFailure(DigiCertFailureKind Kind, PanelRefusalReason Reason, string Code);
