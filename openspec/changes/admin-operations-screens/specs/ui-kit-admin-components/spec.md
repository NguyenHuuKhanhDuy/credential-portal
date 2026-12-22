## ADDED Requirements

### Requirement: Kit components
The kit SHALL provide the tree, description list, diff, popover, notification row, steps, dropzone, banner, dashboard grid, strength meter, checklist, command palette and upload, each with states, before any screen uses them.

#### Scenario: Kit check
- **WHEN** a screen uses a class
- **THEN** the class exists in the kit and no screen has inline style

### Requirement: Shell changes
The shell SHALL drop the languages item, show a Ctrl K hint in the topbar search, render the maintenance banner above the topbar, and show a maintenance notice on login.

#### Scenario: Language item removed
- **WHEN** the nav is rendered
- **THEN** no languages item exists
