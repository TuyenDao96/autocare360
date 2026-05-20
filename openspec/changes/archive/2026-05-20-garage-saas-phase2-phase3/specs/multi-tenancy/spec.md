## MODIFIED Requirements

### Requirement: Subscription plan enforcement
The multi-tenancy system SHALL enforce subscription plan limits on tenant operations.

#### Scenario: Check plan limits on write operations
- **WHEN** a tenant user performs a write operation (create branch, create user, create order, upload photo)
- **THEN** the system checks the tenant's current usage against their plan limits before allowing the operation

#### Scenario: Plan limit exceeded
- **WHEN** a write operation would exceed a plan limit (e.g., creating a 6th branch on a plan with max_branches=5)
- **THEN** the system returns 402 Payment Required with message indicating which limit is reached

#### Scenario: Feature flag enforcement
- **WHEN** a tenant on a plan without a specific feature (e.g., Free plan without "reports") accesses that feature's endpoints
- **THEN** the system returns 403 with message "Feature not available on your plan"

### Requirement: Tenant suspension
The multi-tenancy system SHALL support suspending tenants, blocking all access for their users.

#### Scenario: Suspended tenant user login
- **WHEN** a user belonging to a suspended tenant attempts to login
- **THEN** the system returns 403 with message "Your account has been suspended. Contact support."

#### Scenario: Suspended tenant API access
- **WHEN** a request with a valid JWT for a suspended tenant reaches the API
- **THEN** the system returns 403 regardless of the endpoint
