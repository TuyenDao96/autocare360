# inventory Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Parts catalog management
The system SHALL support a parts catalog per tenant. Each part has code, name, unit, default_price, and low_stock_threshold.

#### Scenario: Create part
- **WHEN** a user with appropriate role creates a part with code, name, unit, default_price, low_stock_threshold
- **THEN** the part is added to the tenant's catalog

#### Scenario: Duplicate part code rejected
- **WHEN** a user creates a part with a code that already exists in the tenant
- **THEN** the system returns 409 Conflict

#### Scenario: Update part details
- **WHEN** a user updates a part's name, price, or threshold
- **THEN** the changes are persisted (existing repair order items retain their original price)

### Requirement: Stock transactions
The system SHALL track stock movements (in/out) per branch. Each transaction records part_id, branch_id, quantity, type, reference, and actor.

#### Scenario: Stock in (manual)
- **WHEN** a user records a stock-in transaction for a part at a branch
- **THEN** the branch stock quantity increases by the specified amount

#### Scenario: Stock out (manual)
- **WHEN** a user records a stock-out transaction for a part at a branch
- **THEN** the branch stock quantity decreases by the specified amount

#### Scenario: Stock out insufficient quantity
- **WHEN** a user attempts to deduct more stock than available at the branch
- **THEN** the system returns 422 with message "Insufficient stock"

#### Scenario: Auto-deduct on repair order part usage
- **WHEN** a part line item is added to a repair order
- **THEN** the system creates a stock-out transaction referencing the repair order, reducing branch stock

#### Scenario: Auto-restore on repair order part removal
- **WHEN** a part line item is removed from a repair order
- **THEN** the system creates a stock-in transaction referencing the repair order, restoring branch stock

### Requirement: Low stock alerts
The system SHALL alert when a part's branch stock falls below its low_stock_threshold.

#### Scenario: Stock falls below threshold
- **WHEN** a stock transaction causes a part's branch quantity to drop below low_stock_threshold
- **THEN** the system flags the part as low-stock (queryable via API)

#### Scenario: Query low stock parts
- **WHEN** a user requests the low-stock parts list for a branch
- **THEN** the system returns all parts where current branch stock < low_stock_threshold

### Requirement: Branch stock view
The system SHALL provide a view of current stock levels per part per branch.

#### Scenario: View branch stock
- **WHEN** a user requests stock levels for a branch
- **THEN** the system returns all parts with their current quantity at that branch

