## MODIFIED Requirements

### Requirement: Payment plan support
The billing system SHALL support splitting an invoice into a payment plan with multiple installments.

#### Scenario: Create payment plan from invoice
- **WHEN** an Accountant creates a payment plan for an unpaid invoice with installment_count and start_date
- **THEN** the system creates installment records with evenly divided amounts and monthly due dates, and the invoice status remains "partial" until all installments are paid

#### Scenario: Payment plan completion updates invoice
- **WHEN** all installments in a payment plan are marked as paid
- **THEN** the associated invoice status changes to "paid"
