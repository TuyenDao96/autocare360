import { useQuery } from '@tanstack/react-query';
import { Card, Descriptions, Tag, Typography, Space, Timeline, Table } from 'antd';
import { useParams, useNavigate } from 'react-router-dom';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

const statusColors: Record<string, string> = {
  Received: 'blue', Inspecting: 'orange', Quoted: 'purple',
  CustomerApproved: 'cyan', Assigned: 'geekblue', Repairing: 'gold',
  QC: 'lime', Completed: 'green', Cancelled: 'red',
};

export default function PortalOrderDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const { data: order, isLoading } = useQuery({
    queryKey: ['portal-order', id],
    queryFn: () => apiClient.get(`/portal/orders/${id}`).then((r) => r.data),
  });

  if (isLoading) return <Card loading />;
  if (!order) return <Card>Order not found</Card>;

  const itemColumns = [
    { title: 'Description', dataIndex: 'description', key: 'description' },
    { title: 'Type', dataIndex: 'type', key: 'type' },
    { title: 'Qty', dataIndex: 'quantity', key: 'quantity' },
    { title: 'Unit Price', dataIndex: 'unitPrice', key: 'unitPrice', render: (v: number) => `${v.toLocaleString()} VND` },
    { title: 'Total', dataIndex: 'totalPrice', key: 'totalPrice', render: (v: number) => `${v.toLocaleString()} VND` },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
        <a onClick={() => navigate('/portal/orders')}>My Orders</a>
        <span>/</span>
        <Title level={3} style={{ margin: 0 }}>Order Details</Title>
      </div>

      <Card title="Order Information">
        <Descriptions bordered column={2}>
          <Descriptions.Item label="Status">
            <Tag color={statusColors[order.status] || 'default'}>{order.status}</Tag>
          </Descriptions.Item>
          <Descriptions.Item label="Total">{order.totalAmount?.toLocaleString()} VND</Descriptions.Item>
          <Descriptions.Item label="Vehicle">
            {order.vehicle?.plateNumber} - {order.vehicle?.make} {order.vehicle?.model}
          </Descriptions.Item>
          <Descriptions.Item label="Branch">{order.branch?.name}</Descriptions.Item>
          <Descriptions.Item label="Received">{new Date(order.receivedAt).toLocaleString()}</Descriptions.Item>
          <Descriptions.Item label="Completed">
            {order.completedAt ? new Date(order.completedAt).toLocaleString() : '-'}
          </Descriptions.Item>
          {order.notes && <Descriptions.Item label="Notes" span={2}>{order.notes}</Descriptions.Item>}
        </Descriptions>
      </Card>

      <Card title="Items">
        <Table dataSource={order.items} columns={itemColumns} rowKey="description" pagination={false} />
      </Card>

      <Card title="Status Timeline">
        <Timeline
          items={order.statusHistory?.map((h: { fromStatus: string; toStatus: string; changedAt: string; notes?: string }) => ({
            color: statusColors[h.toStatus] || 'blue',
            children: (
              <div>
                <Tag color={statusColors[h.toStatus]}>{h.toStatus}</Tag>
                <span style={{ marginLeft: 8, color: '#888' }}>{new Date(h.changedAt).toLocaleString()}</span>
                {h.notes && <div style={{ color: '#666', marginTop: 4 }}>{h.notes}</div>}
              </div>
            ),
          }))}
        />
      </Card>
    </Space>
  );
}
