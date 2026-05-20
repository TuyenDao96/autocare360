## ADDED Requirements

### Requirement: Customer books appointment
The system SHALL allow customers to book an appointment at a specific branch, choosing date, time slot, service type, and vehicle.

#### Scenario: Book appointment successfully
- **WHEN** a customer submits an appointment request with branch_id, vehicle_id, service_type, scheduled_date, and scheduled_time
- **THEN** the system creates an appointment with status=pending and returns confirmation

#### Scenario: Time slot unavailable
- **WHEN** a customer attempts to book a time slot that has reached max_concurrent capacity
- **THEN** the system returns 409 with message "Time slot is fully booked"

#### Scenario: Book for past date rejected
- **WHEN** a customer attempts to book an appointment for a past date
- **THEN** the system returns 422 with message "Cannot book appointments in the past"

### Requirement: Appointment slot configuration
The system SHALL allow branch managers to configure available appointment slots per branch (working hours, days, max concurrent appointments).

#### Scenario: Configure working hours
- **WHEN** a BranchManager sets appointment slots for Monday with start_time=08:00, end_time=17:00, max_concurrent=3
- **THEN** customers can book up to 3 appointments per hour on Mondays between 08:00-17:00

#### Scenario: View available slots
- **WHEN** a customer requests available slots for a branch on a specific date
- **THEN** the system returns time slots with availability count (max_concurrent minus existing bookings)

### Requirement: Staff manages appointments
The system SHALL allow staff to view, confirm, reschedule, and cancel appointments.

#### Scenario: Confirm appointment
- **WHEN** a Receptionist confirms a pending appointment
- **THEN** the appointment status changes to confirmed

#### Scenario: Cancel appointment
- **WHEN** staff or customer cancels an appointment
- **THEN** the appointment status changes to cancelled and the slot is freed

#### Scenario: Reschedule appointment
- **WHEN** staff reschedules an appointment to a new date/time
- **THEN** the old slot is freed, new slot is occupied, appointment is updated

### Requirement: Check-in creates repair order
The system SHALL auto-create a repair order when an appointment is checked in.

#### Scenario: Check-in appointment
- **WHEN** a Receptionist checks in an appointment (status → checked_in)
- **THEN** a new repair order is created with status=Received, linked to the appointment's customer, vehicle, and branch, and the appointment's repair_order_id is set

#### Scenario: Check-in already checked-in appointment
- **WHEN** staff attempts to check in an appointment that is already checked_in or completed
- **THEN** the system returns 422 with message "Appointment already checked in"
