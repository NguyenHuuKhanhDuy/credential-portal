## Decisions (agreed with the user on 2026-12-22)

### Links and secrets
- Link token: derived as HMAC(server key, link id + nonce), 128 bits, 22 base64url characters. Only its hash is stored, so "copy link" can rebuild it.
- Passcode `XXXX-XXXX` without ambiguous characters, case-insensitive, shown once. OTP 6 digits. Both stored as HMAC.
- `ISecretStore`: `AzureKeyVault` (DefaultAzureCredential) or `Database` (AES with Encryption:Key, development only; refused in Production).
- One secret per secret field, named `cred-{linkId}-{key}` with `_` replaced by `-`. Soft delete only, no purge.
- Files: `IFileStorage` under a `credentials/` prefix, encrypted before saving, never served by `/files`; a separate container/bucket when configured.
  No virus scan (extension and size limits, always downloaded as attachment). Downloading a secret file needs 2FA like revealing a value.

### Verification
- Wrong codes are counted per link; reaching the limit (3/5/10 from settings) locks it. A successful verification resets the wrong-code and resend counters, as does unlocking.
- OTP: 10 minutes (setting), resend after 60 s, at most 5 sends between successful verifications.
- Partner session after verification: request link 30 minutes, share link 15 minutes. Kept in memory by the page, sent in a header.
- A view is counted on successful verification, never on opening the link.

### Public API
- Token travels in the body or a header, never in an API path. `/c/...` is masked in nginx logs; `no-referrer`, `no-store`, `noindex`.
- Unknown, expired, revoked and used-up links answer identically. Rate limited per IP and per token. Same origin, no cookies, no CAPTCHA.
- `App:PublicBaseUrl` for partner links (falls back to `App:FrontendBaseUrl`).

### Reveal
- No short-lived token: the 2FA code is sent with each reveal request and the value is returned once.
- Requires 2FA enabled; no recovery codes. A code may be reused inside its 30 s window; 5 wrong codes block revealing for 15 minutes.
- Reveal and copy are written to the link activity and the audit log, never the value.

### Lifecycle
- Hangfire for cleanup; expiry is also checked on every request.
- Share link: content deleted when the last view session ends (page leaves or 15 minutes), on expiry and on revoke; kept while locked. All values are deleted, field names stay.
- Request data: purge date fixed when the data arrives.
- Status filters count locked links as "waiting" (request) and "active" (share).

### Permissions
- Delete received data and unlock belong to "revoke, extend and unlock"; so does "new passcode". Unlocking a share link belongs to "revoke and extend share".
- Non-secret values are visible with "create and view"; secret values need "view received data" / "view sent content".
- Scope "department" means the creator's current department, without sub-departments.

### Email and notifications
- OTP mail is sent inside the request (not queued), ignores `Email:AlwaysBcc`, uses the language the partner has selected, and is editable on the email template screen; the code is never available to the subject or preheader.
- Owner notifications go through the existing notification system; the per-link "tell me when" boxes switch each event on or off, locking included.

### UI not drawn in the design
- Number: min, max. Choice: option list. File: extensions and size within the global setting. Email, URL, JSON: format check only.
- File values show name, size and a download button. Share links may contain files.
- "Preview partner page" opens a dialog with the public page components; no link is created.

## Data model (schema `portal`)

`credential_links` (request and share, column `kind`), `credential_fields`, `credential_values` (not audited), `credential_views`,
`credential_otps`, `credential_sessions`, `credential_events`, `credential_templates`, `credential_template_uses`.
Module settings live in `system_settings` under `credentials`.
