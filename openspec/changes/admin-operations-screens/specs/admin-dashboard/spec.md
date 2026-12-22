## ADDED Requirements

### Requirement: Dashboard widgets
The dashboard SHALL show the core widgets: "to do", users and recent activity, plus an empty slot where business modules register widgets.

#### Scenario: To do lists only permitted work
- **WHEN** an admin opens the dashboard
- **THEN** each item is shown only if the user has the permission to act on it and has a button to the place that handles it

### Requirement: First-run setup
While setup is incomplete the dashboard SHALL show a 4-step card (email, department, invite users, 2FA for admin roles) that hides itself when all steps are done.

#### Scenario: Setup completes
- **WHEN** the fourth step is done
- **THEN** the card is no longer shown

### Requirement: Loading state
The dashboard SHALL show skeletons that follow the widget layout while data loads.

#### Scenario: Data loading
- **WHEN** widgets are fetching
- **THEN** skeletons with the same layout are shown
