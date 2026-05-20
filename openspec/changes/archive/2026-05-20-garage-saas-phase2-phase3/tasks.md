## 1. Infrastructure: Hangfire + Redis Setup

- [x] 1.1 Add Hangfire and Hangfire.Redis NuGet packages to Infrastructure project
- [x] 1.2 Create Hangfire worker project (GarageManagement.Worker) or configure in API
- [x] 1.3 Configure Hangfire with Redis storage in Program.cs
- [x] 1.4 Add Redis and Worker services to Docker Compose (with health checks and depends_on)
- [x] 1.5 Add Hangfire dashboard endpoint (secured to SuperAdmin/PlatformAdmin)
- [x] 1.6 Update .env.example with Redis connection string ← (verify: docker compose up starts all 6 services, Hangfire dashboard accessible, Redis healthy)

## 2. Database Migrations (Phase 2+3 tables)

- [x] 2.1 Create Appointment and AppointmentSlot entities and migration
- [x] 2.2 Create ZaloOaConfig and ZaloMessageLog entities and migration
- [x] 2.3 Create MaintenanceRule and ReminderLog entities and migration
- [x] 2.4 Create SubscriptionPlan and TenantSubscription entities and migration
- [x] 2.5 Create UsageMetric and PlatformInvoice entities and migration
- [x] 2.6 Create PaymentPlan and PaymentPlanInstallment entities and migration
- [x] 2.7 Add appointment_id column to RepairOrder entity
- [x] 2.8 Add status field to Tenant entity (active/suspended/pending)
- [x] 2.9 Create materialized views for reports (mv_revenue_daily, mv_technician_kpi) ← (verify: migration applies cleanly on existing Phase 1 database, no data loss)

## 3. Auth & Multi-tenancy Enhancements

- [x] 3.1 Add PlatformAdmin role to enum and permission matrix
- [x] 3.2 Implement PlatformAdmin JWT handling (tenant_id=null, bypass tenant filter)
- [x] 3.3 Create subscription enforcement middleware (check plan limits on write operations)
- [x] 3.4 Create feature flag middleware (check plan features on module access)
- [x] 3.5 Implement tenant suspension check in auth middleware (403 for suspended tenants)
- [x] 3.6 Seed PlatformAdmin user and default subscription plans ← (verify: PlatformAdmin can access cross-tenant data, suspended tenant blocked, plan limits enforced with 402)

## 4. Customer Portal (Backend)

