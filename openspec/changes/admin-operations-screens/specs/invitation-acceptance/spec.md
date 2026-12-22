## ADDED Requirements

### Requirement: Accept invite
The accept-invite page SHALL let the invited user set a password with a strength meter and a checklist of the policy, then sign in.

#### Scenario: Weak password
- **WHEN** a rule is not met
- **THEN** the checklist shows it and submit is refused

### Requirement: Expired invite
An expired or used invite link SHALL show an expired screen with a way to request a new invite.

#### Scenario: Open expired link
- **WHEN** the token is expired
- **THEN** the expired screen is shown
