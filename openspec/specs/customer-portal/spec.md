## ADDED Requirements

### Requirement: Customer portal layout
The system SHALL provide a separate UI layout for customers at /portal/* routes with minimal navigation (My Vehicles, My Orders, My Invoices, Book Appointment).

#### Scenario: Customer accesses portal after login
- **WHEN** a user with Customer role logs in via phone+OTP
- **THEN** they are redirected to /portal/vehicles (customer layout) instead of the staff dashboard

#### Scenario: Customer cannot access staff routes
- **WHEN** a Customer attempts to navigate to staff routes (/branches, /users, /inventory, etc.)
- **THEN** the system returns 403 and redirects to /portal

### Requirement: View own vehicles and repair history
The system SHALL allow customers to view their own vehicles and the complete repair history for each vehicle.

#### Scenario: List my vehicles
- **WHEN** a customer requests their vehicle list
- **THEN** the system returns only vehicles linked to the customer's record within the tenant

#### Scenario: View vehicle repair history
- **WHEN** a customer selects a vehicle
- **THEN** the system displays all repair orders for that vehicle with status, date, branch, and total amount

### Requirement: View repair order status
The system SHALL allow customers to view the current status and details of their repair orders.

#### Scenario: View order detail
- **WHEN** a customer opens a repair order
- **THEN** the system shows current status, status history timeline, line items (parts + labor), assigned technician name, and photos

#### Scenario: Customer cannot see other customers' orders
- **WHEN** a customer requests an order that belongs to a different customer
- **THEN** the system returns 404

### Requirement: View and download invoices
The system SHALL allow customers to view their invoices and download them as PDF.

#### Scenario: List my invoices
- **WHEN** a customer requests their invoice list
- **THEN** the system returns all invoices linked to their repair orders

#### Scenario: Download invoice PDF
- **WHEN** a customer clicks download on an invoice
- **THEN** the system generates and returns a PDF version of the print-friendly invoice
