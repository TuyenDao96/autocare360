import { useQuery } from '@tanstack/react-query';
import { Card, Table, Tag, Typography, Space, Button } from 'antd';
import { useNavigate } from 'react-router-dom';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

const statusColors: Record<string, string> = {
  Received: 'blue', Inspecting: 'orange', Quoted: 'purple',
  CustomerApproved: 'cyan', Assigned: 'geekblue', Repairing: 'gold',
  QC: 'lime', Completed: 'green', Cancelled: 'red',
};

export default function PortalOrdersPage() {
  const navigate = useNavigate();

  const { data: orders = [], isLoading } = useQuery({
    queryKey: ['portal-orders'],
    queryFn: () => apiClient.get('/portal/orders').then((r) => r.data),
  });

  const columns = [
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (s: string) => <Tag color={statusColors[s] || 'default'}>{s}</Tag>,
    },
    {
      title: 'Vehicle',
      dataIndex: 'vehicle',
      key: 'vehicle',
      render: (v: { plateNumber: string; make: string; model: string }) =>
        `${v.plateNumber} - ${v.make} ${v.model}`,
    },
    {
      title: 'Branch',
      dataIndex: 'branch',
      key: 'branch',
      render: (b: { name: string }) => b.name,
    },
    {
      title: 'Received',
      dataIndex: 'receivedAt',
      key: 'receivedAt',
      render: (d: string) => new Date(d).toLocaleDateString(),
    },
    {
      title: 'Total',
      dataIndex: 'totalAmount',
      key: 'totalAmount',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    {
      title: 'Action',
      key: 'action',
      render: (_: unknown, record: { id: string }) => (
        <Button size="small" onClick={() => navigate(`/portal/orders/${record.id}`)}>
          View Details
        </Button>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>My Orders</Title>
      <Card>
        <Table
          dataSource={orders}
          columns={columns}
          rowKey="id"
          loading={isLoading}
          pagination={{ pageSize: 10 }}
        />
      </Card>
    </Space>
  );
}
