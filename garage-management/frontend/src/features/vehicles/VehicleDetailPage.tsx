import { useParams, useNavigate } from 'react-router-dom';
import { Card, Descriptions, Table, Button, Typography, Spin, Tag } from 'antd';
import { ArrowLeftOutlined } from '@ant-design/icons';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

const STATUS_COLORS: Record<string, string> = {
  Received: 'blue',
  Inspecting: 'orange',
  Quoted: 'purple',
  CustomerApproved: 'cyan',
  Assigned: 'geekblue',
  Repairing: 'gold',
  QC: 'lime',
  Completed: 'green',
  Cancelled: 'red',
};

export default function VehicleDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { t } = useTranslation('vehicles');
  const { t: tr } = useTranslation('repairs');
  const { t: tc } = useTranslation();

  const { data: vehicle, isLoading } = useQuery({
    queryKey: ['vehicle', id],
    queryFn: () => apiClient.get(`/vehicles/${id}`).then((r) => r.data),
  });

  const { data: history } = useQuery({
    queryKey: ['vehicle-history', id],
    queryFn: () => apiClient.get(`/vehicles/${id}/repair-history`).then((r) => r.data),
  });

  if (isLoading) return <Spin />;
  if (!vehicle) return <div>Not found</div>;

  const historyColumns = [
    {
      title: tc('status'),
      dataIndex: 'status',
      key: 'status',
      render: (s: string) => <Tag color={STATUS_COLORS[s]}>{tr(`status.${s}` as keyof typeof tr)}</Tag>,
    },
    { title: tr('receivedAt'), dataIndex: 'receivedAt', key: 'receivedAt', render: (d: string) => new Date(d).toLocaleDateString('vi-VN') },
    { title: tr('completedAt'), dataIndex: 'completedAt', key: 'completedAt', render: (d: string) => d ? new Date(d).toLocaleDateString('vi-VN') : '-' },
    { title: tr('totalAmount'), dataIndex: 'totalAmount', key: 'totalAmount', render: (v: number) => `${v?.toLocaleString('vi-VN')} VND` },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: { id: string }) => (
        <Button size="small" onClick={() => navigate(`/repairs/${record.id}`)}>
          {tc('edit')}
        </Button>
      ),
    },
  ];

  return (
    <div>
      <Button icon={<ArrowLeftOutlined />} onClick={() => navigate('/vehicles')} style={{ marginBottom: 16 }}>
        {tc('back')}
      </Button>
      <Title level={4}>{vehicle.plateNumber} - {vehicle.make} {vehicle.model}</Title>
      <Card style={{ marginBottom: 16 }}>
        <Descriptions column={2}>
          <Descriptions.Item label={t('plateNumber')}>{vehicle.plateNumber}</Descriptions.Item>
          <Descriptions.Item label={t('make')}>{vehicle.make}</Descriptions.Item>
          <Descriptions.Item label={t('model')}>{vehicle.model}</Descriptions.Item>
          <Descriptions.Item label={t('year')}>{vehicle.year}</Descriptions.Item>
          <Descriptions.Item label={t('vin')}>{vehicle.vin}</Descriptions.Item>
          <Descriptions.Item label={t('color')}>{vehicle.color}</Descriptions.Item>
          {vehicle.customer && (
            <Descriptions.Item label={t('customer')}>
              {vehicle.customer.fullName} - {vehicle.customer.phone}
            </Descriptions.Item>
          )}
        </Descriptions>
      </Card>
      <Card title={t('repairHistory')}>
        <Table columns={historyColumns} dataSource={history || []} rowKey="id" />
      </Card>
    </div>
  );
}
