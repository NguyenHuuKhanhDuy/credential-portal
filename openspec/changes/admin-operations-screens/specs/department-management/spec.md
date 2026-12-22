## ADDED Requirements

### Requirement: Department tree
The department list SHALL render as a tree of at most 3 levels with member counts that include child departments, search that opens matching branches, and arrow-key expand/collapse.

#### Scenario: Search inside a collapsed branch
- **WHEN** the query matches a child
- **THEN** the parent branch opens and the child is highlighted

### Requirement: Department detail and member moves
The detail page SHALL list members including child departments, allow selecting members and moving them to another department.

#### Scenario: Move members
- **WHEN** 2 members are selected and a target department is chosen
- **THEN** both members belong to the target and the change is audited

### Requirement: Delete is blocked while in use
Deleting a department MUST be refused while it has members or child departments, and the dialog SHALL say what remains and link to where to fix it.

#### Scenario: Department has members
- **WHEN** the admin deletes it
- **THEN** the response is a business error and nothing is deleted

### Requirement: Empty and no-result states
The list SHALL show a dedicated state when no department exists and when search finds nothing.

#### Scenario: No departments
- **WHEN** none exist
- **THEN** an empty state with a create button is shown
