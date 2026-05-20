## MODIFIED Requirements

### Requirement: Repair order linked to appointment
The repair order system SHALL support linking a repair order to an appointment when created via check-in.

#### Scenario: Repair order created from appointment check-in
- **WHEN** an appointment is checked in
- **THEN** the created repair order has appointment_id set, and the appointment's repair_order_id references the new order

#### Scenario: View appointment from repair order
- **WHEN** a user views a repair order that was created from an appointment
- **THEN** the appointment details (scheduled date, service type) are visible in the order detail
