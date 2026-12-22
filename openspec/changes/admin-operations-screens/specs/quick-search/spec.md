## ADDED Requirements

### Requirement: Command palette
Ctrl+K (Cmd+K on Mac) or the topbar search SHALL open a palette with recent items and quick actions, then grouped results (users, roles, departments, pages, actions), max 5 per group, with matches highlighted.

#### Scenario: No results
- **WHEN** the query matches nothing
- **THEN** an empty message is shown

### Requirement: Permission filtered on the server
Search MUST return only what the caller may view, and MUST NOT search audit content.

#### Scenario: User without roles view
- **WHEN** the caller lacks roles.view
- **THEN** no role results are returned
