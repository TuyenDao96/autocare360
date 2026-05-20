import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Card, Table, Tag, Button, Space, Typography, Select, DatePicker, Popconfirm, message, Modal, Form, Input } from 'antd';
import { CalendarOutlined, CheckOutlined, CloseOutlined, SwapOutlined, LoginOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;
const { Option } = Select;

const statusColors: Record<string, string> = {
  Pending: 'orange', Confirmed: 'blue', Cancelled: 'red', CheckedIn: 'green', Completed: 'purple',
};

export default function AppointmentsPage() {
  const [statusFilter, setStatusFilter] = useState<string | undefined>();
  const [dateFilter, setDateFilter] = useState<dayjs.Dayjs | null>(null);
  const [rescheduleModal, setRescheduleModal] = useState<{ open: boolean; id: string | null }>({ open: false, id: null });
  const [rescheduleForm] = Form.useForm();
  const queryClient = useQueryClient();

  const { data: appointments = [], isLoading } = useQuery({
    queryKey: ['appointments', statusFilter, dateFilter?.format('YYYY-MM-DD')],
    queryFn: () => apiClient.get('/appointments', {
      params: {
        status: statusFilter,
        date: dateFilter?.format('YYYY-MM-DD'),
      }
    }).then((r) => r.data),
  });

  const confirmMutation = useMutation({
    mutationFn: (id: string) => apiClient.post(`/appointments/${id}/confirm`),
    onSuccess: () => { message.success('Appointment confirmed'); queryClient.invalidateQueries({ queryKey: ['appointments'] }); },
  });

  const cancelMutation = useMutation({
    mutationFn: (id: string) => apiClient.post(`/appointments/${id}/cancel`),
    onSuccess: () => { message.success('Appointment cancelled'); queryClient.invalidateQueries({ queryKey: ['appointments'] }); },
  });

  const checkInMutation = useMutation({
    mutationFn: (id: string) => apiClient.post(`/appointments/${id}/check-in`),
    onSuccess: (data) => {
      message.success(`Checked in. Repair order created: ${data.data.repairOrderId}`);
      queryClient.invalidateQueries({ queryKey: ['appointments'] });
    },
  });

  const rescheduleMutation = useMutation({
    mutationFn: ({ id, data }: { id: string; data: Record<string, unknown> }) =>
      apiClient.post(`/appointments/${id}/reschedule`, data),
    onSuccess: () => {
      message.success('Appointment rescheduled');
      setRescheduleModal({ open: false, id: null });
      queryClient.invalidateQueries({ queryKey: ['appointments'] });
    },
  });

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  const columns: any[] = [
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (s: string) => <Tag color={statusColors[s] || 'default'}>{s}</Tag>,
    },
    {
      title: 'Customer',
      dataIndex: 'customer',
      key: 'customer',
      render: (c: { fullName: string; phone: string }) => `${c.fullName} (${c.phone})`,
    },
    {
      title: 'Vehicle',
      dataIndex: 'vehicle',
      key: 'vehicle',
      render: (v: { plateNumber: string; make: string; model: string }) => `${v.plateNumber} - ${v.make} ${v.model}`,
    },
    {
      title: 'Date & Time',
      key: 'datetime',
      render: (_: unknown, r: { scheduledDate: string; scheduledTime: string }) =>
        `${new Date(r.scheduledDate).toLocaleDateString()} ${r.scheduledTime}`,
    },
    { title: 'Service', dataIndex: 'serviceType', key: 'serviceType' },
    {
      title: 'Repair Order',
      dataIndex: 'repairOrderId',
      key: 'repairOrderId',
      render: (id: string) => id ? <Tag color="green">Created</Tag> : '-',
    },
    {
      title: 'Actions',
      key: 'actions',
      render: (_: unknown, record: { id: string; status: string }) => (
        <Space size="small">
          {record.status === 'Pending' && (
            <Button size="small" icon={<CheckOutlined />} onClick={() => confirmMutation.mutate(record.id)}>
              Confirm
            </Button>
          )}
          {(record.status === 'Pending' || record.status === 'Confirmed') && (
            <>
              <Button size="small" icon={<LoginOutlined />} type="primary"
                onClick={() => checkInMutation.mutate(record.id)}>
                Check In
              </Button>
              <Button size="small" icon={<SwapOutlined />}
                onClick={() => setRescheduleModal({ open: true, id: record.id })}>
                Reschedule
              </Button>
              <Popconfirm title="Cancel this appointment?" onConfirm={() => cancelMutation.mutate(record.id)}>
                <Button size="small" danger icon={<CloseOutlined />}>Cancel</Button>
              </Popconfirm>
            </>
          )}
        </Space>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}><CalendarOutlined /> Appointments</Title>

      <Card>
        <Space style={{ marginBottom: 16 }}>
          <Select
            placeholder="Filter by status"
            allowClear
            style={{ width: 160 }}
            onChange={setStatusFilter}
          >
            {['Pending', 'Confirmed', 'Cancelled', 'CheckedIn', 'Completed'].map((s) => (
              <Option key={s} value={s}>{s}</Option>
            ))}
          </Select>
          <DatePicker placeholder="Filter by date" onChange={setDateFilter} />
        </Space>

        <Table
          dataSource={appointments}
          columns={columns}
          rowKey="id"
          loading={isLoading}
          pagination={{ pageSize: 20 }}
        />
      </Card>

      <Modal
        title="Reschedule Appointment"
        open={rescheduleModal.open}
        onCancel={() => setRescheduleModal({ open: false, id: null })}
        onOk={() => {
          rescheduleForm.validateFields().then((values) => {
            rescheduleMutation.mutate({
              id: rescheduleModal.id!,
              data: {
                newDate: values.date.format('YYYY-MM-DD'),
                newTime: values.time.format('HH:mm:ss'),
              },
            });
          });
        }}
      >
        <Form form={rescheduleForm} layout="vertical">
          <Form.Item name="date" label="New Date" rules={[{ required: true }]}>
            <DatePicker style={{ width: '100%' }} disabledDate={(d) => d.isBefore(dayjs(), 'day')} />
          </Form.Item>
          <Form.Item name="time" label="New Time" rules={[{ required: true }]}>
            <Input placeholder="HH:mm" />
          </Form.Item>
        </Form>
      </Modal>
    </Space>
  );
}
