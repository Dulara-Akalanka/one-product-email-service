# MailService

A centralized, **send-only** mail service. Internal systems call it to send email via Microsoft Graph; the service authenticates each caller with a Keycloak-issued JWT and sends from that system's own mailbox using per-system Graph credentials stored in Azure Key Vault.



## Solution layout

| Project | Role |
|---|---|
| `src/MailService.Core` | All business logic — sending, per-system credential resolution (Key Vault), Graph client caching, token validation. Host-agnostic. |
| `src/MailService.Api` | ASP.NET Core host for IIS / App Service / on-prem. Native JWT bearer + **Scalar** docs at `/scalar`. |
| `src/MailService.Functions` | Azure Functions isolated-worker host (HTTP trigger) for Azure. JWT validated in worker middleware. |
| `tests/MailService.Core.Tests` | xUnit tests for the pure mapping/build logic. |

Both hosts expose the same `POST /api/mail/send` and `GET /health`; the API host additionally serves the docs.

## API endpoints & docs

| Method & path | Auth | Hosts | Purpose |
|---|---|---|---|
| `POST /api/mail/send` | Bearer + `mail.send` scope | API + Functions | Send an email — `To`/`Cc`/`Bcc` + base64 attachments. |
| `GET /health` | Anonymous | API + Functions | Liveness probe → `{ "status": "healthy" }`. |
| `GET /scalar` | Anonymous | API only | **Scalar** — interactive API reference (browse models + try requests in the browser). |
| `GET /openapi/v1.json` | Anonymous | API only | OpenAPI 3 document — consumed by Scalar, Postman, or client codegen. |

Local URLs on the API `http` launch profile (base `http://localhost:5247`):

- Scalar UI → <http://localhost:5247/scalar>
- OpenAPI JSON → <http://localhost:5247/openapi/v1.json>
- Health → <http://localhost:5247/health>

The Functions host serves the same `/api/mail/send` and `/health` (default `http://localhost:7071`) but **no** Scalar/OpenAPI — the API host is the documentation surface.

> Scalar's **Authorize** button isn't wired yet (see TODO). For now, paste the bearer token straight into the request's `Authorization` header in Scalar.

## Authentication (inbound)

Pure machine-to-machine. Each calling system uses the **OAuth2 client-credentials** grant against your existing Keycloak; this service only **validates** tokens (it never issues them).

**Keycloak setup (once per environment):**
1. Create a **client per calling system** (e.g. `corebrain-client`) with *Service accounts enabled*, *Standard flow* and *Direct access grants* off.
2. Create a client scope `mail.send` and assign it to each client.
3. Add an **audience mapper** (or audience-resolving client scope) so the access token's `aud` includes `mailservice-api` — Keycloak does **not** include the resource server in `aud` by default.

Callers then request a token from `{authority}/protocol/openid-connect/token` and send it as `Authorization: Bearer <token>`.

## Configuration

Non-secret config lives in `appsettings.json` (API) / `appsettings.json` (Functions). Replace every `CHANGE-ME`:

```jsonc
"Keycloak": {
  "Authority": "https://keycloak.example.com/realms/<realm>",
  "Audience": "mailservice-api",
  "RequiredScope": "mail.send",
  "RequireHttpsMetadata": true
},
"KeyVault": { "VaultUri": "https://<vault>.vault.azure.net/", "SecretCacheMinutes": 30 },
"MailSystems": {
  "Systems": {
    "corebrain-client": { "SecretPrefix": "mailsvc-corebrain" }
    // ... one entry per Keycloak client_id
  }
}
```

The `MailSystems` map is the allowlist: the token's `azp`/`client_id` must be a key here, and its `SecretPrefix` points at that system's Key Vault secrets.

## Key Vault secrets (outbound, per system)

For each system prefix (e.g. `mailsvc-corebrain`) create four secrets:

| Secret name | Value |
|---|---|
| `mailsvc-corebrain-tenantid` | Entra tenant id of that system's Graph app |
| `mailsvc-corebrain-graph-clientid` | App (client) id |
| `mailsvc-corebrain-graph-secret` | Client secret |
| `mailsvc-corebrain-mailbox` | From address, e.g. `corebrain@adv.com` |

The Graph app needs the **`Mail.Send`** application permission (admin-consented), ideally scoped to its mailbox via an Exchange Application Access Policy.

**How the service reads Key Vault** uses `DefaultAzureCredential`:
- **Azure** (Functions / App Service) → assign a **Managed Identity** with `get` on secrets. No secret needed.
- **IIS / on-prem** → provision a **service principal (certificate)** and supply it via environment so `DefaultAzureCredential` picks it up.

## Run locally

```powershell
# API host  ->  http://localhost:5247  (Scalar docs at /scalar)
dotnet run --project src/MailService.Api

# Functions host  ->  http://localhost:7071
# Needs Azure Functions Core Tools (func); MUST run from the project folder.
cd src/MailService.Functions
func start
```

For local dev the API uses `appsettings.Development.json` (`RequireHttpsMetadata: false`).

## Sample request

```http
POST /api/mail/send
Authorization: Bearer <keycloak-access-token>
Content-Type: application/json

{
  "to": [{ "address": "recipient@example.com", "name": "Jane" }],
  "cc": [],
  "bcc": [],
  "subject": "Hello from MailService",
  "body": "<p>It works.</p>",
  "isHtml": true,
  "saveToSentItems": true,
  "attachments": [
    { "fileName": "note.txt", "contentType": "text/plain", "contentBase64": "aGVsbG8=" }
  ]
}
```

Responses: `200` `{ "success": true }`; `400` validation; `401`/`403` auth; `502` Graph send failure.

## Status / TODO

- [x] Solution builds; Core unit tests pass.
- [ ] Fill real Keycloak + Key Vault config and provision per-system secrets.
- [ ] Add an OpenAPI Bearer security scheme so Scalar shows an **Authorize** button (deferred — Microsoft.OpenApi 2.0 API).
- [ ] Large attachments (>3 MB total) need a Graph upload session; current path sends inline.
