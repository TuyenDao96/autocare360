## ADDED Requirements

### Requirement: Maintenance reminder rules
The system SHALL allow tenants to define maintenance reminder rules per service type with time-based and/or km-based intervals.

#### Scenario: Create reminder rule
- **WHEN** a SuperAdmin creates a rule with service_type="oil_change", interval_months=6, interval_km=5000, reminder_days_before=7
- **THEN** the rule is saved and active for the tenant

#### Scenario: Edit reminder rule
- **WHEN** a SuperAdmin updates a rule's intervals
- **THEN** the changes take effect on the next daily scan

#### Scenario: Deactivate rule
- **WHEN** a SuperAdmin deactivates a rule
- **THEN** no reminders are sent for that service type until reactivated

### Requirement: Automated reminder execution
The system SHALL run a daily background job that scans all vehicles and sends reminders based on matching rules.

#### Scenario: Time-based reminder triggered
- **WHEN** a vehicle's last service of type "oil_change" was 6 months minus 7 days ago (matching a rule with interval_months=6, reminder_days_before=7)
- **THEN** the system enqueues a Zalo message to the vehicle's owner reminding them of the upcoming service

#### Scenario: Km-based reminder triggered
- **WHEN** a vehicle's recorded km since last service exceeds the rule's interval_km minus a buffer
- **THEN** the system enqueues a Zalo message reminder

#### Scenario: No duplicate reminders
- **WHEN** a reminder has already been sent for a vehicle+rule combination within the current interval
- **THEN** the system does not send another reminder (checked via reminder_logs)

#### Scenario: Tenant without Zalo OA — skip
- **WHEN** the daily job processes a tenant without an active Zalo OA connection
- **THEN** that tenant is skipped entirely (no errors logged)

### Requirement: Reminder logs
The system SHALL log all sent reminders for audit and deduplication.

#### Scenario: View reminder history
- **WHEN** a staff user requests reminder logs for a vehicle
- **THEN** the system returns all reminders sent, with date, channel, rule, and status
