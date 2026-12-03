using System.Text.RegularExpressions;
using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>
/// How a CertCentral product becomes an SDK certificate product. Only the TLS server certificate groups are sold; within
/// them only products whose <c>validation_type</c> is <c>DV</c>, <c>OV</c> or <c>EV</c>. Terms are order validity years.
/// </summary>
public static partial class DigiCertProductRules
{
    /// <summary>
    /// The most subject alternative names the plugin offers on a product that allows additional names. The product info
    /// answer of CertCentral does not state a maximum; this is the limit of DigiCert's multi-domain products and is listed
    /// under "Assumptions to verify" in the README.
    /// </summary>
    public const int MaxAdditionalNames = 250;

    /// <summary>The months of one order validity year.</summary>
    private const int MonthsPerYear = 12;

    /// <summary>The product groups of public TLS server certificates (Glossary, Product name IDs).</summary>
    private static readonly HashSet<string> TlsGroups = new(StringComparer.Ordinal)
    {
        "dv_ssl_certificate",
        "ssl_certificate",
        "securesite_ssl_certificate",
    };

    /// <summary>Tells whether a product group holds public TLS server certificates.</summary>
    /// <param name="group">The <c>group_name</c> CertCentral answered.</param>
    /// <returns><see langword="true"/> for a TLS group.</returns>
    public static bool IsTlsGroup(string? group)
    {
        return group is not null && TlsGroups.Contains(group);
    }

    /// <summary>Tells whether a product id is safe to put into a request path: lower case letters, digits and underscores.</summary>
    /// <param name="productId">The id.</param>
    /// <returns><see langword="true"/> for a well formed id.</returns>
    public static bool IsWellFormedId(string? productId)
    {
        return productId is not null && ProductIdPattern().IsMatch(productId);
    }

    /// <summary>Reads a <c>validation_type</c> word by its exact name.</summary>
    /// <param name="validationType">The word, such as <c>DV</c>.</param>
    /// <returns>The level, or <see langword="null"/> for a product that is not a DV, OV or EV TLS product.</returns>
    public static CertificateValidationLevel? LevelOf(string? validationType)
    {
        return validationType switch
        {
            "DV" => CertificateValidationLevel.Domain,
            "OV" => CertificateValidationLevel.Organization,
            "EV" => CertificateValidationLevel.Extended,
            _ => null,
        };
    }

    /// <summary>Decides which names one certificate of a product covers.</summary>
    /// <param name="wildcardsAllowed">The product's <c>allowed_wildcards</c>.</param>
    /// <param name="additionalNamesAllowed">The product's <c>additional_dns_names_allowed</c>.</param>
    /// <returns>The coverage.</returns>
    public static CertificateCoverage CoverageOf(bool wildcardsAllowed, bool additionalNamesAllowed)
    {
        if (wildcardsAllowed)
        {
            return CertificateCoverage.Wildcard;
        }

        return additionalNamesAllowed ? CertificateCoverage.MultiDomain : CertificateCoverage.Single;
    }

    /// <summary>Decides how many names besides the common name a product carries.</summary>
    /// <param name="additionalNamesAllowed">The product's <c>additional_dns_names_allowed</c>.</param>
    /// <returns><see cref="MaxAdditionalNames"/>, or 0 for a product that takes none.</returns>
    public static int MaxSansOf(bool additionalNamesAllowed)
    {
        return additionalNamesAllowed ? MaxAdditionalNames : 0;
    }

    /// <summary>Turns order validity years into terms in months.</summary>
    /// <param name="years">The product's <c>allowed_order_validity_years</c>.</param>
    /// <returns>The positive terms in months, each once, shortest first; empty when there is none.</returns>
    public static IReadOnlyList<int> TermsOf(IEnumerable<int> years)
    {
        return years.Where(year => year > 0).Distinct().Order().Select(year => year * MonthsPerYear).ToList();
    }

    /// <summary>Turns a term in months back into order validity years.</summary>
    /// <param name="termMonths">The term the host chose.</param>
    /// <returns>The years, or <see langword="null"/> when the term is not a positive number of whole years.</returns>
    public static int? YearsOf(int termMonths)
    {
        return termMonths > 0 && termMonths % MonthsPerYear == 0 ? termMonths / MonthsPerYear : null;
    }

    /// <summary>A product id: 1 to 64 lower case letters, digits and underscores.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[a-z0-9_]{1,64}$", RegexOptions.CultureInvariant)]
    private static partial Regex ProductIdPattern();
}
