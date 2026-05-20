## MODIFIED Requirements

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
