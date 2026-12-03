using System.Net;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Domain;

/// <summary>The pure rules of the Domain: references, status words, error classification, CSR, names and products.</summary>
public sealed class DigiCertDomainRulesTests
{
    /// <summary>The alternative order id is 64 lower case hexadecimal characters, stable, and differs per reference.</summary>
    [Fact]
    public void AlternativeOrderId_IsStableAlphanumericAnd64Long()
    {
        var first = DigiCertOrderReference.AlternativeOrderId("svc/42 é");

        Assert.Matches("^[0-9a-f]{64}$", first);
        Assert.Equal(first, DigiCertOrderReference.AlternativeOrderId("svc/42 é"));
        Assert.NotEqual(first, DigiCertOrderReference.AlternativeOrderId("svc/43 é"));
    }

    /// <summary>Only a positive decimal order id of reasonable length is read from a provisioning reference.</summary>
    /// <param name="text">The reference.</param>
    /// <param name="expected">The order id, or <see langword="null"/>.</param>
    [Theory]
    [InlineData("112233", 112233L)]
    [InlineData("0", null)]
    [InlineData("-5", null)]
    [InlineData("12a", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("1234567890123456789", null)]
    public void TryParseOrderId_ReadsOnlyOrderIds(string? text, long? expected)
    {
        Assert.Equal(expected, DigiCertOrderReference.TryParseOrderId(text));
    }

    /// <summary>Every documented order status word maps, and an unknown one maps to nothing, never to Issued.</summary>
    /// <param name="word">The word.</param>
    /// <param name="expected">The status, or <see langword="null"/>.</param>
    [Theory]
    [InlineData("needs_approval", CertificateStatus.Pending)]
    [InlineData("pending", CertificateStatus.Validating)]
    [InlineData("processing", CertificateStatus.Validating)]
    [InlineData("waiting_pickup", CertificateStatus.Validating)]
    [InlineData("reissue_pending", CertificateStatus.Validating)]
    [InlineData("issued", CertificateStatus.Issued)]
    [InlineData("rejected", CertificateStatus.Rejected)]
    [InlineData("revoked", CertificateStatus.Revoked)]
    [InlineData("canceled", CertificateStatus.Cancelled)]
    [InlineData("expired", CertificateStatus.Expired)]
    [InlineData("ISSUED", null)]
    [InlineData("active_issued", null)]
    public void OrderStatus_MapsByExactWord(string word, CertificateStatus? expected)
    {
        Assert.Equal(expected, DigiCertOrderStatuses.ToStatus(word));
    }

    /// <summary>The step words map to the step statuses.</summary>
    /// <param name="word">The word.</param>
    /// <param name="expected">The status, or <see langword="null"/>.</param>
    [Theory]
    [InlineData("pending", CertificateValidationStepStatus.Pending)]
    [InlineData("unapproved", CertificateValidationStepStatus.Pending)]
    [InlineData("approved", CertificateValidationStepStatus.Passed)]
    [InlineData("rejected", CertificateValidationStepStatus.Failed)]
    [InlineData("expired", CertificateValidationStepStatus.Failed)]
    [InlineData("other", null)]
    public void StepStatus_MapsByExactWord(string word, CertificateValidationStepStatus? expected)
    {
        Assert.Equal(expected, DigiCertStepStatuses.ToStatus(word));
    }

    /// <summary>The DCV methods round-trip, DNS TXT as <c>dns-txt-token</c>, and a word the SDK lacks reads as nothing.</summary>
    [Fact]
    public void DcvMethods_RoundTrip()
    {
        foreach (var method in Enum.GetValues<CertificateDcvMethod>())
        {
            Assert.Equal(method, DigiCertDcvMethods.FromWire(DigiCertDcvMethods.ToWire(method)));
        }

        Assert.Equal("dns-txt-token", DigiCertDcvMethods.ToWire(CertificateDcvMethod.DnsTxt));
        Assert.Equal(CertificateDcvMethod.DnsTxt, DigiCertDcvMethods.FromWire("dns-txt-token"));
        Assert.Null(DigiCertDcvMethods.FromWire("dns-cname-random"));
    }

    /// <summary>The error classification follows the HTTP status and code of the reference.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="code">The code, or <see langword="null"/> for no CertCentral body.</param>
    /// <param name="kind">The expected kind, or <see langword="null"/> for an unknown outcome.</param>
    /// <param name="reason">The expected reason for a refusal.</param>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, "not_found|order", DigiCertFailureKind.NotFound, PanelRefusalReason.Other)]
    [InlineData(HttpStatusCode.NotFound, "not_found|product", DigiCertFailureKind.Refused, PanelRefusalReason.ProductUnknown)]
    [InlineData(HttpStatusCode.Forbidden, "access_denied|missing_permission", DigiCertFailureKind.Refused, PanelRefusalReason.AccessDenied)]
    [InlineData(HttpStatusCode.BadRequest, "csr_invalid_cannot_parse", DigiCertFailureKind.Refused, PanelRefusalReason.CsrInvalid)]
    [InlineData(HttpStatusCode.BadRequest, "invalid_wildcard_dcv_method", DigiCertFailureKind.Refused, PanelRefusalReason.DcvMethodNotAllowed)]
    [InlineData(HttpStatusCode.BadRequest, "product_not_allowed", DigiCertFailureKind.Refused, PanelRefusalReason.ProductUnknown)]
    [InlineData(HttpStatusCode.BadRequest, "order_renewed_already", DigiCertFailureKind.Refused, PanelRefusalReason.Other)]
    [InlineData(HttpStatusCode.BadRequest, null, null, PanelRefusalReason.Other)]
    [InlineData(HttpStatusCode.TooManyRequests, "request_limit_exceeded", null, PanelRefusalReason.Other)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "service_unavailable", null, PanelRefusalReason.Other)]
    public void Errors_ClassifyByStatusAndCode(HttpStatusCode status, string? code, DigiCertFailureKind? kind, PanelRefusalReason reason)
    {
        var failure = DigiCertErrors.Classify(status, code);

        Assert.Equal(kind, failure?.Kind);
        if (failure is not null)
        {
            Assert.Equal(reason, failure.Reason);
        }
    }

