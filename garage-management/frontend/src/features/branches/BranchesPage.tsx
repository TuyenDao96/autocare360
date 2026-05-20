import { useState } from 'react';
import { Table, Button, Modal, Form, Input, Switch, Space, Popconfirm, message, Typography } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface Branch {
  id: string;
  name: string;
  address?: string;
  phone?: string;
  isActive: boolean;
  createdAt: string;
}

export default function BranchesPage() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const [modalOpen, setModalOpen] = useState(false);
  const [editingBranch, setEditingBranch] = useState<Branch | null>(null);
  const [form] = Form.useForm();

  const { data, isLoading } = useQuery({
    queryKey: ['branches'],
    queryFn: () => apiClient.get('/branches').then((r) => r.data as Branch[]),
  });

  const createMutation = useMutation({
    mutationFn: (values: Partial<Branch>) => apiClient.post('/branches', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['branches'] });
      setModalOpen(false);
      form.resetFields();
      message.success(t('saveSuccess'));
    },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, ...values }: Partial<Branch> & { id: string }) =>
      apiClient.put(`/branches/${id}`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['branches'] });
      setModalOpen(false);
      form.resetFields();
      message.success(t('saveSuccess'));
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/branches/${id}`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['branches'] });
      message.success(t('deleteSuccess'));
    },
  });

  const handleEdit = (branch: Branch) => {
    setEditingBranch(branch);
    form.setFieldsValue(branch);
    setModalOpen(true);
  };

  const handleCreate = () => {
    setEditingBranch(null);
    form.resetFields();
    setModalOpen(true);
  };

  const handleSubmit = (values: Partial<Branch>) => {
    if (editingBranch) {
      updateMutation.mutate({ id: editingBranch.id, ...values });
    } else {
      createMutation.mutate(values);
    }
  };

  const columns = [
    { title: t('name'), dataIndex: 'name', key: 'name' },
    { title: t('address'), dataIndex: 'address', key: 'address' },
    { title: t('phone'), dataIndex: 'phone', key: 'phone' },
    {
      title: t('status'),
      dataIndex: 'isActive',
      key: 'isActive',
      render: (v: boolean) => <Switch checked={v} disabled />,
    },
    {
      title: t('actions'),
      key: 'actions',
      render: (_: unknown, record: Branch) => (
        <Space>
          <Button icon={<EditOutlined />} size="small" onClick={() => handleEdit(record)} />
          <Popconfirm title={t('confirmDelete')} onConfirm={() => deleteMutation.mutate(record.id)}>
            <Button icon={<DeleteOutlined />} size="small" danger />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 16 }}>
        <Title level={4}>{t('branch')}</Title>
        <Button type="primary" icon={<PlusOutlined />} onClick={handleCreate}>
          {t('create')}
        </Button>
      </div>
      <Table columns={columns} dataSource={data} rowKey="id" loading={isLoading} />
      <Modal
        title={editingBranch ? t('edit') : t('create')}
        open={modalOpen}
        onCancel={() => setModalOpen(false)}
        footer={null}
      >
        <Form form={form} layout="vertical" onFinish={handleSubmit}>
          <Form.Item name="name" label={t('name')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="address" label={t('address')}>
            <Input />
          </Form.Item>
          <Form.Item name="phone" label={t('phone')}>
            <Input />
          </Form.Item>
          {editingBranch && (
            <Form.Item name="isActive" label={t('active')} valuePropName="checked">
              <Switch />
            </Form.Item>
          )}
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={createMutation.isPending || updateMutation.isPending}>
                {t('save')}
              </Button>
              <Button onClick={() => setModalOpen(false)}>{t('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
