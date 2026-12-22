## 1. Kit and shell

- [x] 1.1 Read the new kit boards (KitAdmin and the 5 new state rows) and list gaps against `ui-kit.css`
- [x] 1.2 Add tree, description list, diff, popover, notification row, steps, dropzone, banner, dashboard grid, meter, checklist, command palette, upload classes and components
- [x] 1.3 Update the `/_kit` page and the kit check (no unknown classes, no inline styles)
- [x] 1.4 Remove the languages nav item (none existed in the app), add the Ctrl K hint in topbar search; the maintenance banner is wired in task 6.4 (Banner component is ready)
- [x] 1.5 Capture design baselines for the new kit and shell states

## 2. Auth: accept invite and maintenance notice

- [x] 2.1 Backend: invite acceptance endpoint with password policy validation, expired/used token handling
- [x] 2.2 Frontend: accept-invite page (meter, checklist), expired-invite page
- [x] 2.3 Backend: `GET /system/status` (public, window read from the Maintenance config section until the settings table exists in slice 6) and login maintenance notice
- [x] 2.4 Tests: integration and Playwright, visual baselines for the 3 auth boards

## 3. Dashboard

- [x] 3.1 Backend: dashboard summary (to do items by permission, user counts, recent activity) and setup progress
- [x] 3.2 Frontend: dashboard page, setup card, skeleton, module slot
- [x] 3.3 Tests and baselines for default and first-run (the design has no loading board, so loading is checked structurally)

## 4. Departments

- [x] 4.1 Migration: `Path` column, backfill, depth limit validation
- [x] 4.2 Backend: tree query, detail, create, edit, move members, delete with block reasons, CSV export
- [x] 4.3 Frontend: tree list (expand, search, keyboard), empty and no-result states, detail with members, create and move dialogs, delete-blocked dialog
- [x] 4.4 Tests and baselines for the 4 department boards that exist in the design (list, detail, move dialog, delete blocked); empty, no-result and create/edit states have no board

## 5. Users: detail, lock, import

- [x] 5.1 Backend: user detail, update info, lock/unlock with reason, reset 2FA, send reset link, sessions list and revoke
- [x] 5.2 Backend: CSV import preview and commit, error rows download, invite "email exists" error
- [x] 5.3 Frontend: detail page with 3 tabs, lock dialog, locked page, invite dialogs
- [x] 5.4 Frontend: 3-step import with dropzone, wrong-file state, preview table, done page
- [x] 5.5 Tests and baselines for the user and import boards

## 6. Audit and settings

- [x] 6.1 Frontend: audit filtered, empty and detail pages; backend detail endpoint and secret masking
- [x] 6.2 Migration and backend: `system_settings`, company, security, email (encrypted SMTP, test send), maintenance
- [x] 6.3 Backend: maintenance middleware with exempt roles, settings audit entries
- [x] 6.4 Frontend: settings layout with 4 sections and save bar, maintenance preview and in-app banner
- [x] 6.5 Tests and baselines for audit and settings boards

## 7. Quick search, notifications, my account

- [x] 7.1 Backend: `GET /api/search` with server-side permission filtering
- [x] 7.2 Frontend: Ctrl+K palette (recent, results, empty), keyboard navigation and a11y
- [x] 7.3 Migration and backend: notifications and preferences, publisher in handlers, email via Hangfire
- [x] 7.4 Frontend: bell popover, notifications page, empty state
- [x] 7.5 Backend and frontend: account menu, profile page, notification preferences
- [x] 7.6 Tests and baselines for these boards

## 8. Wrap-up

- [x] 8.1 Full test run (backend, Vitest, Playwright, visual) in light and dark
- [x] 8.2 Update main specs and README, list design ambiguities for the designer