    /// <summary>A CSR is flattened to one line with its header and footer.</summary>
    [Fact]
    public void Csr_IsFlattened()
    {
        var flat = DigiCertCsr.TryFlatten(TestCertificates.Csr());

        Assert.NotNull(flat);
        Assert.StartsWith("-----BEGIN CERTIFICATE REQUEST-----", flat, StringComparison.Ordinal);
        Assert.EndsWith("-----END CERTIFICATE REQUEST-----", flat, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", flat, StringComparison.Ordinal);
    }

    /// <summary>A text with a private key, two CSRs, or no CSR is refused.</summary>
    /// <param name="suffix">Text appended to a valid CSR, or the special value <c>none</c> for no CSR.</param>
    [Theory]
    [InlineData("\n-----BEGIN RSA PRIVATE KEY-----\nAAAA\n-----END RSA PRIVATE KEY-----")]
    [InlineData("\n-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----")]
    [InlineData("twice")]
    [InlineData("none")]
    public void Csr_RefusesKeysAndOtherText(string suffix)
    {
        var csr = TestCertificates.Csr();
        var text = suffix switch
        {
            "twice" => csr + csr,
            "none" => "not a csr",
            _ => csr + suffix,
        };

        Assert.Null(DigiCertCsr.TryFlatten(text));
    }

    /// <summary>Text between the CSR markers that is not base64 is refused, so nothing but an encoded request leaves.</summary>
    [Fact]
    public void Csr_RefusesNonBase64Body()
    {
        const string text = "-----BEGIN CERTIFICATE REQUEST-----\nhello world, not base64!\n-----END CERTIFICATE REQUEST-----";

        Assert.Null(DigiCertCsr.TryFlatten(text));
    }

    /// <summary>A wildcard name's CNAME and TXT records are published at the bare domain.</summary>
    [Fact]
    public void DcvInstructions_WildcardNameUsesTheBareDomain()
    {
        Assert.Equal("_dnsauth.example.test", DigiCertDcvInstructions.TxtRecordName("*.example.test"));
        Assert.Equal("_dnsauth.example.test", DigiCertDcvInstructions.CnameHost("*.example.test"));
    }

    /// <summary>A name is split at its first space; a single word is refused; the parts never print.</summary>
    [Fact]
    public void PersonName_SplitsAtTheFirstSpace()
    {
        var name = DigiCertPersonName.TrySplit("  Jane Q Tester ");

        Assert.Equal(new DigiCertPersonName("Jane", "Q Tester"), name);
        Assert.Null(DigiCertPersonName.TrySplit("Mononym"));
        Assert.Null(DigiCertPersonName.TrySplit(" "));
        Assert.DoesNotContain("Jane", name!.ToString(), StringComparison.Ordinal);
    }

    /// <summary>A contact's given and family names are used when both are set, and its one-part name is split otherwise.</summary>
    [Fact]
    public void PersonName_PrefersTheSplitNamesAndFallsBackToTheContactName()
    {
        var contact = new CertificateOrganizationContact("Org", "1 Street", "City", "Region", "00000", "AM", "+0", "Jane Q Tester", "jane@example.test", "+0");

        Assert.Equal(new DigiCertPersonName("Mary Ann", "van Tester"), DigiCertPersonName.Of(contact with { GivenName = " Mary Ann ", FamilyName = "van Tester" }));
        Assert.Equal(new DigiCertPersonName("Jane", "Q Tester"), DigiCertPersonName.Of(contact));
        Assert.Equal(new DigiCertPersonName("Jane", "Q Tester"), DigiCertPersonName.Of(contact with { GivenName = "Mary", FamilyName = " " }));
        Assert.Null(DigiCertPersonName.Of(contact with { ContactName = "Mononym", GivenName = "Mary" }));
    }

    /// <summary>The product rules: TLS groups, levels, coverage, terms and years.</summary>
    [Fact]
    public void ProductRules_MapCertCentralTerms()
    {
        Assert.True(DigiCertProductRules.IsTlsGroup("dv_ssl_certificate"));
        Assert.False(DigiCertProductRules.IsTlsGroup("code_signing_certificate"));
        Assert.Equal(CertificateValidationLevel.Extended, DigiCertProductRules.LevelOf("EV"));
        Assert.Null(DigiCertProductRules.LevelOf("Private SSL"));
        Assert.Equal(CertificateCoverage.Wildcard, DigiCertProductRules.CoverageOf(true, true));
        Assert.Equal(CertificateCoverage.MultiDomain, DigiCertProductRules.CoverageOf(false, true));
        Assert.Equal(CertificateCoverage.Single, DigiCertProductRules.CoverageOf(false, false));
        Assert.Equal(new[] { 12, 36 }, DigiCertProductRules.TermsOf([3, 1, 0, 1]));
        Assert.Equal(2, DigiCertProductRules.YearsOf(24));
        Assert.Null(DigiCertProductRules.YearsOf(6));
        Assert.False(DigiCertProductRules.IsWellFormedId("../user"));
        Assert.True(DigiCertProductRules.IsWellFormedId("ssl_dv_geotrust"));
    }

    /// <summary>A new order prints without its CSR or approver.</summary>
    [Fact]
    public void NewOrder_PrintsWithoutSecrets()
    {
        var approver = new DigiCertApprover("a.test", "admin@a.test");
        var order = new DigiCertNewOrder("ssl_basic", 1, "CSRBODY", "a.test", [], "email", [approver], null, null, "alt", null);

        Assert.DoesNotContain("CSRBODY", order.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("admin@a.test", order.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("admin@a.test", approver.ToString(), StringComparison.Ordinal);
    }
}
