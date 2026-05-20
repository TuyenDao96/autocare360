import { useQuery } from '@tanstack/react-query';
import { Card, Table, Typography, Space, Statistic, Row, Col, Tag } from 'antd';
import { WarningOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

export default function InventoryReportPage() {
  const { data: inventory, isLoading } = useQuery({
    queryKey: ['reports-inventory'],
    queryFn: () => apiClient.get('/reports/inventory').then((r) => r.data),
  });

  const lowStockColumns = [
    { title: 'Code', dataIndex: 'partCode', key: 'partCode' },
    { title: 'Name', dataIndex: 'partName', key: 'partName' },
    { title: 'Branch', dataIndex: 'branchName', key: 'branchName' },
    { title: 'Qty', dataIndex: 'quantity', key: 'quantity', render: (v: number) => <Tag color="red">{v}</Tag> },
    { title: 'Threshold', dataIndex: 'lowStockThreshold', key: 'lowStockThreshold' },
  ];

  const topItemsColumns = [
    { title: 'Code', dataIndex: 'partCode', key: 'partCode' },
    { title: 'Name', dataIndex: 'partName', key: 'partName' },
    { title: 'Qty', dataIndex: 'quantity', key: 'quantity' },
    { title: 'Stock Value', dataIndex: 'stockValue', key: 'stockValue', render: (v: number) => `${v.toLocaleString()} VND` },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Inventory Report</Title>

      <Row gutter={16}>
        <Col span={8}>
          <Card>
            <Statistic
              title="Total Stock Value"
              value={inventory?.totalStockValue ?? 0}
              suffix="VND"
              precision={0}
            />
          </Card>
        </Col>
        <Col span={8}>
          <Card>
            <Statistic
              title="Low Stock Items"
              value={inventory?.lowStockItems?.length ?? 0}
              prefix={<WarningOutlined style={{ color: '#faad14' }} />}
            />
          </Card>
        </Col>
      </Row>

      <Card title={<><WarningOutlined style={{ color: '#faad14' }} /> Low Stock Items (Reorder Needed)</>}>
        <Table
          dataSource={inventory?.lowStockItems ?? []}
          columns={lowStockColumns}
          rowKey="partCode"
          loading={isLoading}
          pagination={false}
        />
      </Card>

      <Card title="Top Items by Quantity">
        <Table
          dataSource={inventory?.topItems ?? []}
          columns={topItemsColumns}
          rowKey="partCode"
          loading={isLoading}
          pagination={false}
        />
      </Card>
    </Space>
  );
}
