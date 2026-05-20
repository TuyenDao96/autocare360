## Context

Greenfield SaaS platform for garage repair management in Vietnam. No existing codebase — building from scratch. The platform serves multiple garage businesses (tenants) from a single Docker deployment. Each tenant can have multiple branches. Target users range from small garages (1-5 staff) to chains (15+ staff across branches).

**Constraints:**
- On-premise deployment via Docker Compose (customer's servers)
- Single deployment serves all tenants (shared DB, shared schema)
- Must support Vietnamese as primary language with English option
- Staff authenticate via email+password, customers via phone+OTP
- Photos stored in MinIO (S3-compatible, self-hosted)

## Goals / Non-Goals

**Goals:**
- Deliver a working MVP with core garage operations (repair orders, inventory, billing)
- Multi-tenant isolation that is secure and performant
- Clean Architecture that supports future phases (customer portal, Zalo integration, platform admin)
- Docker-based deployment that works on modest hardware
- Responsive web UI (mobile-friendly for technicians)

**Non-Goals:**
- Customer-facing portal (Phase 2)
- Zalo OA integration (Phase 2)
- Reports/KPI dashboards (Phase 2)
- Platform admin panel / self-service onboarding (Phase 3)
- Kubernetes deployment (Phase 3)
- Real-time features (WebSocket notifications)
- Offline support

## Decisions

### 1. Project Structure

```
garage-management/
├── src/
│   ├── GarageManagement.Domain/          # Entities, enums, value objects
│   ├── GarageManagement.Application/     # Use cases, interfaces, DTOs
│   ├── GarageManagement.Infrastructure/  # EF Core, MinIO, external services
│   └── GarageManagement.API/            # Controllers, middleware, DI config
├── frontend/
│   ├── src/
│   │   ├── components/                   # Shared UI components
│   │   ├── features/                     # Feature-based modules
│   │   ├── hooks/                        # Custom hooks
│   │   ├── i18n/                         # Translation files
│   │   ├── lib/                          # API client, utilities
│   │   └── routes/                       # Route definitions
│   └── ...
├── docker/
│   ├── docker-compose.yml
│   ├── nginx/
│   └── init-scripts/
└── docs/
```

**Rationale:** Clean Architecture separates concerns clearly. Feature-based frontend organization scales better than type-based for this size of app.

### 2. Multi-Tenancy Strategy

- All tables include `tenant_id` column (UUID, NOT NULL, indexed)
- Global query filter in EF Core: `.HasQueryFilter(e => e.TenantId == currentTenantId)`
- Tenant resolved from JWT `tenant_id` claim on every request
- Tenant context injected via scoped service `ITenantContext`
- No cross-tenant queries possible at the ORM level

**Alternatives considered:**
- Separate database per tenant: Better isolation but complex provisioning for single Docker deployment. Rejected for MVP.
- Schema per tenant: Middle ground but EF Core migration complexity. Rejected.

### 3. Authentication Architecture

```
┌─────────────────────────────────────────────┐
│              Auth Flow                        │
├─────────────────────────────────────────────┤
│                                              │
│  Staff Login:                                │
│  POST /api/v1/auth/login                     │
│  {email, password} → {accessToken,           │
│                       refreshToken}          │
│                                              │
│  Customer Login:                             │
│  POST /api/v1/auth/otp/request               │
│  {phone} → SMS/Zalo OTP sent                 │
│                                              │
│  POST /api/v1/auth/otp/verify                │
│  {phone, otp} → {accessToken,                │
│                   refreshToken}              │
│                                              │
│  Token Refresh:                              │
│  POST /api/v1/auth/refresh                   │
│  {refreshToken} → {newAccessToken,           │
│                    newRefreshToken}           │
│                                              │
│  JWT Claims:                                 │
│  - sub (userId)                              │
│  - tenant_id                                 │
│  - branch_id (nullable)                      │
│  - role                                      │
│  - permissions[]                             │
└─────────────────────────────────────────────┘
```

- Access token: 15 min expiry, stored in memory
- Refresh token: 7 days, stored in httpOnly cookie + DB (for rotation/revocation)
- Password hashing: BCrypt
- OTP: 6-digit, 5-min expiry, stored in Redis/in-memory cache

**Alternatives considered:**
- Session-based auth: Doesn't scale well for SPA + API architecture. Rejected.
- OAuth2/OpenID Connect: Overkill for MVP with no third-party login. Rejected.

### 4. Repair Order State Machine

```
┌──────────┐    ┌────────────┐    ┌────────┐    ┌──────────────────┐
│ Received │───▶│ Inspecting │───▶│ Quoted │───▶│ CustomerApproved │
└──────────┘    └────────────┘    └────────┘    └──────────────────┘
                                       │                   │
                                       │ (reject)          ▼
                                       ▼            ┌──────────┐
                                  ┌────────┐        │ Assigned │
                                  │Cancelled│        └────┬─────┘
                                  └────────┘              │
                                                          ▼
                                                   ┌───────────┐
                                                   │ Repairing │
                                                   └─────┬─────┘
                                                         │
                                                         ▼
                                                   ┌─────┐    ┌───────────┐
                                                   │ QC  │───▶│ Completed │
                                                   └──┬──┘    └───────────┘
                                                      │
                                                      │ (fail)
                                                      ▼
                                                ┌───────────┐
                                                │ Repairing │ (back)
                                                └───────────┘
```

- State transitions enforced in domain layer (not DB triggers)
- Each transition records: timestamp, actor (userId), notes, previous state
- Allowed transitions defined per role (e.g., only Receptionist can move to Quoted)
- Cancelled state accessible from Received, Inspecting, Quoted (before work starts)

### 5. Database Schema (Key Tables)

```sql
-- Core multi-tenant
tenants (id, name, slug, logo_url, primary_color, secondary_color, created_at)
branches (id, tenant_id, name, address, phone, is_active)

-- Auth
users (id, tenant_id, branch_id?, email?, phone?, password_hash?, full_name, role, is_active)
refresh_tokens (id, user_id, token_hash, expires_at, revoked_at)

-- Business
customers (id, tenant_id, full_name, phone, email?, address?, notes)
vehicles (id, tenant_id, customer_id, plate_number, make, model, year, vin?, color?, notes)

-- Repair
repair_orders (id, tenant_id, branch_id, customer_id, vehicle_id, status, received_at, completed_at, total_amount, notes)
repair_order_items (id, repair_order_id, type[part|labor], part_id?, description, quantity, unit_price, total_price)
repair_order_status_history (id, repair_order_id, from_status, to_status, changed_by, changed_at, notes)
repair_order_assignments (id, repair_order_id, technician_id, assigned_at)

-- Inventory
parts (id, tenant_id, code, name, unit, default_price, low_stock_threshold)
stock_transactions (id, part_id, branch_id, type[in|out], quantity, reference_type?, reference_id?, created_by, created_at)
branch_stock (id, part_id, branch_id, quantity) -- materialized view or computed

-- Billing
invoices (id, tenant_id, repair_order_id, invoice_number, total_amount, status[draft|issued|paid|partial], issued_at)
payments (id, invoice_id, amount, payment_method, paid_at, notes)

-- Media
photos (id, tenant_id, repair_order_id, bucket, object_key, original_filename, uploaded_by, uploaded_at, type[before|after|inspection])
```

### 6. API Versioning & Structure

- Base path: `/api/v1/`
- Resource-based URLs: `/api/v1/branches`, `/api/v1/repair-orders`, `/api/v1/customers`
- Pagination: cursor-based for lists (`?cursor=xxx&limit=20`)
- Filtering: query params (`?status=repairing&branch_id=xxx`)
- Error format: RFC 7807 Problem Details

### 7. Frontend Architecture

- **Routing**: React Router v6 with lazy-loaded route modules
- **State**: React Query (TanStack Query) for server state, Zustand for UI state
- **UI Library**: Ant Design (good i18n support, comprehensive components, popular in Asia)
- **Forms**: React Hook Form + Zod validation
- **i18n**: react-i18next with namespace-per-feature translation files
- **API Client**: Axios with interceptors for auth token refresh

**Alternatives considered:**
- MUI: Heavier, less native i18n support for Vietnamese. Rejected.
- Tailwind + Headless UI: More flexible but slower to build MVP. Rejected for MVP timeline.

### 8. Photo Upload Flow

```
Frontend                    API                         MinIO
   │                         │                            │
   │ 1. Request presigned URL│                            │
   │────────────────────────▶│                            │
   │                         │ 2. Generate presigned PUT  │
   │                         │───────────────────────────▶│
   │                         │◀───────────────────────────│
   │◀────────────────────────│                            │
   │ 3. Upload directly      │                            │
   │─────────────────────────────────────────────────────▶│
   │                         │                            │
   │ 4. Confirm upload       │                            │
   │────────────────────────▶│ 5. Verify object exists    │
   │                         │───────────────────────────▶│
   │                         │ 6. Save photo record       │
   │◀────────────────────────│                            │
```

- Bucket naming: `tenant-{tenantId}` (one bucket per tenant)
- Object key: `repair-orders/{orderId}/{uuid}.{ext}`
- Max file size: 10MB
- Allowed types: JPEG, PNG, WebP

## Risks / Trade-offs

- **[Single DB for all tenants]** → If one tenant has massive data, it affects all. Mitigation: Add indexes on tenant_id, monitor query performance, plan sharding strategy for Phase 3.
- **[No real-time updates]** → Staff won't see live status changes without refresh. Mitigation: Acceptable for MVP; add SignalR in Phase 2.
- **[OTP without SMS provider in MVP]** → Customer auth needs an SMS/OTP provider. Mitigation: Use a mock OTP service in dev (always accept "123456"), integrate real provider (Twilio/local) before production.
- **[MinIO single instance]** → No redundancy for photos. Mitigation: Docker volume backup strategy; plan MinIO cluster for production.
- **[Ant Design bundle size]** → Large initial bundle. Mitigation: Tree-shaking + lazy loading routes keeps initial load acceptable.
