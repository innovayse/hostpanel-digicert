using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

/// <summary>
/// A fake CertCentral Services API behind an <see cref="HttpMessageHandler"/>: it keeps a few orders, answers in the
/// shapes of the reference (<see cref="DigiCertSamples"/>), records every request, and can be told to fail. No network.
/// </summary>
internal sealed class FakeDigiCert : HttpMessageHandler
{
    /// <summary>The path every Services API call starts with.</summary>
    private const string Root = "/services/v2/";

    /// <summary>The first order id the fake hands out, as in the reference example.</summary>
    private const long FirstOrderId = 112233;

    /// <summary>The scripted answers that replace the next ones, in order.</summary>
    private readonly Queue<(HttpStatusCode Status, string Body)> _scripted = new();

    /// <summary>The next order id.</summary>
    private long _nextId = FirstOrderId;

    /// <summary>Gets every request, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>Gets the orders by id.</summary>
    public Dictionary<long, FakeOrder> Orders { get; } = [];

    /// <summary>Gets or sets a value indicating whether the API cannot be reached: every request throws.</summary>
    public bool Unreachable { get; set; }

    /// <summary>Gets or sets a value indicating whether the next order is placed but its answer is lost on the way back.</summary>
    public bool LoseNextOrderAnswer { get; set; }

    /// <summary>Gets or sets a value indicating whether the next revoke is applied but its answer is lost on the way back.</summary>
    public bool LoseNextRevokeAnswer { get; set; }

    /// <summary>Gets or sets the error code the next revoke is refused with (HTTP 400), or <see langword="null"/> to apply it.</summary>
    public string? RefuseNextRevokeWith { get; set; }

    /// <summary>Gets or sets a callback run when a revoke request arrives, before it is applied; it lets a test observe the plugin's state at that moment.</summary>
    public Action? OnRevoke { get; set; }

    /// <summary>Gets or sets the status a revoke answers: 204 revokes, 201 files a request.</summary>
    public HttpStatusCode RevokeStatus { get; set; } = HttpStatusCode.NoContent;

    /// <summary>Gets or sets a value indicating whether the price list is refused, as for a key that may not read it.</summary>
    public bool RefusePricing { get; set; }

    /// <summary>Adds an order the fake holds.</summary>
    /// <param name="status">The order status word.</param>
    /// <param name="alternativeOrderId">The alternative order id, or <see langword="null"/>.</param>
    /// <returns>The order.</returns>
    public FakeOrder AddOrder(string status, string? alternativeOrderId = null)
    {
        var order = new FakeOrder { Id = _nextId++, Status = status, AlternativeOrderId = alternativeOrderId };
        order.CertificateId = order.Id + 1000;
        Orders[order.Id] = order;
        return order;
    }

    /// <summary>Makes the next request answer this instead of what it asks for.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="body">The body.</param>
    public void Script(HttpStatusCode status, string body)
    {
        _scripted.Enqueue((status, body));
    }

    /// <summary>Counts the requests with a method whose path, below <c>/services/v2/</c>, equals or starts with a text.</summary>
    /// <param name="method">The method.</param>
    /// <param name="pathPrefix">The path below the root.</param>
    /// <returns>The count.</returns>
    public int Count(HttpMethod method, string pathPrefix)
    {
        return Requests.Count(request => request.Method == method && request.Path.StartsWith(Root + pathPrefix, StringComparison.Ordinal));
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var uri = request.RequestUri ?? throw new InvalidOperationException("A request without an address.");
        Requests.Add(new RecordedRequest(
            request.Method,
            uri.Scheme,
            uri.Host,
            uri.Port,
            uri.AbsolutePath,
            uri.Query,
            body,
            Header(request, "X-DC-DEVKEY"),
            Header(request, "Authorization")));

        if (Unreachable)
        {
            throw new HttpRequestException("Connection refused (www.digicert.com:443)");
        }

        var (status, text, mediaType) = _scripted.Count > 0
            ? Scripted()
            : Route(request.Method, uri.AbsolutePath.StartsWith(Root, StringComparison.Ordinal) ? uri.AbsolutePath[Root.Length..] : string.Empty, body);
        var response = new HttpResponseMessage(status) { RequestMessage = request };
        if (text.Length > 0)
        {
            response.Content = new StringContent(text, Encoding.UTF8, mediaType);
        }

        return response;
    }

    /// <summary>Reads a request header.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The header name.</param>
    /// <returns>The value, or an empty text.</returns>
    private static string Header(HttpRequestMessage request, string name)
    {
        return request.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : string.Empty;
    }

    /// <summary>Builds a JSON answer.</summary>
    /// <param name="status">The status.</param>
    /// <param name="json">The body.</param>
    /// <returns>The answer.</returns>
    private static (HttpStatusCode, string, string) Json(HttpStatusCode status, string json)
    {
        return (status, json, "application/json");
    }

    /// <summary>Builds the 404 answer of a missing order.</summary>
    /// <returns>The answer.</returns>
    private static (HttpStatusCode, string, string) OrderNotFound()
    {
        return Json(HttpStatusCode.NotFound, DigiCertSamples.Error("not_found|order"));
    }

