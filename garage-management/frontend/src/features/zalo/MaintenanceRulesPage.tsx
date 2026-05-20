import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Card, Table, Typography, Space, Button, Modal, Form, Input, InputNumber,
  Switch, Popconfirm, message, Tag,
} from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface MaintenanceRule {
  id: string;
  serviceType: string;
  intervalMonths?: number;
  intervalKm?: number;
  reminderDaysBefore: number;
  isActive: boolean;
}

export default function MaintenanceRulesPage() {
  const queryClient = useQueryClient();
  const [modalOpen, setModalOpen] = useState(false);
  const [editingRule, setEditingRule] = useState<MaintenanceRule | null>(null);
  const [form] = Form.useForm();

  const { data: rules = [], isLoading } = useQuery<MaintenanceRule[]>({
    queryKey: ['maintenance-rules'],
    queryFn: () => apiClient.get('/maintenance-rules').then((r) => r.data),
  });

  const saveMutation = useMutation({
    mutationFn: (values: Partial<MaintenanceRule>) =>
      editingRule
        ? apiClient.put(`/maintenance-rules/${editingRule.id}`, values)
        : apiClient.post('/maintenance-rules', values),
    onSuccess: () => {
      message.success(editingRule ? 'Rule updated' : 'Rule created');
      queryClient.invalidateQueries({ queryKey: ['maintenance-rules'] });
      setModalOpen(false);
      form.resetFields();
      setEditingRule(null);
    },
    onError: () => message.error('Failed to save rule'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/maintenance-rules/${id}`),
    onSuccess: () => {
      message.success('Rule deleted');
      queryClient.invalidateQueries({ queryKey: ['maintenance-rules'] });
    },
    onError: () => message.error('Failed to delete rule'),
  });

  const openCreate = () => {
    setEditingRule(null);
    form.resetFields();
    setModalOpen(true);
  };

  const openEdit = (rule: MaintenanceRule) => {
    setEditingRule(rule);
    form.setFieldsValue(rule);
    setModalOpen(true);
  };

  const columns = [
    { title: 'Service Type', dataIndex: 'serviceType', key: 'serviceType' },
    {
      title: 'Interval (Months)',
      dataIndex: 'intervalMonths',
      key: 'intervalMonths',
      render: (v?: number) => v ? `${v} months` : '-',
    },
    {
      title: 'Interval (Km)',
      dataIndex: 'intervalKm',
      key: 'intervalKm',
      render: (v?: number) => v ? `${v.toLocaleString()} km` : '-',
    },
    {
      title: 'Reminder Days Before',
      dataIndex: 'reminderDaysBefore',
      key: 'reminderDaysBefore',
      render: (v: number) => `${v} days`,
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
      render: (_: unknown, record: MaintenanceRule) => (
        <Space>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)}>Edit</Button>
          <Popconfirm
            title="Delete this rule?"
            onConfirm={() => deleteMutation.mutate(record.id)}
          >
            <Button size="small" danger icon={<DeleteOutlined />}>Delete</Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Maintenance Rules</Title>

      <Card
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
            Add Rule
          </Button>
        }
      >
        <Table
          dataSource={rules}
          columns={columns}
          rowKey="id"
          loading={isLoading}
        />
      </Card>

      <Modal
        title={editingRule ? 'Edit Maintenance Rule' : 'Add Maintenance Rule'}
        open={modalOpen}
        onCancel={() => { setModalOpen(false); setEditingRule(null); form.resetFields(); }}
        onOk={() => form.submit()}
        confirmLoading={saveMutation.isPending}
      >
        <Form form={form} layout="vertical" onFinish={(v) => saveMutation.mutate(v)}>
          <Form.Item name="serviceType" label="Service Type" rules={[{ required: true }]}>
            <Input placeholder="e.g. Oil Change, Tire Rotation" />
          </Form.Item>
          <Form.Item name="intervalMonths" label="Interval (Months)">
            <InputNumber min={1} max={120} style={{ width: '100%' }} placeholder="e.g. 6" />
          </Form.Item>
          <Form.Item name="intervalKm" label="Interval (Km)">
            <InputNumber min={1000} style={{ width: '100%' }} placeholder="e.g. 5000" />
          </Form.Item>
          <Form.Item name="reminderDaysBefore" label="Reminder Days Before" rules={[{ required: true }]} initialValue={7}>
            <InputNumber min={1} max={30} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="isActive" label="Active" valuePropName="checked" initialValue={true}>
            <Switch />
          </Form.Item>
        </Form>
      </Modal>
    </Space>
  );
}
