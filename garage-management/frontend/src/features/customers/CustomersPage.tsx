import { useState } from 'react';
import { Table, Button, Modal, Form, Input, Space, Popconfirm, message, Typography } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined, EyeOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface Customer {
  id: string;
  fullName: string;
  phone: string;
  email?: string;
  address?: string;
  notes?: string;
  createdAt: string;
}

export default function CustomersPage() {
  const { t } = useTranslation('customers');
  const { t: tc } = useTranslation();
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const [modalOpen, setModalOpen] = useState(false);
  const [editingCustomer, setEditingCustomer] = useState<Customer | null>(null);
  const [searchPhone, setSearchPhone] = useState('');
  const [form] = Form.useForm();

  const { data, isLoading } = useQuery({
    queryKey: ['customers', searchPhone],
    queryFn: () =>
      apiClient.get('/customers', { params: { phone: searchPhone || undefined } })
        .then((r) => r.data.data as Customer[]),
  });

  const createMutation = useMutation({
    mutationFn: (values: Partial<Customer>) => apiClient.post('/customers', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customers'] });
      setModalOpen(false);
      form.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, ...values }: Partial<Customer> & { id: string }) =>
      apiClient.put(`/customers/${id}`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customers'] });
      setModalOpen(false);
      form.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/customers/${id}`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customers'] });
      message.success(tc('deleteSuccess'));
    },
  });

  const handleEdit = (customer: Customer) => {
    setEditingCustomer(customer);
    form.setFieldsValue(customer);
    setModalOpen(true);
  };

  const handleCreate = () => {
    setEditingCustomer(null);
    form.resetFields();
    setModalOpen(true);
  };

  const handleSubmit = (values: Partial<Customer>) => {
    if (editingCustomer) {
      updateMutation.mutate({ id: editingCustomer.id, ...values });
    } else {
      createMutation.mutate(values);
    }
  };

  const columns = [
    { title: t('fullName'), dataIndex: 'fullName', key: 'fullName' },
    { title: t('phone'), dataIndex: 'phone', key: 'phone' },
    { title: t('email'), dataIndex: 'email', key: 'email' },
    { title: t('address'), dataIndex: 'address', key: 'address' },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: Customer) => (
        <Space>
          <Button icon={<EyeOutlined />} size="small" onClick={() => navigate(`/customers/${record.id}`)} />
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
        <Title level={4}>{t('title')}</Title>
        <Button type="primary" icon={<PlusOutlined />} onClick={handleCreate}>
          {t('createCustomer')}
        </Button>
      </div>
      <Input.Search
        placeholder={t('searchByPhone')}
        onSearch={setSearchPhone}
        style={{ marginBottom: 16, maxWidth: 300 }}
        allowClear
      />
      <Table columns={columns} dataSource={data} rowKey="id" loading={isLoading} />
      <Modal
        title={editingCustomer ? tc('edit') : t('createCustomer')}
        open={modalOpen}
        onCancel={() => setModalOpen(false)}
        footer={null}
      >
        <Form form={form} layout="vertical" onFinish={handleSubmit}>
          <Form.Item name="fullName" label={t('fullName')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="phone" label={t('phone')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="email" label={t('email')} rules={[{ type: 'email' }]}>
            <Input />
          </Form.Item>
          <Form.Item name="address" label={t('address')}>
            <Input />
          </Form.Item>
          <Form.Item name="notes" label={t('notes')}>
            <Input.TextArea rows={3} />
          </Form.Item>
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
