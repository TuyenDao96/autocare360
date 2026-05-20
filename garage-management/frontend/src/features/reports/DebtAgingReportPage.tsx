import { useQuery } from '@tanstack/react-query';
import { Card, Table, Typography, Space, Tag, Row, Col, Statistic } from 'antd';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface DebtAgingCustomer {
  customerId: string;
  customerName: string;
  phone: string;
  current: number;
  days1to30: number;
  days31to60: number;
  days61to90: number;
  over90: number;
  total: number;
}

interface DebtAgingData {
  summary: {
    current: number;
    days1to30: number;
    days31to60: number;
    days61to90: number;
    over90: number;
    totalOutstanding: number;
  };
  customers: DebtAgingCustomer[];
}

export default function DebtAgingReportPage() {
  const { data: aging, isLoading } = useQuery<DebtAgingData>({
    queryKey: ['reports-debt-aging'],
    queryFn: () => apiClient.get('/reports/debt-aging').then((r) => r.data),
  });

  const bucketChartData = aging?.summary
    ? [
        { bucket: 'Current', amount: aging.summary.current },
        { bucket: '1-30 days', amount: aging.summary.days1to30 },
        { bucket: '31-60 days', amount: aging.summary.days31to60 },
        { bucket: '61-90 days', amount: aging.summary.days61to90 },
        { bucket: '90+ days', amount: aging.summary.over90 },
      ]
    : [];

  const columns = [
    { title: 'Customer', dataIndex: 'customerName', key: 'customerName' },
    { title: 'Phone', dataIndex: 'phone', key: 'phone' },
    {
      title: 'Current',
      dataIndex: 'current',
      key: 'current',
      render: (v: number) => v > 0 ? `${v.toLocaleString()} VND` : '-',
    },
    {
      title: '1-30 Days',
      dataIndex: 'days1to30',
      key: 'days1to30',
      render: (v: number) => v > 0 ? <Tag color="orange">{v.toLocaleString()} VND</Tag> : '-',
    },
    {
      title: '31-60 Days',
      dataIndex: 'days31to60',
      key: 'days31to60',
      render: (v: number) => v > 0 ? <Tag color="volcano">{v.toLocaleString()} VND</Tag> : '-',
    },
    {
      title: '61-90 Days',
      dataIndex: 'days61to90',
      key: 'days61to90',
      render: (v: number) => v > 0 ? <Tag color="red">{v.toLocaleString()} VND</Tag> : '-',
    },
    {
      title: '90+ Days',
      dataIndex: 'over90',
      key: 'over90',
      render: (v: number) => v > 0 ? <Tag color="magenta">{v.toLocaleString()} VND</Tag> : '-',
    },
    {
      title: 'Total',
      dataIndex: 'total',
      key: 'total',
      render: (v: number) => <strong>{v.toLocaleString()} VND</strong>,
      sorter: (a: DebtAgingCustomer, b: DebtAgingCustomer) => a.total - b.total,
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Debt Aging Report</Title>

      <Row gutter={16}>
        <Col span={6}>
          <Card>
            <Statistic title="Total Outstanding" value={aging?.summary.totalOutstanding ?? 0} suffix="VND" />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic title="1-30 Days Overdue" value={aging?.summary.days1to30 ?? 0} suffix="VND" valueStyle={{ color: '#fa8c16' }} />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic title="31-90 Days Overdue" value={(aging?.summary.days31to60 ?? 0) + (aging?.summary.days61to90 ?? 0)} suffix="VND" valueStyle={{ color: '#f5222d' }} />
          </Card>
        </Col>
        <Col span={6}>
          <Card>
            <Statistic title="90+ Days Overdue" value={aging?.summary.over90 ?? 0} suffix="VND" valueStyle={{ color: '#a8071a' }} />
          </Card>
        </Col>
      </Row>

      <Card title="Aging Buckets">
        <ResponsiveContainer width="100%" height={280}>
          <BarChart data={bucketChartData}>
            <CartesianGrid strokeDasharray="3 3" />
            <XAxis dataKey="bucket" />
            <YAxis tickFormatter={(v) => `${(v / 1000000).toFixed(0)}M`} />
            <Tooltip formatter={(v: unknown) => typeof v === 'number' ? `${v.toLocaleString()} VND` : String(v)} />
            <Legend />
            <Bar dataKey="amount" fill="#f5222d" name="Outstanding Amount" />
          </BarChart>
        </ResponsiveContainer>
      </Card>

      <Card title="Customer Debt Aging">
        <Table
          dataSource={aging?.customers ?? []}
          columns={columns}
          rowKey="customerId"
          loading={isLoading}
          pagination={{ pageSize: 20 }}
        />
      </Card>
    </Space>
  );
}
