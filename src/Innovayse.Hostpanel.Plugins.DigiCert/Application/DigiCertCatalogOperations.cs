using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Application;

/// <summary>
/// The product catalogue with the account's prices, and the connection test. A product is listed when it belongs to a
/// public TLS group, its <c>validation_type</c> is DV, OV or EV, and it is sold for at least one order validity period.
/// Prices come from the account's price list; a key that may not read it still lists the products, without a cost.
/// </summary>
internal sealed class DigiCertCatalogOperations
{
    /// <summary>Structured logger; it receives product ids and vendor codes only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes the operations.</summary>
    /// <param name="logger">Structured logger.</param>
    public DigiCertCatalogOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Lists the certificate products the account can order.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> with the products, or <c>Refused</c>.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>> ListAsync(IDigiCertApi api, CancellationToken ct)
    {
        var listed = await api.ListProductsAsync(ct);
        if (listed.Value is not { } products)
        {
            return ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>.Refused(Refusal(DigiCertStateReader.Failure(listed.Failure)));
        }

        var prices = await PricesAsync(api, ct);
        var catalogue = new List<CertificateProduct>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var product in products)
        {
            if (!DigiCertProductRules.IsTlsGroup(product.Group) || !DigiCertProductRules.IsWellFormedId(product.NameId) || !seen.Add(product.NameId))
            {
                continue;
            }

            var info = await api.GetProductAsync(product.NameId, ct);
            if (info.Value is not { } details)
            {
                _logger.LogWarning("DigiCert product {ProductId} details could not be read ({Code}).", product.NameId, DigiCertStateReader.Failure(info.Failure).Code);
                continue;
            }

            if (ToProduct(product, details, prices) is { } item)
            {
                catalogue.Add(item);
            }
        }

        return ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>.Done(catalogue);
    }

    /// <summary>Checks that CertCentral accepts the key; never throws for an API that cannot be reached.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The outcome.</returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(IDigiCertApi api, CancellationToken ct)
    {
        try
        {
            var access = await api.CheckAccessAsync(ct);
            return access.Failure is null
                ? PanelConnectionTestResult.Connected(null, null)
                : PanelConnectionTestResult.Failed(PanelConnectionOutcome.AuthenticationFailed);
        }
        catch (DigiCertApiException exception)
        {
            _logger.LogWarning("DigiCert connection test failed ({Kind}).", exception.Kind);
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }

    /// <summary>Reads the price list into the shortest term's price per product.</summary>
    /// <param name="api">The account's API.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The price of the shortest term per product id; empty when the list cannot be read.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    private async Task<IReadOnlyDictionary<string, DigiCertPrice>> PricesAsync(IDigiCertApi api, CancellationToken ct)
    {
        var prices = await api.ListPricesAsync(ct);
        if (prices.Value is not { } list)
        {
            _logger.LogWarning("DigiCert prices could not be read ({Code}); products are listed without a cost.", DigiCertStateReader.Failure(prices.Failure).Code);
            return new Dictionary<string, DigiCertPrice>();
        }

        return list
            .Where(price => price.Years > 0 && price.Cost >= 0)
            .GroupBy(price => price.NameId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(price => price.Years).First(), StringComparer.Ordinal);
    }

    /// <summary>Builds the SDK product of a CertCentral product.</summary>
    /// <param name="product">The listed product.</param>
    /// <param name="details">Its details.</param>
    /// <param name="prices">The shortest term's price per product id.</param>
    /// <returns>The product, or <see langword="null"/> when it is not a DV, OV or EV product sold for some term.</returns>
    private static CertificateProduct? ToProduct(DigiCertProduct product, DigiCertProductInfo details, IReadOnlyDictionary<string, DigiCertPrice> prices)
    {
        var terms = DigiCertProductRules.TermsOf(details.OrderValidityYears);
        if (DigiCertProductRules.LevelOf(details.ValidationType) is not { } level || terms.Count == 0)
        {
            return null;
        }

        var name = string.IsNullOrWhiteSpace(details.Name) ? product.Name : details.Name;
        var item = new CertificateProduct(
            product.NameId,
            name,
            level,
            DigiCertProductRules.CoverageOf(details.WildcardsAllowed, details.AdditionalNamesAllowed),
            DigiCertProductRules.MaxSansOf(details.AdditionalNamesAllowed),
            terms);

        // The contract prices the shortest term; a price for another term would mislead.
        return prices.TryGetValue(product.NameId, out var price) && DigiCertProductRules.YearsOf(terms[0]) == price.Years
            ? item with { Cost = price.Cost, Currency = price.Currency }
            : item;
    }

    /// <summary>Picks the refusal of a catalogue read.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The reason; a missing list is a refusal, since the catalogue always exists.</returns>
    private static PanelRefusalReason Refusal(DigiCertFailure failure)
    {
        return failure.Kind == DigiCertFailureKind.NotFound ? PanelRefusalReason.Other : failure.Reason;
    }
}
