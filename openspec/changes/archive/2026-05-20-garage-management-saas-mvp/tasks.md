## 1. Project Scaffold & Docker Setup

- [x] 1.1 Create solution structure: GarageManagement.sln with Domain, Application, Infrastructure, API projects
- [x] 1.2 Create React frontend project with Vite, React Router, Ant Design, react-i18next, Zustand, TanStack Query, Axios
- [x] 1.3 Create Docker Compose file with services: api, postgres, minio, frontend (nginx)
- [x] 1.4 Create nginx configuration for frontend serving and API proxy
- [x] 1.5 Create .env.example with all required environment variables
- [x] 1.6 Verify `docker compose up` starts all services successfully ← (verify: all 4 services healthy, API responds on /health)

## 2. Multi-Tenancy Foundation

- [x] 2.1 Create Domain entities: Tenant, Branch with base entity (Id, TenantId, CreatedAt, UpdatedAt)
- [x] 2.2 Create ITenantContext interface and TenantContext implementation (resolves tenant_id from JWT claims)
- [x] 2.3 Configure EF Core DbContext with global query filter for tenant_id on all entities
- [x] 2.4 Create initial migration with Tenants and Branches tables
- [x] 2.5 Create Tenant API endpoints: POST /api/v1/tenants (register), GET /api/v1/tenants/current, PUT /api/v1/tenants/current (update branding)
- [x] 2.6 Create Branch API endpoints: CRUD at /api/v1/branches ← (verify: tenant isolation works — cross-tenant access returns 404, branch CRUD scoped to tenant)

## 3. Authentication & Authorization

- [x] 3.1 Create User entity with email, phone, password_hash, role, branch_id, is_active
- [x] 3.2 Create RefreshToken entity and migration
- [x] 3.3 Implement password hashing service (BCrypt)
- [x] 3.4 Implement JWT token generation with claims: sub, tenant_id, branch_id, role, permissions
- [x] 3.5 Implement staff login endpoint: POST /api/v1/auth/login (email + password → tokens)
- [x] 3.6 Implement token refresh endpoint: POST /api/v1/auth/refresh with rotation and revocation
- [x] 3.7 Implement OTP service (mock: always accept "123456" in dev) with request/verify endpoints
- [x] 3.8 Create permission matrix and authorization middleware/policy handlers for 6 roles
- [x] 3.9 Create User management endpoints: CRUD at /api/v1/users (SuperAdmin/BranchManager only) ← (verify: login flow works end-to-end, role-based access enforced, refresh token rotation works)

## 4. Customer & Vehicle Registry

- [x] 4.1 Create Customer entity and migration (full_name, phone, email, address, notes, tenant_id)
- [x] 4.2 Create Vehicle entity and migration (plate_number, make, model, year, vin, color, notes, customer_id, tenant_id)
- [x] 4.3 Create Customer API endpoints: CRUD + search by phone at /api/v1/customers
- [x] 4.4 Create Vehicle API endpoints: CRUD + search by plate + list by customer at /api/v1/vehicles
- [x] 4.5 Implement unique plate_number constraint per tenant (409 on duplicate) ← (verify: customer shared across branches, vehicle plate uniqueness enforced, search works)

## 5. Repair Order Workflow

- [x] 5.1 Create RepairOrder entity with status enum (8 states + Cancelled)
- [x] 5.2 Create RepairOrderItem entity (type: part/labor, part_id, description, quantity, unit_price, total_price)
- [x] 5.3 Create RepairOrderStatusHistory entity (from_status, to_status, changed_by, changed_at, notes)
- [x] 5.4 Create RepairOrderAssignment entity (technician_id, assigned_at)
- [x] 5.5 Create migration for all repair order tables
- [x] 5.6 Implement state machine in domain layer with valid transitions and role-based transition rules
- [x] 5.7 Create RepairOrder API: POST /api/v1/repair-orders (create with status=Received)
- [x] 5.8 Create state transition endpoint: POST /api/v1/repair-orders/{id}/transition (with target status + notes)
- [x] 5.9 Create line items endpoints: CRUD at /api/v1/repair-orders/{id}/items (with inventory auto-deduct/restore)
- [x] 5.10 Create assignment endpoint: POST /api/v1/repair-orders/{id}/assignments
- [x] 5.11 Create listing endpoint with filters: GET /api/v1/repair-orders?status=&branch_id=&date_from=&date_to=
- [x] 5.12 Create vehicle history endpoint: GET /api/v1/vehicles/{id}/repair-history ← (verify: state machine enforces valid transitions only, line items auto-deduct inventory, full workflow Received→Completed works)

## 6. Inventory Management

