import { useParams, useNavigate } from 'react-router-dom';
import { Card, Descriptions, Table, Button, Typography, Spin } from 'antd';
import { ArrowLeftOutlined } from '@ant-design/icons';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

export default function CustomerDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { t } = useTranslation('customers');
  const { t: tc } = useTranslation();

  const { data: customer, isLoading } = useQuery({
    queryKey: ['customer', id],
    queryFn: () => apiClient.get(`/customers/${id}`).then((r) => r.data),
  });

  const { data: balance } = useQuery({
    queryKey: ['customer-balance', id],
    queryFn: () => apiClient.get(`/customers/${id}/balance`).then((r) => r.data),
  });

  if (isLoading) return <Spin />;
  if (!customer) return <div>Not found</div>;

  const vehicleColumns = [
    { title: t('plateNumber', { ns: 'vehicles' }), dataIndex: 'plateNumber', key: 'plateNumber' },
    { title: t('make', { ns: 'vehicles' }), dataIndex: 'make', key: 'make' },
    { title: t('model', { ns: 'vehicles' }), dataIndex: 'model', key: 'model' },
    { title: t('year', { ns: 'vehicles' }), dataIndex: 'year', key: 'year' },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: { id: string }) => (
        <Button size="small" onClick={() => navigate(`/vehicles/${record.id}`)}>
          {tc('edit')}
        </Button>
      ),
    },
  ];

  return (
    <div>
      <Button icon={<ArrowLeftOutlined />} onClick={() => navigate('/customers')} style={{ marginBottom: 16 }}>
        {tc('back')}
      </Button>
      <Title level={4}>{customer.fullName}</Title>
      <Card style={{ marginBottom: 16 }}>
        <Descriptions column={2}>
          <Descriptions.Item label={t('phone')}>{customer.phone}</Descriptions.Item>
          <Descriptions.Item label={t('email')}>{customer.email}</Descriptions.Item>
          <Descriptions.Item label={t('address')}>{customer.address}</Descriptions.Item>
          <Descriptions.Item label={t('balance')}>
            {balance?.outstandingBalance?.toLocaleString('vi-VN')} VND
          </Descriptions.Item>
          <Descriptions.Item label={t('notes')} span={2}>{customer.notes}</Descriptions.Item>
        </Descriptions>
      </Card>
      <Card title={t('vehicles')}>
        <Table
          columns={vehicleColumns}
          dataSource={customer.vehicles || []}
          rowKey="id"
          locale={{ emptyText: t('noVehicles') }}
        />
      </Card>
    </div>
  );
}
