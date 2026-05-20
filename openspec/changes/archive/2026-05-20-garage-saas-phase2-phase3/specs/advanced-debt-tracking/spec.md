## ADDED Requirements

### Requirement: Debt aging report
The system SHALL provide a debt aging report showing outstanding balances categorized by age (current, 30 days, 60 days, 90+ days).

#### Scenario: View aging report
- **WHEN** an Accountant requests the debt aging report
- **THEN** the system returns customers with outstanding debt grouped by aging buckets: current (0-30 days), 30-60 days, 60-90 days, 90+ days

#### Scenario: Filter aging by branch
- **WHEN** a BranchManager requests aging report for their branch
- **THEN** only invoices from that branch are included in the calculation

### Requirement: Payment plans (installments)
The system SHALL support creating payment plans that split an invoice into multiple installments with due dates.

#### Scenario: Create payment plan
- **WHEN** an Accountant creates a payment plan for an invoice with installment_count=3
- **THEN** the system creates a payment_plan record and 3 installments with evenly divided amounts and monthly due dates

#### Scenario: Record installment payment
- **WHEN** a payment is recorded against a specific installment
- **THEN** the installment status changes to paid, and if all installments are paid, the plan status changes to completed

#### Scenario: Overdue installment
- **WHEN** an installment's due_date passes without payment
- **THEN** the installment status changes to overdue (checked by daily job)

#### Scenario: Default on payment plan
- **WHEN** 2 or more installments are overdue
- **THEN** the payment plan status changes to defaulted

### Requirement: Auto-reminder for overdue debts
The system SHALL send automated reminders via Zalo for overdue invoices and installments.

#### Scenario: Debt reminder sent
- **WHEN** the daily debt reminder job finds a customer with an invoice overdue by 7+ days and the tenant has active Zalo OA
- **THEN** the system sends a Zalo message reminding the customer of the outstanding amount

#### Scenario: No reminder if no Zalo
- **WHEN** the tenant has no active Zalo OA connection
- **THEN** overdue debts are flagged in the report but no automated message is sent
