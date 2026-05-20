import { useQuery } from '@tanstack/react-query';
import { Card, Row, Col, Typography, Space, Spin, Alert } from 'antd';
import { DashboardOutlined } from '@ant-design/icons';
import { KpiCard, RevenueChart } from '../../components/charts/ChartComponents';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

export default function DashboardPage() {
  const { data: dashboard, isLoading: dashLoading } = useQuery({
    queryKey: ['dashboard'],
    queryFn: () => apiClient.get('/dashboard').then((r) => r.data),
    refetchInterval: 60000,
  });

  const { data: revenueData = [] } = useQuery({
    queryKey: ['reports-revenue-trend'],
    queryFn: () => apiClient.get('/reports/revenue', { params: { group_by: 'period', period: 'monthly' } }).then((r) => r.data),
  });

  if (dashLoading) return <Spin size="large" style={{ display: 'block', margin: '100px auto' }} />;

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}><DashboardOutlined /> Dashboard</Title>

      <Row gutter={[16, 16]}>
        <Col xs={24} sm={12} lg={6}>
          <KpiCard title="Active Orders" value={dashboard?.activeOrders ?? 0} color="#1890ff" />
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <KpiCard title="Completed This Month" value={dashboard?.completedThisMonth ?? 0} color="#52c41a" />
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <KpiCard title="Revenue This Month" value={dashboard?.revenueThisMonth ?? 0} suffix="VND" color="#faad14" />
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <KpiCard title="Outstanding Debt" value={dashboard?.outstandingDebt ?? 0} suffix="VND" color="#f5222d" />
        </Col>
      </Row>

      {dashboard?.lowStockAlerts > 0 && (
        <Alert
          type="warning"
          message={`${dashboard.lowStockAlerts} items are below low stock threshold`}
          showIcon
        />
      )}

      <Card title="Revenue Trend (Last 6 Months)">
        <RevenueChart
          data={revenueData.map((d: { period: string; revenue: number; orderCount: number }) => ({
            ...d,
            period: d.period ? new Date(d.period).toLocaleDateString('en', { month: 'short', year: '2-digit' }) : d.period,
          }))}
          xKey="period"
          type="line"
        />
      </Card>

      <div style={{ color: '#888', fontSize: 12, textAlign: 'right' }}>
        Last updated: {dashboard?.lastUpdated ? new Date(dashboard.lastUpdated).toLocaleString() : '-'}
      </div>
    </Space>
  );
}
