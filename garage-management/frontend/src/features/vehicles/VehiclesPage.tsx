import { useState } from 'react';
import { Table, Button, Modal, Form, Input, InputNumber, Select, Space, Popconfirm, message, Typography } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined, EyeOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface Vehicle {
  id: string;
  plateNumber: string;
  make: string;
  model: string;
  year: number;
  vin?: string;
  color?: string;
  notes?: string;
  customerId: string;
}

interface Customer {
  id: string;
  fullName: string;
  phone: string;
}

export default function VehiclesPage() {
  const { t } = useTranslation('vehicles');
  const { t: tc } = useTranslation();
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const [modalOpen, setModalOpen] = useState(false);
  const [editingVehicle, setEditingVehicle] = useState<Vehicle | null>(null);
  const [searchPlate, setSearchPlate] = useState('');
  const [form] = Form.useForm();

  const { data, isLoading } = useQuery({
    queryKey: ['vehicles', searchPlate],
    queryFn: () =>
      apiClient.get('/vehicles', { params: { plate: searchPlate || undefined } })
        .then((r) => r.data.data as Vehicle[]),
  });

  const { data: customers } = useQuery({
    queryKey: ['customers-select'],
    queryFn: () => apiClient.get('/customers').then((r) => r.data.data as Customer[]),
  });

  const createMutation = useMutation({
    mutationFn: (values: Partial<Vehicle>) => apiClient.post('/vehicles', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['vehicles'] });
      setModalOpen(false);
      form.resetFields();
      message.success(tc('saveSuccess'));
    },
    onError: (err: { response?: { data?: { detail?: string } } }) => {
      message.error(err.response?.data?.detail || tc('error'));
    },
  });

  const updateMutation = useMutation({
    mutationFn: ({ id, ...values }: Partial<Vehicle> & { id: string }) =>
      apiClient.put(`/vehicles/${id}`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['vehicles'] });
      setModalOpen(false);
      form.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/vehicles/${id}`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['vehicles'] });
      message.success(tc('deleteSuccess'));
    },
  });

  const handleEdit = (vehicle: Vehicle) => {
    setEditingVehicle(vehicle);
    form.setFieldsValue(vehicle);
    setModalOpen(true);
  };

  const handleCreate = () => {
    setEditingVehicle(null);
    form.resetFields();
    setModalOpen(true);
  };

  const handleSubmit = (values: Partial<Vehicle>) => {
    if (editingVehicle) {
      updateMutation.mutate({ id: editingVehicle.id, ...values });
    } else {
      createMutation.mutate(values);
    }
  };

  const columns = [
    { title: t('plateNumber'), dataIndex: 'plateNumber', key: 'plateNumber' },
    { title: t('make'), dataIndex: 'make', key: 'make' },
    { title: t('model'), dataIndex: 'model', key: 'model' },
    { title: t('year'), dataIndex: 'year', key: 'year' },
    { title: t('color'), dataIndex: 'color', key: 'color' },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: Vehicle) => (
        <Space>
          <Button icon={<EyeOutlined />} size="small" onClick={() => navigate(`/vehicles/${record.id}`)} />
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
          {t('createVehicle')}
        </Button>
      </div>
      <Input.Search
        placeholder={t('searchByPlate')}
        onSearch={setSearchPlate}
        style={{ marginBottom: 16, maxWidth: 300 }}
        allowClear
      />
      <Table columns={columns} dataSource={data} rowKey="id" loading={isLoading} />
      <Modal
        title={editingVehicle ? t('editVehicle') : t('createVehicle')}
        open={modalOpen}
        onCancel={() => setModalOpen(false)}
        footer={null}
      >
        <Form form={form} layout="vertical" onFinish={handleSubmit}>
          {!editingVehicle && (
            <Form.Item name="customerId" label={t('customer')} rules={[{ required: true }]}>
              <Select
                showSearch
                filterOption={(input, option) =>
                  (option?.label as string)?.toLowerCase().includes(input.toLowerCase())
                }
                options={customers?.map((c) => ({ value: c.id, label: `${c.fullName} - ${c.phone}` }))}
              />
            </Form.Item>
          )}
          {!editingVehicle && (
            <Form.Item name="plateNumber" label={t('plateNumber')} rules={[{ required: true }]}>
              <Input />
            </Form.Item>
          )}
          <Form.Item name="make" label={t('make')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="model" label={t('model')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="year" label={t('year')} rules={[{ required: true }]}>
            <InputNumber min={1900} max={2030} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="vin" label={t('vin')}>
            <Input />
          </Form.Item>
          <Form.Item name="color" label={t('color')}>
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
