## Why

Phase 1 MVP delivered core garage operations (repair orders, inventory, billing) for staff. However, customers have no self-service access, garages cannot proactively retain customers (no maintenance reminders), there are no analytics for business decisions, and the SaaS operator has no tools to manage tenants or monetize the platform. Phase 2 adds customer-facing features and business intelligence; Phase 3 adds platform-level management and production-grade deployment infrastructure.

## What Changes

**Phase 2 — Customer Experience & Business Intelligence:**
- Customer portal: self-service UI for customers to view vehicles, repair history, order status, and invoices
- Appointment booking system: customers book online, staff manages slots and confirmations
- Zalo OA integration: tenant-specific OA connection, automated maintenance reminders (time/km-based rules), repair status notifications
- Reports & KPI dashboards: revenue, technician performance, inventory, customer analytics with charts
- Advanced debt tracking: aging reports (30/60/90 days), payment plans (installments), auto-reminders via Zalo

**Phase 3 — Platform Operations & Scale:**
- Platform admin panel: tenant lifecycle management, subscription plans (Free/Pro/Enterprise), feature flags
- Self-service tenant onboarding: public registration, auto-provisioning, email verification, trial periods
- Usage monitoring & SaaS billing: per-tenant metrics, overage alerts, monthly invoicing
- Kubernetes deployment: Helm charts, HPA, ingress with TLS, CI/CD pipeline (GitHub Actions)

## Capabilities

### New Capabilities
- `customer-portal`: Customer-facing UI with vehicle history, order status tracking, invoice viewing/downloading
- `appointment-booking`: Online appointment scheduling with branch slots, staff management, auto-repair-order creation on check-in
- `zalo-oa-integration`: Tenant Zalo OA connection (OAuth2), message sending infrastructure for reminders and notifications
- `maintenance-reminders`: Rule-based reminder engine (time/km triggers), scheduled job execution, Zalo delivery
- `reports-kpi`: Revenue/technician/inventory/customer reports with aggregation queries and chart-ready data
- `advanced-debt-tracking`: Debt aging (30/60/90), payment plans with installments, auto-reminder integration
- `platform-admin`: SaaS operator panel for tenant management, plan configuration, feature flags, usage monitoring
- `tenant-onboarding`: Public registration flow, auto-provisioning, email verification, trial management, plan upgrades
- `usage-monitoring`: Per-tenant metrics collection (storage, users, orders), overage detection, SaaS billing/invoicing
- `k8s-deployment`: Helm charts, HPA, ingress, CI/CD pipeline for production Kubernetes deployment

### Modified Capabilities
- `billing`: Adding payment plan (installment) support and debt aging calculation to existing billing module
- `repair-order`: Adding appointment linkage (repair order auto-created from appointment check-in)
- `auth-and-roles`: Adding platform admin role (PlatformAdmin) that operates outside tenant scope
- `multi-tenancy`: Adding subscription plan enforcement middleware, tenant suspension, feature flags per plan
- `docker-deployment`: Updating Docker Compose to include Hangfire worker service and Redis for job queuing

## Impact

- **Backend**: New controllers (Appointments, Reports, ZaloOA, PlatformAdmin, Onboarding, Usage), Hangfire background job service, new EF Core migrations (~10 new tables), subscription enforcement middleware
- **Frontend**: Customer portal route group, appointment booking pages, dashboard with charts (recharts/chart.js), platform admin SPA section, public onboarding pages
- **New dependencies**: Hangfire + Redis (background jobs), Zalo OA SDK/HTTP client, chart library (frontend), SMTP service (email verification), Helm/K8s tooling
- **Infrastructure**: Redis container added to Docker Compose, Hangfire dashboard, Helm chart directory, GitHub Actions workflows
- **APIs**: ~30 new endpoints across appointments, reports, Zalo config, platform admin, onboarding, usage
- **Database**: ~10 new tables (appointments, appointment_slots, zalo_oa_configs, maintenance_rules, reminder_logs, subscription_plans, tenant_subscriptions, usage_metrics, payment_plans, payment_plan_installments)
