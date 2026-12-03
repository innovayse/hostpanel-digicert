namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;

/// <summary>The fixed words the plugin writes to CertCentral and the labels of its calls in log lines and exception messages.</summary>
internal static class DigiCertWireWords
{
    /// <summary>The sub-resource of an order's validation state.</summary>
    public const string Validation = "validation";

    /// <summary>The sub-resource of an order's DCV random value.</summary>
    public const string RandomValue = "dcv-random-value";

    /// <summary>The sub-resource that reissues an order's certificate.</summary>
    public const string Reissue = "reissue";

    /// <summary>The sub-resource that changes an order's status.</summary>
    public const string Status = "status";

    /// <summary>The status that cancels an order; the update order status reference lists it in lower case and calls it case sensitive.</summary>
    public const string Canceled = "canceled";

    /// <summary>The signature hash CertCentral is asked to sign with, the default of the TLS products.</summary>
    public const string SignatureHash = "sha256";

    /// <summary>The payment method of an order: the account balance, the documented default.</summary>
    public const string PaymentBalance = "balance";

    /// <summary>The revocation reason sent when the host ends a service.</summary>
    public const string CessationOfOperation = "cessationOfOperation";

    /// <summary>The label of the product list call.</summary>
    public const string ListProducts = "list products";

    /// <summary>The label of the product info call.</summary>
    public const string GetProduct = "get product";

    /// <summary>The label of the price list call.</summary>
    public const string ListPrices = "list prices";

    /// <summary>The label of the alternative order id lookup.</summary>
    public const string FindOrders = "find orders";

    /// <summary>The label of the order info call.</summary>
    public const string GetOrder = "get order";

    /// <summary>The label of the order validation call.</summary>
    public const string GetValidation = "get order validation";

    /// <summary>The label of the random value call.</summary>
    public const string GetRandomValue = "get random value";

    /// <summary>The label of the order call.</summary>
    public const string PlaceOrder = "place order";

    /// <summary>The label of the reissue call.</summary>
    public const string ReissueOrder = "reissue";

    /// <summary>The label of the cancel call.</summary>
    public const string CancelOrder = "cancel order";

    /// <summary>The label of the revoke call.</summary>
    public const string RevokeCertificate = "revoke certificate";

    /// <summary>The label of the download call.</summary>
    public const string DownloadCertificate = "download certificate";

    /// <summary>The label of the connection test call.</summary>
    public const string CheckAccess = "check access";
}
