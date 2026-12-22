## ADDED Requirements

### Requirement: Filter and empty states
The audit list SHALL show states for no result after filtering and for no activity yet.

#### Scenario: Filter finds nothing
- **WHEN** filters match no event
- **THEN** a no-result state with a clear-filter action is shown

### Requirement: Read-only detail with before/after
The detail page SHALL show who, where and the target, and a before/after table of changed fields only, with no edit or delete actions; secrets are shown as "changed".

#### Scenario: Password changed
- **WHEN** an event changed a password
- **THEN** the table shows only that it was changed