    /// <summary>Takes the next scripted answer.</summary>
    /// <returns>The answer.</returns>
    private (HttpStatusCode, string, string) Scripted()
    {
        var (status, body) = _scripted.Dequeue();
        return Json(status, body);
    }

    /// <summary>Answers a request by its method and path.</summary>
    /// <param name="method">The method.</param>
    /// <param name="path">The path below the root.</param>
    /// <param name="body">The request body.</param>
    /// <returns>The status, the body and its media type.</returns>
    /// <exception cref="HttpRequestException">The order answer is to be lost.</exception>
    private (HttpStatusCode, string, string) Route(HttpMethod method, string path, string body)
    {
        var parts = path.Split('/');
        switch (parts)
        {
            case ["product"] when method == HttpMethod.Get:
                return Json(HttpStatusCode.OK, DigiCertSamples.Products);
            case ["product", "pricing"] when method == HttpMethod.Get:
                return RefusePricing
                    ? Json(HttpStatusCode.Forbidden, DigiCertSamples.Error("access_denied|missing_permission"))
                    : Json(HttpStatusCode.OK, DigiCertSamples.Pricing);
            case ["product", var nameId] when method == HttpMethod.Get:
                return DigiCertSamples.ProductInfo(nameId) is { } info
                    ? Json(HttpStatusCode.OK, info)
                    : Json(HttpStatusCode.NotFound, DigiCertSamples.Error("not_found|product"));
            case ["user", "me"] when method == HttpMethod.Get:
                return Json(HttpStatusCode.OK, DigiCertSamples.Me);
            case ["order", "alternate", var alternative] when method == HttpMethod.Get:
                return Alternate(Uri.UnescapeDataString(alternative));
            case ["order", "certificate", var product] when method == HttpMethod.Post && !product.All(char.IsAsciiDigit):
                return Place(product, body);
            case ["order", "certificate", var id] when method == HttpMethod.Get:
                return Find(id) is { } order ? Json(HttpStatusCode.OK, OrderJson(order)) : OrderNotFound();
            case ["order", "certificate", var id, "validation"] when method == HttpMethod.Get:
                return Find(id) is { } validated ? Json(HttpStatusCode.OK, ValidationJson(validated)) : OrderNotFound();
            case ["order", "certificate", var id, "dcv-random-value"] when method == HttpMethod.Put:
                return Find(id) is null ? OrderNotFound() : Json(HttpStatusCode.OK, DigiCertSamples.RandomValueAnswer);
            case ["order", "certificate", var id, "reissue"] when method == HttpMethod.Post:
                return Reissue(id);
            case ["order", "certificate", var id, "status"] when method == HttpMethod.Put:
                return Cancel(id);
            case ["certificate", var certificate, "revoke"] when method == HttpMethod.Put:
                return Revoke(certificate);
            case ["certificate", var certificate, "download", "format", "pem_noroot"] when method == HttpMethod.Get:
                return ByCertificate(certificate) is null
                    ? Json(HttpStatusCode.NotFound, DigiCertSamples.Error("not_found"))
                    : (HttpStatusCode.OK, TestCertificates.NoRootBundle, "application/x-pem-file");
            default:
                return Json(HttpStatusCode.NotFound, DigiCertSamples.Error("not_found|route"));
        }
    }

    /// <summary>Finds an order by the id in a path.</summary>
    /// <param name="id">The id text.</param>
    /// <returns>The order, or <see langword="null"/>.</returns>
    private FakeOrder? Find(string id)
    {
        return long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && Orders.TryGetValue(value, out var order) ? order : null;
    }

    /// <summary>Finds an order by the certificate id in a path.</summary>
    /// <param name="id">The certificate id text.</param>
    /// <returns>The order, or <see langword="null"/>.</returns>
    private FakeOrder? ByCertificate(string id)
    {
        return long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? Orders.Values.FirstOrDefault(order => order.CertificateId == value)
            : null;
    }

    /// <summary>Answers the lookup by alternative order id.</summary>
    /// <param name="alternative">The id.</param>
    /// <returns>The answer.</returns>
    private (HttpStatusCode, string, string) Alternate(string alternative)
    {
        var found = Orders.Values.Where(order => order.AlternativeOrderId == alternative).ToList();
        var items = string.Join(",", found.Select(order => $$"""{ "order_id": {{order.Id}}, "certificate_id": {{order.CertificateId}}, "status": "{{order.Status}}" }"""));
        return Json(HttpStatusCode.OK, $$"""{ "orders": [{{items}}], "page": { "total": {{found.Count}}, "limit": 1000, "offset": 0 } }""");
    }

