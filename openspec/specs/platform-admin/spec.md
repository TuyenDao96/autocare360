## ADDED Requirements

### Requirement: Tenant management
The system SHALL allow PlatformAdmins to list, view, suspend, and delete tenants.

#### Scenario: List all tenants
- **WHEN** a PlatformAdmin requests the tenant list
- **THEN** the system returns all tenants with name, plan, status, user count, order count, and created_at

#### Scenario: Suspend tenant
- **WHEN** a PlatformAdmin suspends a tenant
- **THEN** the tenant's subscription status changes to suspended, all users of that tenant receive 403 on login, and a notification is sent

#### Scenario: Reactivate tenant
- **WHEN** a PlatformAdmin reactivates a suspended tenant
- **THEN** the tenant's subscription status changes to active and users can login again

#### Scenario: Delete tenant
- **WHEN** a PlatformAdmin deletes a tenant
- **THEN** all tenant data is soft-deleted (marked as deleted, not physically removed) and the tenant cannot be accessed

### Requirement: Subscription plan management
The system SHALL allow PlatformAdmins to define and manage subscription plans with limits and feature flags.

#### Scenario: Create subscription plan
- **WHEN** a PlatformAdmin creates a plan with name="Pro", max_branches=5, max_users=20, max_orders_per_month=500, max_storage_mb=5000, price_monthly=500000, features=["appointments","reports","zalo"]
- **THEN** the plan is created and available for tenant assignment

#### Scenario: Edit plan limits
- **WHEN** a PlatformAdmin updates a plan's limits
- **THEN** existing tenants on that plan are subject to the new limits on their next billing cycle

#### Scenario: Assign plan to tenant
- **WHEN** a PlatformAdmin assigns a plan to a tenant
- **THEN** a tenant_subscription record is created with status=active and period dates set

### Requirement: Feature flags per plan
The system SHALL enforce feature availability based on the tenant's subscription plan.

#### Scenario: Access enabled feature
- **WHEN** a tenant on Pro plan (which includes "appointments") accesses the appointments module
- **THEN** the request is allowed

#### Scenario: Access disabled feature
- **WHEN** a tenant on Free plan (which does not include "reports") accesses the reports module
- **THEN** the system returns 403 with message "This feature is not available on your current plan"

### Requirement: Platform admin dashboard
The system SHALL provide a dashboard for PlatformAdmins showing aggregate platform metrics.

#### Scenario: View platform metrics
- **WHEN** a PlatformAdmin views the platform dashboard
- **THEN** the system shows: total tenants, active tenants, total users across all tenants, total orders this month, total revenue (from platform billing), storage usage
