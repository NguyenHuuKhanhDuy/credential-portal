## ADDED Requirements

### Requirement: Bell popover and page
The bell SHALL show the 5 latest notifications with read state, mark-all-read, and a full page grouped by today and earlier.

#### Scenario: Open an unread item
- **WHEN** the user clicks it
- **THEN** it is marked read and the target opens

### Requirement: Preferences
Users SHALL choose in-app and email delivery per type; security and maintenance types are mandatory.

#### Scenario: Turn off an optional type
- **WHEN** email is off for a type
- **THEN** no email is sent for it
