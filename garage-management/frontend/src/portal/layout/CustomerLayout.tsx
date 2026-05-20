import { Layout, Menu, Typography } from 'antd';
import { CarOutlined, FileTextOutlined, CalendarOutlined, LogoutOutlined, ShoppingOutlined } from '@ant-design/icons';
import { Outlet, useNavigate, useLocation } from 'react-router-dom';
import { useAuthStore } from '../../store/authStore';

const { Sider, Content } = Layout;
const { Title } = Typography;

export default function CustomerLayout() {
  const navigate = useNavigate();
  const location = useLocation();
  const logout = useAuthStore((s) => s.logout);
  const tenant = useAuthStore((s) => s.tenant);

  const menuItems = [
    { key: '/portal/vehicles', icon: <CarOutlined />, label: 'My Vehicles' },
    { key: '/portal/orders', icon: <ShoppingOutlined />, label: 'My Orders' },
    { key: '/portal/invoices', icon: <FileTextOutlined />, label: 'My Invoices' },
    { key: '/portal/appointments', icon: <CalendarOutlined />, label: 'Book Appointment' },
  ];

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Sider width={220} theme="light" style={{ borderRight: '1px solid #f0f0f0' }}>
        <div style={{ padding: '16px', borderBottom: '1px solid #f0f0f0' }}>
          <Title level={5} style={{ margin: 0 }}>{tenant?.name || 'Garage'}</Title>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>Customer Portal</Typography.Text>
        </div>
        <Menu
          mode="inline"
          selectedKeys={[location.pathname]}
          items={menuItems}
          onClick={({ key }) => navigate(key)}
          style={{ border: 'none' }}
        />
        <div style={{ position: 'absolute', bottom: 16, left: 0, right: 0, padding: '0 16px' }}>
          <Menu
            mode="inline"
            items={[{ key: 'logout', icon: <LogoutOutlined />, label: 'Logout', danger: true }]}
            onClick={() => logout()}
            style={{ border: 'none' }}
          />
        </div>
      </Sider>
      <Layout>
        <Content style={{ padding: 24, background: '#f5f5f5', minHeight: '100vh' }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  );
}
