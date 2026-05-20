import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Card, Table, Button, Space, Typography, Form, Select, InputNumber, Popconfirm, message, Modal } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;
const { Option } = Select;

const DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export default function AppointmentSlotsPage() {
  const [modalOpen, setModalOpen] = useState(false);
  const [editingSlot, setEditingSlot] = useState<Record<string, unknown> | null>(null);
  const [form] = Form.useForm();
  const queryClient = useQueryClient();

  const { data: branches = [] } = useQuery({
    queryKey: ['branches'],
    queryFn: () => apiClient.get('/branches').then((r) => r.data),
  });

  const { data: slots = [], isLoading } = useQuery({
    queryKey: ['appointment-slots'],
    queryFn: () => apiClient.get('/appointments/slots').then((r) => r.data),
  });

  const createMutation = useMutation({
    mutationFn: (data: Record<string, unknown>) => apiClient.post('/appointments/slots', data),
    onSuccess: () => { message.success('Slot created'); setModalOpen(false); queryClient.invalidateQueries({ queryKey: ['appointment-slots'] }); },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, data }: { id: string; data: Record<string, unknown> }) => apiClient.put(`/appointments/slots/${id}`, data),
    onSuccess: () => { message.success('Slot updated'); setModalOpen(false); queryClient.invalidateQueries({ queryKey: ['appointment-slots'] }); },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/appointments/slots/${id}`),
    onSuccess: () => { message.success('Slot deleted'); queryClient.invalidateQueries({ queryKey: ['appointment-slots'] }); },
  });

  const openCreate = () => {
    setEditingSlot(null);
    form.resetFields();
    setModalOpen(true);
  };

  const openEdit = (slot: Record<string, unknown>) => {
    setEditingSlot(slot);
    form.setFieldsValue(slot);
    setModalOpen(true);
  };

  const onFinish = (values: Record<string, unknown>) => {
    if (editingSlot) {
      updateMutation.mutate({ id: editingSlot.id as string, data: values });
    } else {
      createMutation.mutate(values);
    }
  };

  const columns = [
    { title: 'Branch', dataIndex: 'branchId', key: 'branchId', render: (id: string) => branches.find((b: { id: string; name: string }) => b.id === id)?.name || id },
    { title: 'Day', dataIndex: 'dayOfWeek', key: 'dayOfWeek', render: (d: number) => DAYS[d] },
    { title: 'Start', dataIndex: 'startTime', key: 'startTime' },
    { title: 'End', dataIndex: 'endTime', key: 'endTime' },
    { title: 'Max Concurrent', dataIndex: 'maxConcurrent', key: 'maxConcurrent' },
    {
      title: 'Actions',
      key: 'actions',
      render: (_: unknown, record: Record<string, unknown>) => (
        <Space>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)}>Edit</Button>
          <Popconfirm title="Delete this slot?" onConfirm={() => deleteMutation.mutate(record.id as string)}>
            <Button size="small" danger icon={<DeleteOutlined />}>Delete</Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <Title level={3}>Appointment Slots Configuration</Title>
        <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>Add Slot</Button>
      </div>

      <Card>
        <Table dataSource={slots} columns={columns} rowKey="id" loading={isLoading} />
      </Card>

      <Modal
        title={editingSlot ? 'Edit Slot' : 'Add Slot'}
        open={modalOpen}
        onCancel={() => setModalOpen(false)}
        onOk={() => form.submit()}
        confirmLoading={createMutation.isPending || updateMutation.isPending}
      >
        <Form form={form} layout="vertical" onFinish={onFinish}>
          <Form.Item name="branchId" label="Branch" rules={[{ required: true }]}>
            <Select placeholder="Select branch">
              {branches.map((b: { id: string; name: string }) => (
                <Option key={b.id} value={b.id}>{b.name}</Option>
              ))}
            </Select>
          </Form.Item>
          <Form.Item name="dayOfWeek" label="Day of Week" rules={[{ required: true }]}>
            <Select placeholder="Select day">
              {DAYS.map((d, i) => <Option key={i} value={i}>{d}</Option>)}
            </Select>
          </Form.Item>
          <Form.Item name="startTime" label="Start Time (HH:mm:ss)" rules={[{ required: true }]}>
            <input className="ant-input" placeholder="08:00:00" />
          </Form.Item>
          <Form.Item name="endTime" label="End Time (HH:mm:ss)" rules={[{ required: true }]}>
            <input className="ant-input" placeholder="17:00:00" />
          </Form.Item>
          <Form.Item name="maxConcurrent" label="Max Concurrent" rules={[{ required: true }]}>
            <InputNumber min={1} max={20} style={{ width: '100%' }} />
          </Form.Item>
        </Form>
      </Modal>
    </Space>
  );
}
