# Testing

> **Required:** every member documented (tests included), every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md)

A change is finished when its tests exist and pass. Tests are written with the code, in the same change.

## The test project

`tests/Innovayse.Hostpanel.Plugins.DigiCert.Tests` mirrors `src/`, plus `Architecture/` and `Support/`. xUnit.

| Folder | Tests | Against |
|---|---|---|
| `Domain/` | references, status words, error classification, CSR, names, product rules | nothing, pure |
| `Application/` | the provider through its public surface, including the SDK `CertificateContract` checks | the fake CertCentral behind a fake `IPanelTransport` |
| `Infrastructure/` | the endpoint and the PEM bundle reader | nothing, or synthetic certificates |
| `Architecture/` | the layer rules | the compiled assembly |
| root | manifest and release metadata | the manifest copied beside the test assembly |

Test names are `Method_Scenario_Expectation`. Every test class and method carries an XML summary.

## Rules

- **No network, ever.** CertCentral is `Support/FakeDigiCert`, an `HttpMessageHandler` that keeps a few orders, answers
  in the shapes of the API reference (`Support/DigiCertSamples`) and records requests.
- **No mocks of our own code.** Only the outside (HTTP handler, transport, clock, store) is replaced.
- **Secrets never leak.** Tests assert that the key, a CSR or a vendor message is not in a log line, an exception or an address.
- **Fixtures are synthetic.** Certificates and CSRs are made at run time by `Support/TestCertificates`; no real key,
  certificate, host or account data is in the repository.

## Running

Inside the dev containers, with the repository's `.editorconfig` in the build; warnings are errors:

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```
