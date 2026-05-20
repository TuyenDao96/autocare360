import { useQuery } from '@tanstack/react-query';
import { Card, Row, Col, Typography, Space, Statistic, Table, Tag } from 'antd';
import { TeamOutlined, DollarOutlined, WarningOutlined, CheckCircleOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface PlatformDashboard {
  totalTenants: number;
  activeTenants: number;
  suspendedTenants: number;
  trialTenants: number;
  totalRevenue: number;
  unpaidInvoices: number;
  recentTenants: Array<{
    id: string;
    name: string;
    slug: string;
    status: string;
    planName: string;
    createdAt: string;
  }>;
}

export default function PlatformDashboardPage() {
  const { data: dashboard, isLoading } = useQuery<PlatformDashboard>({
    queryKey: ['platform-dashboard'],
    queryFn: () => apiClient.get('/platform/dashboard').then((r) => r.data),
  });

  const recentColumns = [
    { title: 'Name', dataIndex: 'name', key: 'name' },
    { title: 'Slug', dataIndex: 'slug', key: 'slug' },
    {
      title: 'Plan',
      dataIndex: 'planName',
      key: 'planName',
      render: (v: string) => <Tag color="blue">{v}</Tag>,
    },
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (v: string) => (
        <Tag color={v === 'Active' ? 'green' : v === 'Suspended' ? 'red' : 'orange'}>{v}</Tag>
      ),
    },
    {
      title: 'Joined',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (v: string) => new Date(v).toLocaleDateString(),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Platform Dashboard</Title>

      <Row gutter={[16, 16]}>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Total Tenants"
              value={dashboard?.totalTenants ?? 0}
              prefix={<TeamOutlined />}
              loading={isLoading}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Active Tenants"
              value={dashboard?.activeTenants ?? 0}
              prefix={<CheckCircleOutlined style={{ color: '#52c41a' }} />}
              loading={isLoading}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Total Revenue"
              value={dashboard?.totalRevenue ?? 0}
              suffix="VND"
              prefix={<DollarOutlined style={{ color: '#faad14' }} />}
              loading={isLoading}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Unpaid Invoices"
              value={dashboard?.unpaidInvoices ?? 0}
              prefix={<WarningOutlined style={{ color: '#f5222d' }} />}
              loading={isLoading}
            />
          </Card>
        </Col>
      </Row>

      <Card title="Recent Tenants">
        <Table
          dataSource={dashboard?.recentTenants ?? []}
          columns={recentColumns}
          rowKey="id"
          loading={isLoading}
          pagination={false}
        />
      </Card>
    </Space>
  );
}
