# DigiCert certificate plugin for Hostpanel

Sells TLS certificates from a DigiCert CertCentral account: the product catalogue with the account's prices, orders
with the client's CSR and a domain control validation (DCV) method, the validation steps for the client, download of the
certificate and chain, reissue, renew, cancel and revoke.

The manifest declares the capabilities `certificate` and `certificateRevoke`, so the host shows revoke and may revoke on
termination when its operator allows it.

> **Status:** written against the CertCentral Services API reference only. It has **not** been tested against the
> CertCentral sandbox or a live account. Every behaviour is covered by unit tests against a fake API that answers in the
> shapes of the reference. See "Assumptions to verify in the sandbox" below.

## Requirements

- A Hostpanel host that knows the certificate contract of `Hostpanel.Sdk` (`Hostpanel.Sdk` 3.19.0, host 0.12.0 or later).
- A CertCentral account with a prepaid balance: orders are paid with `payment_method` `balance`.

## Setting up

1. In CertCentral, open **Automation > API keys** and add a key.
2. Link the key to a user (or service user) whose role may place, cancel and reissue orders.
3. Set **API key restrictions**:
   - **Orders** when you sell DV certificates only. It allows the order, request and certificate actions.
   - **Orders, Domains, Organizations** when you also sell OV or EV certificates, because those orders create the
     client's organization.
   - Never **View Only** (it blocks the `POST` and `PUT` calls) and never an unrestricted administrator key.
4. In Hostpanel add a server with module `digicert`: host name `www.digicert.com`, SSL on, port empty or 443, and the API
   key in **API token**. Any other host or port is refused, so the key can never be sent elsewhere. The host stores the
   key encrypted; the plugin never logs it, never puts it in an address and never returns it.
5. Run **Test connection**. It reads `GET user/me` and answers Connected, AuthenticationFailed or Unreachable.

A revoke is filed as a request. If your account requires approval, an administrator approves it in CertCentral; the
plugin answers Pending until CertCentral reports the certificate revoked. The plugin never sends `skip_approval` on a
revoke, because that needs an administrator key.

## How it works

| Operation | CertCentral call |
|---|---|
| List products | `GET product`, `GET product/{name_id}`, `GET product/pricing` |
| Order, renew | `GET order/alternate/{id}` first, then `POST order/certificate/{product}` |
| Find order | `GET order/alternate/{id}` |
| Status and steps | `GET order/certificate/{id}`, `GET order/certificate/{id}/validation`, `PUT order/certificate/{id}/dcv-random-value` |
| Download | `GET certificate/{certificate_id}/download/format/pem_noroot` |
| Reissue | `POST order/certificate/{id}/reissue` |
| Cancel | `PUT order/certificate/{id}/status` with `canceled` |
| Revoke | `PUT certificate/{certificate_id}/revoke` with `cessationOfOperation` |
| Test connection | `GET user/me` |

**Never buying twice.** The host's service reference is hashed (SHA-256, 64 lower case hex characters, which fits the
64 character alphanumeric `alternative_order_id`) and sent with the order. Every order and renewal first looks that id
up; an order found there is answered `AlreadyApplied`. When the answer to a purchase is lost, the call throws, the host
retries, and the lookup finds the order. Turn on **Require unique alternative order IDs** in the CertCentral account
settings so CertCentral also refuses a duplicate.

**Failing safely.** A refusal is read from the HTTP status and the `errors[].code` of CertCentral's error body only;
the message is never read, logged or returned. A rate limit, a server error, an error without CertCentral's body, a
timeout or an API that cannot be reached is thrown, so the service stays pending and the host retries. An order is
reported issued only when CertCentral says `issued`; an unknown status word is thrown.

**Keys and personal data.** Only the CSR is sent. A CSR text that holds a private key block is refused before anything is
sent, and a download that holds one is thrown. CSRs, approver addresses and organization contacts are never logged.

**Product mapping.** Products of the groups `dv_ssl_certificate`, `ssl_certificate` and `securesite_ssl_certificate`
whose `validation_type` is DV, OV or EV are listed. Terms are `allowed_order_validity_years` in months. The cost is the
price of the shortest term from the account's price list; a key that may not read it lists the products without a cost.

**DCV methods.** The SDK methods map to CertCentral's `dcv_method` words: Email to `email`, Http to `http-token`, Cname
to `dns-cname-token` and DnsTxt to `dns-txt-token`. For e-mail validation every name (common name and SANs) is sent in
`dcv_emails` with its own approver from `CertificateDcvChoice.ApproverEmailFor(name)`: the approver the client chose for
that name, otherwise the order's approver. A name without an approver is left out, so CertCentral uses its own addresses.

**Organization contact.** An OV or EV order creates the organization with a contact whose name CertCentral takes in two
parts. The host's `GivenName` and `FamilyName` are sent when both are set; otherwise `ContactName` is split at its first
space, and a one-word name is refused. The organization's `OrganizationDivision` is not used: the CA/Browser Forum
Baseline Requirements (7.1.2.7.3 and 7.1.2.7.4, Ballot SC47) say `organizationalUnitName` MUST NOT appear in a
publicly-trusted TLS certificate, and this plugin sells TLS certificates only, so `certificate.organization_units` is never
sent.

**Validation steps.** For an HTTP validation the client serves the random value at
`http://{name}/.well-known/pki-validation/fileauth.txt`; for a CNAME validation the client creates `_dnsauth.{domain}`
pointing to `{random value}.dcv.digicert.com`; for a DNS TXT validation (`dns-txt-token`) the client creates a TXT record
at `_dnsauth.{domain}` holding the random value itself, shown as `TxtRecordName` and `TxtRecordValue` of the step. Organization validation steps are not shown, because their status words
are not documented.

## Assumptions to verify in the sandbox

- `cost` in the price list is in whole currency units (the reference types it as an integer without a unit).
- The most subject alternative names on a multi-domain product is 250 (product info does not state a maximum).
- `GET order/alternate/{id}` answers an empty `orders` list, not 404, for an unknown id (both are handled).
- The cancel status word is `canceled` (the update order status reference; one lifecycle page writes `CANCELED`).
- `dcv_emails` is accepted on OV and EV orders as well as DV ones.
- The CNAME record lives under the base domain the validation answer names.
- An order with `skip_approval` true is submitted without a CertCentral approval step for a key of the linked role.
- DigiCert accepts the `dns-txt-token` record at the name or at `_dnsauth.{name}`; the plugin shows `_dnsauth.{domain}`
  so the record stays apart from other TXT records of the zone apex.
- The validation status words include `unapproved` (from the reference example) besides the glossary words.

## Brand assets

The plugin icon, the cover and the screenshots show the official DigiCert logo, unaltered: the file
`https://www.digicert.com/content/dam/dcg/logos/digicert-logo-blue.svg`, which DigiCert lists in the logo downloads of its
press kits page (`https://www.digicert.com/news/press-kits`). The design sources in `design/` use its path data character
for character inside a group whose `transform` only sets position and size, and the cover and the screenshots are
rendered from them at 1600 by 1000 (`design/digicert-icon.svg` is the source of the 512 by 512 icon). The settings and
order screens are mock-ups of this plugin's own Hostpanel screens. `BrandAssetsTests` pins the path data. The DigiCert
name and logo belong to DigiCert and are used here only to identify the service this plugin connects to; they are not
licensed under this repository's license.

## Building and testing

Build and test inside the dev containers, with the repository's `.editorconfig` in the build:

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

The tests include the SDK's `CertificateContract` checks.
