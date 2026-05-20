# auth-and-roles Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Staff authentication via email and password
The system SHALL authenticate staff users using email and password, returning JWT access and refresh tokens.

#### Scenario: Successful staff login
- **WHEN** a staff user submits valid email and password to POST /api/v1/auth/login
- **THEN** the system returns an access token (15 min expiry) and sets a refresh token (7 day expiry) in an httpOnly cookie

#### Scenario: Invalid credentials
- **WHEN** a staff user submits incorrect email or password
- **THEN** the system returns 401 Unauthorized with a generic "Invalid credentials" message

#### Scenario: Inactive user login attempt
- **WHEN** a user with is_active=false attempts to login
- **THEN** the system returns 401 Unauthorized

### Requirement: Customer authentication via phone OTP
The system SHALL authenticate customers using phone number and one-time password (OTP).

#### Scenario: Request OTP
- **WHEN** a customer submits their phone number to POST /api/v1/auth/otp/request
- **THEN** the system generates a 6-digit OTP (5 min expiry) and sends it via the configured channel

#### Scenario: Verify OTP successfully
- **WHEN** a customer submits a valid phone + OTP combination to POST /api/v1/auth/otp/verify
- **THEN** the system returns access and refresh tokens

#### Scenario: Invalid or expired OTP
- **WHEN** a customer submits an incorrect or expired OTP
- **THEN** the system returns 401 Unauthorized

### Requirement: Token refresh with rotation
The system SHALL support token refresh with rotation — each refresh token is single-use and issues a new pair.

#### Scenario: Successful token refresh
- **WHEN** a valid refresh token is submitted to POST /api/v1/auth/refresh
- **THEN** the system revokes the old refresh token, issues new access + refresh tokens

#### Scenario: Reuse of revoked refresh token
- **WHEN** a previously-used (revoked) refresh token is submitted
- **THEN** the system revokes ALL refresh tokens for that user (security: possible token theft)

### Requirement: Role-based access control
The system SHALL enforce role-based permissions. Six roles exist: SuperAdmin, BranchManager, Receptionist, Technician, Accountant, Customer.

#### Scenario: SuperAdmin has full tenant access
- **WHEN** a SuperAdmin makes any request within their tenant
- **THEN** the system allows the operation regardless of branch

#### Scenario: BranchManager scoped to branch
- **WHEN** a BranchManager attempts to access data from a different branch
- **THEN** the system returns 403 Forbidden

#### Scenario: Technician limited access
- **WHEN** a Technician attempts to create a repair order
- **THEN** the system returns 403 Forbidden (Technicians can only view assigned orders and update repair status)

#### Scenario: Receptionist permissions
- **WHEN** a Receptionist creates a customer, vehicle, or repair order
- **THEN** the system allows the operation within their branch

#### Scenario: Accountant permissions
- **WHEN** an Accountant attempts to access billing, invoices, and payment records
- **THEN** the system allows the operation within their branch

### Requirement: User management
The system SHALL support CRUD operations for users within a tenant, with role assignment and branch assignment.

#### Scenario: Create staff user
- **WHEN** a SuperAdmin or BranchManager creates a new user with email, full_name, role, and branch_id
- **THEN** the user is created with a temporary password and is_active=true

#### Scenario: Assign user to branch
- **WHEN** a SuperAdmin assigns a user to a different branch
- **THEN** the user's branch_id is updated and their access scope changes accordingly

### Requirement: PlatformAdmin role
The auth system SHALL support a PlatformAdmin role that operates outside tenant scope and has access to platform-level management features.

#### Scenario: PlatformAdmin login
- **WHEN** a PlatformAdmin logs in
- **THEN** the JWT contains role=PlatformAdmin and tenant_id=null (no tenant scope)

#### Scenario: PlatformAdmin bypasses tenant filter
- **WHEN** a PlatformAdmin queries data
- **THEN** the global tenant query filter is bypassed, allowing cross-tenant data access

#### Scenario: PlatformAdmin cannot access tenant-specific operations
- **WHEN** a PlatformAdmin attempts to create a repair order or customer (tenant-scoped operations)
- **THEN** the system returns 403 (PlatformAdmin manages the platform, not individual tenant data)

