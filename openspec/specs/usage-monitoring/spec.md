## ADDED Requirements

### Requirement: Per-tenant usage tracking
The system SHALL track usage metrics per tenant: storage used, active users, repair orders per month.

#### Scenario: Record usage metrics
- **WHEN** the hourly usage metrics job runs
- **THEN** the system records current values for each tenant: storage_mb (from MinIO), active_users (logged in within 30 days), orders_this_month (count)

#### Scenario: Query tenant usage
- **WHEN** a PlatformAdmin or tenant SuperAdmin requests usage data
- **THEN** the system returns current usage vs plan limits with percentage utilization

### Requirement: Overage detection and alerts
The system SHALL detect when tenants approach or exceed their plan limits.

#### Scenario: Approaching limit (80%)
- **WHEN** a tenant reaches 80% of any plan limit
- **THEN** the system flags the tenant and shows a warning in the tenant's dashboard

#### Scenario: At limit (100%)
- **WHEN** a tenant reaches 100% of a plan limit (e.g., max_users)
- **THEN** the system blocks the specific action (e.g., cannot create new user) and returns 402 with message "Plan limit reached. Upgrade to continue."

#### Scenario: Storage limit enforcement
- **WHEN** a tenant attempts to upload a photo but storage usage exceeds max_storage_mb
- **THEN** the system returns 402 with message "Storage limit reached"

### Requirement: Platform billing
The system SHALL generate monthly invoices for tenants based on their subscription plan.

#### Scenario: Generate monthly invoice
- **WHEN** the monthly billing job runs (1st of each month)
- **THEN** the system creates a platform_invoice for each active paid tenant with amount=plan.price_monthly

#### Scenario: Mark invoice as paid
- **WHEN** a PlatformAdmin marks a platform invoice as paid
- **THEN** the invoice status changes to paid and paid_at is set

#### Scenario: Suspend for non-payment
- **WHEN** a tenant has an unpaid invoice older than 30 days
- **THEN** the system suspends the tenant (same as manual suspension)

### Requirement: Usage dashboard for platform admin
The system SHALL provide a usage overview dashboard for PlatformAdmins.

#### Scenario: View usage overview
- **WHEN** a PlatformAdmin views the usage dashboard
- **THEN** the system shows: total storage used across all tenants, tenants approaching limits, tenants over limits, revenue this month, unpaid invoices
