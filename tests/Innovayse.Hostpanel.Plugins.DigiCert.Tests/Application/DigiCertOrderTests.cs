using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Application;

/// <summary>Ordering, finding, renewing and reissuing through the provider, against the fake CertCentral.</summary>
public sealed class DigiCertOrderTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>An order carries the key in X-DC-DEVKEY only, goes to the API host, keys the order by the hashed service reference, and pays from the balance.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_SendsTheKeyHeaderAndTheAlternativeOrderId()
    {
        var result = await Harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(CertificateStatus.Pending, result.Value!.Status);
        var post = Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Post);
        Assert.Equal("https", post.Scheme);
        Assert.Equal("www.digicert.com", post.Host);
        Assert.Equal(443, post.Port);
        Assert.Equal("/services/v2/order/certificate/ssl_dv_geotrust", post.Path);
        Assert.All(Harness.DigiCert.Requests, request => Assert.Equal(ProviderHarness.ApiKey, request.DevKey));
        Assert.All(Harness.DigiCert.Requests, request => Assert.Empty(request.Authorization));
        Assert.All(Harness.DigiCert.Requests, request => Assert.DoesNotContain(ProviderHarness.ApiKey, request.Path + request.Query, StringComparison.Ordinal));
        using var body = JsonDocument.Parse(post.Body);
        Assert.Equal(DigiCertOrderReference.AlternativeOrderId(ProviderHarness.ServiceReference), body.RootElement.GetProperty("alternative_order_id").GetString());
        Assert.Equal("balance", body.RootElement.GetProperty("payment_method").GetString());
        Assert.Equal("http-token", body.RootElement.GetProperty("dcv_method").GetString());
        Assert.Equal(1, body.RootElement.GetProperty("order_validity").GetProperty("years").GetInt32());
        Assert.DoesNotContain("\n", body.RootElement.GetProperty("certificate").GetProperty("csr").GetString(), StringComparison.Ordinal);
        Assert.False(body.RootElement.TryGetProperty("organization", out _));
    }

    /// <summary>When the answer to a purchase is lost, the call throws; the retry finds the order and does not buy again.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_WhenTheAnswerIsLost_ThrowsAndTheRetryFindsTheOrder()
    {
        Harness.DigiCert.LoseNextOrderAnswer = true;

        var lost = await Assert.ThrowsAsync<DigiCertApiException>(() => Harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None));
        var found = await Harness.Provider.FindOrderAsync(new CertificateFindContext(ProviderHarness.Server, ProviderHarness.ServiceReference), CancellationToken.None);
        var retried = await Harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(DigiCertApiFailureKind.Unreachable, lost.Kind);
        Assert.Null(lost.InnerException);
        var order = Assert.Single(Harness.DigiCert.Orders.Values);
        Assert.Equal(PanelOperationOutcome.Succeeded, found.Outcome);
        Assert.Equal(DigiCertOrderReference.ToProvisioningRef(order.Id), found.Value!.ProvisioningRef);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retried.Outcome);
        Assert.Equal(found.Value.ProvisioningRef, retried.Value!.ProvisioningRef);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Post, "order/certificate/"));
    }

    /// <summary>An API that cannot be reached throws, so the service stays pending and is never reported issued, and the exception names no host.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Status_WhenUnreachable_ThrowsWithoutTheAddress()
    {
        var order = Harness.DigiCert.AddOrder("issued");
        Harness.DigiCert.Unreachable = true;

        var exception = await Assert.ThrowsAsync<DigiCertApiException>(() => Harness.Provider.GetStatusAsync(ProviderHarness.On(order), CancellationToken.None));

        Assert.Equal(DigiCertApiFailureKind.Unreachable, exception.Kind);
        Assert.DoesNotContain("digicert.com", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(exception.InnerException);
    }

    /// <summary>A pending HTTP validation shows the client the file address and its content.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Status_PendingHttpValidation_ShowsTheFileToServe()
    {
        var order = Harness.DigiCert.AddOrder("pending");

        var result = await Harness.Provider.GetStatusAsync(ProviderHarness.On(order), CancellationToken.None);

        Assert.Equal(CertificateStatus.Validating, result.Value!.Status);
        var step = Assert.Single(result.Value.ValidationSteps);
        Assert.Equal(TestCertificates.CommonName, step.Name);
        Assert.Equal(CertificateDcvMethod.Http, step.Method);
        Assert.Equal(CertificateValidationStepStatus.Pending, step.Status);
        Assert.Equal("http://shop.example.test/.well-known/pki-validation/fileauth.txt", step.HttpUrl);
        Assert.Equal(DigiCertSamples.RandomValue, step.HttpContent);
    }

    /// <summary>A pending CNAME validation shows the record to create under the base domain.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Status_PendingCnameValidation_ShowsTheRecordToCreate()
    {
        var order = Harness.DigiCert.AddOrder("pending");
        order.DcvMethod = "dns-cname-token";

        var step = Assert.Single((await Harness.Provider.GetStatusAsync(ProviderHarness.On(order), CancellationToken.None)).Value!.ValidationSteps);

        Assert.Equal(CertificateDcvMethod.Cname, step.Method);
        Assert.Equal("_dnsauth.example.test", step.CnameHost);
        Assert.Equal("fjqr7th5ds.dcv.digicert.com", step.CnameTarget);
    }

    /// <summary>A pending DNS TXT validation shows the TXT record (at <c>_dnsauth</c> of the base domain) and the random value.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Status_PendingTxtValidation_ShowsTheTxtRecordToCreate()
    {
        var order = Harness.DigiCert.AddOrder("pending");
        order.DcvMethod = "dns-txt-token";

        var step = Assert.Single((await Harness.Provider.GetStatusAsync(ProviderHarness.On(order), CancellationToken.None)).Value!.ValidationSteps);

        Assert.Equal(CertificateDcvMethod.DnsTxt, step.Method);
        Assert.Equal("_dnsauth.example.test", step.TxtRecordName);
        Assert.Equal(DigiCertSamples.RandomValue, step.TxtRecordValue);
        Assert.Null(step.CnameHost);
        Assert.Null(step.CnameTarget);
    }

    /// <summary>An approved name passes and asks for no random value.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Status_ApprovedName_PassesWithoutInstructions()
    {
        var order = Harness.DigiCert.AddOrder("pending");
        order.ValidationStatus = "approved";

        var step = Assert.Single((await Harness.Provider.GetStatusAsync(ProviderHarness.On(order), CancellationToken.None)).Value!.ValidationSteps);

        Assert.Equal(CertificateValidationStepStatus.Passed, step.Status);
        Assert.Null(step.HttpContent);
        Assert.Equal(0, Harness.DigiCert.Count(HttpMethod.Put, $"order/certificate/{order.Id}/dcv-random-value"));
    }

    /// <summary>An issued order is Issued and reads no validation.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Status_Issued_IsIssued()
    {
        var order = Harness.DigiCert.AddOrder("issued");

        var result = await Harness.Provider.GetStatusAsync(ProviderHarness.On(order), CancellationToken.None);

        Assert.Equal(CertificateStatus.Issued, result.Value!.Status);
        Assert.Empty(result.Value.ValidationSteps);
        Assert.Equal(0, Harness.DigiCert.Count(HttpMethod.Get, $"order/certificate/{order.Id}/validation"));
    }

    /// <summary>A status word the plugin does not know is thrown, never guessed.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Status_UnknownWord_Throws()
    {
        var order = Harness.DigiCert.AddOrder("something_new");

        await Assert.ThrowsAsync<DigiCertApiException>(() => Harness.Provider.GetStatusAsync(ProviderHarness.On(order), CancellationToken.None));
    }

    /// <summary>A CSR refusal of CertCentral is CsrInvalid, and its message reaches neither the answer nor a log line.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_RefusedCsr_IsCsrInvalidWithoutTheVendorMessage()
    {
        Harness.DigiCert.Script(HttpStatusCode.OK, """{ "orders": [], "page": { "total": 0, "limit": 1000, "offset": 0 } }""");
        Harness.DigiCert.Script(HttpStatusCode.BadRequest, DigiCertSamples.Error("csr_invalid_key_size"));

        var result = await Harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.CsrInvalid, result.Reason);
        Assert.DoesNotContain(Harness.LoggedText(), line => line.Contains("vendor sentence", StringComparison.Ordinal));
        Assert.Contains(Harness.LoggedText(), line => line.Contains("csr_invalid_key_size", StringComparison.Ordinal));
    }

    /// <summary>A CSR text that holds a private key is refused before anything is sent.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_CsrWithAPrivateKey_IsRefusedAndNotSent()
    {
        var context = ProviderHarness.Order() with { CsrPem = TestCertificates.Csr() + "\n-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----\n" };

        var result = await Harness.Provider.OrderAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.CsrInvalid, result.Reason);
        Assert.Equal(0, Harness.DigiCert.Count(HttpMethod.Post, "order/certificate/"));
        Assert.All(Harness.DigiCert.Requests, request => Assert.DoesNotContain("PRIVATE KEY", request.Body, StringComparison.Ordinal));
    }

    /// <summary>A term that is not whole years is ProductUnknown and nothing is bought.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_TermNotWholeYears_IsProductUnknown()
    {
        var result = await Harness.Provider.OrderAsync(ProviderHarness.Order(termMonths: 18), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.ProductUnknown, result.Reason);
        Assert.Equal(0, Harness.DigiCert.Count(HttpMethod.Post, "order/certificate/"));
    }

    /// <summary>An OV order creates the organization with its contact split in two and sends the approver for every name.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_WithAnOrganization_SendsItAndTheApprover()
    {
        var result = await Harness.Provider.OrderAsync(ProviderHarness.OrganizationOrder(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        using var body = JsonDocument.Parse(Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Post).Body);
        var organization = body.RootElement.GetProperty("organization");
        Assert.Equal("am", organization.GetProperty("country").GetString());
        Assert.Equal("Jane", organization.GetProperty("organization_contact").GetProperty("first_name").GetString());
        Assert.Equal("Q Tester", organization.GetProperty("organization_contact").GetProperty("last_name").GetString());
        Assert.Equal("email", body.RootElement.GetProperty("dcv_method").GetString());
        var emails = body.RootElement.GetProperty("dcv_emails").EnumerateArray().ToList();
        Assert.Equal(2, emails.Count);
        Assert.All(emails, entry => Assert.Equal("example.test", entry.GetProperty("email_domain").GetString()));
    }

    /// <summary>The host's given and family names are sent as they are, instead of the split one-part name.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_WithGivenAndFamilyNames_SendsThemUnsplit()
    {
        var context = ProviderHarness.OrganizationOrder();
        context = context with { Organization = context.Organization! with { ContactName = "Mononym", GivenName = "Mary Ann", FamilyName = "van Tester" } };

        var result = await Harness.Provider.OrderAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        using var body = JsonDocument.Parse(Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Post).Body);
        var contact = body.RootElement.GetProperty("organization").GetProperty("organization_contact");
        Assert.Equal("Mary Ann", contact.GetProperty("first_name").GetString());
        Assert.Equal("van Tester", contact.GetProperty("last_name").GetString());
    }

    /// <summary>
    /// A division is never sent as an organization unit: the Baseline Requirements forbid the OU attribute in publicly-trusted
    /// TLS certificates (Ballot SC47).
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_WithADivision_SendsNoOrganizationUnit()
    {
        var context = ProviderHarness.OrganizationOrder();
        context = context with { Organization = context.Organization! with { OrganizationDivision = "Web Team" } };

        var result = await Harness.Provider.OrderAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        using var body = JsonDocument.Parse(Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Post).Body);
        Assert.False(body.RootElement.GetProperty("certificate").TryGetProperty("organization_units", out _));
        Assert.DoesNotContain("Web Team", Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Post).Body, StringComparison.Ordinal);
    }

    /// <summary>A DNS TXT validation is ordered as <c>dns-txt-token</c> without approver addresses.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_WithDnsTxt_SendsTheTxtMethod()
    {
        var context = ProviderHarness.Order() with { Dcv = new CertificateDcvChoice(CertificateDcvMethod.DnsTxt, null) };

        var result = await Harness.Provider.OrderAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        using var body = JsonDocument.Parse(Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Post).Body);
        Assert.Equal("dns-txt-token", body.RootElement.GetProperty("dcv_method").GetString());
        Assert.False(body.RootElement.TryGetProperty("dcv_emails", out _));
    }

    /// <summary>A name with its own approver is sent with that address and its domain; the others use the order's approver.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_WithAnApproverPerName_SendsEachNamesOwnApprover()
    {
        var context = ProviderHarness.OrganizationOrder();
        context = context with
        {
            Dcv = context.Dcv with { ApproverEmails = new Dictionary<string, string> { ["www.shop.example.test"] = "hostmaster@shop.example.test" } },
        };

        await Harness.Provider.OrderAsync(context, CancellationToken.None);

        using var body = JsonDocument.Parse(Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Post).Body);
        var emails = body.RootElement.GetProperty("dcv_emails").EnumerateArray().ToDictionary(
            entry => entry.GetProperty("dns_name").GetString()!,
            entry => (entry.GetProperty("email").GetString(), entry.GetProperty("email_domain").GetString()));
        Assert.Equal((ProviderHarness.Approver, "example.test"), emails[TestCertificates.CommonName]);
        Assert.Equal(("hostmaster@shop.example.test", "shop.example.test"), emails["www.shop.example.test"]);
    }

    /// <summary>A contact name of one word cannot be split and is refused without a purchase.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_ContactNameOfOneWord_IsRefused()
    {
        var context = ProviderHarness.OrganizationOrder();
        context = context with { Organization = context.Organization! with { ContactName = "Mononym" } };

        var result = await Harness.Provider.OrderAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(0, Harness.DigiCert.Count(HttpMethod.Post, "order/certificate/"));
    }

    /// <summary>A server error and a rate limit are thrown with their kind, so the host retries.</summary>
    /// <param name="status">The status CertCentral answers.</param>
    /// <param name="kind">The expected kind.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, DigiCertApiFailureKind.ServerError)]
    [InlineData(HttpStatusCode.TooManyRequests, DigiCertApiFailureKind.RateLimited)]
    public async Task Find_ServerErrorOrRateLimit_Throws(HttpStatusCode status, DigiCertApiFailureKind kind)
    {
        Harness.DigiCert.Script(status, DigiCertSamples.Error("request_limit_exceeded"));

        var exception = await Assert.ThrowsAsync<DigiCertApiException>(
            () => Harness.Provider.FindOrderAsync(new CertificateFindContext(ProviderHarness.Server, ProviderHarness.ServiceReference), CancellationToken.None));

        Assert.Equal(kind, exception.Kind);
    }

    /// <summary>An error answer without CertCentral's error body is thrown, never read as a refusal.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Find_ErrorWithoutTheErrorBody_Throws()
    {
        Harness.DigiCert.Script(HttpStatusCode.BadRequest, "<html>proxy</html>");

        await Assert.ThrowsAsync<DigiCertApiException>(
            () => Harness.Provider.FindOrderAsync(new CertificateFindContext(ProviderHarness.Server, ProviderHarness.ServiceReference), CancellationToken.None));
    }

    /// <summary>A reissue of an issued order sends the new CSR and answers Validating on the same order.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_IssuedOrder_ReissuesOnTheSameOrder()
    {
        var order = Harness.DigiCert.AddOrder("issued");

        var result = await Harness.Provider.ReissueAsync(ProviderHarness.Reissue(order), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(CertificateStatus.Validating, result.Value!.Status);
        Assert.Equal(DigiCertOrderReference.ToProvisioningRef(order.Id), result.Value.ProvisioningRef);
        Assert.Equal("reissue_pending", order.Status);
        using var body = JsonDocument.Parse(Harness.DigiCert.Requests.Single(request => request.Path.EndsWith("/reissue", StringComparison.Ordinal)).Body);
        Assert.Equal("dns-cname-token", body.RootElement.GetProperty("dcv_method").GetString());
    }

    /// <summary>A reissue of an order that is not issued is refused with NotIssuedYet and nothing is sent.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_PendingOrder_IsNotIssuedYet()
    {
        var order = Harness.DigiCert.AddOrder("pending");

        var result = await Harness.Provider.ReissueAsync(ProviderHarness.Reissue(order), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.NotIssuedYet, result.Reason);
        Assert.Equal(0, Harness.DigiCert.Count(HttpMethod.Post, $"order/certificate/{order.Id}/reissue"));
    }

    /// <summary>Neither the key nor the CSR reaches a log line during an order and its status.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Logs_NeverHoldTheKeyOrTheCsr()
    {
        var context = ProviderHarness.Order();
        Harness.DigiCert.Script(HttpStatusCode.OK, """{ "orders": [] }""");
        Harness.DigiCert.Script(HttpStatusCode.BadRequest, DigiCertSamples.Error("csr_invalid_cannot_parse"));
        await Harness.Provider.OrderAsync(context, CancellationToken.None);
        await Harness.Provider.OrderAsync(context, CancellationToken.None);

        var csrBody = context.CsrPem.Split('\n')[1];
        Assert.NotEmpty(Harness.LoggedText());
        Assert.DoesNotContain(Harness.LoggedText(), line => line.Contains(ProviderHarness.ApiKey, StringComparison.Ordinal));
        Assert.DoesNotContain(Harness.LoggedText(), line => line.Contains(csrBody, StringComparison.Ordinal));
        Assert.DoesNotContain(ProviderHarness.ApiKey, context.ToString(), StringComparison.Ordinal);
    }
}
