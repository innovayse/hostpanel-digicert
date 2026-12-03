using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// Classifies an error answer of CertCentral from its HTTP status and the <c>errors[].code</c> of its body, never from
/// the message text. CertCentral answers every error as <c>{"errors":[{"code":"...","message":"..."}]}</c>; an error
/// answer without that body (a proxy, a gateway) leaves the outcome unknown and is thrown by the caller.
/// </summary>
public static class DigiCertErrors
{
    /// <summary>The code of a missing order or product; specific codes add <c>|order</c> or <c>|product</c>.</summary>
    public const string NotFound = "not_found";

    /// <summary>The code of a product id CertCentral does not know.</summary>
    public const string NotFoundProduct = "not_found|product";

    /// <summary>The code of a key that lacks the permission for the call.</summary>
    public const string MissingPermission = "access_denied|missing_permission";

    /// <summary>The code of a user that cannot use the organization of the order.</summary>
    public const string CannotAccessOrganization = "user_cannot_access_organization";

    /// <summary>The prefix every CSR refusal code starts with, such as <c>csr_invalid_cannot_parse</c>.</summary>
    public const string CsrPrefix = "csr_";

    /// <summary>The code of a check of a DCV token on an order validated by e-mail.</summary>
    public const string InvalidDnsMethod = "invalid_dns_method";

    /// <summary>The code of an HTTP token method chosen for a wildcard name.</summary>
    public const string InvalidWildcardDcvMethod = "invalid_wildcard_dcv_method";

    /// <summary>The code of a product the account may not order.</summary>
    public const string ProductNotAllowed = "product_not_allowed";

    /// <summary>The code of a product id that names more than one product.</summary>
    public const string AmbiguousProduct = "ambiguous_product";

    /// <summary>The code of an operation that needs a pending order.</summary>
    public const string OrderNotPending = "order_not_pending";

    /// <summary>
    /// Classifies an error answer.
    /// </summary>
    /// <param name="status">The HTTP status, not a success.</param>
    /// <param name="code">The first <c>errors[].code</c> of the body, or <see langword="null"/> when the body is not CertCentral's error shape.</param>
    /// <returns>The failure, or <see langword="null"/> when the outcome is unknown and must be thrown.</returns>
    public static DigiCertFailure? Classify(HttpStatusCode status, string? code)
    {
        if (code is null || status == HttpStatusCode.TooManyRequests || (int)status >= 500)
        {
            return null;
        }

        return status switch
        {
            HttpStatusCode.NotFound when code == NotFoundProduct => Refuse(PanelRefusalReason.ProductUnknown, code),
            HttpStatusCode.NotFound when code.StartsWith(NotFound, StringComparison.Ordinal)
                => new DigiCertFailure(DigiCertFailureKind.NotFound, PanelRefusalReason.Other, code),
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => Refuse(PanelRefusalReason.AccessDenied, code),
            HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity
                => Refuse(ReasonOf(code), code),
            _ => null,
        };
    }

    /// <summary>Tells which kind of unknown outcome an error status is.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <returns>The kind.</returns>
    public static DigiCertApiFailureKind KindOf(HttpStatusCode status)
    {
        if (status == HttpStatusCode.TooManyRequests)
        {
            return DigiCertApiFailureKind.RateLimited;
        }

        return (int)status >= 500 ? DigiCertApiFailureKind.ServerError : DigiCertApiFailureKind.Unexpected;
    }

    /// <summary>Maps the code of a refused request to an SDK reason.</summary>
    /// <param name="code">The code.</param>
    /// <returns>The reason; <see cref="PanelRefusalReason.Other"/> for a code without a closer reason.</returns>
    private static PanelRefusalReason ReasonOf(string code)
    {
        if (code.StartsWith(CsrPrefix, StringComparison.Ordinal))
        {
            return PanelRefusalReason.CsrInvalid;
        }

        return code switch
        {
            InvalidDnsMethod or InvalidWildcardDcvMethod => PanelRefusalReason.DcvMethodNotAllowed,
            ProductNotAllowed or AmbiguousProduct => PanelRefusalReason.ProductUnknown,
            CannotAccessOrganization or MissingPermission => PanelRefusalReason.AccessDenied,
            _ => PanelRefusalReason.Other,
        };
    }

    /// <summary>Builds a refusal.</summary>
    /// <param name="reason">The SDK reason.</param>
    /// <param name="code">CertCentral's code.</param>
    /// <returns>The failure.</returns>
    private static DigiCertFailure Refuse(PanelRefusalReason reason, string code)
    {
        return new DigiCertFailure(DigiCertFailureKind.Refused, reason, code);
    }
}
