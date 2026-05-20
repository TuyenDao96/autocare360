import { useState } from 'react';
import { Table, Button, Modal, Form, Select, Input, Space, message, Typography, Tag } from 'antd';
import { PlusOutlined, EyeOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

const STATUS_COLORS: Record<string, string> = {
  Received: 'blue', Inspecting: 'orange', Quoted: 'purple',
  CustomerApproved: 'cyan', Assigned: 'geekblue', Repairing: 'gold',
  QC: 'lime', Completed: 'green', Cancelled: 'red',
};

const STATUSES = ['Received', 'Inspecting', 'Quoted', 'CustomerApproved', 'Assigned', 'Repairing', 'QC', 'Completed', 'Cancelled'];

interface RepairOrder {
  id: string;
  status: string;
  receivedAt: string;
  completedAt?: string;
  totalAmount: number;
  notes?: string;
  customerId: string;
  vehicleId: string;
  branchId: string;
}

interface Customer { id: string; fullName: string; phone: string; }
interface Vehicle { id: string; plateNumber: string; make: string; model: string; }
interface Branch { id: string; name: string; }

export default function RepairOrdersPage() {
  const { t } = useTranslation('repairs');
  const { t: tc } = useTranslation();
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const [modalOpen, setModalOpen] = useState(false);
  const [statusFilter, setStatusFilter] = useState<string | undefined>();
  const [form] = Form.useForm();

  const { data, isLoading } = useQuery({
    queryKey: ['repair-orders', statusFilter],
    queryFn: () =>
      apiClient.get('/repair-orders', { params: { status: statusFilter } })
        .then((r) => r.data.data as RepairOrder[]),
  });

  const { data: customers } = useQuery({
    queryKey: ['customers-select'],
    queryFn: () => apiClient.get('/customers').then((r) => r.data.data as Customer[]),
  });

  const { data: vehicles } = useQuery({
    queryKey: ['vehicles-select'],
    queryFn: () => apiClient.get('/vehicles').then((r) => r.data.data as Vehicle[]),
  });

  const { data: branches } = useQuery({
    queryKey: ['branches'],
    queryFn: () => apiClient.get('/branches').then((r) => r.data as Branch[]),
  });

  const createMutation = useMutation({
    mutationFn: (values: Partial<RepairOrder>) => apiClient.post('/repair-orders', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['repair-orders'] });
      setModalOpen(false);
      form.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const columns = [
    {
      title: tc('status'),
      dataIndex: 'status',
      key: 'status',
      render: (s: string) => <Tag color={STATUS_COLORS[s]}>{t(`status.${s}` as keyof typeof t)}</Tag>,
    },
    { title: t('receivedAt'), dataIndex: 'receivedAt', key: 'receivedAt', render: (d: string) => new Date(d).toLocaleDateString('vi-VN') },
    { title: t('totalAmount'), dataIndex: 'totalAmount', key: 'totalAmount', render: (v: number) => `${v?.toLocaleString('vi-VN')} VND` },
    { title: t('notes'), dataIndex: 'notes', key: 'notes' },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: RepairOrder) => (
        <Button icon={<EyeOutlined />} size="small" onClick={() => navigate(`/repairs/${record.id}`)}>
          {tc('edit')}
        </Button>
      ),
    },
  ];

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 16 }}>
        <Title level={4}>{t('title')}</Title>
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setModalOpen(true)}>
          {t('createOrder')}
        </Button>
      </div>
      <Space style={{ marginBottom: 16 }}>
        <Select
          placeholder={tc('status')}
          allowClear
          style={{ width: 200 }}
          onChange={setStatusFilter}
          options={STATUSES.map((s) => ({ value: s, label: t(`status.${s}` as keyof typeof t) }))}
        />
      </Space>
      <Table columns={columns} dataSource={data} rowKey="id" loading={isLoading} />
      <Modal
        title={t('createOrder')}
        open={modalOpen}
        onCancel={() => setModalOpen(false)}
        footer={null}
      >
        <Form form={form} layout="vertical" onFinish={(v) => createMutation.mutate(v)}>
          <Form.Item name="branchId" label={tc('branch')} rules={[{ required: true }]}>
            <Select options={branches?.map((b) => ({ value: b.id, label: b.name }))} />
          </Form.Item>
          <Form.Item name="customerId" label={t('customer')} rules={[{ required: true }]}>
            <Select
              showSearch
              filterOption={(input, option) =>
                (option?.label as string)?.toLowerCase().includes(input.toLowerCase())
              }
              options={customers?.map((c) => ({ value: c.id, label: `${c.fullName} - ${c.phone}` }))}
            />
          </Form.Item>
          <Form.Item name="vehicleId" label={t('vehicle')} rules={[{ required: true }]}>
            <Select
              showSearch
              filterOption={(input, option) =>
                (option?.label as string)?.toLowerCase().includes(input.toLowerCase())
              }
              options={vehicles?.map((v) => ({ value: v.id, label: `${v.plateNumber} - ${v.make} ${v.model}` }))}
            />
          </Form.Item>
          <Form.Item name="notes" label={t('notes')}>
            <Input.TextArea rows={3} />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={createMutation.isPending}>
                {tc('save')}
              </Button>
              <Button onClick={() => setModalOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
