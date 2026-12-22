## Context

The base portal (change `internal-admin-portal`, archived) has auth, users, roles, audit and a thin settings page. The designer added about 50 boards: dashboard, department tree, user detail, CSV import, audit detail, company settings, maintenance, quick search, notifications, my account, accept-invite. FE must match the design exactly; where the design is missing or contradicts itself we ask instead of inventing. Backend follows the existing modular layout (`Features/<Module>/{Commands,Queries}`), BaseResponse for business errors, `PagingRequest` for lists, all tables in the `portal` schema.

## Goals / Non-Goals

**Goals:**
- Build every board as a real screen with real data, in vi and en, light and dark.
- Backend endpoints, permissions and audit entries for every state-changing action.
- Pixel comparison against the design for each board, as done for the first change.

**Non-Goals:**
- No delete-user (lock only), no admin-set passwords, no editing or deleting audit logs.
- No business-module widgets (only the empty slot).
- No new languages; Settings only toggles languages that already have translations.
- No real-time push for notifications in this change (polling on focus/interval).

## Decisions

- **Slices.** Deliver in 7 slices (kit, auth/invite, dashboard, departments, users, audit/settings, search/notifications/account), each with its own migration, tests and baselines. Alternative: one big migration; rejected because review and rollback get hard.
- **Department tree storage.** Adjacency list (`ParentId`) with a materialized path column (`Path`, e.g. `/kd/kd-mn/`) for subtree queries and the "own department incl. children" data scope. Depth is limited to 3 in validation. Alternative: recursive CTE only; rejected because scope filters run on every list query.
- **Member counts.** Parent counts include children; computed with the path prefix in one grouped query, not stored.
- **Settings.** One `system_settings` table of key → JSON value with typed accessors per group (company, security, email, maintenance), cached in Redis and invalidated on save. SMTP password is encrypted with Data Protection and never returned. Alternative: a column per setting; rejected because new settings would need migrations.
- **Email test send.** Runs immediately through the existing mail interface (no queue), reports success or the SMTP error text.
- **Maintenance.** Stored in settings; a public endpoint `GET /api/system/status` returns the next window and the "in maintenance" flag; middleware returns the maintenance response to non-exempt users. Role-based exemption uses the system role flag.
- **Notifications.** `notifications` table (user, type, payload JSON with localized parts, read at). Created from audit-worthy events through a small publisher called by handlers. Preferences per user and type for in-app and email; security and maintenance types are mandatory. Email delivery goes through Hangfire.
- **Quick search.** One endpoint `GET /api/search?q=` that fans out to users, roles, departments, pages and actions, max 5 per group, filtered by the caller's permissions on the server. Pages and actions come from the menu/permission tables. No audit search.
- **CSV import.** Two calls: `POST /api/users/import/preview` (parse, validate each row, return statuses) and `POST /api/users/import` (re-validate and create invitations). Limit 1000 rows, UTF-8, header row; error rows downloadable as CSV. Re-validation on commit avoids trusting the preview.
- **Lock.** `POST /api/users/{id}/lock` requires a reason (stored and audited); unlock is symmetric. Locked users are rejected at login with the existing locked response.
- **Audit detail.** Reuses the audit table; the before/after table renders `Changes` JSON, hides secrets (password, 2FA secret show "Đã đổi").
- **Frontend structure.** New feature folders (`dashboard`, `departments`, `settings`, `search`, `notifications`, `account`, `users/import`), kit components added to `ui-kit.css` before use in screens, no inline styles, strings in locales.
- **Shell.** Banner above the topbar, user chip becomes a menu button, Ctrl+K opens the palette from any admin page.

## Risks / Trade-offs

- [Scope is large] → slices with tests and baselines per slice; the user can stop after any slice.
- [Design ambiguity, e.g. "Mở tất cả" behavior, widget permissions] → collect questions per slice and ask before building, do not invent.
- [Path column can drift] → updated only in one service inside the move transaction; covered by tests.
- [Maintenance middleware could lock out admins] → exempt flag for system roles and a config switch to disable it.
- [Notification fan-out cost] → create rows only for users who can receive the type; cap panel to 5 latest.
- [SMTP secrets] → encrypted at rest, never logged, never returned.

## Migration Plan

One EF migration per slice in schema `portal`. Existing data: departments get `Path` backfilled in the migration; settings are seeded with defaults. Rollback by reverting the slice migration (down methods kept reversible, except the path backfill).

## Open Questions

- Should "Mở tất cả" on the tree persist per user?
- Which roles are "system roles" allowed in during maintenance?
- Is CSV `vai_tro` matched by role name or code?
