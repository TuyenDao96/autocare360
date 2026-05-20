## ADDED Requirements

### Requirement: Tenant registration
The system SHALL allow creating a new tenant with name, slug, and branding information (logo URL, primary color, secondary color).

#### Scenario: Successful tenant creation
- **WHEN** a valid tenant registration request is submitted with name, slug, logo_url, primary_color, secondary_color
- **THEN** the system creates a new tenant record and returns the tenant details with a generated UUID

#### Scenario: Duplicate slug rejected
- **WHEN** a tenant registration request is submitted with a slug that already exists
- **THEN** the system returns a 409 Conflict error

### Requirement: Tenant data isolation
The system SHALL ensure that all data queries are filtered by the current user's tenant_id. No user SHALL be able to access data belonging to another tenant.

#### Scenario: Query returns only tenant-scoped data
- **WHEN** a user with tenant_id=A requests a list of customers
- **THEN** the system returns only customers where tenant_id=A

#### Scenario: Cross-tenant access denied
- **WHEN** a user with tenant_id=A attempts to access a resource belonging to tenant_id=B
- **THEN** the system returns 404 Not Found (not 403, to avoid leaking existence)

### Requirement: Tenant branding
The system SHALL store and serve tenant-specific branding (logo, primary color, secondary color, display name). The frontend SHALL apply tenant branding to the UI.

#### Scenario: Branding applied on login
- **WHEN** a user navigates to the tenant's login page (via slug or after authentication)
- **THEN** the UI displays the tenant's logo, name, and uses the tenant's color scheme

#### Scenario: Update branding
- **WHEN** a SuperAdmin updates the tenant's branding fields
- **THEN** the changes are persisted and reflected on next page load

### Requirement: Branch management
The system SHALL support CRUD operations for branches within a tenant. Each branch has a name, address, phone, and active status.

#### Scenario: Create branch
- **WHEN** a SuperAdmin creates a new branch with name, address, phone
- **THEN** the branch is created under the current tenant with is_active=true

#### Scenario: List branches
- **WHEN** any authenticated user requests the branch list
- **THEN** the system returns all branches for the current tenant

#### Scenario: Deactivate branch
- **WHEN** a SuperAdmin sets a branch's is_active to false
- **THEN** the branch is no longer available for new repair orders but existing data is preserved
