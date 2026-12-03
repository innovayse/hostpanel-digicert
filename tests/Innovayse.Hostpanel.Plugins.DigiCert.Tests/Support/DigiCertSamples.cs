namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

/// <summary>
/// Reply bodies in the shapes of the CertCentral Services API reference (Product list, Product info, Pricing list, Get
/// order DCV random value, Errors), with synthetic values. The fake CertCentral answers them.
/// </summary>
internal static class DigiCertSamples
{
    /// <summary>The DV product with one name.</summary>
    public const string DvProduct = "ssl_dv_geotrust";

    /// <summary>The DV wildcard product.</summary>
    public const string WildcardProduct = "wildcard_dv_geotrust";

    /// <summary>The OV product with additional names.</summary>
    public const string OvProduct = "ssl_basic";

    /// <summary>A product of a group that is not a TLS server certificate.</summary>
    public const string CodeSigningProduct = "code_signing";

    /// <summary>The random value the fake answers, as in the reference example.</summary>
    public const string RandomValue = "fjqr7th5ds";

    /// <summary>The answer of <c>GET product</c>.</summary>
    public const string Products = """
        {
          "products": [
            { "group_name": "dv_ssl_certificate", "name_id": "ssl_dv_geotrust", "name": "GeoTrust Standard DV", "type": "dv_ssl_certificate",
              "allowed_validity_years": [1], "allowed_order_validity_years": [1, 2, 3],
              "signature_hash_types": { "allowed_hash_types": [{ "id": "sha256", "name": "SHA-256" }], "default_hash_type_id": "sha256" },
              "csr_required": true },
            { "group_name": "dv_ssl_certificate", "name_id": "wildcard_dv_geotrust", "name": "GeoTrust Wildcard DV", "type": "dv_ssl_certificate",
              "allowed_validity_years": [1], "allowed_order_validity_years": [1],
              "signature_hash_types": { "allowed_hash_types": [{ "id": "sha256", "name": "SHA-256" }], "default_hash_type_id": "sha256" },
              "csr_required": true },
            { "group_name": "ssl_certificate", "name_id": "ssl_basic", "name": "Basic OV", "type": "ssl_certificate",
              "allowed_container_ids": [123456], "allowed_validity_years": [1], "allowed_order_validity_years": [1, 2, 3],
              "signature_hash_types": { "allowed_hash_types": [{ "id": "sha256", "name": "SHA-256" }], "default_hash_type_id": "sha256" },
              "csr_required": true },
            { "group_name": "code_signing_certificate", "name_id": "code_signing", "name": "Code Signing", "type": "code_signing_certificate",
              "allowed_validity_years": [1], "allowed_order_validity_years": [1], "csr_required": true }
          ]
        }
        """;

    /// <summary>The answer of <c>GET product/pricing</c>; the currency is lower case as in the reference example.</summary>
    public const string Pricing = """
        {
          "standard_prices": [
            { "group_name": "dv_ssl_certificate", "name_id": "ssl_dv_geotrust", "name": "GeoTrust Standard DV",
              "prices": [ { "lifetime": 2, "cost": 376, "currency": "usd" }, { "lifetime": 1, "cost": 198, "currency": "usd" } ] },
            { "group_name": "ssl_certificate", "name_id": "ssl_basic", "name": "Basic OV",
              "prices": [ { "lifetime": 1, "cost": 175, "additional_name_cost": 99, "currency": "usd" } ] }
          ]
        }
        """;

    /// <summary>The answer of <c>PUT order/certificate/{id}/dcv-random-value</c>.</summary>
    public const string RandomValueAnswer = """{ "dcv_random_value": "fjqr7th5ds", "expiration_date": "2026-03-24T16:25:52+00:00" }""";

    /// <summary>The answer of <c>GET user/me</c>, reduced.</summary>
    public const string Me = """{ "id": 125039, "username": "api.user", "account_id": 5244 }""";

    /// <summary>Builds the answer of <c>GET product/{name_id}</c>.</summary>
    /// <param name="nameId">The product id.</param>
    /// <returns>The JSON, or <see langword="null"/> for a product the fake does not sell.</returns>
    public static string? ProductInfo(string nameId)
    {
        return nameId switch
        {
            DvProduct => Info(nameId, "GeoTrust Standard DV", "DV", "[1, 2, 3]", additional: false, wildcards: false),
            WildcardProduct => Info(nameId, "GeoTrust Wildcard DV", "DV", "[1]", additional: false, wildcards: true),
            OvProduct => Info(nameId, "Basic OV", "OV", "[1, 2, 3]", additional: true, wildcards: false),
            _ => null,
        };
    }

    /// <summary>Builds the error body of the reference.</summary>
    /// <param name="code">The error code.</param>
    /// <returns>The JSON, with a message the plugin must never read or show.</returns>
    public static string Error(string code)
    {
        return $$"""{ "errors": [ { "code": "{{code}}", "message": "vendor sentence that must never be shown" } ] }""";
    }

    /// <summary>Builds a product info body.</summary>
    /// <param name="nameId">The product id.</param>
    /// <param name="name">The display name.</param>
    /// <param name="validationType">The validation type word.</param>
    /// <param name="years">The order validity years as a JSON array.</param>
    /// <param name="additional">Whether additional names are allowed.</param>
    /// <param name="wildcards">Whether wildcards are allowed.</param>
    /// <returns>The JSON.</returns>
    private static string Info(string nameId, string name, string validationType, string years, bool additional, bool wildcards)
    {
        return $$"""
            {
              "group_name": "x", "name_id": "{{nameId}}", "name": "{{name}}", "type": "x", "validation_type": "{{validationType}}",
              "duplicates_allowed": true, "allowed_validity_years": [1], "allowed_order_validity_years": {{years}},
              "additional_dns_names_allowed": {{(additional ? "true" : "false")}}, "allowed_wildcards": {{(wildcards ? "true" : "false")}},
              "csr_required": true, "allow_auto_renew": true
            }
            """;
    }
}
