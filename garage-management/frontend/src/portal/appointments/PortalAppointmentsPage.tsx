import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Card, Form, Select, DatePicker, Button, Typography, Space, Table, Tag, message, Row, Col, TimePicker } from 'antd';
import { CalendarOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;
const { Option } = Select;

export default function PortalAppointmentsPage() {
  const [form] = Form.useForm();
  const [selectedBranch, setSelectedBranch] = useState<string | null>(null);
  const [selectedDate, setSelectedDate] = useState<dayjs.Dayjs | null>(null);
  const queryClient = useQueryClient();

  const { data: vehicles = [] } = useQuery({
    queryKey: ['portal-vehicles'],
    queryFn: () => apiClient.get('/portal/vehicles').then((r) => r.data),
  });

  const { data: branches = [] } = useQuery({
    queryKey: ['branches'],
    queryFn: () => apiClient.get('/branches').then((r) => r.data),
  });

  const { data: availableSlots = [] } = useQuery({
    queryKey: ['available-slots', selectedBranch, selectedDate?.format('YYYY-MM-DD')],
    queryFn: () => apiClient.get('/appointments/available-slots', {
      params: { branch_id: selectedBranch, date: selectedDate?.format('YYYY-MM-DD') }
    }).then((r) => r.data),
    enabled: !!selectedBranch && !!selectedDate,
  });

  const bookMutation = useMutation({
    mutationFn: (data: Record<string, unknown>) => apiClient.post('/appointments', data),
    onSuccess: () => {
      message.success('Appointment booked successfully!');
      form.resetFields();
      queryClient.invalidateQueries({ queryKey: ['portal-appointments'] });
    },
    onError: () => message.error('Failed to book appointment'),
  });

  const onFinish = (values: Record<string, unknown>) => {
    const date = values.date as dayjs.Dayjs;
    const time = values.time as dayjs.Dayjs;
    bookMutation.mutate({
      branchId: values.branchId,
      customerId: values.customerId,
      vehicleId: values.vehicleId,
      serviceType: values.serviceType,
      scheduledDate: date.format('YYYY-MM-DD'),
      scheduledTime: time.format('HH:mm:ss'),
      durationMinutes: 60,
      notes: values.notes,
    });
  };

  const slotColumns = [
    { title: 'Start', dataIndex: 'startTime', key: 'startTime' },
    { title: 'End', dataIndex: 'endTime', key: 'endTime' },
    { title: 'Capacity', dataIndex: 'maxConcurrent', key: 'maxConcurrent' },
    { title: 'Booked', dataIndex: 'bookedCount', key: 'bookedCount' },
    {
      title: 'Status',
      dataIndex: 'available',
      key: 'available',
      render: (v: boolean) => <Tag color={v ? 'green' : 'red'}>{v ? 'Available' : 'Full'}</Tag>,
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}><CalendarOutlined /> Book Appointment</Title>

      <Row gutter={24}>
        <Col span={14}>
          <Card title="Book New Appointment">
            <Form form={form} layout="vertical" onFinish={onFinish}>
              <Form.Item name="branchId" label="Branch" rules={[{ required: true }]}>
                <Select placeholder="Select branch" onChange={(v) => setSelectedBranch(v)}>
                  {branches.map((b: { id: string; name: string }) => (
                    <Option key={b.id} value={b.id}>{b.name}</Option>
                  ))}
                </Select>
              </Form.Item>

              <Form.Item name="vehicleId" label="Vehicle" rules={[{ required: true }]}>
                <Select placeholder="Select vehicle">
                  {vehicles.map((v: { id: string; plateNumber: string; make: string; model: string }) => (
                    <Option key={v.id} value={v.id}>{v.plateNumber} - {v.make} {v.model}</Option>
                  ))}
                </Select>
              </Form.Item>

              <Form.Item name="serviceType" label="Service Type" rules={[{ required: true }]}>
                <Select placeholder="Select service">
                  <Option value="oil_change">Oil Change</Option>
                  <Option value="tire_rotation">Tire Rotation</Option>
                  <Option value="brake_service">Brake Service</Option>
                  <Option value="general_inspection">General Inspection</Option>
                  <Option value="other">Other</Option>
                </Select>
              </Form.Item>

              <Form.Item name="date" label="Date" rules={[{ required: true }]}>
                <DatePicker
                  style={{ width: '100%' }}
                  disabledDate={(d) => d.isBefore(dayjs(), 'day')}
                  onChange={(d) => setSelectedDate(d)}
                />
              </Form.Item>

              <Form.Item name="time" label="Time" rules={[{ required: true }]}>
                <TimePicker style={{ width: '100%' }} format="HH:mm" minuteStep={30} />
              </Form.Item>

              <Form.Item>
                <Button type="primary" htmlType="submit" loading={bookMutation.isPending} block>
                  Book Appointment
                </Button>
              </Form.Item>
            </Form>
          </Card>
        </Col>

        <Col span={10}>
          <Card title="Available Slots">
            {selectedBranch && selectedDate ? (
              <Table
                dataSource={availableSlots}
                columns={slotColumns}
                rowKey="id"
                pagination={false}
                size="small"
              />
            ) : (
              <Typography.Text type="secondary">Select a branch and date to see available slots</Typography.Text>
            )}
          </Card>
        </Col>
      </Row>
    </Space>
  );
}
