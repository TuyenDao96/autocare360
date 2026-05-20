# Hệ thống Routing theo Role

## Tổng quan kiến trúc

Hệ thống sử dụng React Router v6 với mô hình routing dựa trên role (vai trò). Mỗi role được điều hướng đến một layout và tập hợp trang riêng biệt. Toàn bộ logic phân quyền routing nằm trong `frontend/src/App.tsx`.

Có 3 khu vực chính trong ứng dụng:

| Khu vực | Base path | Layout | Dành cho |
|---|---|---|---|
| Staff Portal | `/` | `MainLayout` | SuperAdmin, BranchManager, Receptionist, Technician, Accountant |
| Customer Portal | `/portal` | `CustomerLayout` | Customer |
| Platform Admin | `/platform-admin` | `PlatformAdminLayout` | PlatformAdmin |

---

## Enum UserRole (Backend)

Định nghĩa tại `src/GarageManagement.Domain/Enums/UserRole.cs`:

```csharp
public enum UserRole
{
    SuperAdmin    = 0,
    BranchManager = 1,
    Receptionist  = 2,
    Technician    = 3,
    Accountant    = 4,
    Customer      = 5,
    PlatformAdmin = 6
}
```

---

## Auth Guards

Ba guard component bảo vệ các khu vực routing:

### AuthGuard
Bảo vệ toàn bộ Staff Portal (`/`). Yêu cầu người dùng đã đăng nhập. Nếu chưa đăng nhập, chuyển hướng về `/login`.

```
Chưa đăng nhập → /login
Đã đăng nhập   → cho phép vào
```

### CustomerGuard
Bảo vệ Customer Portal (`/portal`). Yêu cầu đăng nhập VÀ role phải là `Customer`. Nếu đã đăng nhập nhưng không phải Customer, chuyển hướng về `/` (Staff Portal).

```
Chưa đăng nhập          → /login
Đăng nhập, không phải Customer → /
Đăng nhập, role Customer       → cho phép vào
```

### PlatformAdminGuard
Bảo vệ Platform Admin (`/platform-admin`). Yêu cầu đăng nhập VÀ role phải là `PlatformAdmin`.

```
Chưa đăng nhập               → /login
Đăng nhập, không phải PlatformAdmin → /
Đăng nhập, role PlatformAdmin        → cho phép vào
```

---

## RoleRedirect — Logic điều hướng sau đăng nhập

Khi người dùng truy cập `/` (root), component `RoleRedirect` xác định trang đích dựa trên role:

```
Customer      → /portal
PlatformAdmin → /platform-admin
Tất cả role còn lại → /dashboard
```

---

## Luồng đăng nhập

### Staff (email + password)
1. Người dùng nhập email/password tại `/login`
2. API `/auth/login` trả về JWT access token
3. Frontend decode JWT để lấy `role`, `tenant_id`, `branch_id`
4. Gọi `/tenants/current` để load thông tin tenant
5. `RoleRedirect` điều hướng đến trang phù hợp với role

### Customer (OTP qua số điện thoại)
1. Người dùng nhập số điện thoại, nhận OTP
2. API `/auth/otp/verify` trả về JWT access token
3. Frontend decode JWT, xác nhận role = `Customer`
4. `RoleRedirect` điều hướng đến `/portal`

---

## Chi tiết từng Role

### PlatformAdmin

**Layout:** `PlatformAdminLayout` — sidebar tối (dark), tiêu đề "Platform Admin"

**Guard:** `PlatformAdminGuard`

**Điều hướng sau đăng nhập:** `/platform-admin`

**Các trang có thể truy cập:**

| Route | Trang |
|---|---|
| `/platform-admin` | Dashboard tổng quan platform |
| `/platform-admin/tenants` | Quản lý Tenants (garage) |
| `/platform-admin/plans` | Quản lý gói Subscription |
| `/platform-admin/billing` | Billing platform |
| `/platform-admin/usage` | Thống kê sử dụng |

**Menu items:**
- Dashboard
- Tenants
- Subscription Plans
- Billing
- Usage Overview

**Lưu ý:** PlatformAdmin không có quyền vào Staff Portal hay Customer Portal. Tài khoản này thuộc tenant đặc biệt có slug `platform`.

---

### SuperAdmin

**Layout:** `MainLayout` — sidebar tối, hiển thị tên tenant

**Guard:** `AuthGuard`

**Điều hướng sau đăng nhập:** `/dashboard`

**Các trang có thể truy cập (toàn bộ Staff Portal):**

