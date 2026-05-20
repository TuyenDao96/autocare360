# customer-vehicle-registry Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Customer CRUD
The system SHALL support creating, reading, updating, and listing customers within a tenant. Customers are shared across all branches within the same tenant.

#### Scenario: Create customer
- **WHEN** a Receptionist or higher role creates a customer with full_name, phone, and optional email/address/notes
- **THEN** the customer is created under the current tenant and accessible from all branches

#### Scenario: Search customer by phone
- **WHEN** a user searches for a customer by phone number
- **THEN** the system returns matching customers within the current tenant

#### Scenario: List customers with pagination
- **WHEN** a user requests the customer list with cursor and limit
- **THEN** the system returns paginated customers for the current tenant

#### Scenario: Update customer
- **WHEN** a user updates a customer's details
- **THEN** the changes are persisted and visible across all branches

### Requirement: Vehicle CRUD
The system SHALL support creating, reading, updating, and listing vehicles. Each vehicle is linked to exactly one customer.

#### Scenario: Create vehicle
- **WHEN** a user creates a vehicle with plate_number, make, model, year, and customer_id (optional: VIN, color, notes)
- **THEN** the vehicle is created and linked to the specified customer

#### Scenario: Duplicate plate number within tenant rejected
- **WHEN** a user creates a vehicle with a plate_number that already exists in the tenant
- **THEN** the system returns 409 Conflict

#### Scenario: List vehicles by customer
- **WHEN** a user requests vehicles for a specific customer_id
- **THEN** the system returns all vehicles belonging to that customer

#### Scenario: Search vehicle by plate number
- **WHEN** a user searches by plate number (partial match)
- **THEN** the system returns matching vehicles within the current tenant

### Requirement: Vehicle repair history
The system SHALL provide a complete repair history for any vehicle, showing all repair orders across all branches.

#### Scenario: View vehicle history
- **WHEN** a user requests the repair history for a vehicle
- **THEN** the system returns all repair orders for that vehicle, ordered by date descending, regardless of which branch performed the work

