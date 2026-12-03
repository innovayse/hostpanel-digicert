using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Application;

/// <summary>Cancel and revoke when a service ends, and the download of an issued certificate.</summary>
public sealed class DigiCertTerminationTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>A cancel sends the documented status word and the host reason as the note.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_PendingOrder_SendsCanceledWithANote()
    {
        var order = Harness.DigiCert.AddOrder("pending");

        var result = await Harness.Provider.CancelAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        using var body = JsonDocument.Parse(Harness.DigiCert.Requests.Single(request => request.Method == HttpMethod.Put).Body);
        Assert.Equal("canceled", body.RootElement.GetProperty("status").GetString());
        Assert.Equal("service terminated", body.RootElement.GetProperty("note").GetString());
    }

    /// <summary>An issued certificate is not cancelled: the host decides whether to revoke it.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_IssuedOrder_IsRefused()
    {
        var order = Harness.DigiCert.AddOrder("issued");

        var result = await Harness.Provider.CancelAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(0, Harness.DigiCert.Count(HttpMethod.Put, $"order/certificate/{order.Id}/status"));
    }

    /// <summary>A rejected order counts as already cancelled.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_RejectedOrder_IsAlreadyApplied()
    {
        var order = Harness.DigiCert.AddOrder("rejected");

        var result = await Harness.Provider.CancelAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
    }

    /// <summary>A revoke sends the cessation of operation reason and nothing else.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_IssuedOrder_SendsTheReason()
    {
        var order = Harness.DigiCert.AddOrder("issued");

        var result = await Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal("revoked", order.Status);
        var request = Harness.DigiCert.Requests.Single(sent => sent.Method == HttpMethod.Put);
        Assert.Equal($"/services/v2/certificate/{order.CertificateId}/revoke", request.Path);
        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal("cessationOfOperation", body.RootElement.GetProperty("revocation_reason").GetString());
        Assert.False(body.RootElement.TryGetProperty("skip_approval", out _));
    }

    /// <summary>A certificate that is not issued is not revoked: NotIssuedYet.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_PendingOrder_IsNotIssuedYet()
    {
        var order = Harness.DigiCert.AddOrder("pending");

        var result = await Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.NotIssuedYet, result.Reason);
    }

    /// <summary>The revoke mark is in the store when the request reaches CertCentral, not only after its answer.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_StoresTheMarkBeforeTheRequestIsSent()
    {
        var order = Harness.DigiCert.AddOrder("issued");
        string? markAtRequest = null;
        Harness.DigiCert.OnRevoke = () => markAtRequest = Harness.Store.GetAsync(RevokeMark(order), CancellationToken.None).GetAwaiter().GetResult();

        await Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.NotNull(markAtRequest);
    }

    /// <summary>A revoke request filed by CertCentral whose answer is lost is not sent again on retry: the retry is Pending.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_AnswerLostAfterTheRequestWasFiled_RetrySendsNothing()
    {
        var order = Harness.DigiCert.AddOrder("issued");
        Harness.DigiCert.RevokeStatus = HttpStatusCode.Created;
        Harness.DigiCert.LoseNextRevokeAnswer = true;

        await Assert.ThrowsAsync<DigiCertApiException>(() => Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None));
        var retried = await Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, retried.Outcome);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Put, $"certificate/{order.CertificateId}/revoke"));
    }

    /// <summary>A revoke CertCentral refuses removes the mark, so a later revoke sends the request again.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_Refused_ClearsTheMark()
    {
        var order = Harness.DigiCert.AddOrder("issued");
        Harness.DigiCert.RefuseNextRevokeWith = "invalid_certificate_status";

        var refused = await Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None);
        var markAfterRefusal = await Harness.Store.GetAsync(RevokeMark(order), CancellationToken.None);
        var retried = await Harness.Provider.RevokeAsync(ProviderHarness.Action(order), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, refused.Outcome);
        Assert.Null(markAfterRefusal);
        Assert.Equal(PanelOperationOutcome.Succeeded, retried.Outcome);
        Assert.Equal(2, Harness.DigiCert.Count(HttpMethod.Put, $"certificate/{order.CertificateId}/revoke"));
    }

    /// <summary>The download splits the leaf from the chain whatever order the bundle has, and reads the serial and validity from the leaf.</summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Download_IssuedOrder_AnswersTheLeafAndTheChain()
    {
        var order = Harness.DigiCert.AddOrder("issued");

        var result = await Harness.Provider.DownloadAsync(ProviderHarness.On(order), CancellationToken.None);

        var certificate = result.Value!;
        Assert.Equal(TestCertificates.LeafPem.Trim(), certificate.CertificatePem.Trim());
        Assert.Equal(TestCertificates.IntermediatePem.Trim(), certificate.ChainPem.Trim());
        Assert.Equal(TestCertificates.LeafNotBefore, certificate.NotBefore);
        Assert.Equal(TestCertificates.LeafNotAfter, certificate.NotAfter);
        Assert.Equal(1, Harness.DigiCert.Count(HttpMethod.Get, $"certificate/{order.CertificateId}/download/format/pem_noroot"));
    }

    /// <summary>Builds the store key of the revoke mark of an order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The key.</returns>
    private static string RevokeMark(FakeOrder order)
    {
        return $"revoke-requested:{order.Id}";
    }
}
