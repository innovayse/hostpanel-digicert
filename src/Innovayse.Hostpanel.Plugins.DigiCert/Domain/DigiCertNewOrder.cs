using Hostpanel.Sdk.Plugins.Certificates;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// An order the plugin places, checked and in CertCentral's terms. It holds the CSR, the approver addresses and the
/// organization contact, so it prints without them.
/// </summary>
public sealed class DigiCertNewOrder
{
    /// <summary>Initializes the order.</summary>
    /// <param name="productId">The product id, well formed.</param>
    /// <param name="years">The order validity in years.</param>
    /// <param name="csr">The CSR in CertCentral's one-line form.</param>
    /// <param name="commonName">The common name.</param>
    /// <param name="sans">The names besides the common name; empty for none.</param>
    /// <param name="dcvMethod">The DCV method word.</param>
    /// <param name="approvers">The approver address per name for e-mail validation; empty for none.</param>
    /// <param name="organization">The organization for an OV or EV product, or <see langword="null"/>.</param>
    /// <param name="contactName">The organization contact's name in two parts, set together with <paramref name="organization"/>.</param>
    /// <param name="alternativeOrderId">The alternative order id that keys the order.</param>
    /// <param name="renewalOfOrderId">The order this one renews, or <see langword="null"/> for a new order.</param>
    public DigiCertNewOrder(
        string productId,
        int years,
        string csr,
        string commonName,
        IReadOnlyList<string> sans,
        string dcvMethod,
        IReadOnlyList<DigiCertApprover> approvers,
        CertificateOrganizationContact? organization,
        DigiCertPersonName? contactName,
        string alternativeOrderId,
        long? renewalOfOrderId)
    {
        ProductId = productId;
        Years = years;
        Csr = csr;
        CommonName = commonName;
        Sans = sans;
        DcvMethod = dcvMethod;
        Approvers = approvers;
        Organization = organization;
        ContactName = contactName;
        AlternativeOrderId = alternativeOrderId;
        RenewalOfOrderId = renewalOfOrderId;
    }

    /// <summary>Gets the product id.</summary>
    public string ProductId { get; }

    /// <summary>Gets the order validity in years.</summary>
    public int Years { get; }

    /// <summary>Gets the CSR in one-line form. Never logged.</summary>
    public string Csr { get; }

    /// <summary>Gets the common name.</summary>
    public string CommonName { get; }

    /// <summary>Gets the names besides the common name.</summary>
    public IReadOnlyList<string> Sans { get; }

    /// <summary>Gets the DCV method word.</summary>
    public string DcvMethod { get; }

    /// <summary>Gets the approver address per name; empty when the order is not validated by e-mail. Personal data, never logged.</summary>
    public IReadOnlyList<DigiCertApprover> Approvers { get; }

    /// <summary>Gets the organization, or <see langword="null"/>. Its contact is personal data, never logged; its division is the organization unit.</summary>
    public CertificateOrganizationContact? Organization { get; }

    /// <summary>Gets the contact's name in two parts, or <see langword="null"/>.</summary>
    public DigiCertPersonName? ContactName { get; }

    /// <summary>Gets the alternative order id.</summary>
    public string AlternativeOrderId { get; }

    /// <summary>Gets the order renewed, or <see langword="null"/>.</summary>
    public long? RenewalOfOrderId { get; }

    /// <summary>Describes the order without its CSR, approver or contact.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"DigiCertNewOrder {{ ProductId = {ProductId}, Years = {Years}, Csr = ***, Contacts = *** }}";
    }
}
