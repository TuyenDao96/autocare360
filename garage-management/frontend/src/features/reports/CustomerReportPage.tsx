import { useQuery } from '@tanstack/react-query';
import { Card, Table, Typography, Space, Row, Col, Statistic } from 'antd';
import { SimplePieChart } from '../../components/charts/ChartComponents';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

export default function CustomerReportPage() {
  const { data: newVsReturning } = useQuery({
    queryKey: ['reports-customers-nvr'],
    queryFn: () => apiClient.get('/reports/customers', { params: { type: 'new_vs_returning' } }).then((r) => r.data),
  });

  const { data: topCustomers = [], isLoading } = useQuery({
    queryKey: ['reports-customers-top'],
    queryFn: () => apiClient.get('/reports/customers', { params: { type: 'top' } }).then((r) => r.data),
  });

  const pieData = newVsReturning ? [
    { name: 'New Customers', value: newVsReturning.newCustomers },
    { name: 'Returning Customers', value: newVsReturning.returningCustomers },
  ] : [];

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  const topColumns: any[] = [
    { title: 'Customer', dataIndex: 'customerName', key: 'customerName' },
    { title: 'Phone', dataIndex: 'phone', key: 'phone' },
    { title: 'Orders', dataIndex: 'orderCount', key: 'orderCount', sorter: (a: { orderCount: number }, b: { orderCount: number }) => a.orderCount - b.orderCount },
    { title: 'Total Spent', dataIndex: 'totalSpent', key: 'totalSpent', render: (v: number) => `${v.toLocaleString()} VND`, sorter: (a: { totalSpent: number }, b: { totalSpent: number }) => a.totalSpent - b.totalSpent },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Customer Report</Title>

      <Row gutter={16}>
        <Col span={12}>
          <Card title="New vs Returning Customers">
            {pieData.length > 0 && <SimplePieChart data={pieData} />}
          </Card>
        </Col>
        <Col span={12}>
          <Card>
            <Row gutter={16}>
              <Col span={12}>
                <Statistic title="New Customers" value={newVsReturning?.newCustomers ?? 0} />
              </Col>
              <Col span={12}>
                <Statistic title="Returning Customers" value={newVsReturning?.returningCustomers ?? 0} />
              </Col>
            </Row>
          </Card>
        </Col>
      </Row>

      <Card title="Top Customers">
        <Table dataSource={topCustomers} columns={topColumns} rowKey="customerId" loading={isLoading} />
      </Card>
    </Space>
  );
}
