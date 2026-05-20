import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Card, Table, Typography, Space, Button, Modal, Form, Input, InputNumber,
  Switch, Popconfirm, message, Tag,
} from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface SubscriptionPlan {
  id: string;
  name: string;
  maxBranches: number;
  maxUsers: number;
  maxOrdersPerMonth: number;
  maxStorageMb: number;
  priceMonthly: number;
  isActive: boolean;
}

export default function SubscriptionPlansPage() {
  const queryClient = useQueryClient();
  const [modalOpen, setModalOpen] = useState(false);
  const [editingPlan, setEditingPlan] = useState<SubscriptionPlan | null>(null);
  const [form] = Form.useForm();

  const { data: plans = [], isLoading } = useQuery<SubscriptionPlan[]>({
    queryKey: ['platform-plans'],
    queryFn: () => apiClient.get('/platform/plans').then((r) => r.data),
  });

  const saveMutation = useMutation({
    mutationFn: (values: Partial<SubscriptionPlan>) =>
      editingPlan
        ? apiClient.put(`/platform/plans/${editingPlan.id}`, values)
        : apiClient.post('/platform/plans', values),
    onSuccess: () => {
      message.success(editingPlan ? 'Plan updated' : 'Plan created');
      queryClient.invalidateQueries({ queryKey: ['platform-plans'] });
      setModalOpen(false);
      form.resetFields();
      setEditingPlan(null);
    },
    onError: () => message.error('Failed to save plan'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/platform/plans/${id}`),
    onSuccess: () => {
      message.success('Plan deleted');
      queryClient.invalidateQueries({ queryKey: ['platform-plans'] });
    },
    onError: () => message.error('Failed to delete plan'),
  });

  const openCreate = () => {
    setEditingPlan(null);
    form.resetFields();
    setModalOpen(true);
  };

  const openEdit = (plan: SubscriptionPlan) => {
    setEditingPlan(plan);
    form.setFieldsValue(plan);
    setModalOpen(true);
  };

  const columns = [
    { title: 'Name', dataIndex: 'name', key: 'name', render: (v: string) => <Tag color="blue">{v}</Tag> },
    { title: 'Max Branches', dataIndex: 'maxBranches', key: 'maxBranches' },
    { title: 'Max Users', dataIndex: 'maxUsers', key: 'maxUsers' },
    { title: 'Max Orders/Month', dataIndex: 'maxOrdersPerMonth', key: 'maxOrdersPerMonth' },
    {
      title: 'Storage',
      dataIndex: 'maxStorageMb',
      key: 'maxStorageMb',
      render: (v: number) => `${v >= 1024 ? `${(v / 1024).toFixed(0)} GB` : `${v} MB`}`,
    },
    {
      title: 'Price/Month',
      dataIndex: 'priceMonthly',
      key: 'priceMonthly',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    {
      title: 'Status',
      dataIndex: 'isActive',
      key: 'isActive',
      render: (v: boolean) => <Tag color={v ? 'green' : 'default'}>{v ? 'Active' : 'Inactive'}</Tag>,
    },
    {
      title: 'Actions',
      key: 'actions',
      render: (_: unknown, record: SubscriptionPlan) => (
        <Space>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)}>Edit</Button>
          <Popconfirm title="Delete this plan?" onConfirm={() => deleteMutation.mutate(record.id)}>
            <Button size="small" danger icon={<DeleteOutlined />}>Delete</Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Subscription Plans</Title>

      <Card extra={<Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>Add Plan</Button>}>
        <Table dataSource={plans} columns={columns} rowKey="id" loading={isLoading} />
      </Card>

      <Modal
        title={editingPlan ? 'Edit Plan' : 'Create Plan'}
        open={modalOpen}
        onCancel={() => { setModalOpen(false); setEditingPlan(null); form.resetFields(); }}
        onOk={() => form.submit()}
        confirmLoading={saveMutation.isPending}
      >
        <Form form={form} layout="vertical" onFinish={(v) => saveMutation.mutate(v)}>
          <Form.Item name="name" label="Plan Name" rules={[{ required: true }]}>
            <Input placeholder="e.g. Free, Pro, Enterprise" />
          </Form.Item>
          <Form.Item name="maxBranches" label="Max Branches" rules={[{ required: true }]}>
            <InputNumber min={1} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="maxUsers" label="Max Users" rules={[{ required: true }]}>
            <InputNumber min={1} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="maxOrdersPerMonth" label="Max Orders/Month" rules={[{ required: true }]}>
            <InputNumber min={1} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="maxStorageMb" label="Max Storage (MB)" rules={[{ required: true }]}>
            <InputNumber min={100} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="priceMonthly" label="Price/Month (VND)" rules={[{ required: true }]}>
            <InputNumber min={0} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="isActive" label="Active" valuePropName="checked" initialValue={true}>
            <Switch />
          </Form.Item>
        </Form>
      </Modal>
    </Space>
  );
}
