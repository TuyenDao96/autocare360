## ADDED Requirements

### Requirement: Public registration
The system SHALL provide a public registration page where garage owners can sign up for the platform.

#### Scenario: Register new tenant
- **WHEN** a garage owner submits registration with business_name, owner_name, email, phone, and selected plan
- **THEN** the system creates a tenant record with status=pending and sends a verification email

#### Scenario: Duplicate email rejected
- **WHEN** a registration is submitted with an email already in use
- **THEN** the system returns 409 with message "Email already registered"

### Requirement: Email verification
The system SHALL verify the registrant's email before activating the tenant.

#### Scenario: Verify email successfully
- **WHEN** the user clicks the verification link (with valid token, not expired)
- **THEN** the tenant status changes to active, auto-provisioning runs, and the user is redirected to login

#### Scenario: Expired verification link
- **WHEN** the user clicks a verification link that has expired (>24 hours)
- **THEN** the system shows "Link expired" and offers to resend verification

### Requirement: Auto-provisioning
The system SHALL automatically set up a new tenant's environment after email verification.

#### Scenario: Provision new tenant
- **WHEN** email verification succeeds
- **THEN** the system creates: default branch (from registration data), SuperAdmin user (with temporary password sent via email), assigns the selected plan (or Pro trial if Free not selected), and sets trial_ends_at to 14 days from now

### Requirement: Trial period
The system SHALL provide a 14-day free Pro trial for new tenants.

#### Scenario: Trial active
- **WHEN** a new tenant is within their 14-day trial period
- **THEN** they have full Pro plan features regardless of selected plan

#### Scenario: Trial expired — downgrade
- **WHEN** a tenant's trial_ends_at passes without upgrading to a paid plan
- **THEN** the system downgrades them to Free plan limits (daily job checks this)

### Requirement: Plan upgrade/downgrade
The system SHALL allow tenant SuperAdmins to change their subscription plan.

#### Scenario: Upgrade plan
- **WHEN** a SuperAdmin upgrades from Free to Pro
- **THEN** the new plan limits take effect immediately and billing starts from the current date

#### Scenario: Downgrade plan
- **WHEN** a SuperAdmin downgrades from Pro to Free
- **THEN** the downgrade takes effect at the end of the current billing period (no immediate restriction)

#### Scenario: Downgrade blocked if over limits
- **WHEN** a SuperAdmin attempts to downgrade but current usage exceeds the target plan's limits (e.g., 5 branches but Free allows 1)
- **THEN** the system returns 422 with message listing which limits are exceeded and what needs to be reduced
