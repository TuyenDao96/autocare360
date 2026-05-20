import { useQuery } from '@tanstack/react-query';
import { Card, Table, Tag, Typography, Space } from 'antd';
import { useParams, useNavigate } from 'react-router-dom';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

const statusColors: Record<string, string> = {
  Received: 'blue', Inspecting: 'orange', Quoted: 'purple',
  CustomerApproved: 'cyan', Assigned: 'geekblue', Repairing: 'gold',
  QC: 'lime', Completed: 'green', Cancelled: 'red',
};

export default function PortalVehicleDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const { data: history = [], isLoading } = useQuery({
    queryKey: ['portal-vehicle-history', id],
    queryFn: () => apiClient.get(`/portal/vehicles/${id}/repair-history`).then((r) => r.data),
  });

  const columns = [
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (s: string) => <Tag color={statusColors[s] || 'default'}>{s}</Tag>,
    },
    {
      title: 'Received',
      dataIndex: 'receivedAt',
      key: 'receivedAt',
      render: (d: string) => new Date(d).toLocaleDateString(),
    },
    {
      title: 'Completed',
      dataIndex: 'completedAt',
      key: 'completedAt',
      render: (d: string) => d ? new Date(d).toLocaleDateString() : '-',
    },
    {
      title: 'Total',
      dataIndex: 'totalAmount',
      key: 'totalAmount',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    {
      title: 'Items',
      dataIndex: 'itemCount',
      key: 'itemCount',
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
        <a onClick={() => navigate('/portal/vehicles')}>My Vehicles</a>
        <span>/</span>
        <Title level={3} style={{ margin: 0 }}>Repair History</Title>
      </div>
      <Card>
        <Table
          dataSource={history}
          columns={columns}
          rowKey="id"
          loading={isLoading}
          pagination={{ pageSize: 10 }}
        />
      </Card>
    </Space>
  );
}
