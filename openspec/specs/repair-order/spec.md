# repair-order Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Repair order creation
The system SHALL allow creating a repair order with customer, vehicle, branch, and initial notes. The order starts in "Received" status.

#### Scenario: Create repair order
- **WHEN** a Receptionist creates a repair order with customer_id, vehicle_id, branch_id, and optional notes
- **THEN** the order is created with status=Received, received_at=now, and a status history entry is recorded

### Requirement: Repair order state machine
The system SHALL enforce the following state transitions: Received→Inspecting→Quoted→CustomerApproved→Assigned→Repairing→QC→Completed. Additionally: Quoted can transition to Cancelled, and QC can transition back to Repairing (failed QC).

#### Scenario: Valid state transition
- **WHEN** a user with appropriate role advances an order from Received to Inspecting
- **THEN** the status is updated, a status_history record is created with timestamp, actor, from_status, to_status, and optional notes

#### Scenario: Invalid state transition rejected
- **WHEN** a user attempts to move an order from Received directly to Repairing
- **THEN** the system returns 422 Unprocessable Entity with message indicating invalid transition

#### Scenario: Cancel order
- **WHEN** a user cancels an order that is in Received, Inspecting, or Quoted status
- **THEN** the order moves to Cancelled status with a history entry

#### Scenario: Cancel not allowed after approval
- **WHEN** a user attempts to cancel an order in CustomerApproved, Assigned, Repairing, QC, or Completed status
- **THEN** the system returns 422 indicating cancellation is not allowed at this stage

#### Scenario: QC failure returns to Repairing
- **WHEN** a QC inspector fails the quality check
- **THEN** the order moves back to Repairing status with notes explaining the failure

### Requirement: Repair order line items
The system SHALL support adding line items (parts or labor) to a repair order. Each item has type, description, quantity, unit_price, and computed total_price.

#### Scenario: Add part line item
- **WHEN** a user adds a part line item with part_id, quantity, and unit_price
- **THEN** the item is added to the order, total_price is computed (quantity * unit_price), and inventory is deducted from the branch stock

#### Scenario: Add labor line item
- **WHEN** a user adds a labor line item with description, hours, and hourly_rate
- **THEN** the item is added with type=labor and total_price computed

#### Scenario: Remove line item restores stock
- **WHEN** a user removes a part line item from an order
- **THEN** the item is deleted and the deducted inventory quantity is restored to branch stock

### Requirement: Technician assignment
The system SHALL support assigning one or more technicians to a repair order.

#### Scenario: Assign technician
- **WHEN** a BranchManager or Receptionist assigns a technician to an order in Assigned or Repairing status
- **THEN** the assignment is recorded with assigned_at timestamp

#### Scenario: Technician views assigned orders
- **WHEN** a Technician requests their order list
- **THEN** the system returns only orders assigned to them in the current branch

### Requirement: Repair order notes and photos
The system SHALL support adding notes and photo attachments to a repair order at any stage.

#### Scenario: Add note to order
- **WHEN** a user adds a note to a repair order
- **THEN** the note is saved with timestamp and author

#### Scenario: Attach photo to order
- **WHEN** a user uploads a photo (before/after/inspection type) to a repair order
- **THEN** the photo is stored in MinIO and linked to the order with metadata

### Requirement: Repair order listing and filtering
The system SHALL support listing repair orders with filtering by status, branch, date range, customer, and vehicle.

#### Scenario: Filter by status
- **WHEN** a user requests orders with status=Repairing
- **THEN** the system returns only orders in Repairing status within the user's access scope

#### Scenario: Filter by date range
- **WHEN** a user requests orders between two dates
- **THEN** the system returns orders where received_at falls within the range

### Requirement: Repair order linked to appointment
The repair order system SHALL support linking a repair order to an appointment when created via check-in.

#### Scenario: Repair order created from appointment check-in
- **WHEN** an appointment is checked in
- **THEN** the created repair order has appointment_id set, and the appointment's repair_order_id references the new order

#### Scenario: View appointment from repair order
- **WHEN** a user views a repair order that was created from an appointment
- **THEN** the appointment details (scheduled date, service type) are visible in the order detail
