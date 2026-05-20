import { useState } from 'react';
import { Layout, Menu, Button, Dropdown, Space, Select } from 'antd';
import { Outlet, useNavigate, useLocation } from 'react-router-dom';
import {
  BranchesOutlined,
  TeamOutlined,
  UserOutlined,
  CarOutlined,
  ToolOutlined,
  ShoppingOutlined,
  DollarOutlined,
  LogoutOutlined,
  MenuFoldOutlined,
  MenuUnfoldOutlined,
  GlobalOutlined,
  DashboardOutlined,
  CalendarOutlined,
  BarChartOutlined,
  WechatOutlined,
  BellOutlined,
  CreditCardOutlined,
  CrownOutlined,
} from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { useAuthStore } from '../store/authStore';

const { Header, Sider, Content } = Layout;

const ROLE_MENU_ACCESS: Record<string, string[]> = {
  SuperAdmin: [
    'dashboard', 'branches', 'users', 'customers', 'vehicles', 'repairs',
    'inventory', 'billing', 'appointments', 'appointment-slots',
    'reports', 'zalo', 'maintenance-rules', 'payment-plans', 'subscription',
  ],
  BranchManager: [
    'dashboard', 'users', 'customers', 'vehicles', 'repairs',
    'inventory', 'billing', 'appointments', 'appointment-slots',
    'reports', 'payment-plans',
  ],
  Receptionist: ['customers', 'vehicles', 'repairs', 'appointments'],
  Technician: ['repairs'],
  Accountant: ['billing', 'repairs', 'payment-plans', 'reports'],
  Customer: [],
  PlatformAdmin: [],
};

export default function MainLayout() {
  const [collapsed, setCollapsed] = useState(false);
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const { user, tenant, logout } = useAuthStore();

  const role = user?.role || 'Receptionist';
  const allowedMenus = ROLE_MENU_ACCESS[role] || [];

  const menuItems = [
    { key: 'dashboard', icon: <DashboardOutlined />, label: 'Dashboard', path: '/dashboard' },
    { key: 'branches', icon: <BranchesOutlined />, label: t('branch'), path: '/branches' },
    { key: 'users', icon: <TeamOutlined />, label: t('management'), path: '/users' },
    { key: 'customers', icon: <UserOutlined />, label: t('customers', { ns: 'customers' }), path: '/customers' },
    { key: 'vehicles', icon: <CarOutlined />, label: t('title', { ns: 'vehicles' }), path: '/vehicles' },
    { key: 'repairs', icon: <ToolOutlined />, label: t('title', { ns: 'repairs' }), path: '/repairs' },
    { key: 'appointments', icon: <CalendarOutlined />, label: 'Appointments', path: '/appointments' },
    { key: 'appointment-slots', icon: <CalendarOutlined />, label: 'Appointment Slots', path: '/appointment-slots' },
    { key: 'inventory', icon: <ShoppingOutlined />, label: t('title', { ns: 'inventory' }), path: '/inventory' },
    { key: 'billing', icon: <DollarOutlined />, label: t('title', { ns: 'billing' }), path: '/billing' },
    { key: 'payment-plans', icon: <CreditCardOutlined />, label: 'Payment Plans', path: '/payment-plans' },
    {
      key: 'reports',
      icon: <BarChartOutlined />,
      label: 'Reports',
      path: '/reports/revenue',
      children: [
        { key: 'reports/revenue', label: 'Revenue', path: '/reports/revenue' },
        { key: 'reports/technician-kpi', label: 'Technician KPI', path: '/reports/technician-kpi' },
        { key: 'reports/inventory', label: 'Inventory', path: '/reports/inventory' },
        { key: 'reports/customers', label: 'Customers', path: '/reports/customers' },
        { key: 'reports/debt-aging', label: 'Debt Aging', path: '/reports/debt-aging' },
      ],
    },
    { key: 'zalo', icon: <WechatOutlined />, label: 'Zalo OA', path: '/zalo' },
    { key: 'maintenance-rules', icon: <BellOutlined />, label: 'Maintenance Rules', path: '/maintenance-rules' },
    { key: 'subscription', icon: <CrownOutlined />, label: 'Subscription', path: '/subscription' },
  ].filter((item) => allowedMenus.includes(item.key));

  const selectedKey = (() => {
    const path = location.pathname;
    // Check sub-paths first (reports/*)
    for (const item of menuItems) {
      if (item.children) {
        const child = item.children.find((c) => path.startsWith(c.path));
        if (child) return child.key;
      }
    }
    return menuItems.find((item) => path.startsWith(item.path))?.key || '';
  })();

  const openKeys = menuItems
    .filter((item) => item.children?.some((c) => location.pathname.startsWith(c.path)))
    .map((item) => item.key);

  const handleLanguageChange = (lang: string) => {
    i18n.changeLanguage(lang);
    localStorage.setItem('language', lang);
  };

  const userMenuItems = [
    {
      key: 'logout',
      icon: <LogoutOutlined />,
      label: t('logout'),
      onClick: () => logout().then(() => navigate('/login')),
    },
  ];

  const buildMenuItems = (items: typeof menuItems) =>
    items.map((item) => ({
      key: item.key,
      icon: item.icon,
      label: item.label,
      onClick: item.children ? undefined : () => navigate(item.path),
      children: item.children?.map((child) => ({
        key: child.key,
        label: child.label,
        onClick: () => navigate(child.path),
      })),
    }));

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Sider
        trigger={null}
        collapsible
        collapsed={collapsed}
        style={{ background: '#001529' }}
        width={220}
      >
        <div style={{
          height: 64,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          color: 'white',
          fontSize: collapsed ? 14 : 18,
          fontWeight: 'bold',
          padding: '0 16px',
          overflow: 'hidden',
          whiteSpace: 'nowrap',
        }}>
          {collapsed ? 'GM' : (tenant?.name || t('appName'))}
        </div>
        <Menu
          theme="dark"
          mode="inline"
          selectedKeys={[selectedKey]}
          defaultOpenKeys={openKeys}
          items={buildMenuItems(menuItems)}
        />
      </Sider>
      <Layout>
        <Header style={{
          padding: '0 16px',
          background: '#fff',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          boxShadow: '0 1px 4px rgba(0,21,41,.08)',
        }}>
          <Button
            type="text"
            icon={collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
            onClick={() => setCollapsed(!collapsed)}
            style={{ fontSize: 16, width: 64, height: 64 }}
          />
          <Space>
            <Select
              value={i18n.language}
              onChange={handleLanguageChange}
              style={{ width: 130 }}
              prefix={<GlobalOutlined />}
              options={[
                { value: 'vi', label: t('vietnamese') },
                { value: 'en', label: t('english') },
              ]}
            />
            <Dropdown menu={{ items: userMenuItems }} placement="bottomRight">
              <Button type="text" icon={<UserOutlined />}>
                {user?.fullName || user?.email || 'User'}
              </Button>
            </Dropdown>
          </Space>
        </Header>
        <Content style={{ margin: '24px 16px', padding: 24, background: '#fff', minHeight: 280 }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  );
}
