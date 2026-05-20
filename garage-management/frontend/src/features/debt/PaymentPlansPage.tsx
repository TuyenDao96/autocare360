import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Card, Table, Typography, Space, Button, Modal, Form, InputNumber, Select,
  Tag, Popconfirm, message, Descriptions,
} from 'antd';
import { PlusOutlined, DollarOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface Installment {
  id: string;
  dueDate: string;
  amount: number;
  status: string;
  paidAt?: string;
}

interface PaymentPlan {
  id: string;
  customerName: string;
  invoiceId: string;
  totalAmount: number;
  installmentCount: number;
  status: string;
  installments: Installment[];
}

interface Invoice {
  id: string;
  invoiceNumber: string;
  totalAmount: number;
  customerName: string;
}

export default function PaymentPlansPage() {
  const queryClient = useQueryClient();
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [detailPlan, setDetailPlan] = useState<PaymentPlan | null>(null);
  const [form] = Form.useForm();

  const { data: plans = [], isLoading } = useQuery<PaymentPlan[]>({
    queryKey: ['payment-plans'],
    queryFn: () => apiClient.get('/payment-plans').then((r) => r.data),
  });

  const { data: unpaidInvoices = [] } = useQuery<Invoice[]>({
    queryKey: ['unpaid-invoices'],
    queryFn: () => apiClient.get('/billing/invoices', { params: { status: 'Unpaid' } }).then((r) => r.data),
    enabled: createModalOpen,
  });

  const createMutation = useMutation({
    mutationFn: (values: { invoiceId: string; installmentCount: number }) =>
      apiClient.post('/payment-plans', values),
    onSuccess: () => {
      message.success('Payment plan created');
      queryClient.invalidateQueries({ queryKey: ['payment-plans'] });
      setCreateModalOpen(false);
      form.resetFields();
    },
    onError: () => message.error('Failed to create payment plan'),
  });

  const recordPaymentMutation = useMutation({
    mutationFn: ({ planId, installmentId }: { planId: string; installmentId: string }) =>
      apiClient.post(`/payment-plans/${planId}/installments/${installmentId}/pay`),
    onSuccess: () => {
      message.success('Payment recorded');
      queryClient.invalidateQueries({ queryKey: ['payment-plans'] });
      if (detailPlan) {
        apiClient.get(`/payment-plans/${detailPlan.id}`).then((r) => setDetailPlan(r.data));
      }
    },
    onError: () => message.error('Failed to record payment'),
  });

  const planColumns = [
    { title: 'Customer', dataIndex: 'customerName', key: 'customerName' },
    {
      title: 'Total Amount',
      dataIndex: 'totalAmount',
      key: 'totalAmount',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    { title: 'Installments', dataIndex: 'installmentCount', key: 'installmentCount' },
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (v: string) => (
        <Tag color={v === 'Completed' ? 'green' : v === 'Defaulted' ? 'red' : v === 'Active' ? 'blue' : 'default'}>{v}</Tag>
      ),
    },
    {
      title: 'Actions',
      key: 'actions',
      render: (_: unknown, record: PaymentPlan) => (
        <Button size="small" onClick={() => setDetailPlan(record)}>View Installments</Button>
      ),
    },
  ];

  const installmentColumns = [
    {
      title: 'Due Date',
      dataIndex: 'dueDate',
      key: 'dueDate',
      render: (v: string) => new Date(v).toLocaleDateString(),
    },
    {
      title: 'Amount',
      dataIndex: 'amount',
      key: 'amount',
      render: (v: number) => `${v.toLocaleString()} VND`,
    },
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (v: string) => (
        <Tag color={v === 'Paid' ? 'green' : v === 'Overdue' ? 'red' : 'default'}>{v}</Tag>
      ),
    },
    {
      title: 'Paid At',
      dataIndex: 'paidAt',
      key: 'paidAt',
      render: (v?: string) => v ? new Date(v).toLocaleDateString() : '-',
    },
    {
      title: 'Actions',
      key: 'actions',
      render: (_: unknown, record: Installment) =>
        record.status !== 'Paid' && detailPlan ? (
          <Popconfirm
            title="Record payment for this installment?"
            onConfirm={() => recordPaymentMutation.mutate({ planId: detailPlan.id, installmentId: record.id })}
          >
            <Button size="small" icon={<DollarOutlined />} type="primary">Record Payment</Button>
          </Popconfirm>
        ) : null,
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Payment Plans</Title>

      <Card
        extra={
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateModalOpen(true)}>
            Create Plan
          </Button>
        }
      >
        <Table dataSource={plans} columns={planColumns} rowKey="id" loading={isLoading} />
      </Card>

      <Modal
        title="Create Payment Plan"
        open={createModalOpen}
        onCancel={() => { setCreateModalOpen(false); form.resetFields(); }}
        onOk={() => form.submit()}
        confirmLoading={createMutation.isPending}
      >
        <Form form={form} layout="vertical" onFinish={(v) => createMutation.mutate(v)}>
          <Form.Item name="invoiceId" label="Invoice" rules={[{ required: true }]}>
            <Select
              placeholder="Select an unpaid invoice"
              options={unpaidInvoices.map((inv) => ({
                value: inv.id,
                label: `${inv.invoiceNumber} — ${inv.customerName} — ${inv.totalAmount.toLocaleString()} VND`,
              }))}
            />
          </Form.Item>
          <Form.Item name="installmentCount" label="Number of Installments" rules={[{ required: true }]} initialValue={3}>
            <InputNumber min={2} max={12} style={{ width: '100%' }} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={`Installments — ${detailPlan?.customerName}`}
        open={!!detailPlan}
        onCancel={() => setDetailPlan(null)}
        footer={null}
        width={700}
      >
        {detailPlan && (
          <Space direction="vertical" style={{ width: '100%' }}>
            <Descriptions size="small" bordered>
              <Descriptions.Item label="Total">{detailPlan.totalAmount.toLocaleString()} VND</Descriptions.Item>
              <Descriptions.Item label="Status">
                <Tag color={detailPlan.status === 'Completed' ? 'green' : detailPlan.status === 'Defaulted' ? 'red' : 'blue'}>
                  {detailPlan.status}
                </Tag>
              </Descriptions.Item>
            </Descriptions>
            <Table
              dataSource={detailPlan.installments}
              columns={installmentColumns}
              rowKey="id"
              pagination={false}
              size="small"
            />
          </Space>
        )}
      </Modal>
    </Space>
  );
}
