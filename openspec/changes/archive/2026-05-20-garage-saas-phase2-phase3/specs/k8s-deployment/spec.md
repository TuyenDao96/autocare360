## ADDED Requirements

### Requirement: Helm chart for full stack
The system SHALL provide a Helm chart that deploys the complete application stack to Kubernetes.

#### Scenario: Deploy with default values
- **WHEN** an operator runs `helm install garage-mgmt ./helm/garage-management`
- **THEN** all components are deployed: API (Deployment), Worker (Deployment), Frontend (Deployment), PostgreSQL (StatefulSet), MinIO (StatefulSet), Redis (Deployment), Ingress

#### Scenario: Custom values override
- **WHEN** an operator provides a custom values.yaml with different resource limits, replicas, or image tags
- **THEN** the deployment uses the overridden values

### Requirement: Horizontal Pod Autoscaling
The system SHALL auto-scale the API deployment based on CPU and memory utilization.

#### Scenario: Scale up under load
- **WHEN** API pod CPU utilization exceeds 70% for 2 minutes
- **THEN** HPA creates additional API pods (up to maxReplicas)

#### Scenario: Scale down after load
- **WHEN** API pod CPU utilization drops below 30% for 5 minutes
- **THEN** HPA removes excess pods (down to minReplicas)

### Requirement: Ingress with TLS
The system SHALL expose the application via Kubernetes Ingress with TLS termination.

#### Scenario: HTTPS access
- **WHEN** a user accesses the application URL
- **THEN** traffic is served over HTTPS with a valid TLS certificate (cert-manager or provided secret)

#### Scenario: HTTP redirect
- **WHEN** a user accesses via HTTP
- **THEN** they are redirected to HTTPS

### Requirement: Health and readiness probes
The system SHALL define health and readiness probes for all deployments.

#### Scenario: API readiness
- **WHEN** the API container starts but database is not yet available
- **THEN** the readiness probe fails and no traffic is routed to the pod

#### Scenario: API liveness
- **WHEN** the API container becomes unresponsive
- **THEN** the liveness probe fails and Kubernetes restarts the container

### Requirement: CI/CD pipeline
The system SHALL include GitHub Actions workflows for continuous integration and deployment.

#### Scenario: CI on pull request
- **WHEN** a pull request is opened
- **THEN** the CI workflow runs: build .NET, run tests, build frontend, lint

#### Scenario: CD on main merge
- **WHEN** code is merged to main branch
- **THEN** the CD workflow builds Docker images, pushes to registry, and deploys to K8s cluster via Helm upgrade