- [x] 6.1 Create Part entity (code, name, unit, default_price, low_stock_threshold, tenant_id)
- [x] 6.2 Create StockTransaction entity (part_id, branch_id, type[in/out], quantity, reference_type, reference_id, created_by)
- [x] 6.3 Create BranchStock entity or computed view (part_id, branch_id, quantity)
- [x] 6.4 Create migration for inventory tables
- [x] 6.5 Create Part API endpoints: CRUD at /api/v1/parts (unique code per tenant)
- [x] 6.6 Create stock transaction endpoints: POST /api/v1/stock-transactions (manual in/out)
- [x] 6.7 Create branch stock view endpoint: GET /api/v1/branches/{id}/stock
- [x] 6.8 Create low-stock alert endpoint: GET /api/v1/branches/{id}/stock/low
- [x] 6.9 Implement insufficient stock validation (422 when deducting more than available) ← (verify: stock in/out updates branch quantity, low-stock alert triggers correctly, insufficient stock rejected)

## 7. Billing & Payments

- [x] 7.1 Create Invoice entity (invoice_number, repair_order_id, total_amount, status[draft/issued/paid/partial], issued_at)
- [x] 7.2 Create Payment entity (invoice_id, amount, payment_method, paid_at, notes)
- [x] 7.3 Create migration for billing tables
- [x] 7.4 Create invoice endpoints: POST /api/v1/invoices (generate from repair order), PUT status transitions
- [x] 7.5 Create payment endpoints: POST /api/v1/invoices/{id}/payments (with overpayment validation)
- [x] 7.6 Create customer debt endpoint: GET /api/v1/customers/{id}/balance
- [x] 7.7 Create debt report endpoint: GET /api/v1/reports/debts (customers with outstanding balance)
- [x] 7.8 Create print-friendly invoice view: GET /api/v1/invoices/{id}/print (HTML formatted for A4) ← (verify: invoice generated from order items, partial payments tracked, debt calculation correct, print view renders)

## 8. Photo Upload (MinIO)

- [x] 8.1 Create Photo entity (repair_order_id, bucket, object_key, original_filename, type[before/after/inspection], uploaded_by)
- [x] 8.2 Create migration for photos table
- [x] 8.3 Implement MinIO service: presigned PUT URL generation, object existence check, presigned GET URL
- [x] 8.4 Create upload URL endpoint: POST /api/v1/photos/upload-url (validates file size/type, returns presigned URL)
- [x] 8.5 Create upload confirmation endpoint: POST /api/v1/photos/confirm (verifies object in MinIO, creates record)
- [x] 8.6 Create photo listing endpoint: GET /api/v1/repair-orders/{id}/photos (returns presigned view URLs)
- [x] 8.7 Implement auto-create tenant bucket on first upload ← (verify: presigned upload flow works end-to-end, file constraints enforced, photos linked to repair orders)

## 9. Internationalization (i18n)

- [x] 9.1 Configure react-i18next with namespace-per-feature structure
- [x] 9.2 Create Vietnamese translation files for all features (common, auth, customers, vehicles, repairs, inventory, billing)
- [x] 9.3 Create English translation files for all features
- [x] 9.4 Create language switcher component with localStorage persistence
- [x] 9.5 Implement API error message localization via Accept-Language header ← (verify: language switch works, all UI text translated, API errors localized)

## 10. Frontend Core Implementation

- [x] 10.1 Set up routing structure with lazy-loaded feature modules and auth guards
- [x] 10.2 Implement Axios API client with JWT interceptor (auto-refresh on 401)
- [x] 10.3 Create login page (staff email+password form) with tenant branding
- [x] 10.4 Create main layout with sidebar navigation (role-based menu items)
- [x] 10.5 Create Branch management pages (list, create, edit)
- [x] 10.6 Create User management pages (list, create, edit with role/branch assignment)
- [x] 10.7 Create Customer pages (list with search, create, edit, detail with vehicles)
- [x] 10.8 Create Vehicle pages (list with search, create, edit, repair history view)
- [x] 10.9 Create Repair Order pages (list with filters, create wizard, detail with state transitions)
- [x] 10.10 Create Repair Order detail: line items management (add part/labor, remove)
- [x] 10.11 Create Repair Order detail: photo upload section (before/after/inspection)
- [x] 10.12 Create Repair Order detail: technician assignment
- [x] 10.13 Create Inventory pages (parts catalog CRUD, stock transactions, branch stock view, low-stock alerts)
- [x] 10.14 Create Billing pages (invoice generation, payment recording, debt list)
- [x] 10.15 Create Invoice print view (A4 formatted with tenant branding) ← (verify: all pages render correctly, navigation works per role, forms submit successfully, responsive on mobile)

## 11. Integration & Final Verification

- [x] 11.1 Add EF Core auto-migration on API startup
- [x] 11.2 Add MinIO health check and bucket auto-creation on startup
- [x] 11.3 Create seed data script (default tenant, admin user, sample data for development)
- [x] 11.4 Verify docker compose up starts cleanly with all services healthy
- [x] 11.5 Verify complete repair order workflow end-to-end (create → complete → invoice → payment)
- [x] 11.6 Verify multi-tenant isolation (create 2 tenants, confirm data separation) ← (verify: full stack works end-to-end, docker deployment clean, multi-tenant isolation confirmed)
