## ADDED Requirements

### Requirement: User detail tabs
The user detail page SHALL have tabs Info, Security and Activity with role, department, data scope and site access.

#### Scenario: Open detail
- **WHEN** an admin opens a user
- **THEN** the three tabs are shown and Info is active

### Requirement: Lock with a required reason
Locking an account MUST require a reason, MUST be audited, and there SHALL be no delete-user action.

#### Scenario: Lock without reason
- **WHEN** the reason is empty
- **THEN** validation fails and the account stays active

### Requirement: Admin cannot set passwords
Admins SHALL only send a reset link or reset 2FA; they MUST NOT view or set a user password.

#### Scenario: Reset 2FA
- **WHEN** an admin resets 2FA
- **THEN** the user must set it up again at next sign-in and the action is audited

### Requirement: CSV import
Import SHALL work in 3 steps (upload, check, done) for up to 1000 UTF-8 rows, mark invalid cells, skip invalid or existing rows, and let the admin download the error rows.

#### Scenario: Wrong file type
- **WHEN** a non-CSV file is dropped
- **THEN** the dropzone shows an error saying how to fix it

#### Scenario: Preview then import
- **WHEN** 46 rows are valid, 3 invalid, 2 exist
- **THEN** 46 invitations are created and the others are skipped with their reason

### Requirement: Invite dialog
Inviting SHALL report when the email already has an account.

#### Scenario: Email exists
- **WHEN** the email belongs to an account
- **THEN** an error is shown under the field
