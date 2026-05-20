# docker-deployment Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Docker Compose orchestration
The system SHALL be deployable via a single `docker compose up` command that starts all required services.

#### Scenario: Full stack startup
- **WHEN** an operator runs `docker compose up -d`
- **THEN** the following services start and become healthy: .NET API, PostgreSQL, MinIO, React frontend (nginx)

#### Scenario: Service dependency order
- **WHEN** Docker Compose starts services
- **THEN** PostgreSQL and MinIO start before the API, and the API starts before nginx (which proxies to it)

### Requirement: Environment-based configuration
The system SHALL use environment variables for all deployment-specific configuration (database connection, MinIO credentials, JWT secrets, etc.).

#### Scenario: Configure via .env file
- **WHEN** an operator provides a .env file with required variables
- **THEN** Docker Compose uses those values for all service configuration

#### Scenario: Missing required variable
- **WHEN** a required environment variable is not set
- **THEN** the API fails to start with a clear error message indicating which variable is missing

### Requirement: Database initialization
The system SHALL automatically apply pending migrations on startup.

#### Scenario: First deployment
- **WHEN** the API starts against an empty database
- **THEN** all migrations are applied, creating the complete schema

#### Scenario: Subsequent deployment with new migrations
- **WHEN** the API starts with pending migrations
- **THEN** only new migrations are applied without affecting existing data

### Requirement: MinIO bucket initialization
The system SHALL ensure required MinIO buckets exist on startup.

#### Scenario: Auto-create default bucket
- **WHEN** the API starts and the configured bucket does not exist
- **THEN** the API creates the bucket automatically

### Requirement: Health checks
The system SHALL expose health check endpoints for monitoring.

#### Scenario: API health check
- **WHEN** a request is made to GET /health
- **THEN** the system returns 200 with status of database and MinIO connectivity

#### Scenario: Docker health check integration
- **WHEN** Docker checks container health
- **THEN** the API container reports healthy only when database and MinIO are reachable

### Requirement: Docker Compose includes Hangfire worker and Redis
The Docker Compose configuration SHALL include Redis and a Hangfire background worker service alongside existing services.

#### Scenario: Full stack with background jobs
- **WHEN** an operator runs `docker compose up`
- **THEN** the following services start: API, PostgreSQL, MinIO, Frontend (nginx), Redis, Hangfire Worker

#### Scenario: Redis health check
- **WHEN** Docker checks Redis container health
- **THEN** Redis responds to PING command

#### Scenario: Worker depends on Redis and PostgreSQL
- **WHEN** Docker Compose starts services
- **THEN** the Hangfire Worker waits for Redis and PostgreSQL to be healthy before starting

