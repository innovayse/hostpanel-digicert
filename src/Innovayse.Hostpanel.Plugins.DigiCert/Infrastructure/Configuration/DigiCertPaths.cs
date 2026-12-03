using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;

/// <summary>The paths of the Services API calls the plugin makes, below <c>services/v2</c>, as the CertCentral API reference names them.</summary>
internal static class DigiCertPaths
{
    /// <summary>The product list.</summary>
    public const string Products = "product";

    /// <summary>The price list of the account.</summary>
    public const string Pricing = "product/pricing";

    /// <summary>The user the key belongs to; read by the connection test.</summary>
    public const string Me = "user/me";

    /// <summary>The format of a download: the leaf and its intermediates in one PEM file, without the root.</summary>
    public const string PemWithoutRoot = "pem_noroot";

    /// <summary>Builds the path of one product.</summary>
    /// <param name="nameId">The product id, well formed.</param>
    /// <returns>The path.</returns>
    public static string Product(string nameId)
    {
        return $"product/{Uri.EscapeDataString(nameId)}";
    }

    /// <summary>Builds the path that places an order for a product.</summary>
    /// <param name="nameId">The product id, well formed.</param>
    /// <returns>The path.</returns>
    public static string NewOrder(string nameId)
    {
        return $"order/certificate/{Uri.EscapeDataString(nameId)}";
    }

    /// <summary>Builds the path that lists the orders under an alternative order id.</summary>
    /// <param name="alternativeOrderId">The alternative order id.</param>
    /// <returns>The path.</returns>
    public static string Alternate(string alternativeOrderId)
    {
        return $"order/alternate/{Uri.EscapeDataString(alternativeOrderId)}";
    }

    /// <summary>Builds the path of an order, or of one of its sub-resources.</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="action">The sub-resource (<c>validation</c>, <c>dcv-random-value</c>, <c>reissue</c>, <c>status</c>), or <see langword="null"/> for the order itself.</param>
    /// <returns>The path.</returns>
    public static string Order(long orderId, string? action = null)
    {
        var id = orderId.ToString(CultureInfo.InvariantCulture);
        return action is null ? $"order/certificate/{id}" : $"order/certificate/{id}/{action}";
    }

    /// <summary>Builds the path that revokes a certificate.</summary>
    /// <param name="certificateId">The certificate id.</param>
    /// <returns>The path.</returns>
    public static string Revoke(long certificateId)
    {
        return $"certificate/{certificateId.ToString(CultureInfo.InvariantCulture)}/revoke";
    }

    /// <summary>Builds the path that downloads a certificate.</summary>
    /// <param name="certificateId">The certificate id.</param>
    /// <returns>The path.</returns>
    public static string Download(long certificateId)
    {
        return $"certificate/{certificateId.ToString(CultureInfo.InvariantCulture)}/download/format/{PemWithoutRoot}";
    }
}
