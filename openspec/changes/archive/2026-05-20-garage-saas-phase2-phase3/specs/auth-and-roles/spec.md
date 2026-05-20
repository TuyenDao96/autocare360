## MODIFIED Requirements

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
