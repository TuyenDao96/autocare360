import { useQuery } from '@tanstack/react-query';
import { Card, Table, Tag, Typography, Space } from 'antd';
import { CarOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

export default function PortalVehiclesPage() {
  const navigate = useNavigate();

  const { data: vehicles = [], isLoading } = useQuery({
    queryKey: ['portal-vehicles'],
    queryFn: () => apiClient.get('/portal/vehicles').then((r) => r.data),
  });

  const columns = [
    { title: 'Plate', dataIndex: 'plateNumber', key: 'plateNumber', render: (v: string) => <Tag color="blue">{v}</Tag> },
    { title: 'Make', dataIndex: 'make', key: 'make' },
    { title: 'Model', dataIndex: 'model', key: 'model' },
    { title: 'Year', dataIndex: 'year', key: 'year' },
    { title: 'Color', dataIndex: 'color', key: 'color' },
    {
      title: 'Action',
      key: 'action',
      render: (_: unknown, record: { id: string }) => (
        <a onClick={() => navigate(`/portal/vehicles/${record.id}`)}>View History</a>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}><CarOutlined /> My Vehicles</Title>
      <Card>
        <Table
          dataSource={vehicles}
          columns={columns}
          rowKey="id"
          loading={isLoading}
          pagination={{ pageSize: 10 }}
        />
      </Card>
    </Space>
  );
}