| Route | Trang |
|---|---|
| `/dashboard` | Dashboard & báo cáo tổng quan |
| `/branches` | Quản lý chi nhánh |
| `/users` | Quản lý nhân viên |
| `/customers` | Quản lý khách hàng |
| `/customers/:id` | Chi tiết khách hàng |
| `/vehicles` | Quản lý xe |
| `/vehicles/:id` | Chi tiết xe |
| `/vehicles/:vehicleId/reminders` | Lịch sử nhắc bảo dưỡng |
| `/repairs` | Lệnh sửa chữa |
| `/repairs/:id` | Chi tiết lệnh sửa chữa |
| `/inventory` | Kho phụ tùng |
| `/billing` | Hóa đơn & thanh toán |
| `/appointments` | Lịch hẹn |
| `/appointment-slots` | Cấu hình khung giờ hẹn |
| `/reports/revenue` | Báo cáo doanh thu |
| `/reports/technician-kpi` | KPI kỹ thuật viên |
| `/reports/inventory` | Báo cáo kho |
| `/reports/customers` | Báo cáo khách hàng |
| `/reports/debt-aging` | Báo cáo công nợ |
| `/zalo` | Cài đặt Zalo OA |
| `/maintenance-rules` | Quy tắc nhắc bảo dưỡng |
| `/payment-plans` | Kế hoạch trả góp |
| `/subscription` | Quản lý gói dịch vụ |

**Menu items:** Dashboard, Chi nhánh, Quản lý nhân viên, Khách hàng, Xe, Sửa chữa, Lịch hẹn, Khung giờ hẹn, Kho, Hóa đơn, Payment Plans, Reports (submenu), Zalo OA, Maintenance Rules, Subscription

---

### BranchManager

**Layout:** `MainLayout`

**Guard:** `AuthGuard`

**Điều hướng sau đăng nhập:** `/dashboard`

**Các trang có thể truy cập:**

| Route | Trang |
|---|---|
| `/dashboard` | Dashboard |
| `/users` | Quản lý nhân viên chi nhánh |
| `/customers` | Quản lý khách hàng |
| `/customers/:id` | Chi tiết khách hàng |
| `/vehicles` | Quản lý xe |
| `/vehicles/:id` | Chi tiết xe |
| `/repairs` | Lệnh sửa chữa |
| `/repairs/:id` | Chi tiết lệnh sửa chữa |
| `/inventory` | Kho phụ tùng |
| `/billing` | Hóa đơn |
| `/appointments` | Lịch hẹn |
| `/appointment-slots` | Cấu hình khung giờ hẹn |
| `/reports/*` | Tất cả báo cáo |
| `/payment-plans` | Kế hoạch trả góp |

**Khác biệt so với SuperAdmin:** Không có quyền quản lý chi nhánh (`/branches`), không có Zalo OA, không có Maintenance Rules, không có Subscription.

---

### Receptionist

**Layout:** `MainLayout`

**Guard:** `AuthGuard`

**Điều hướng sau đăng nhập:** `/dashboard` (nhưng không có menu Dashboard — sẽ thấy trang trống hoặc redirect)

**Các trang có thể truy cập:**

| Route | Trang |
|---|---|
| `/customers` | Quản lý khách hàng |
| `/customers/:id` | Chi tiết khách hàng |
| `/vehicles` | Quản lý xe |
| `/vehicles/:id` | Chi tiết xe |
| `/repairs` | Lệnh sửa chữa |
| `/repairs/:id` | Chi tiết lệnh sửa chữa |
| `/appointments` | Lịch hẹn |

**Menu items:** Khách hàng, Xe, Sửa chữa, Lịch hẹn

---

### Technician

**Layout:** `MainLayout`

**Guard:** `AuthGuard`

**Điều hướng sau đăng nhập:** `/dashboard` (không có menu Dashboard)

**Các trang có thể truy cập:**

| Route | Trang |
|---|---|
| `/repairs` | Lệnh sửa chữa |
| `/repairs/:id` | Chi tiết lệnh sửa chữa |

**Menu items:** Sửa chữa

**Lưu ý:** Technician chỉ thấy và làm việc với lệnh sửa chữa. Đây là role có quyền hạn hẹp nhất trong Staff Portal.

---

### Accountant

**Layout:** `MainLayout`

**Guard:** `AuthGuard`

**Điều hướng sau đăng nhập:** `/dashboard` (không có menu Dashboard)

**Các trang có thể truy cập:**

