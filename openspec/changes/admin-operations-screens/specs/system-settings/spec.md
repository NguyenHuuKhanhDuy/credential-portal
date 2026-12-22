## ADDED Requirements

### Requirement: Company settings
Settings SHALL store company name, logo, default language, enabled languages and default time zone; the default language is always enabled.

#### Scenario: Disable a language
- **WHEN** an admin turns off a language in use
- **THEN** the setting is saved and users on it fall back to the default

### Requirement: Security policy
Settings SHALL store password length and rules, 2FA required per role with a grace period, and idle sign-out.

#### Scenario: Require 2FA for a role
- **WHEN** the role is switched on
- **THEN** members without 2FA must enable it within the grace period

### Requirement: SMTP email with test send
Settings SHALL store SMTP data, encrypt the password and never return it, and offer an immediate test email that reports success or failure.

#### Scenario: Test send fails
- **WHEN** SMTP rejects the message
- **THEN** the error is shown and nothing is saved

### Requirement: Maintenance schedule
Settings SHALL schedule a maintenance window with a message and notice period, show a banner in the app and a notice on login, and allow exempt roles to sign in.

#### Scenario: Window is active
- **WHEN** current time is inside the window
- **THEN** non-exempt users see the maintenance page

### Requirement: Changes are audited
Every settings change SHALL be written to the audit log.

#### Scenario: Save settings
- **WHEN** a group is saved
- **THEN** an audit entry with before and after exists
