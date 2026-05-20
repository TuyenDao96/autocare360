import { useState } from 'react';
import { Tabs, Table, Button, Modal, Form, Input, InputNumber, Select, Space, Popconfirm, message, Typography, Tag } from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import apiClient from '../../lib/apiClient';
import { useAuthStore } from '../../store/authStore';

const { Title } = Typography;

interface Part {
  id: string;
  code: string;
  name: string;
  unit: string;
  defaultPrice: number;
  lowStockThreshold: number;
}

interface Branch { id: string; name: string; }

export default function InventoryPage() {
  const { t } = useTranslation('inventory');
  const { t: tc } = useTranslation();
  const queryClient = useQueryClient();
  const user = useAuthStore((s) => s.user);
  const [partModalOpen, setPartModalOpen] = useState(false);
  const [editingPart, setEditingPart] = useState<Part | null>(null);
  const [stockModalOpen, setStockModalOpen] = useState(false);
  const [selectedBranch, setSelectedBranch] = useState<string | undefined>();
  const [partForm] = Form.useForm();
  const [stockForm] = Form.useForm();

  const { data: parts, isLoading: partsLoading } = useQuery({
    queryKey: ['parts'],
    queryFn: () => apiClient.get('/parts').then((r) => r.data.data as Part[]),
  });

  const { data: branches } = useQuery({
    queryKey: ['branches'],
    queryFn: () => apiClient.get('/branches').then((r) => r.data as Branch[]),
  });

  const branchId = selectedBranch || user?.branchId || branches?.[0]?.id;

  const { data: branchStock } = useQuery({
    queryKey: ['branch-stock', branchId],
    queryFn: () => branchId ? apiClient.get(`/branches/${branchId}/stock`).then((r) => r.data) : Promise.resolve([]),
    enabled: !!branchId,
  });

  const { data: lowStock } = useQuery({
    queryKey: ['low-stock', branchId],
    queryFn: () => branchId ? apiClient.get(`/branches/${branchId}/stock/low`).then((r) => r.data) : Promise.resolve([]),
    enabled: !!branchId,
  });

  const createPartMutation = useMutation({
    mutationFn: (values: Partial<Part>) => apiClient.post('/parts', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['parts'] });
      setPartModalOpen(false);
      partForm.resetFields();
      message.success(tc('saveSuccess'));
    },
    onError: (err: { response?: { data?: { detail?: string } } }) => {
      message.error(err.response?.data?.detail || tc('error'));
    },
  });

  const updatePartMutation = useMutation({
    mutationFn: ({ id, ...values }: Partial<Part> & { id: string }) => apiClient.put(`/parts/${id}`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['parts'] });
      setPartModalOpen(false);
      partForm.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const deletePartMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/parts/${id}`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['parts'] });
      message.success(tc('deleteSuccess'));
    },
  });

  const stockTxMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) => apiClient.post('/stock-transactions', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['branch-stock', branchId] });
      queryClient.invalidateQueries({ queryKey: ['low-stock', branchId] });
      setStockModalOpen(false);
      stockForm.resetFields();
      message.success(tc('saveSuccess'));
    },
    onError: (err: { response?: { data?: { detail?: string } } }) => {
      message.error(err.response?.data?.detail || tc('error'));
    },
  });

  const partColumns = [
    { title: t('partCode'), dataIndex: 'code', key: 'code' },
    { title: t('partName'), dataIndex: 'name', key: 'name' },
    { title: t('unit'), dataIndex: 'unit', key: 'unit' },
    { title: t('defaultPrice'), dataIndex: 'defaultPrice', key: 'defaultPrice', render: (v: number) => `${v?.toLocaleString('vi-VN')}` },
    { title: t('lowStockThreshold'), dataIndex: 'lowStockThreshold', key: 'lowStockThreshold' },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: Part) => (
        <Space>
          <Button icon={<EditOutlined />} size="small" onClick={() => { setEditingPart(record); partForm.setFieldsValue(record); setPartModalOpen(true); }} />
          <Popconfirm title={tc('confirmDelete')} onConfirm={() => deletePartMutation.mutate(record.id)}>
            <Button icon={<DeleteOutlined />} size="small" danger />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  const stockColumns = [
    { title: t('partCode'), dataIndex: 'partCode', key: 'partCode' },
    { title: t('partName'), dataIndex: 'partName', key: 'partName' },
    { title: t('unit'), dataIndex: 'unit', key: 'unit' },
    { title: t('currentStock'), dataIndex: 'quantity', key: 'quantity' },
    { title: t('lowStockThreshold'), dataIndex: 'lowStockThreshold', key: 'lowStockThreshold' },
    {
      title: tc('status'),
      dataIndex: 'isLowStock',
      key: 'isLowStock',
      render: (v: boolean) => v ? <Tag color="red">{t('lowStock')}</Tag> : <Tag color="green">OK</Tag>,
    },
  ];

  const tabItems = [
    {
      key: 'parts',
      label: t('parts'),
      children: (
        <div>
          <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 16 }}>
            <span />
            <Button type="primary" icon={<PlusOutlined />} onClick={() => { setEditingPart(null); partForm.resetFields(); setPartModalOpen(true); }}>
              {t('createPart')}
            </Button>
          </div>
          <Table columns={partColumns} dataSource={parts} rowKey="id" loading={partsLoading} />
        </div>
      ),
    },
    {
      key: 'stock',
      label: t('branchStock'),
      children: (
        <div>
          <Space style={{ marginBottom: 16 }}>
            <Select
              placeholder={tc('branch')}
              style={{ width: 200 }}
              value={branchId}
              onChange={setSelectedBranch}
              options={branches?.map((b) => ({ value: b.id, label: b.name }))}
            />
            <Button icon={<PlusOutlined />} onClick={() => setStockModalOpen(true)}>
              {t('stockIn')} / {t('stockOut')}
            </Button>
          </Space>
          <Table columns={stockColumns} dataSource={branchStock || []} rowKey="partId" />
        </div>
      ),
    },
    {
      key: 'lowstock',
      label: <span>{t('lowStock')} {lowStock?.length > 0 && <Tag color="red">{lowStock.length}</Tag>}</span>,
      children: (
        <div>
          <Space style={{ marginBottom: 16 }}>
            <Select
              placeholder={tc('branch')}
              style={{ width: 200 }}
              value={branchId}
              onChange={setSelectedBranch}
              options={branches?.map((b) => ({ value: b.id, label: b.name }))}
            />
          </Space>
          <Table
            columns={[
              { title: t('partCode'), dataIndex: 'partCode', key: 'partCode' },
              { title: t('partName'), dataIndex: 'partName', key: 'partName' },
              { title: t('currentStock'), dataIndex: 'quantity', key: 'quantity' },
              { title: t('lowStockThreshold'), dataIndex: 'lowStockThreshold', key: 'lowStockThreshold' },
              { title: 'Deficit', dataIndex: 'deficit', key: 'deficit', render: (v: number) => <Tag color="red">-{v}</Tag> },
            ]}
            dataSource={lowStock || []}
            rowKey="partId"
          />
        </div>
      ),
    },
  ];

  return (
    <div>
      <Title level={4}>{t('title')}</Title>
      <Tabs items={tabItems} />

      <Modal title={editingPart ? t('editPart') : t('createPart')} open={partModalOpen} onCancel={() => setPartModalOpen(false)} footer={null}>
        <Form form={partForm} layout="vertical" onFinish={(v) => editingPart ? updatePartMutation.mutate({ id: editingPart.id, ...v }) : createPartMutation.mutate(v)}>
          {!editingPart && (
            <Form.Item name="code" label={t('partCode')} rules={[{ required: true }]}>
              <Input />
            </Form.Item>
          )}
          <Form.Item name="name" label={t('partName')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="unit" label={t('unit')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="defaultPrice" label={t('defaultPrice')} rules={[{ required: true }]}>
            <InputNumber min={0} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="lowStockThreshold" label={t('lowStockThreshold')} rules={[{ required: true }]}>
            <InputNumber min={0} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={createPartMutation.isPending || updatePartMutation.isPending}>{tc('save')}</Button>
              <Button onClick={() => setPartModalOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>

      <Modal title={`${t('stockIn')} / ${t('stockOut')}`} open={stockModalOpen} onCancel={() => setStockModalOpen(false)} footer={null}>
        <Form form={stockForm} layout="vertical" onFinish={(v) => stockTxMutation.mutate({ ...v, branchId })}>
          <Form.Item name="partId" label={t('parts')} rules={[{ required: true }]}>
            <Select
              showSearch
              filterOption={(input, option) =>
                (option?.label as string)?.toLowerCase().includes(input.toLowerCase())
              }
              options={parts?.map((p) => ({ value: p.id, label: `${p.code} - ${p.name}` }))}
            />
          </Form.Item>
          <Form.Item name="type" label={t('type')} rules={[{ required: true }]}>
            <Select options={[{ value: 'In', label: t('stockIn') }, { value: 'Out', label: t('stockOut') }]} />
          </Form.Item>
          <Form.Item name="quantity" label={t('quantity')} rules={[{ required: true }]}>
            <InputNumber min={0.01} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={stockTxMutation.isPending}>{tc('save')}</Button>
              <Button onClick={() => setStockModalOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
