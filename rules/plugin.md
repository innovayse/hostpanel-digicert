# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel provisioning plugin for DigiCert CertCentral certificates, published by Innovayse.
The plugin contract is the `Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`.
Move the pin deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.DigiCert/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types: references, status words, error classification, CSR, products
    Enums/                     the enums, with explicit values
    Exceptions/                the one exception for an answer that leaves the outcome unknown
  Application/                 the entry point (DigiCertProvisioningProvider) and the behaviour it orchestrates
    Interfaces/                ports: IDigiCertApi and IDigiCertMarks
  Infrastructure/              everything that touches the outside world
    Configuration/             the endpoint and key, paths, wire words, limits
    Dtos/                      CertCentral's JSON shapes (the Wire records), mapped to Domain types before they leave
    Storage/                   the revoke-request marks in the host's plugin store
tests/Innovayse.Hostpanel.Plugins.DigiCert.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only. The entry point is the one Application class allowed to build the Infrastructure client.
`Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is `digicert`, never changed after release. `type` is `Provisioning`. `capabilities` lists `certificate` only.
- `entryPoint` is the full name of the provider class. `version` equals `<Version>` in the project file.

## What the plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`.
- **Reach CertCentral only through `IPanelTransport`.** Never its own `HttpClient`.
- **The key goes only to `www.digicert.com` on 443, in the `X-DC-DEVKEY` header.** Another host or port, no SSL, or a key
  with a space or control character gets no endpoint. A redirect and an answer from another address are thrown.
- **Never accept, send, store or return a private key.** A CSR text with a key block is refused; a download with one is thrown.
- **Never log a key, a CSR, an approver address, an organization contact, or CertCentral's message.** The error code is
  logged only when it is in CertCentral's code vocabulary.
- **An order is keyed by `alternative_order_id`** (SHA-256 of the service reference) and looked up before every order
  and renewal. A lost answer is thrown; the retry finds the order.
- **A refusal is decided from the HTTP status and the error code only.** A rate limit, a server error, an error without
  CertCentral's body, a timeout and an unreachable API are thrown, never turned into an outcome.
- **A vendor word is read by its exact name.** An unknown order or step status is thrown, never guessed; `issued` is the
  only word that means issued.
- **Every read is bounded** by size and deadline, measured on the injected `TimeProvider`.
- **No external product names, internal system names or real account data** in code, fixtures or documentation.

## Signing and release

As in every Innovayse plugin: bump `<Version>` and `plugin.json`, add a `CHANGELOG.md` section, merge to `main` with a
green `ci.yml`, and push the tag `vX.Y.Z`; `release.yml` signs and uploads the package from the protected `release`
environment.
