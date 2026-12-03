namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

/// <summary>One order the fake CertCentral holds; the tests change its members to move it through its life.</summary>
internal sealed class FakeOrder
{
    /// <summary>Gets or sets the order id.</summary>
    public long Id { get; set; }

    /// <summary>Gets or sets the alternative order id the order was placed under, or <see langword="null"/>.</summary>
    public string? AlternativeOrderId { get; set; }

    /// <summary>Gets or sets the product id.</summary>
    public string ProductId { get; set; } = "ssl_dv_geotrust";

    /// <summary>Gets or sets the order status word.</summary>
    public string Status { get; set; } = "pending";

    /// <summary>Gets or sets the certificate id.</summary>
    public long CertificateId { get; set; }

    /// <summary>Gets or sets the DCV method word of the order.</summary>
    public string DcvMethod { get; set; } = "http-token";

    /// <summary>Gets or sets the status word of the domain validation of every name.</summary>
    public string ValidationStatus { get; set; } = "unapproved";

    /// <summary>Gets or sets the names of the order, the common name first.</summary>
    public List<string> Names { get; set; } = [TestCertificates.CommonName];

    /// <summary>Gets or sets the order this one renews, or <see langword="null"/>.</summary>
    public long? RenewalOfOrderId { get; set; }
}
