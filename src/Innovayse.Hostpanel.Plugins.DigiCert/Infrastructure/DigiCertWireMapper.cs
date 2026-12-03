using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;

/// <summary>Maps CertCentral's JSON shapes to Domain types and Domain requests to request bodies. Wire types never leave Infrastructure.</summary>
internal static class DigiCertWireMapper
{
    /// <summary>The separator between the local part and the domain of an e-mail address.</summary>
    private const char AddressSeparator = '@';

    /// <summary>Maps an order info answer.</summary>
    /// <param name="wire">The answer.</param>
    /// <returns>The order; a missing status reads as an empty word, which no status matches.</returns>
    public static DigiCertOrder ToOrder(DigiCertOrderWire wire)
    {
        return new DigiCertOrder(wire.Id, wire.Status ?? string.Empty, wire.Certificate?.Id);
    }

    /// <summary>Maps an order validation answer.</summary>
    /// <param name="wire">The answer.</param>
    /// <returns>The validation state.</returns>
    public static DigiCertValidation ToValidation(DigiCertValidationWire wire)
    {
        var names = (wire.DnsNameValidations ?? [])
            .Select(entry => new DigiCertNameValidation(entry.Status ?? string.Empty, entry.Method, entry.DnsNames ?? [], entry.BaseDomain))
            .ToList();
        return new DigiCertValidation(wire.OrderDcvMethod, names);
    }

    /// <summary>Maps a product list answer, leaving out entries without an id.</summary>
    /// <param name="wire">The answer.</param>
    /// <returns>The products.</returns>
    public static IReadOnlyList<DigiCertProduct> ToProducts(DigiCertProductsWire wire)
    {
        return (wire.Products ?? [])
            .Where(product => !string.IsNullOrWhiteSpace(product.NameId))
            .Select(product => new DigiCertProduct(product.NameId ?? string.Empty, product.Name ?? string.Empty, product.GroupName ?? string.Empty))
            .ToList();
    }

    /// <summary>Maps a product info answer.</summary>
    /// <param name="nameId">The product id asked for, used when the answer omits it.</param>
    /// <param name="wire">The answer.</param>
    /// <returns>The details.</returns>
    public static DigiCertProductInfo ToProductInfo(string nameId, DigiCertProductInfoWire wire)
    {
        return new DigiCertProductInfo(
            wire.NameId ?? nameId,
            wire.Name ?? string.Empty,
            wire.ValidationType,
            wire.AllowedOrderValidityYears ?? [],
            wire.AdditionalDnsNamesAllowed ?? false,
            wire.AllowedWildcards ?? false);
    }

    /// <summary>Maps a price list answer, leaving out entries without a product id or a three letter currency.</summary>
    /// <param name="wire">The answer.</param>
    /// <returns>The prices, the currency upper case.</returns>
    public static IReadOnlyList<DigiCertPrice> ToPrices(DigiCertPricingWire wire)
    {
        var prices = new List<DigiCertPrice>();
        foreach (var product in wire.StandardPrices ?? [])
        {
            if (string.IsNullOrWhiteSpace(product.NameId))
            {
                continue;
            }

            foreach (var price in product.Prices ?? [])
            {
                var currency = price.Currency?.Trim().ToUpperInvariant();
                if (currency is { Length: 3 } && currency.All(char.IsAsciiLetterUpper))
                {
                    prices.Add(new DigiCertPrice(product.NameId, price.Lifetime, price.Cost, currency));
                }
            }
        }

        return prices;
    }

    /// <summary>Builds the body of a new order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The body.</returns>
    public static DigiCertOrderBodyWire ToBody(DigiCertNewOrder order)
    {
        return new DigiCertOrderBodyWire(
            Certificate(order.CommonName, order.Sans, order.Csr),
            new DigiCertOrderValidityWire(order.Years),
            order.DcvMethod,
            DcvEmails(order),
            Organization(order),
            Contact(order),
            order.AlternativeOrderId,
            DigiCertWireWords.PaymentBalance,
            SkipApproval: true,
            order.RenewalOfOrderId);
    }

    /// <summary>Builds the body of a reissue.</summary>
    /// <param name="reissue">The reissue.</param>
    /// <returns>The body.</returns>
    public static DigiCertReissueBodyWire ToBody(DigiCertReissue reissue)
    {
        return new DigiCertReissueBodyWire(Certificate(reissue.CommonName, reissue.Sans, reissue.Csr), reissue.DcvMethod, SkipApproval: true);
    }

    /// <summary>Builds the certificate object of an order or a reissue.</summary>
    /// <param name="commonName">The common name.</param>
    /// <param name="sans">The other names.</param>
    /// <param name="csr">The one-line CSR.</param>
    /// <returns>The object; no <c>dns_names</c> when there are none. No <c>organization_units</c>: see <see cref="DigiCertCertificateBodyWire"/>.</returns>
    private static DigiCertCertificateBodyWire Certificate(string commonName, IReadOnlyList<string> sans, string csr)
    {
        return new DigiCertCertificateBodyWire(commonName, sans.Count == 0 ? null : sans, csr, DigiCertWireWords.SignatureHash);
    }

    /// <summary>Builds the approver addresses of an e-mail validated order: each name's own address and its domain.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The entries, or <see langword="null"/> when no well formed approver was chosen.</returns>
    private static IReadOnlyList<DigiCertDcvEmailWire>? DcvEmails(DigiCertNewOrder order)
    {
        var entries = new List<DigiCertDcvEmailWire>();
        foreach (var approver in order.Approvers)
        {
            var at = approver.Email.LastIndexOf(AddressSeparator);
            if (at > 0 && at < approver.Email.Length - 1)
            {
                entries.Add(new DigiCertDcvEmailWire(approver.Name, approver.Email[(at + 1)..], approver.Email));
            }
        }

        return entries.Count == 0 ? null : entries;
    }

    /// <summary>Builds the organization to create for an OV or EV order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The organization, or <see langword="null"/> for a DV order.</returns>
    private static DigiCertOrganizationWire? Organization(DigiCertNewOrder order)
    {
        if (order.Organization is not { } organization || Contact(order) is not { } contact)
        {
            return null;
        }

        return new DigiCertOrganizationWire(
            organization.OrganizationName,
            organization.AddressLine,
            organization.City,
            organization.Region ?? string.Empty,
            organization.PostalCode ?? string.Empty,
            organization.CountryCode.ToLowerInvariant(),
            organization.Phone,
            contact);
    }

    /// <summary>Builds the organization contact of an OV or EV order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The contact, or <see langword="null"/> for a DV order.</returns>
    private static DigiCertContactWire? Contact(DigiCertNewOrder order)
    {
        if (order.Organization is not { } organization || order.ContactName is not { } name)
        {
            return null;
        }

        return new DigiCertContactWire(name.First, name.Last, organization.ContactEmail, organization.ContactPhone);
    }
}