- [x] 4.1 Create customer-scoped API endpoints: GET /api/v1/portal/vehicles (my vehicles)
- [x] 4.2 Create GET /api/v1/portal/vehicles/{id}/repair-history (my vehicle's orders)
- [x] 4.3 Create GET /api/v1/portal/orders and GET /api/v1/portal/orders/{id} (my orders with detail)
- [x] 4.4 Create GET /api/v1/portal/invoices and GET /api/v1/portal/invoices/{id}/download (PDF)
- [x] 4.5 Implement PDF invoice generation (using QuestPDF or similar library) ← (verify: customer can only see own data, PDF generates correctly, 404 on other customer's data)

## 5. Appointment Booking (Backend)

- [x] 5.1 Create AppointmentSlot CRUD endpoints for BranchManager (configure working hours)
- [x] 5.2 Create GET /api/v1/appointments/available-slots?branch_id=&date= (returns availability)
- [x] 5.3 Create POST /api/v1/appointments (customer books appointment)
- [x] 5.4 Create appointment management endpoints: confirm, cancel, reschedule (staff)
- [x] 5.5 Implement check-in endpoint that auto-creates repair order
- [x] 5.6 Add slot capacity validation (409 when full) ← (verify: booking respects capacity, check-in creates repair order, past date rejected)

## 6. Zalo OA Integration (Backend)

- [x] 6.1 Create IZaloOaService interface and implementation (OAuth2 flow, send message, refresh token)
- [x] 6.2 Create Zalo OAuth2 callback endpoint: GET /api/v1/zalo/callback
- [x] 6.3 Create Zalo connection management endpoints: POST connect, DELETE disconnect, GET status
- [x] 6.4 Implement ZaloMessageJob (Hangfire job: load tenant token, send message, log result)
- [x] 6.5 Integrate repair order status change → enqueue Zalo notification
- [x] 6.6 Encrypt OA tokens at rest using Data Protection API ← (verify: OAuth2 flow works, messages sent and logged, token refresh on expiry, tokens encrypted in DB)

## 7. Maintenance Reminders (Backend)

- [x] 7.1 Create MaintenanceRule CRUD endpoints (SuperAdmin manages rules per tenant)
- [x] 7.2 Implement MaintenanceReminderJob (daily recurring Hangfire job)
- [x] 7.3 Implement reminder logic: scan vehicles, match rules (time/km), check deduplication via reminder_logs
- [x] 7.4 Create reminder log query endpoint: GET /api/v1/vehicles/{id}/reminders
- [x] 7.5 Register recurring job on application startup ← (verify: rules trigger correctly, no duplicate reminders sent, tenants without Zalo skipped)

## 8. Reports & KPI (Backend)

- [x] 8.1 Create report endpoints: GET /api/v1/reports/revenue?group_by=branch&period=monthly&from=&to=
- [x] 8.2 Create GET /api/v1/reports/technician-kpi?branch_id=&from=&to=
- [x] 8.3 Create GET /api/v1/reports/inventory?branch_id= (stock value, most used, reorder suggestions)
- [x] 8.4 Create GET /api/v1/reports/customers?type=new_vs_returning&from=&to= and top customers
- [x] 8.5 Create GET /api/v1/dashboard (aggregated metrics for SuperAdmin/BranchManager)
- [x] 8.6 Implement materialized view refresh job (hourly via Hangfire)
- [x] 8.7 Scope reports to branch for BranchManager role ← (verify: reports return correct aggregated data, BranchManager sees only their branch, dashboard loads)

## 9. Advanced Debt Tracking (Backend)

- [x] 9.1 Create debt aging endpoint: GET /api/v1/reports/debt-aging?branch_id=
- [x] 9.2 Create payment plan endpoints: POST /api/v1/payment-plans, GET list, record installment payment
- [x] 9.3 Implement DebtReminderJob (daily: find overdue invoices/installments, send Zalo reminder)
- [x] 9.4 Implement installment overdue detection job (daily: mark overdue, detect defaults)
- [x] 9.5 Register recurring debt jobs on startup ← (verify: aging buckets calculated correctly, installments track payments, overdue detection works)

## 10. Platform Admin (Backend)

- [x] 10.1 Create tenant management endpoints: GET /api/v1/platform/tenants, POST suspend, POST reactivate, DELETE
- [x] 10.2 Create subscription plan CRUD: /api/v1/platform/plans
- [x] 10.3 Create plan assignment endpoint: POST /api/v1/platform/tenants/{id}/subscription
- [x] 10.4 Create platform dashboard endpoint: GET /api/v1/platform/dashboard (aggregate metrics)
- [x] 10.5 Create platform billing endpoints: GET /api/v1/platform/invoices, POST mark-paid ← (verify: tenant CRUD works, suspension blocks login, plan assignment enforces limits)

## 11. Tenant Onboarding (Backend)

- [x] 11.1 Create public registration endpoint: POST /api/v1/register (no auth required)
- [x] 11.2 Implement email verification service (generate token, send email, verify endpoint)
- [x] 11.3 Implement auto-provisioning logic (create tenant, branch, SuperAdmin user, assign plan)
- [x] 11.4 Implement trial period logic (14-day Pro trial, daily expiration check job)
- [x] 11.5 Create plan upgrade/downgrade endpoint: POST /api/v1/subscription/change-plan
- [x] 11.6 Implement downgrade validation (block if over target plan limits) ← (verify: registration → email verify → auto-provision → login works end-to-end, trial expires correctly)

## 12. Usage Monitoring (Backend)

- [x] 12.1 Implement UsageMetricsJob (hourly: collect storage, users, orders per tenant)
- [x] 12.2 Create usage query endpoint: GET /api/v1/usage (tenant's own usage vs limits)
- [x] 12.3 Implement monthly billing job (1st of month: generate platform invoices)
- [x] 12.4 Implement non-payment suspension job (30 days overdue → suspend)
- [x] 12.5 Create platform usage dashboard endpoint: GET /api/v1/platform/usage ← (verify: metrics collected accurately, billing generates correct amounts, suspension triggers on non-payment)

## 13. Frontend: Customer Portal

- [x] 13.1 Create /portal route group with CustomerLayout (minimal nav: Vehicles, Orders, Invoices, Appointments)
- [x] 13.2 Redirect Customer role to /portal after login
- [x] 13.3 Create My Vehicles page (list + detail with repair history)
- [x] 13.4 Create My Orders page (list with status badges + detail with timeline)
- [x] 13.5 Create My Invoices page (list + PDF download button)
- [x] 13.6 Create Book Appointment page (branch select, date picker, time slot grid, service type) ← (verify: customer portal renders, navigation works, data scoped to logged-in customer)

## 14. Frontend: Appointment Management (Staff)

- [x] 14.1 Create Appointment Slots configuration page (BranchManager: set working hours per day)
- [x] 14.2 Create Appointments list page (staff: view all appointments with status filters)
- [x] 14.3 Create appointment actions: confirm, cancel, reschedule, check-in buttons
- [x] 14.4 Add appointment link in repair order detail (when created from check-in) ← (verify: staff can manage appointments, check-in creates order, slot config works)

## 15. Frontend: Reports & Dashboard

- [x] 15.1 Install chart library (recharts) and create reusable chart components
- [x] 15.2 Create Dashboard page with KPI cards and revenue trend chart
- [x] 15.3 Create Revenue Report page (filters: branch, period, date range; bar/line charts)
- [x] 15.4 Create Technician KPI page (table + charts per technician)
- [x] 15.5 Create Inventory Report page (stock value, most used parts, reorder list)
- [x] 15.6 Create Customer Report page (new vs returning chart, top customers table)
- [x] 15.7 Create Debt Aging Report page (aging buckets visualization, customer list) ← (verify: charts render with data, filters work, BranchManager sees only their branch)

## 16. Frontend: Zalo & Reminders Settings

- [x] 16.1 Create Zalo OA connection page (connect button → OAuth2 redirect, status display, disconnect)
- [x] 16.2 Create Maintenance Rules management page (CRUD rules with service type, intervals)
- [x] 16.3 Create Reminder Logs page (view sent reminders per vehicle) ← (verify: Zalo connect flow works in UI, rules CRUD functional)

## 17. Frontend: Platform Admin

- [x] 17.1 Create /platform-admin route group with PlatformAdminLayout
- [x] 17.2 Create Tenant Management page (list with status/plan, suspend/reactivate/delete actions)
- [x] 17.3 Create Subscription Plans page (CRUD plans with limits and features)
- [x] 17.4 Create Platform Dashboard page (aggregate metrics, charts)
- [x] 17.5 Create Platform Billing page (invoice list, mark-paid action)
- [x] 17.6 Create Usage Overview page (per-tenant usage, approaching limits alerts) ← (verify: platform admin pages render, tenant actions work, metrics display correctly)

## 18. Frontend: Onboarding & Subscription

- [x] 18.1 Create public Registration page (/register — no auth required)
- [x] 18.2 Create Email Verification page (/verify-email?token=)
- [x] 18.3 Create Subscription/Plan page for tenant SuperAdmin (current plan, usage, upgrade/downgrade)
- [x] 18.4 Add plan limit warnings in tenant UI (approaching limit banners) ← (verify: registration flow works, email verify redirects to login, plan page shows usage)

## 19. Frontend: Advanced Debt

- [x] 19.1 Create Payment Plans page (create plan from invoice, view installments, record payments)
- [x] 19.2 Add payment plan indicator on invoice list (installment status)
- [x] 19.3 Add debt aging summary on customer detail page ← (verify: payment plan creation works, installment tracking displays correctly)

## 20. Kubernetes Deployment

- [x] 20.1 Create Helm chart structure (Chart.yaml, values.yaml, templates/)
- [x] 20.2 Create API Deployment + HPA template (min 2, max 10, target CPU 70%)
- [x] 20.3 Create Worker Deployment template (Hangfire worker, 1 replica)
- [x] 20.4 Create Frontend Deployment template (nginx, 2 replicas)
- [x] 20.5 Create PostgreSQL StatefulSet template (with PVC)
- [x] 20.6 Create MinIO StatefulSet template (with PVC)
- [x] 20.7 Create Redis Deployment template
- [x] 20.8 Create Ingress template with TLS (cert-manager annotation)
- [x] 20.9 Create ConfigMap and Secret templates
- [x] 20.10 Create values-production.yaml with production defaults
- [x] 20.11 Create GitHub Actions CI workflow (build, test, lint on PR)
- [x] 20.12 Create GitHub Actions CD workflow (build images, push registry, helm upgrade on main merge) ← (verify: helm template renders without errors, CI/CD workflows have valid syntax)

## 21. Integration & Final Verification

- [x] 21.1 Run dotnet build — verify 0 errors
- [x] 21.2 Run npm run build — verify 0 errors
- [ ] 21.3 Verify docker compose up starts all 6 services (API, Worker, PostgreSQL, MinIO, Redis, Frontend)
- [ ] 21.4 Verify existing Phase 1 functionality not broken (repair order workflow still works)
- [ ] 21.5 Verify customer portal end-to-end (login → view vehicles → view orders → download invoice)
- [ ] 21.6 Verify appointment booking end-to-end (book → confirm → check-in → repair order created)
- [ ] 21.7 Verify platform admin end-to-end (create plan → register tenant → verify email → login → use features) ← (verify: full stack works, no Phase 1 regressions, all new flows functional)
