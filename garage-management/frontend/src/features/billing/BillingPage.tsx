import { useState } from 'react';
import { Tabs, Table, Button, Modal, Form, Select, InputNumber, Space, message, Typography, Tag } from 'antd';
import { PlusOutlined, PrinterOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface Invoice {
  id: string;
  invoiceNumber: string;
  totalAmount: number;
  status: string;
  issuedAt?: string;
  createdAt: string;
  repairOrderId: string;
}

const STATUS_COLORS: Record<string, string> = {
  Draft: 'default', Issued: 'blue', Paid: 'green', Partial: 'orange',
};

export default function BillingPage() {
  const { t } = useTranslation('billing');
  const { t: tc } = useTranslation();
  const queryClient = useQueryClient();
  const [generateOpen, setGenerateOpen] = useState(false);
  const [paymentOpen, setPaymentOpen] = useState(false);
  const [selectedInvoice, setSelectedInvoice] = useState<Invoice | null>(null);
  const [generateForm] = Form.useForm();
  const [paymentForm] = Form.useForm();

  const { data: invoices, isLoading } = useQuery({
    queryKey: ['invoices'],
    queryFn: () => apiClient.get('/invoices').then((r) => r.data.data as Invoice[]),
  });

  const { data: debts } = useQuery({
    queryKey: ['debts'],
    queryFn: () => apiClient.get('/reports/debts').then((r) => r.data),
  });

  const { data: repairOrders } = useQuery({
    queryKey: ['repair-orders-select'],
    queryFn: () => apiClient.get('/repair-orders').then((r) => r.data.data),
  });

  const generateMutation = useMutation({
    mutationFn: (values: { repairOrderId: string }) => apiClient.post('/invoices', values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      setGenerateOpen(false);
      generateForm.resetFields();
      message.success(tc('saveSuccess'));
    },
    onError: (err: { response?: { data?: { detail?: string } } }) => {
      message.error(err.response?.data?.detail || tc('error'));
    },
  });

  const issueMutation = useMutation({
    mutationFn: (id: string) => apiClient.put(`/invoices/${id}/status`, { status: 'Issued' }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      message.success(tc('saveSuccess'));
    },
  });

  const paymentMutation = useMutation({
    mutationFn: ({ id, ...values }: { id: string; amount: number; paymentMethod: string; notes?: string }) =>
      apiClient.post(`/invoices/${id}/payments`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
      queryClient.invalidateQueries({ queryKey: ['debts'] });
      setPaymentOpen(false);
      paymentForm.resetFields();
      message.success(tc('saveSuccess'));
    },
    onError: (err: { response?: { data?: { detail?: string } } }) => {
      message.error(err.response?.data?.detail || tc('error'));
    },
  });

  const invoiceColumns = [
    { title: t('invoiceNumber'), dataIndex: 'invoiceNumber', key: 'invoiceNumber' },
    { title: t('totalAmount'), dataIndex: 'totalAmount', key: 'totalAmount', render: (v: number) => `${v?.toLocaleString('vi-VN')} VND` },
    {
      title: tc('status'),
      dataIndex: 'status',
      key: 'status',
      render: (s: string) => <Tag color={STATUS_COLORS[s]}>{t(`status.${s}` as keyof typeof t)}</Tag>,
    },
    { title: t('issuedAt', { ns: 'billing' }), dataIndex: 'issuedAt', key: 'issuedAt', render: (d: string) => d ? new Date(d).toLocaleDateString('vi-VN') : '-' },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: Invoice) => (
        <Space>
          {record.status === 'Draft' && (
            <Button size="small" onClick={() => issueMutation.mutate(record.id)}>{t('issueInvoice')}</Button>
          )}
          {(record.status === 'Issued' || record.status === 'Partial') && (
            <Button size="small" type="primary" onClick={() => { setSelectedInvoice(record); setPaymentOpen(true); }}>
              {t('recordPayment')}
            </Button>
          )}
          <Button
            size="small"
            icon={<PrinterOutlined />}
            onClick={() => window.open(`/api/v1/invoices/${record.id}/print`, '_blank')}
          >
            {t('printInvoice')}
          </Button>
        </Space>
      ),
    },
  ];

  const debtColumns = [
    { title: tc('name'), dataIndex: 'customerName', key: 'customerName' },
    { title: tc('phone'), dataIndex: 'customerPhone', key: 'customerPhone' },
    { title: t('outstandingBalance'), dataIndex: 'outstandingBalance', key: 'outstandingBalance', render: (v: number) => `${v?.toLocaleString('vi-VN')} VND` },
  ];

  const tabItems = [
    {
      key: 'invoices',
      label: t('invoices'),
      children: (
        <div>
          <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 16 }}>
            <span />
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setGenerateOpen(true)}>
              {t('generateInvoice')}
            </Button>
          </div>
          <Table columns={invoiceColumns} dataSource={invoices} rowKey="id" loading={isLoading} />
        </div>
      ),
    },
    {
      key: 'debts',
      label: t('debtReport'),
      children: (
        <Table columns={debtColumns} dataSource={debts || []} rowKey="customerId" />
      ),
    },
  ];

  return (
    <div>
      <Title level={4}>{t('title')}</Title>
      <Tabs items={tabItems} />

      <Modal title={t('generateInvoice')} open={generateOpen} onCancel={() => setGenerateOpen(false)} footer={null}>
        <Form form={generateForm} layout="vertical" onFinish={(v) => generateMutation.mutate(v)}>
          <Form.Item name="repairOrderId" label="Repair Order" rules={[{ required: true }]}>
            <Select
              showSearch
              filterOption={(input, option) =>
                (option?.label as string)?.toLowerCase().includes(input.toLowerCase())
              }
              options={repairOrders?.map((r: { id: string; status: string }) => ({
                value: r.id,
                label: `${r.id.slice(0, 8)} - ${r.status}`,
              }))}
            />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={generateMutation.isPending}>{tc('save')}</Button>
              <Button onClick={() => setGenerateOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>

      <Modal title={t('recordPayment')} open={paymentOpen} onCancel={() => setPaymentOpen(false)} footer={null}>
        <Form form={paymentForm} layout="vertical" onFinish={(v) => paymentMutation.mutate({ id: selectedInvoice!.id, ...v })}>
          <Form.Item name="amount" label={tc('amount')} rules={[{ required: true }]}>
            <InputNumber min={0.01} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="paymentMethod" label="Payment Method" rules={[{ required: true }]}>
            <Select options={[
              { value: 'Cash', label: t('paymentMethod.Cash') },
              { value: 'BankTransfer', label: t('paymentMethod.BankTransfer') },
              { value: 'Card', label: t('paymentMethod.Card') },
              { value: 'Other', label: t('paymentMethod.Other') },
            ]} />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={paymentMutation.isPending}>{tc('save')}</Button>
              <Button onClick={() => setPaymentOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
