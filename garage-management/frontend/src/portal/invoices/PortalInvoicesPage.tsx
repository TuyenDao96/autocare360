import { useQuery } from '@tanstack/react-query';
import { Card, Table, Tag, Typography, Space, Button, message } from 'antd';
import { DownloadOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

const statusColors: Record<string, string> = {
  Draft: 'default', Issued: 'blue', Paid: 'green', Partial: 'orange',
};

export default function PortalInvoicesPage() {
  const { data: invoices = [], isLoading } = useQuery({
    queryKey: ['portal-invoices'],
    queryFn: () => apiClient.get('/portal/invoices').then((r) => r.data),
  });

  const handleDownload = async (id: string, invoiceNumber: string) => {
    try {
      const response = await apiClient.get(`/portal/invoices/${id}/download`, { responseType: 'blob' });
      const url = window.URL.createObjectURL(new Blob([response.data]));
      const link = document.createElement('a');
      link.href = url;
      link.setAttribute('download', `invoice-${invoiceNumber}.pdf`);
      document.body.appendChild(link);
      link.click();
      link.remove();
    } catch {
      message.error('Failed to download invoice');
    }
  };

  const columns = [
    { title: 'Invoice #', dataIndex: 'invoiceNumber', key: 'invoiceNumber' },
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
      render: (v: { plateNumber: string }) => v?.plateNumber,
    },
    {
      title: 'Total',
      dataIndex: 'totalAmount',
      key: 'totalAmount',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    {
      title: 'Paid',
      dataIndex: 'paidAmount',
      key: 'paidAmount',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    {
      title: 'Date',
      dataIndex: 'issuedAt',
      key: 'issuedAt',
      render: (d: string) => new Date(d).toLocaleDateString(),
    },
    {
      title: 'Action',
      key: 'action',
      render: (_: unknown, record: { id: string; invoiceNumber: string }) => (
        <Button
          size="small"
          icon={<DownloadOutlined />}
          onClick={() => handleDownload(record.id, record.invoiceNumber)}
        >
          Download PDF
        </Button>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>My Invoices</Title>
      <Card>
        <Table
          dataSource={invoices}
          columns={columns}
          rowKey="id"
          loading={isLoading}
          pagination={{ pageSize: 10 }}
        />
      </Card>
    </Space>
  );
}
