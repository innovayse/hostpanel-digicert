# Changelog

All notable changes to this plugin are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this plugin adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0]

### Added

- DigiCert CertCentral certificate plugin implementing `IProvisioningCertificatePlugin` (capability `certificate`):
  product catalogue with the account's prices, order with a CSR and a DCV method (email, HTTP file, CNAME), find by
  service reference through `alternative_order_id`, validation status with the steps for the client, download of the
  certificate and chain, reissue, renew, cancel and revoke, and the connection test.
- The API key travels only in the `X-DC-DEVKEY` header to `www.digicert.com:443`. Private keys are never accepted; a CSR
  text holding one is refused, and a download holding one is thrown.
- Manifest capability `certificateRevoke`: CertCentral can revoke an issued certificate.
- DNS TXT validation: `CertificateDcvMethod.DnsTxt` is sent and read as `dns-txt-token`.
- Per-name approvers: `dcv_emails` carries each name's approver from `CertificateDcvChoice.ApproverEmailFor(name)`.
- A pending DNS TXT step shows `TxtRecordName` (`_dnsauth.{domain}`) and `TxtRecordValue` (the order's `dcv_random_value`).

### Changed

- `certificate.organization_units` is never sent and `OrganizationDivision` is not used: the CA/Browser Forum Baseline
  Requirements forbid `organizationalUnitName` in publicly-trusted TLS certificates (Ballot SC47).
- The organization contact uses the host's `GivenName` and `FamilyName` when both are set; `ContactName` is split only as
  a fallback.
- Revoke stores its `revoke-requested:{order id}` mark in the plugin store before the request is sent, so a lost answer
  or a crash after CertCentral acted cannot lead a retry to file a second revoke request: while CertCentral still reports
  the certificate issued, the retry answers `Pending`. The mark is removed when CertCentral refuses the request, so a
  later revoke tries again.
- The contract tests check revoke with `CertificateContract.AssertRevokeMatchesCapabilityAsync`, reading the capability
  from `plugin.json`.

### Notes

- Built against `Hostpanel.Sdk` 3.19.0, the release that ships the certificate contract (`Hostpanel.Sdk.Plugins.Certificates`),
  first shipped by host 0.12.0.
- Not yet tested against the CertCentral sandbox; see the README.