    /// <summary>Places an order from its body.</summary>
    /// <param name="product">The product id of the path.</param>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="HttpRequestException">The answer is to be lost.</exception>
    private (HttpStatusCode, string, string) Place(string product, string body)
    {
        if (DigiCertSamples.ProductInfo(product) is null)
        {
            return Json(HttpStatusCode.NotFound, DigiCertSamples.Error("not_found|product"));
        }

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var certificate = root.GetProperty("certificate");
        var order = AddOrder("pending", root.GetProperty("alternative_order_id").GetString());
        order.ProductId = product;
        order.DcvMethod = root.GetProperty("dcv_method").GetString() ?? string.Empty;
        order.Names = [certificate.GetProperty("common_name").GetString() ?? string.Empty];
        if (certificate.TryGetProperty("dns_names", out var names))
        {
            order.Names.AddRange(names.EnumerateArray().Select(name => name.GetString() ?? string.Empty));
        }

        if (root.TryGetProperty("renewal_of_order_id", out var renewed))
        {
            order.RenewalOfOrderId = renewed.GetInt64();
        }

        if (LoseNextOrderAnswer)
        {
            LoseNextOrderAnswer = false;
            throw new HttpRequestException("The connection was reset (www.digicert.com:443)");
        }

        return Json(HttpStatusCode.Created, $$"""{ "id": {{order.Id}}, "certificate_id": {{order.CertificateId}}, "dcv_random_value": "{{DigiCertSamples.RandomValue}}" }""");
    }

    /// <summary>Reissues the certificate of an issued order.</summary>
    /// <param name="id">The order id text.</param>
    /// <returns>The answer.</returns>
    private (HttpStatusCode, string, string) Reissue(string id)
    {
        if (Find(id) is not { } order)
        {
            return OrderNotFound();
        }

        if (order.Status != "issued")
        {
            return Json(HttpStatusCode.BadRequest, DigiCertSamples.Error("va_not_eligible_order"));
        }

        order.Status = "reissue_pending";
        order.CertificateId += 1;
        return Json(HttpStatusCode.Created, $$"""{ "id": {{order.Id}}, "certificate_id": {{order.CertificateId}} }""");
    }

    /// <summary>Cancels a pending order.</summary>
    /// <param name="id">The order id text.</param>
    /// <returns>The answer.</returns>
    private (HttpStatusCode, string, string) Cancel(string id)
    {
        if (Find(id) is not { } order)
        {
            return OrderNotFound();
        }

        if (order.Status is not ("pending" or "waiting_pickup" or "needs_approval"))
        {
            return Json(HttpStatusCode.BadRequest, DigiCertSamples.Error("order_not_pending"));
        }

        order.Status = "canceled";
        return (HttpStatusCode.NoContent, string.Empty, "application/json");
    }

    /// <summary>Revokes a certificate, or files a request when <see cref="RevokeStatus"/> says so.</summary>
    /// <param name="id">The certificate id text.</param>
    /// <returns>The answer.</returns>
    private (HttpStatusCode, string, string) Revoke(string id)
    {
        OnRevoke?.Invoke();
        if (ByCertificate(id) is not { } order)
        {
            return Json(HttpStatusCode.NotFound, DigiCertSamples.Error("not_found"));
        }

        if (RefuseNextRevokeWith is { } code)
        {
            RefuseNextRevokeWith = null;
            return Json(HttpStatusCode.BadRequest, DigiCertSamples.Error(code));
        }

        if (LoseNextRevokeAnswer)
        {
            // The request is filed, then the connection drops: the plugin never learns the outcome.
            LoseNextRevokeAnswer = false;
            throw new HttpRequestException("The connection was reset (www.digicert.com:443)");
        }

        if (RevokeStatus == HttpStatusCode.Created)
        {
            return Json(HttpStatusCode.Created, """{ "id": 1, "date": "2026-01-02T03:04:05+00:00", "type": "revoke", "status": "pending", "requester": { "id": 1, "first_name": "A", "last_name": "B", "email": "a@example.test" }, "comments": null }""");
        }

        order.Status = "revoked";
        return (HttpStatusCode.NoContent, string.Empty, "application/json");
    }

    /// <summary>Builds the order info body of an order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The JSON.</returns>
    private static string OrderJson(FakeOrder order)
    {
        var names = string.Join(",", order.Names.Skip(1).Select(name => $"\"{name}\""));
        return $$"""
            {
              "id": {{order.Id}},
              "certificate": { "id": {{order.CertificateId}}, "common_name": "{{order.Names[0]}}", "dns_names": [{{names}}], "signature_hash": "sha256" },
              "status": "{{order.Status}}",
              "is_renewed": false,
              "product": { "name_id": "{{order.ProductId}}", "name": "x", "type": "ssl_certificate" },
              "dcv_method": "{{order.DcvMethod}}"
            }
            """;
    }

    /// <summary>Builds the order validation body of an order.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The JSON.</returns>
    private static string ValidationJson(FakeOrder order)
    {
        var entries = string.Join(",", order.Names.Select(name => $$"""
            { "status": "{{order.ValidationStatus}}", "method": "{{order.DcvMethod}}", "name_scope": "fqdn", "dns_names": ["{{name}}"], "base_domain": "example.test" }
            """));
        return $$"""
            { "order_id": "{{order.Id}}", "order_status": "{{order.Status}}", "order_name_scope": "fqdn", "order_dcv_method": "{{order.DcvMethod}}", "dns_name_validations": [{{entries}}] }
            """;
    }
}
