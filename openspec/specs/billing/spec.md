# billing Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Invoice generation from repair order
The system SHALL generate an invoice from a completed (or in-progress) repair order, summarizing all line items with totals.

#### Scenario: Generate invoice
- **WHEN** a user generates an invoice for a repair order
- **THEN** the system creates an invoice with auto-generated invoice_number, total_amount computed from order items, status=draft, and links to the repair order

#### Scenario: Issue invoice
- **WHEN** a user issues a draft invoice
- **THEN** the invoice status changes to "issued" and issued_at is set to now

#### Scenario: Duplicate invoice prevented
- **WHEN** a user attempts to generate a second invoice for the same repair order
- **THEN** the system returns 409 Conflict (one invoice per repair order)

### Requirement: Payment recording
The system SHALL support recording payments against an invoice. Multiple partial payments are allowed.

#### Scenario: Record full payment
- **WHEN** a user records a payment equal to the invoice total_amount
- **THEN** the payment is saved, invoice status changes to "paid"

#### Scenario: Record partial payment
- **WHEN** a user records a payment less than the remaining balance
- **THEN** the payment is saved, invoice status changes to "partial"

#### Scenario: Overpayment rejected
- **WHEN** a user records a payment that would exceed the invoice total_amount
- **THEN** the system returns 422 with message "Payment exceeds remaining balance"

### Requirement: Customer debt tracking
The system SHALL track outstanding balances per customer (sum of unpaid invoice amounts).

#### Scenario: Query customer balance
- **WHEN** a user requests a customer's outstanding balance
- **THEN** the system returns the sum of all unpaid/partially-paid invoice amounts for that customer

#### Scenario: List customers with debt
- **WHEN** a user requests the debt report
- **THEN** the system returns all customers with outstanding balance > 0, sorted by amount descending

### Requirement: Print-friendly invoice
The system SHALL provide a print-friendly invoice view with tenant branding, customer details, vehicle info, line items, and totals.

#### Scenario: Print invoice
- **WHEN** a user requests the print view of an invoice
- **THEN** the system returns an HTML page (or PDF) formatted for A4 printing with: tenant logo/name, customer name/phone, vehicle plate/make/model, itemized parts and labor, subtotals, total, payment status

### Requirement: Payment plan support
The billing system SHALL support splitting an invoice into a payment plan with multiple installments.

#### Scenario: Create payment plan from invoice
- **WHEN** an Accountant creates a payment plan for an unpaid invoice with installment_count and start_date
- **THEN** the system creates installment records with evenly divided amounts and monthly due dates, and the invoice status remains "partial" until all installments are paid

#### Scenario: Payment plan completion updates invoice
- **WHEN** all installments in a payment plan are marked as paid
- **THEN** the associated invoice status changes to "paid"

