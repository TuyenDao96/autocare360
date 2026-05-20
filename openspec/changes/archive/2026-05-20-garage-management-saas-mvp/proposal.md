## Why

There is no existing system — garages in Vietnam currently track repair history on paper or spreadsheets, leading to lost records, no customer visibility, and inability to scale across branches. This SaaS platform allows garage owners to digitize their operations (repair tracking, inventory, billing) and serve multiple branches from a single system. The multi-tenant architecture enables selling the platform to multiple garage businesses from a single deployment.

## What Changes

- New full-stack SaaS application built from scratch
- .NET Web API backend with Clean Architecture (Domain, Application, Infrastructure, API)
- React (Vite) frontend SPA with i18n support (Vietnamese + English)
- PostgreSQL database with EF Core Code-First migrations
- Multi-tenant data isolation via `tenant_id` column on all tables
- JWT authentication with refresh token rotation (staff: email+password, customer: phone+OTP)
- Role-based access control with 6 roles and permission matrix
- Repair order workflow with 8-state state machine
- Basic inventory management (parts catalog, stock in/out, low-stock alerts)
- Billing system (invoices, receipts, debt tracking per customer)
- Photo upload via MinIO (S3-compatible) with presigned URLs
- Docker Compose deployment (API, PostgreSQL, MinIO, React/nginx)

## Capabilities

### New Capabilities
- `multi-tenancy`: Tenant registration, branding (logo/color/name), tenant isolation via tenant_id, branch CRUD per tenant
- `auth-and-roles`: Staff authentication (email+password JWT), customer authentication (phone+OTP), 6 roles (SuperAdmin, BranchManager, Receptionist, Technician, Accountant, Customer), permission matrix
- `customer-vehicle-registry`: Customer CRUD shared across branches within tenant, vehicle CRUD linked to customer (plate number, make, model, year, VIN, color)
- `repair-order`: Full repair workflow with 8 states (Received→Inspecting→Quoted→CustomerApproved→Assigned→Repairing→QC→Completed), line items (parts+labor), technician assignment, notes, photo attachments, state transition history
- `inventory`: Parts catalog per tenant, stock transactions (in/out) per branch, low-stock threshold alerts, auto-deduct on repair order usage
- `billing`: Invoice generation from repair orders, receipt/payment recording, outstanding balance per customer, print-friendly invoice template
- `photo-upload`: MinIO storage integration, presigned URL upload from frontend, photos linked to repair orders
- `i18n`: Vietnamese default + English, react-i18next infrastructure
- `docker-deployment`: Docker Compose orchestration for all services, environment-based configuration

### Modified Capabilities
<!-- None — this is a greenfield project -->

## Impact

- **New codebase**: Entire project scaffolded from scratch in `E:/works/` (or a subdirectory)
- **Infrastructure**: Docker Compose with 4 services (API, PostgreSQL, MinIO, nginx/React)
- **External dependencies**: .NET 8, React 18, Vite, EF Core, MinIO client SDK, react-i18next, JWT libraries
- **APIs**: RESTful API versioned at `/api/v1/` — all CRUD endpoints for tenants, branches, users, customers, vehicles, repair orders, parts, invoices, payments
- **Database**: PostgreSQL with ~15 tables, all with `tenant_id` for isolation
- **Storage**: MinIO bucket per tenant for photo uploads
