## Context

Phase 1 MVP is deployed at E:/works/garage-management/ with:
- .NET 8 Clean Architecture backend (Domain, Application, Infrastructure, API)
- React (Vite) frontend with Ant Design, react-i18next, Zustand, TanStack Query
- PostgreSQL with EF Core, multi-tenant via `tenant_id` global query filters
- MinIO for photo storage, Docker Compose deployment
- JWT auth (staff email+password, customer phone+OTP), 6 roles

Phase 2 adds customer-facing features (portal, appointments, Zalo notifications, reports, advanced debt). Phase 3 adds SaaS platform management (admin panel, onboarding, usage billing, K8s).

**Constraints:**
- Must not break existing Phase 1 functionality
- Same tech stack — extend, don't replace
- On-premise Docker deployment must continue working alongside new K8s option
- Zalo OA API requires tenant-specific OAuth2 tokens (each garage has their own OA)

## Goals / Non-Goals

**Goals:**
- Customer self-service (reduce phone calls to garage for status checks)
- Proactive customer retention via automated maintenance reminders
- Business intelligence for garage owners to make data-driven decisions
- SaaS monetization infrastructure (plans, billing, usage tracking)
- Production-grade deployment with auto-scaling and CI/CD

**Non-Goals:**
- Mobile native apps (web responsive is sufficient)
- Real-time WebSocket push (polling/refresh is acceptable for MVP)
- Payment gateway for garage customers (garages handle their own payment collection)
- Offline support
- Multi-region deployment

## Decisions

### 1. Background Job Infrastructure — Hangfire + Redis

```
┌─────────────────────────────────────────────────────────┐
│                  Job Architecture                         │
├─────────────────────────────────────────────────────────┤
│                                                          │
│  ┌──────────┐    ┌─────────┐    ┌──────────────────┐   │
│  │ API      │───▶│  Redis  │◀───│ Hangfire Worker  │   │
│  │ (enqueue)│    │ (queue) │    │ (process jobs)   │   │
│  └──────────┘    └─────────┘    └──────────────────┘   │
│                                                          │
│  Job Types:                                              │
│  - MaintenanceReminderJob (recurring, daily scan)        │
│  - DebtReminderJob (recurring, daily scan)               │
│  - ZaloMessageJob (fire-and-forget, per message)         │
│  - UsageMetricsJob (recurring, hourly aggregation)       │
│  - TrialExpirationJob (recurring, daily check)           │
│                                                          │
└─────────────────────────────────────────────────────────┘
```

**Rationale:** Hangfire is the standard .NET background job library. Redis as storage provides persistence and supports distributed workers. Alternatives considered:
- Quartz.NET: More complex configuration, less dashboard visibility. Rejected.
- Azure Service Bus: Cloud-specific, doesn't fit on-premise requirement. Rejected.
- Simple Timer/HostedService: No persistence, no retry, no dashboard. Rejected.

### 2. Customer Portal — Same App, Separate Route Group

```
frontend/src/
├── features/
│   ├── auth/           (shared)
│   ├── repairs/        (staff)
│   └── ...
├── portal/             ← NEW: customer-facing features
│   ├── layout/         (CustomerLayout with minimal nav)
│   ├── vehicles/       (my vehicles + history)
│   ├── orders/         (my repair orders + status)
│   ├── invoices/       (my invoices + download)
│   └── appointments/   (book + view my appointments)
└── routes/
    ├── staff.tsx       (existing staff routes)
    └── portal.tsx      ← NEW: customer routes
```

**Rationale:** Same React app avoids duplicating build infrastructure. Separate route group with its own layout provides distinct UX. Customer role already exists in auth system. Alternatives considered:
- Separate React app: More isolation but doubles build/deploy complexity. Rejected for MVP.
- Subdomain-based routing: Adds DNS complexity for on-premise. Rejected.

### 3. Zalo OA Integration Architecture

```
┌────────────────────────────────────────────────────────────┐
│                 Zalo OA Flow                                 │
├────────────────────────────────────────────────────────────┤
│                                                             │
│  1. Tenant Admin connects OA:                               │
│     Browser → Zalo OAuth2 → Callback → Store tokens         │
│                                                             │
│  2. Send message (reminder/notification):                   │
│     Hangfire Job → ZaloOaService → Zalo API                 │
│                    ↓                                        │
│              Load tenant's OA token                          │
│              Refresh if expired                              │
│              Send via Zalo Send Message API                  │
│                                                             │
│  3. Token refresh:                                          │
│     Stored refresh_token → Zalo OAuth2 refresh endpoint     │
│     → New access_token + refresh_token stored               │
│                                                             │
│  Tables:                                                    │
│  - zalo_oa_configs (tenant_id, oa_id, access_token,         │
│    refresh_token, token_expires_at, is_active)              │
│  - zalo_message_logs (id, tenant_id, customer_id,           │
│    message_type, status, sent_at, error)                    │
│                                                             │
└────────────────────────────────────────────────────────────┘
```

