import { useState } from 'react';
import { Table, Button, Modal, Form, Input, Select, Switch, Space, Popconfirm, message, Typography } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

const ROLES = ['SuperAdmin', 'BranchManager', 'Receptionist', 'Technician', 'Accountant'];

interface User {
  id: string;
  fullName: string;
  email?: string;
  phone?: string;
  role: string;
  branchId?: string;
  isActive: boolean;
}

interface Branch {
  id: string;
  name: string;
}

export default function UsersPage() {
  const { t } = useTranslation('auth');
  const { t: tc } = useTranslation();
  const queryClient = useQueryClient();
  const [modalOpen, setModalOpen] = useState(false);
  const [editingUser, setEditingUser] = useState<User | null>(null);
  const [form] = Form.useForm();

  const { data: users, isLoading } = useQuery({
    queryKey: ['users'],
    queryFn: () => apiClient.get('/users').then((r) => r.data as User[]),
  });

  const { data: branches } = useQuery({
    queryKey: ['branches'],
    queryFn: () => apiClient.get('/branches').then((r) => r.data as Branch[]),
  });

  const createMutation = useMutation({
    mutationFn: (values: Partial<User> & { password?: string }) => apiClient.post('/users', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['users'] });
      setModalOpen(false);
      form.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, ...values }: Partial<User> & { id: string }) =>
      apiClient.put(`/users/${id}`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['users'] });
      setModalOpen(false);
      form.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/users/${id}`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['users'] });
      message.success(tc('deleteSuccess'));
    },
  });

  const handleEdit = (user: User) => {
    setEditingUser(user);
    form.setFieldsValue(user);
    setModalOpen(true);
  };

  const handleCreate = () => {
    setEditingUser(null);
    form.resetFields();
    setModalOpen(true);
  };

  const handleSubmit = (values: Partial<User> & { password?: string }) => {
    if (editingUser) {
      updateMutation.mutate({ id: editingUser.id, ...values });
    } else {
      createMutation.mutate(values);
    }
  };

  const columns = [
    { title: tc('name'), dataIndex: 'fullName', key: 'fullName' },
    { title: tc('email'), dataIndex: 'email', key: 'email' },
    { title: tc('phone'), dataIndex: 'phone', key: 'phone' },
    {
      title: tc('role'),
      dataIndex: 'role',
      key: 'role',
      render: (role: string) => t(`roles.${role}` as keyof typeof t),
    },
    {
      title: tc('status'),
      dataIndex: 'isActive',
      key: 'isActive',
      render: (v: boolean) => <Switch checked={v} disabled />,
    },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: User) => (
        <Space>
          <Button icon={<EditOutlined />} size="small" onClick={() => handleEdit(record)} />
          <Popconfirm title={tc('confirmDelete')} onConfirm={() => deleteMutation.mutate(record.id)}>
            <Button icon={<DeleteOutlined />} size="small" danger />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 16 }}>
        <Title level={4}>{tc('management')}</Title>
        <Button type="primary" icon={<PlusOutlined />} onClick={handleCreate}>
          {tc('create')}
        </Button>
      </div>
      <Table columns={columns} dataSource={users} rowKey="id" loading={isLoading} />
      <Modal
        title={editingUser ? tc('edit') : tc('create')}
        open={modalOpen}
        onCancel={() => setModalOpen(false)}
        footer={null}
      >
        <Form form={form} layout="vertical" onFinish={handleSubmit}>
          <Form.Item name="fullName" label={tc('name')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="email" label={tc('email')} rules={[{ type: 'email' }]}>
            <Input />
          </Form.Item>
          <Form.Item name="phone" label={tc('phone')}>
            <Input />
          </Form.Item>
          <Form.Item name="role" label={tc('role')} rules={[{ required: true }]}>
            <Select options={ROLES.map((r) => ({ value: r, label: t(`roles.${r}` as keyof typeof t) }))} />
          </Form.Item>
          <Form.Item name="branchId" label={tc('branch')}>
            <Select
              allowClear
              options={branches?.map((b) => ({ value: b.id, label: b.name }))}
            />
          </Form.Item>
          {!editingUser && (
            <Form.Item name="password" label="Password" rules={[{ required: true }]}>
              <Input.Password />
            </Form.Item>
          )}
          {editingUser && (
            <Form.Item name="isActive" label={tc('active')} valuePropName="checked">
              <Switch />
            </Form.Item>
          )}
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={createMutation.isPending || updateMutation.isPending}>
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
