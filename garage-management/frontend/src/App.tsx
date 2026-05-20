import { Suspense, lazy } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { ConfigProvider, Spin } from 'antd';
import viVN from 'antd/locale/vi_VN';
import enUS from 'antd/locale/en_US';
import { useTranslation } from 'react-i18next';
import './i18n';
import { useAuthStore } from './store/authStore';
import MainLayout from './components/MainLayout';

// Auth
const LoginPage = lazy(() => import('./features/auth/LoginPage'));
const RegisterPage = lazy(() => import('./features/auth/RegisterPage'));
const VerifyEmailPage = lazy(() => import('./features/auth/VerifyEmailPage'));

// Staff pages (Phase 1)
const BranchesPage = lazy(() => import('./features/branches/BranchesPage'));
const UsersPage = lazy(() => import('./features/users/UsersPage'));
const CustomersPage = lazy(() => import('./features/customers/CustomersPage'));
const CustomerDetailPage = lazy(() => import('./features/customers/CustomerDetailPage'));
const VehiclesPage = lazy(() => import('./features/vehicles/VehiclesPage'));
const VehicleDetailPage = lazy(() => import('./features/vehicles/VehicleDetailPage'));
const RepairOrdersPage = lazy(() => import('./features/repairs/RepairOrdersPage'));
const RepairOrderDetailPage = lazy(() => import('./features/repairs/RepairOrderDetailPage'));
const InventoryPage = lazy(() => import('./features/inventory/InventoryPage'));
const BillingPage = lazy(() => import('./features/billing/BillingPage'));

// Phase 2 staff pages
const AppointmentsPage = lazy(() => import('./features/appointments/AppointmentsPage'));
const AppointmentSlotsPage = lazy(() => import('./features/appointments/AppointmentSlotsPage'));
const DashboardPage = lazy(() => import('./features/reports/DashboardPage'));
const RevenueReportPage = lazy(() => import('./features/reports/RevenueReportPage'));
const TechnicianKpiPage = lazy(() => import('./features/reports/TechnicianKpiPage'));
const InventoryReportPage = lazy(() => import('./features/reports/InventoryReportPage'));
const CustomerReportPage = lazy(() => import('./features/reports/CustomerReportPage'));
const DebtAgingReportPage = lazy(() => import('./features/reports/DebtAgingReportPage'));
const ZaloSettingsPage = lazy(() => import('./features/zalo/ZaloSettingsPage'));
const MaintenanceRulesPage = lazy(() => import('./features/zalo/MaintenanceRulesPage'));
const ReminderLogsPage = lazy(() => import('./features/zalo/ReminderLogsPage'));
const PaymentPlansPage = lazy(() => import('./features/debt/PaymentPlansPage'));
const SubscriptionPage = lazy(() => import('./features/subscription/SubscriptionPage'));

// Customer portal
const CustomerLayout = lazy(() => import('./portal/layout/CustomerLayout'));
const PortalVehiclesPage = lazy(() => import('./portal/vehicles/PortalVehiclesPage'));
const PortalVehicleDetailPage = lazy(() => import('./portal/vehicles/PortalVehicleDetailPage'));
const PortalOrdersPage = lazy(() => import('./portal/orders/PortalOrdersPage'));
const PortalOrderDetailPage = lazy(() => import('./portal/orders/PortalOrderDetailPage'));
const PortalInvoicesPage = lazy(() => import('./portal/invoices/PortalInvoicesPage'));
const PortalAppointmentsPage = lazy(() => import('./portal/appointments/PortalAppointmentsPage'));

// Platform admin
const PlatformAdminLayout = lazy(() => import('./features/platform/PlatformAdminLayout'));
const PlatformDashboardPage = lazy(() => import('./features/platform/PlatformDashboardPage'));
const TenantManagementPage = lazy(() => import('./features/platform/TenantManagementPage'));
const SubscriptionPlansPage = lazy(() => import('./features/platform/SubscriptionPlansPage'));
const PlatformBillingPage = lazy(() => import('./features/platform/PlatformBillingPage'));
const UsageOverviewPage = lazy(() => import('./features/platform/UsageOverviewPage'));

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      staleTime: 30000,
    },
  },
});

const Loader = (
  <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: '100vh' }}>
    <Spin size="large" />
  </div>
);

function AuthGuard({ children }: { children: React.ReactNode }) {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  if (!isAuthenticated) return <Navigate to="/login" replace />;
  return <>{children}</>;
}