**Rationale:** Each tenant manages their own Zalo OA. The system stores OAuth2 tokens per tenant and uses them to send messages on behalf of the garage's OA. This gives customers a familiar channel (Zalo is dominant in Vietnam).

### 4. Maintenance Reminder Engine

```
┌────────────────────────────────────────────────────────────┐
│              Reminder Rule Engine                            │
├────────────────────────────────────────────────────────────┤
│                                                             │
│  maintenance_rules table:                                   │
│  - tenant_id, service_type (e.g., "oil_change")            │
│  - interval_months (e.g., 6)                                │
│  - interval_km (e.g., 5000)                                 │
│  - reminder_days_before (e.g., 7)                           │
│                                                             │
│  Daily Job Logic:                                           │
│  FOR each tenant with active Zalo OA:                       │
│    FOR each vehicle with last service date:                  │
│      FOR each matching rule:                                 │
│        IF (now - last_service_date) >= interval_months       │
│           - reminder_days_before                             │
│        OR last_km + interval_km <= current_km (if tracked)  │
│        THEN enqueue ZaloMessageJob(customer, reminder)       │
│                                                             │
│  Note: km tracking is optional — if vehicle has no km       │
│  recorded, only time-based rules apply.                     │
│                                                             │
└────────────────────────────────────────────────────────────┘
```

### 5. Reports — Materialized Views + Query Endpoints

**Rationale:** Reports query large datasets. Pre-computing aggregates avoids slow real-time queries. Use PostgreSQL materialized views refreshed by Hangfire jobs (hourly for dashboards, nightly for detailed reports).

```sql
-- Example materialized views
CREATE MATERIALIZED VIEW mv_revenue_daily AS
SELECT tenant_id, branch_id, DATE(completed_at) as date,
       SUM(total_amount) as revenue, COUNT(*) as order_count
FROM repair_orders WHERE status = 'Completed'
GROUP BY tenant_id, branch_id, DATE(completed_at);

CREATE MATERIALIZED VIEW mv_technician_kpi AS
SELECT tenant_id, technician_id, DATE_TRUNC('month', completed_at) as month,
       COUNT(*) as orders_completed,
       AVG(EXTRACT(EPOCH FROM (completed_at - received_at))/3600) as avg_hours,
       SUM(total_amount) as revenue_generated
FROM repair_orders ro
JOIN repair_order_assignments roa ON ro.id = roa.repair_order_id
WHERE ro.status = 'Completed'
GROUP BY tenant_id, technician_id, DATE_TRUNC('month', completed_at);
```

**Alternatives considered:**
- CQRS with separate read DB: Overkill for current scale. Rejected.
- Real-time aggregation: Too slow for large tenants. Rejected.
- External analytics (Metabase): Adds operational complexity. Rejected for built-in.

### 6. Platform Admin — Separate Route Group with PlatformAdmin Role

```
┌────────────────────────────────────────────────────────────┐
│              Platform Admin Architecture                     │
├────────────────────────────────────────────────────────────┤
│                                                             │
│  New role: PlatformAdmin (not scoped to any tenant)         │
│  Auth: Same JWT system, but tenant_id claim is NULL         │
│  Middleware: PlatformAdmin bypasses tenant query filters     │
│                                                             │
│  Frontend: /platform-admin/* routes                         │
│  - Tenant list (with status, plan, usage)                   │
│  - Tenant detail (edit, suspend, delete)                    │
│  - Plan management (CRUD subscription plans)                │
│  - Usage dashboard (aggregate metrics)                      │
│  - Billing overview (invoices sent to tenants)              │
│                                                             │
│  Subscription enforcement middleware:                       │
│  - On each request, check tenant's active plan              │
│  - Compare usage against plan limits                        │
│  - Return 402 Payment Required if over limit                │
│  - Feature flags: check if module is enabled for plan       │
│                                                             │
└────────────────────────────────────────────────────────────┘
```

### 7. Self-Service Onboarding Flow

```
Register → Email Verify → Auto-Provision → Login
    │                          │
    ▼                          ▼
 Create tenant record     Create DB records:
 (status: pending)        - Tenant (active)
                          - Default branch
                          - SuperAdmin user
                          - Assign Free plan (or Pro trial)
```

