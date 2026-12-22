## Why

The designer finished a second round of boards (about 50 screens plus a new "Quản trị hệ thống & vận hành" kit page). They cover the daily work of an admin that the first change did not: a dashboard, departments as a tree, user detail and lock, CSV import, audit detail, company settings, maintenance, quick search, notifications and "my account". The base portal needs them to be usable beyond role and user lists.

## What Changes

- Auth: login shows a maintenance notice; accept-invite sets a password with a strength meter and checklist; an expired-invite screen.
- Dashboard: "to do" list, user counts, recent activity, an empty slot for modules; first-run setup card (4 steps); skeleton while loading.
- Users: invite dialog (including "email already has an account"), detail page with tabs Info / Security / Activity, lock with a required reason, locked state, CSV import in 3 steps with row validation and error download.
- Departments: tree list (max 3 levels), empty and no-result states, detail page with members including child departments, create, move members, delete blocked while members or child departments exist.
- Audit: filtered and empty states, read-only detail page with a before/after table.
- Settings: Company (name, logo, languages, time zone), Security (password policy, 2FA required per role, idle sign-out), Email (SMTP with test send), Maintenance (schedule, message, banner).
- Quick search (Ctrl+K), notifications (bell popover, full page, per-user preferences), account menu and "my account" page shared by both sites.
- Navigation: remove the "Languages & translations" item; the language switch moves to Settings → Company.
- UI kit: new components (tree, description list, diff, popover, notification row, steps, dropzone, banner, dashboard grid, meter, checklist, command palette, upload) and kit page updates.
- Backend: department tree and member moves, user lock and 2FA reset, CSV import, notifications, system settings, maintenance mode, search, profile and invitation acceptance. New tables live in the `portal` schema; list endpoints use `PagingRequest`.
- **BREAKING**: the language management screen and its menu entry are removed.

## Capabilities

### New Capabilities
- `admin-dashboard`: dashboard widgets, first-run setup, loading state.
- `department-management`: department tree, detail, member moves, delete rules.
- `user-detail-and-import`: user detail tabs, lock/unlock, 2FA reset, CSV import.
- `audit-detail`: audit filtering states and read-only before/after detail.
- `system-settings`: company, security policy, SMTP email, maintenance schedule and banner.
- `quick-search`: Ctrl+K command palette with permission-filtered results.
- `notifications`: in-app notifications, preferences, bell popover and page.
- `ui-kit-admin-components`: kit components and states added by the new boards, plus shell changes (navigation, topbar search hint, maintenance banner, login maintenance notice).
- `my-account`: account menu, profile, notification preferences.
- `invitation-acceptance`: accept-invite and expired-invite flows.

### Modified Capabilities

None. Existing specs stay as they are; the new behavior is described in the new capabilities below, which extend them (lock with a reason, audit detail, maintenance notice on login, navigation changes, kit components).

## Impact

- Backend: new modules under `Portal.Application/Features` (Departments commands, Notifications, Settings, Search, Imports), new EF migration in schema `portal`, new permissions and menu entries, Hangfire jobs for invite emails and maintenance notices.
- Frontend: new routes and feature folders, `ui-kit.css` additions, i18n strings (vi/en), regenerated orval client, new visual baselines for each board.
- Tests: integration tests per module, Playwright flows and pixel comparison against the design boards.
- Large scope: delivered in slices (see tasks), each slice shippable with its own tests.
