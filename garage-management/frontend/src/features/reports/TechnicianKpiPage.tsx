import { useQuery } from '@tanstack/react-query';
import { Card, Table, Typography, Space } from 'antd';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

export default function TechnicianKpiPage() {
  const { data: kpiData = [], isLoading } = useQuery({
    queryKey: ['reports-technician-kpi'],
    queryFn: () => apiClient.get('/reports/technician-kpi').then((r) => r.data),
  });

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  const columns: any[] = [
    { title: 'Technician', dataIndex: 'technicianName', key: 'technicianName' },
    { title: 'Orders Completed', dataIndex: 'ordersCompleted', key: 'ordersCompleted', sorter: (a: { ordersCompleted: number }, b: { ordersCompleted: number }) => a.ordersCompleted - b.ordersCompleted },
    { title: 'Revenue Generated', dataIndex: 'revenueGenerated', key: 'revenueGenerated', render: (v: number) => `${v.toLocaleString()} VND`, sorter: (a: { revenueGenerated: number }, b: { revenueGenerated: number }) => a.revenueGenerated - b.revenueGenerated },
    { title: 'Avg Hours/Order', dataIndex: 'avgHours', key: 'avgHours', render: (v: number) => v.toFixed(1) },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Technician KPI</Title>

      <Card title="Performance Chart">
        <ResponsiveContainer width="100%" height={300}>
          <BarChart data={kpiData}>
            <CartesianGrid strokeDasharray="3 3" />
            <XAxis dataKey="technicianName" />
            <YAxis />
            <Tooltip />
            <Legend />
            <Bar dataKey="ordersCompleted" fill="#1890ff" name="Orders" />
          </BarChart>
        </ResponsiveContainer>
      </Card>

      <Card title="Technician Details">
        <Table dataSource={kpiData} columns={columns} rowKey="technicianId" loading={isLoading} />
      </Card>
    </Space>
  );
}