### 8. Kubernetes Deployment

```
k8s/
├── helm/
│   └── garage-management/
│       ├── Chart.yaml
│       ├── values.yaml
│       ├── values-production.yaml
│       ├── templates/
│       │   ├── api-deployment.yaml
│       │   ├── api-hpa.yaml
│       │   ├── worker-deployment.yaml
│       │   ├── frontend-deployment.yaml
│       │   ├── ingress.yaml
│       │   ├── configmap.yaml
│       │   ├── secrets.yaml
│       │   ├── postgres-statefulset.yaml
│       │   └── minio-statefulset.yaml
│       └── ...
├── .github/
│   └── workflows/
│       ├── ci.yml (build + test)
│       └── cd.yml (deploy to K8s)
```

**Rationale:** Helm is the standard K8s package manager. HPA for API auto-scaling based on CPU/memory. StatefulSets for databases. GitHub Actions for CI/CD (widely used, free for public repos).

### 9. Database Schema Additions

```sql
-- Appointments
appointments (id, tenant_id, branch_id, customer_id, vehicle_id,
  service_type, scheduled_date, scheduled_time, duration_minutes,
  status[pending|confirmed|cancelled|checked_in|completed],
  repair_order_id?, notes, created_at)
appointment_slots (id, tenant_id, branch_id, day_of_week,
  start_time, end_time, max_concurrent)

-- Zalo OA
zalo_oa_configs (id, tenant_id, oa_id, access_token_encrypted,
  refresh_token_encrypted, token_expires_at, is_active)
zalo_message_logs (id, tenant_id, customer_id, message_type,
  template_data, status[queued|sent|failed], sent_at, error_message)

-- Maintenance Reminders
maintenance_rules (id, tenant_id, service_type, interval_months,
  interval_km, reminder_days_before, is_active)
reminder_logs (id, tenant_id, vehicle_id, rule_id,
  sent_at, channel, status)

-- Platform & Subscriptions
subscription_plans (id, name, max_branches, max_users,
  max_orders_per_month, max_storage_mb, features_json,
  price_monthly, is_active)
tenant_subscriptions (id, tenant_id, plan_id, status[trial|active|
  suspended|cancelled], trial_ends_at, current_period_start,
  current_period_end)
usage_metrics (id, tenant_id, metric_type, value, recorded_at)
platform_invoices (id, tenant_id, amount, period_start,
  period_end, status[draft|sent|paid], issued_at, paid_at)

-- Advanced Debt
payment_plans (id, tenant_id, customer_id, invoice_id,
  total_amount, installment_count, status[active|completed|defaulted])
payment_plan_installments (id, payment_plan_id, due_date,
  amount, status[pending|paid|overdue], paid_at)
```

## Risks / Trade-offs

- **[Zalo OA API changes]** → Zalo may change their API without notice. Mitigation: Abstract behind IZaloOaService interface; version-pin API calls; add circuit breaker pattern.
- **[Token storage security]** → OA tokens stored in DB could be compromised. Mitigation: Encrypt tokens at rest using Data Protection API; restrict DB access.
- **[Materialized view staleness]** → Reports may show data up to 1 hour old. Mitigation: Show "last refreshed" timestamp on dashboards; allow manual refresh trigger.
- **[Hangfire Redis dependency]** → Redis failure stops all background jobs. Mitigation: Redis health check in Docker; fallback to in-memory storage for dev; Redis persistence (AOF) enabled.
- **[Subscription enforcement performance]** → Checking plan limits on every request adds latency. Mitigation: Cache tenant plan in memory (5 min TTL); only check write operations, not reads.
- **[K8s complexity for small deployments]** → Overkill for single-tenant on-premise. Mitigation: Docker Compose remains the default; K8s is optional for scale.
- **[Email deliverability for onboarding]** → Self-hosted SMTP may hit spam filters. Mitigation: Support configurable SMTP (SendGrid, Mailgun) via environment variables.

## Migration Plan

1. **Database**: Add new tables via EF Core migration. No breaking changes to existing tables (only additions).
2. **Docker Compose**: Add Redis and Hangfire worker containers. Existing services unchanged.
3. **Frontend**: New route groups added alongside existing. No changes to staff routes.
4. **Rollback**: Remove new migration, revert Docker Compose to Phase 1 version. No data loss for existing features.
5. **K8s**: Entirely additive — Helm chart is a new deployment option, doesn't affect Docker Compose.
