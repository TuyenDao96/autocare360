## ADDED Requirements

### Requirement: Tenant connects Zalo OA
The system SHALL allow tenant SuperAdmins to connect their Zalo Official Account via OAuth2 flow.

#### Scenario: Initiate OA connection
- **WHEN** a SuperAdmin clicks "Connect Zalo OA" in settings
- **THEN** the system redirects to Zalo OAuth2 authorization URL with the tenant's callback URL

#### Scenario: OAuth2 callback success
- **WHEN** Zalo redirects back with an authorization code
- **THEN** the system exchanges the code for access_token and refresh_token, stores them encrypted in zalo_oa_configs, and marks the connection as active

#### Scenario: Disconnect OA
- **WHEN** a SuperAdmin disconnects their Zalo OA
- **THEN** the system revokes tokens, marks the config as inactive, and stops all Zalo messaging for the tenant

### Requirement: Send Zalo messages
The system SHALL send messages to customers via the tenant's connected Zalo OA.

#### Scenario: Send message successfully
- **WHEN** the system sends a Zalo message to a customer who follows the OA
- **THEN** the message is delivered and logged in zalo_message_logs with status=sent

#### Scenario: Send message to non-follower
- **WHEN** the system attempts to send a message to a customer who does not follow the OA
- **THEN** the message fails and is logged with status=failed and appropriate error

#### Scenario: Token expired during send
- **WHEN** the access_token is expired during a send attempt
- **THEN** the system automatically refreshes the token using refresh_token, retries the send, and stores the new tokens

### Requirement: Repair status notifications via Zalo
The system SHALL send repair order status updates to customers via Zalo when their order transitions to key states.

#### Scenario: Notify on status change
- **WHEN** a repair order transitions to Quoted, CustomerApproved, Repairing, QC, or Completed
- **THEN** the system enqueues a ZaloMessageJob to notify the customer with order details and new status

#### Scenario: Zalo not connected — skip notification
- **WHEN** a repair order status changes but the tenant has no active Zalo OA connection
- **THEN** no notification is sent and no error is raised
