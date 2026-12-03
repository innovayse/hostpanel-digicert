using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Application;

/// <summary>Turns a clear, final failure of CertCentral into the SDK answer of an operation. The one place this mapping is made.</summary>
internal static class DigiCertOutcomes
{
    /// <summary>Builds the answer of an operation that returns a value.</summary>
    /// <typeparam name="T">The kind of value.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <returns><c>NotFound</c> for a missing order, otherwise <c>Refused</c> with the failure's reason.</returns>
    public static ValueResult<T, PanelRefusalReason> Value<T>(DigiCertFailure failure)
        where T : class
    {
        return failure.Kind == DigiCertFailureKind.NotFound
            ? ValueResult<T, PanelRefusalReason>.NotFound()
            : ValueResult<T, PanelRefusalReason>.Refused(failure.Reason);
    }

    /// <summary>Builds the answer of an operation that returns no value.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns><c>NotFound</c> for a missing order, otherwise <c>Refused</c> with the failure's reason.</returns>
    public static PanelActionResult Action(DigiCertFailure failure)
    {
        return failure.Kind == DigiCertFailureKind.NotFound
            ? PanelActionResult.NotFound()
            : PanelActionResult.Refused(failure.Reason);
    }
}
