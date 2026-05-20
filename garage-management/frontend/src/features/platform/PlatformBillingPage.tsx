import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Card, Table, Typography, Space, Button, Tag, Popconfirm, message } from 'antd';
import { CheckOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface PlatformInvoice {
  id: string;
  tenantName: string;
  amount: number;
  periodStart: string;
  periodEnd: string;
  status: string;
  issuedAt: string;
  paidAt?: string;
}

export default function PlatformBillingPage() {
  const queryClient = useQueryClient();

  const { data: invoices = [], isLoading } = useQuery<PlatformInvoice[]>({
    queryKey: ['platform-invoices'],
    queryFn: () => apiClient.get('/platform/invoices').then((r) => r.data),
  });

  const markPaidMutation = useMutation({
    mutationFn: (id: string) => apiClient.post(`/platform/invoices/${id}/mark-paid`),
    onSuccess: () => {
      message.success('Invoice marked as paid');
      queryClient.invalidateQueries({ queryKey: ['platform-invoices'] });
    },
    onError: () => message.error('Failed to mark invoice as paid'),
  });

  const columns = [
    { title: 'Tenant', dataIndex: 'tenantName', key: 'tenantName' },
    {
      title: 'Amount',
      dataIndex: 'amount',
      key: 'amount',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    {
      title: 'Period',
      key: 'period',
      render: (_: unknown, record: PlatformInvoice) =>
        `${new Date(record.periodStart).toLocaleDateString()} - ${new Date(record.periodEnd).toLocaleDateString()}`,
    },
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (v: string) => (
        <Tag color={v === 'Paid' ? 'green' : v === 'Overdue' ? 'red' : 'orange'}>{v}</Tag>
      ),
    },
    {
      title: 'Issued At',
      dataIndex: 'issuedAt',
      key: 'issuedAt',
      render: (v: string) => new Date(v).toLocaleDateString(),
    },
    {
      title: 'Paid At',
      dataIndex: 'paidAt',
      key: 'paidAt',
      render: (v?: string) => v ? new Date(v).toLocaleDateString() : '-',
    },
    {
      title: 'Actions',
      key: 'actions',
      render: (_: unknown, record: PlatformInvoice) =>
        record.status !== 'Paid' ? (
          <Popconfirm title="Mark this invoice as paid?" onConfirm={() => markPaidMutation.mutate(record.id)}>
            <Button size="small" icon={<CheckOutlined />} style={{ color: '#52c41a' }}>Mark Paid</Button>
          </Popconfirm>
        ) : null,
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Platform Billing</Title>
      <Card>
        <Table dataSource={invoices} columns={columns} rowKey="id" loading={isLoading} />
      </Card>
    </Space>
  );
}
