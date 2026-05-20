import { useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Card, Table, Typography, Space, Tag } from 'antd';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface ReminderLog {
  id: string;
  serviceType: string;
  sentAt: string;
  channel: string;
  status: string;
}

export default function ReminderLogsPage() {
  const { vehicleId } = useParams<{ vehicleId: string }>();

  const { data: logs = [], isLoading } = useQuery<ReminderLog[]>({
    queryKey: ['reminder-logs', vehicleId],
    queryFn: () => apiClient.get(`/vehicles/${vehicleId}/reminders`).then((r) => r.data),
    enabled: !!vehicleId,
  });

  const columns = [
    { title: 'Service Type', dataIndex: 'serviceType', key: 'serviceType' },
    {
      title: 'Sent At',
      dataIndex: 'sentAt',
      key: 'sentAt',
      render: (v: string) => new Date(v).toLocaleString(),
    },
    { title: 'Channel', dataIndex: 'channel', key: 'channel' },
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (v: string) => (
        <Tag color={v === 'Sent' ? 'green' : v === 'Failed' ? 'red' : 'default'}>{v}</Tag>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Reminder Logs</Title>
      <Card>
        <Table
          dataSource={logs}
          columns={columns}
          rowKey="id"
          loading={isLoading}
          pagination={{ pageSize: 20 }}
        />
      </Card>
    </Space>
  );
}