| Route | Trang |
|---|---|
| `/billing` | Hóa đơn & thanh toán |
| `/repairs` | Lệnh sửa chữa (xem) |
| `/repairs/:id` | Chi tiết lệnh sửa chữa |
| `/payment-plans` | Kế hoạch trả góp |
| `/reports/*` | Tất cả báo cáo |

**Menu items:** Hóa đơn, Sửa chữa, Payment Plans, Reports (submenu)

---

### Customer

**Layout:** `CustomerLayout` — sidebar sáng (light), tiêu đề tên garage + "Customer Portal"

**Guard:** `CustomerGuard`

**Điều hướng sau đăng nhập:** `/portal` → tự động redirect đến `/portal/vehicles`

**Phương thức đăng nhập:** OTP qua số điện thoại (không dùng email/password)

**Các trang có thể truy cập:**

| Route | Trang |
|---|---|
| `/portal/vehicles` | Danh sách xe của tôi |
| `/portal/vehicles/:id` | Chi tiết xe |
| `/portal/orders` | Lịch sử sửa chữa |
| `/portal/orders/:id` | Chi tiết lệnh sửa chữa |
| `/portal/invoices` | Hóa đơn của tôi |
| `/portal/appointments` | Đặt lịch hẹn |

**Menu items:** My Vehicles, My Orders, My Invoices, Book Appointment

**Lưu ý:** Customer hoàn toàn tách biệt với Staff Portal. Nếu Customer cố truy cập `/`, `CustomerGuard` sẽ chặn và redirect về `/login`.

---

## Bảng tổng hợp quyền truy cập menu

| Menu Item | SuperAdmin | BranchManager | Receptionist | Technician | Accountant |
|---|:---:|:---:|:---:|:---:|:---:|
| Dashboard | v | v | - | - | - |
| Chi nhánh | v | - | - | - | - |
| Nhân viên | v | v | - | - | - |
| Khách hàng | v | v | v | - | - |
| Xe | v | v | v | - | - |
| Sửa chữa | v | v | v | v | v |
| Lịch hẹn | v | v | v | - | - |
| Khung giờ hẹn | v | v | - | - | - |
| Kho | v | v | - | - | - |
| Hóa đơn | v | v | - | - | v |
| Payment Plans | v | v | - | - | v |
| Reports | v | v | - | - | v |
| Zalo OA | v | - | - | - | - |
| Maintenance Rules | v | - | - | - | - |
| Subscription | v | - | - | - | - |

---

## Sơ đồ luồng routing

```
Truy cập ứng dụng
       |
       v
  Đã đăng nhập?
  /           \
Không          Có
  |             |
  v             v
/login      RoleRedirect
              /    |    \
    Customer /     |     \ PlatformAdmin
            /      |      \
           v       v       v
        /portal /dashboard /platform-admin
    (CustomerLayout) (MainLayout) (PlatformAdminLayout)
```

---

## Tài khoản demo

### Demo Tenant (tự động seed khi khởi động lần đầu)

| Role | Email | Password | Redirect sau login |
|---|---|---|---|
| SuperAdmin | `admin@demo-garage.com` | `Admin@123` | `/dashboard` |

Tenant demo: **Demo Garage** (slug: `demo-garage`)

### Platform Admin

| Role | Email | Password | Redirect sau login |
|---|---|---|---|
| PlatformAdmin | `admin@platform.local` *(hoặc theo config)* | `Admin@123456` *(hoặc theo config)* | `/platform-admin` |

Email và password của PlatformAdmin được cấu hình qua `appsettings.json` hoặc biến môi trường:
```json
{
  "PlatformAdmin": {
    "Email": "admin@platform.local",
    "Password": "Admin@123456"
  }
}
```

### Customer (đăng nhập bằng OTP)
Customer đăng nhập qua số điện thoại. Không có tài khoản demo mặc định — cần tạo customer record trong hệ thống trước.

---

## Các file liên quan

| File | Mô tả |
|---|---|
| `frontend/src/App.tsx` | Định nghĩa toàn bộ routes, guards, RoleRedirect |
| `frontend/src/components/MainLayout.tsx` | Layout Staff Portal, ROLE_MENU_ACCESS map |
| `frontend/src/portal/layout/CustomerLayout.tsx` | Layout Customer Portal |
| `frontend/src/features/platform/PlatformAdminLayout.tsx` | Layout Platform Admin |
| `frontend/src/store/authStore.ts` | Auth state, login/logout logic, JWT decode |
| `src/GarageManagement.Domain/Enums/UserRole.cs` | Enum UserRole (backend) |
| `src/GarageManagement.API/Middleware/SeedData.cs` | Seed dữ liệu demo và platform admin |
