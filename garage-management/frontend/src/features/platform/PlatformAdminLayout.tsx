import { Layout, Menu } from 'antd';
import { Outlet, useNavigate, useLocation } from 'react-router-dom';
import {
  DashboardOutlined,
  TeamOutlined,
  CrownOutlined,
  DollarOutlined,
  BarChartOutlined,
} from '@ant-design/icons';

const { Sider, Content } = Layout;

const menuItems = [
  { key: '/platform-admin', icon: <DashboardOutlined />, label: 'Dashboard' },
  { key: '/platform-admin/tenants', icon: <TeamOutlined />, label: 'Tenants' },
  { key: '/platform-admin/plans', icon: <CrownOutlined />, label: 'Subscription Plans' },
  { key: '/platform-admin/billing', icon: <DollarOutlined />, label: 'Billing' },
  { key: '/platform-admin/usage', icon: <BarChartOutlined />, label: 'Usage Overview' },
];

export default function PlatformAdminLayout() {
  const navigate = useNavigate();
  const location = useLocation();

  const selectedKey = menuItems
    .slice()
    .reverse()
    .find((item) => location.pathname.startsWith(item.key))?.key || '/platform-admin';

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Sider width={220} style={{ background: '#001529' }}>
        <div style={{
          height: 64,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          color: 'white',
          fontSize: 16,
          fontWeight: 'bold',
        }}>
          Platform Admin
        </div>
        <Menu
          theme="dark"
          mode="inline"
          selectedKeys={[selectedKey]}
          items={menuItems.map((item) => ({
            key: item.key,
            icon: item.icon,
            label: item.label,
            onClick: () => navigate(item.key),
          }))}
        />
      </Sider>
      <Layout>
        <Content style={{ margin: '24px 16px', padding: 24, background: '#fff', minHeight: 280 }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  );
}