function CustomerGuard({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, user } = useAuthStore();
  if (!isAuthenticated) return <Navigate to="/login" replace />;
  if (user?.role !== 'Customer') return <Navigate to="/" replace />;
  return <>{children}</>;
}

function PlatformAdminGuard({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, user } = useAuthStore();
  if (!isAuthenticated) return <Navigate to="/login" replace />;
  if (user?.role !== 'PlatformAdmin') return <Navigate to="/" replace />;
  return <>{children}</>;
}

function RoleRedirect() {
  const user = useAuthStore((s) => s.user);
  if (user?.role === 'Customer') return <Navigate to="/portal" replace />;
  if (user?.role === 'PlatformAdmin') return <Navigate to="/platform-admin" replace />;
  return <Navigate to="/dashboard" replace />;
}

function App() {
  const { i18n } = useTranslation();
  const locale = i18n.language === 'vi' ? viVN : enUS;

  return (
    <QueryClientProvider client={queryClient}>
      <ConfigProvider locale={locale}>
        <BrowserRouter>
          <Suspense fallback={Loader}>
            <Routes>
              {/* Public routes */}
              <Route path="/login" element={<LoginPage />} />
              <Route path="/register" element={<RegisterPage />} />
              <Route path="/verify-email" element={<VerifyEmailPage />} />

              {/* Customer portal */}
              <Route
                path="/portal"
                element={
                  <CustomerGuard>
                    <CustomerLayout />
                  </CustomerGuard>
                }
              >
                <Route index element={<Navigate to="/portal/vehicles" replace />} />
                <Route path="vehicles" element={<PortalVehiclesPage />} />
                <Route path="vehicles/:id" element={<PortalVehicleDetailPage />} />
                <Route path="orders" element={<PortalOrdersPage />} />
                <Route path="orders/:id" element={<PortalOrderDetailPage />} />
                <Route path="invoices" element={<PortalInvoicesPage />} />
                <Route path="appointments" element={<PortalAppointmentsPage />} />
              </Route>

              {/* Platform admin */}
              <Route
                path="/platform-admin"
                element={
                  <PlatformAdminGuard>
                    <PlatformAdminLayout />
                  </PlatformAdminGuard>
                }
              >
                <Route index element={<PlatformDashboardPage />} />
                <Route path="tenants" element={<TenantManagementPage />} />
                <Route path="plans" element={<SubscriptionPlansPage />} />
                <Route path="billing" element={<PlatformBillingPage />} />
                <Route path="usage" element={<UsageOverviewPage />} />
              </Route>

              {/* Staff routes */}
              <Route
                path="/"
                element={
                  <AuthGuard>
                    <MainLayout />
                  </AuthGuard>
                }
              >
                <Route index element={<RoleRedirect />} />
                <Route path="dashboard" element={<DashboardPage />} />
                <Route path="branches" element={<BranchesPage />} />
                <Route path="users" element={<UsersPage />} />
                <Route path="customers" element={<CustomersPage />} />
                <Route path="customers/:id" element={<CustomerDetailPage />} />
                <Route path="vehicles" element={<VehiclesPage />} />
                <Route path="vehicles/:id" element={<VehicleDetailPage />} />
                <Route path="vehicles/:vehicleId/reminders" element={<ReminderLogsPage />} />
                <Route path="repairs" element={<RepairOrdersPage />} />
                <Route path="repairs/:id" element={<RepairOrderDetailPage />} />
                <Route path="inventory" element={<InventoryPage />} />
                <Route path="billing" element={<BillingPage />} />
                <Route path="appointments" element={<AppointmentsPage />} />
                <Route path="appointment-slots" element={<AppointmentSlotsPage />} />
                <Route path="reports/revenue" element={<RevenueReportPage />} />
                <Route path="reports/technician-kpi" element={<TechnicianKpiPage />} />
                <Route path="reports/inventory" element={<InventoryReportPage />} />
                <Route path="reports/customers" element={<CustomerReportPage />} />
                <Route path="reports/debt-aging" element={<DebtAgingReportPage />} />
                <Route path="zalo" element={<ZaloSettingsPage />} />
                <Route path="maintenance-rules" element={<MaintenanceRulesPage />} />
                <Route path="payment-plans" element={<PaymentPlansPage />} />
                <Route path="subscription" element={<SubscriptionPage />} />
              </Route>
            </Routes>
          </Suspense>
        </BrowserRouter>
      </ConfigProvider>
    </QueryClientProvider>
  );
}

export default App;
