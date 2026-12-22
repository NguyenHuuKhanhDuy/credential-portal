## Why

The company exchanges API keys, passwords and certificates with partners over email and chat. The Credentials module
replaces that with one-off links: a partner submits secrets to the company (request link), or the company shares them
with a partner for a limited number of views (share link).

## What Changes

- New admin navigation group "Credentials": request links, share links, field templates, module settings.
- New permission group `credentials` with data scope; the example group "Requests" (`leave.*`) is removed.
- Public page `/c/:token` for partners, without sign-in.
- Secrets in a secret store (Azure Key Vault; an encrypted database store for development), files in file storage.
- OTP email, notifications to the link owner, background cleanup.

Design source: canvas "Internal app — Credential Portal", page "Credentials" (board "Kit · Credentials" holds the business rules).

## Impact

Backend (schema, API, jobs, email templates), frontend (new admin screens and a public page), deployment (nginx, new settings).
