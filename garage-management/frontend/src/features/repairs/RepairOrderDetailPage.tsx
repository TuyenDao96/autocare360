import { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { Card, Descriptions, Table, Button, Modal, Form, Select, InputNumber, Input, Space, message, Typography, Tag, Timeline, Upload } from 'antd';
import { ArrowLeftOutlined, PlusOutlined, DeleteOutlined, UploadOutlined } from '@ant-design/icons';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import apiClient from '../../lib/apiClient';
import axios from 'axios';

const { Title } = Typography;

const STATUS_COLORS: Record<string, string> = {
  Received: 'blue', Inspecting: 'orange', Quoted: 'purple',
  CustomerApproved: 'cyan', Assigned: 'geekblue', Repairing: 'gold',
  QC: 'lime', Completed: 'green', Cancelled: 'red',
};

const VALID_TRANSITIONS: Record<string, string[]> = {
  Received: ['Inspecting', 'Cancelled'],
  Inspecting: ['Quoted', 'Cancelled'],
  Quoted: ['CustomerApproved', 'Cancelled'],
  CustomerApproved: ['Assigned'],
  Assigned: ['Repairing'],
  Repairing: ['QC'],
  QC: ['Completed', 'Repairing'],
  Completed: [],
  Cancelled: [],
};

export default function RepairOrderDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { t } = useTranslation('repairs');
  const { t: tc } = useTranslation();
  const queryClient = useQueryClient();
  const [addItemOpen, setAddItemOpen] = useState(false);
  const [transitionOpen, setTransitionOpen] = useState(false);
  const [assignOpen, setAssignOpen] = useState(false);
  const [itemForm] = Form.useForm();
  const [transitionForm] = Form.useForm();
  const [assignForm] = Form.useForm();

  const { data: order, isLoading } = useQuery({
    queryKey: ['repair-order', id],
    queryFn: () => apiClient.get(`/repair-orders/${id}`).then((r) => r.data),
  });

  const { data: photos } = useQuery({
    queryKey: ['repair-order-photos', id],
    queryFn: () => apiClient.get(`/repair-orders/${id}/photos`).then((r) => r.data),
  });

  const { data: parts } = useQuery({
    queryKey: ['parts-select'],
    queryFn: () => apiClient.get('/parts').then((r) => r.data.data),
  });

  const { data: technicians } = useQuery({
    queryKey: ['technicians'],
    queryFn: () => apiClient.get('/users').then((r) =>
      (r.data as { role: string; id: string; fullName: string }[]).filter((u) => u.role === 'Technician')
    ),
  });

  const addItemMutation = useMutation({
    mutationFn: (values: Record<string, unknown>) => apiClient.post(`/repair-orders/${id}/items`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['repair-order', id] });
      setAddItemOpen(false);
      itemForm.resetFields();
      message.success(tc('saveSuccess'));
    },
    onError: (err: { response?: { data?: { detail?: string } } }) => {
      message.error(err.response?.data?.detail || tc('error'));
    },
  });

  const removeItemMutation = useMutation({
    mutationFn: (itemId: string) => apiClient.delete(`/repair-orders/${id}/items/${itemId}`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['repair-order', id] });
      message.success(tc('deleteSuccess'));
    },
  });

  const transitionMutation = useMutation({
    mutationFn: (values: { targetStatus: string; notes?: string }) =>
      apiClient.post(`/repair-orders/${id}/transition`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['repair-order', id] });
      setTransitionOpen(false);
      transitionForm.resetFields();
      message.success(tc('saveSuccess'));
    },
    onError: (err: { response?: { data?: { detail?: string } } }) => {
      message.error(err.response?.data?.detail || tc('error'));
    },
  });

  const assignMutation = useMutation({
    mutationFn: (values: { technicianId: string }) =>
      apiClient.post(`/repair-orders/${id}/assignments`, values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['repair-order', id] });
      setAssignOpen(false);
      assignForm.resetFields();
      message.success(tc('saveSuccess'));
    },
  });

  const handlePhotoUpload = async (file: File, photoType: string) => {
    try {
      const urlRes = await apiClient.post('/photos/upload-url', {
        repairOrderId: id,
        originalFilename: file.name,
        contentType: file.type,
        fileSizeBytes: file.size,
      });
      const { presignedUrl, objectKey, bucket } = urlRes.data;

      await axios.put(presignedUrl, file, { headers: { 'Content-Type': file.type } });

      await apiClient.post('/photos/confirm', {
        repairOrderId: id,
        bucket,
        objectKey,
        originalFilename: file.name,
        photoType,
      });

      queryClient.invalidateQueries({ queryKey: ['repair-order-photos', id] });
      message.success('Photo uploaded successfully');
    } catch {
      message.error('Upload failed');
    }
    return false; // prevent default upload
  };

  if (isLoading || !order) return <div>Loading...</div>;

  const nextStatuses = VALID_TRANSITIONS[order.status] || [];

  const itemColumns = [
    { title: t('description'), dataIndex: 'description', key: 'description' },
    { title: tc('status'), dataIndex: 'type', key: 'type' },
    { title: t('quantity'), dataIndex: 'quantity', key: 'quantity' },
    { title: t('unitPrice'), dataIndex: 'unitPrice', key: 'unitPrice', render: (v: number) => `${v?.toLocaleString('vi-VN')}` },
    { title: t('totalPrice'), dataIndex: 'totalPrice', key: 'totalPrice', render: (v: number) => `${v?.toLocaleString('vi-VN')}` },
    {
      title: tc('actions'),
      key: 'actions',
      render: (_: unknown, record: { id: string }) => (
        <Button icon={<DeleteOutlined />} size="small" danger onClick={() => removeItemMutation.mutate(record.id)} />
      ),
    },
  ];

  return (
    <div>
      <Button icon={<ArrowLeftOutlined />} onClick={() => navigate('/repairs')} style={{ marginBottom: 16 }}>
        {tc('back')}
      </Button>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
        <Title level={4}>{t('title')} #{id?.slice(0, 8)}</Title>
        <Space>
          <Tag color={STATUS_COLORS[order.status]} style={{ fontSize: 14, padding: '4px 12px' }}>
            {t(`status.${order.status}` as keyof typeof t)}
          </Tag>
          {nextStatuses.length > 0 && (
            <Button type="primary" onClick={() => setTransitionOpen(true)}>
              {t('transition')}
            </Button>
          )}
        </Space>
      </div>

      <Card style={{ marginBottom: 16 }}>
        <Descriptions column={2}>
          <Descriptions.Item label={t('customer')}>{order.customer?.fullName} - {order.customer?.phone}</Descriptions.Item>
          <Descriptions.Item label={t('vehicle')}>{order.vehicle?.plateNumber} - {order.vehicle?.make} {order.vehicle?.model}</Descriptions.Item>
          <Descriptions.Item label={t('branch')}>{order.branch?.name}</Descriptions.Item>
          <Descriptions.Item label={t('receivedAt')}>{new Date(order.receivedAt).toLocaleDateString('vi-VN')}</Descriptions.Item>
          <Descriptions.Item label={t('totalAmount')}>{order.totalAmount?.toLocaleString('vi-VN')} VND</Descriptions.Item>
          <Descriptions.Item label={t('notes')}>{order.notes}</Descriptions.Item>
        </Descriptions>
      </Card>

      <Card
        title={t('lineItems')}
        extra={<Button icon={<PlusOutlined />} onClick={() => setAddItemOpen(true)}>{t('addItem')}</Button>}
        style={{ marginBottom: 16 }}
      >
        <Table columns={itemColumns} dataSource={order.items || []} rowKey="id" pagination={false} />
      </Card>

      <Card
        title={t('technician')}
        extra={<Button icon={<PlusOutlined />} onClick={() => setAssignOpen(true)}>{t('assignTechnician')}</Button>}
        style={{ marginBottom: 16 }}
      >
        {order.assignments?.map((a: { id: string; technicianName: string; assignedAt: string }) => (
          <div key={a.id}>{a.technicianName} - {new Date(a.assignedAt).toLocaleDateString('vi-VN')}</div>
        ))}
      </Card>

      <Card title={t('photos')} style={{ marginBottom: 16 }}>
        <Space direction="vertical" style={{ width: '100%' }}>
          {['Before', 'After', 'Inspection'].map((photoType) => (
            <div key={photoType}>
              <strong>{t(photoType.toLowerCase() as keyof typeof t)}</strong>
              <Upload
                beforeUpload={(file) => handlePhotoUpload(file, photoType)}
                showUploadList={false}
                accept="image/jpeg,image/png,image/webp"
              >
                <Button icon={<UploadOutlined />} size="small" style={{ marginLeft: 8 }}>Upload</Button>
              </Upload>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, marginTop: 8 }}>
                {(photos || [])
                  .filter((p: { type: string }) => p.type === photoType)
                  .map((p: { id: string; viewUrl: string; originalFilename: string }) => (
                    <img key={p.id} src={p.viewUrl} alt={p.originalFilename} style={{ width: 100, height: 100, objectFit: 'cover', borderRadius: 4 }} />
                  ))}
              </div>
            </div>
          ))}
        </Space>
      </Card>

      <Card title={t('history')}>
        <Timeline
          items={(order.statusHistory || []).map((h: { fromStatus: string; toStatus: string; changedAt: string; notes?: string }) => ({
            color: STATUS_COLORS[h.toStatus],
            children: (
              <div>
                <Tag color={STATUS_COLORS[h.toStatus]}>{t(`status.${h.toStatus}` as keyof typeof t)}</Tag>
                <span style={{ marginLeft: 8, color: '#888' }}>{new Date(h.changedAt).toLocaleString('vi-VN')}</span>
                {h.notes && <div style={{ color: '#666' }}>{h.notes}</div>}
              </div>
            ),
          }))}
        />
      </Card>

      <Modal title={t('addItem')} open={addItemOpen} onCancel={() => setAddItemOpen(false)} footer={null}>
        <Form form={itemForm} layout="vertical" onFinish={(v) => addItemMutation.mutate(v)}>
          <Form.Item name="type" label="Type" rules={[{ required: true }]}>
            <Select options={[{ value: 'Part', label: t('part') }, { value: 'Labor', label: t('labor') }]} />
          </Form.Item>
          <Form.Item noStyle shouldUpdate={(prev, curr) => prev.type !== curr.type}>
            {({ getFieldValue }) =>
              getFieldValue('type') === 'Part' && (
                <Form.Item name="partId" label={t('part')}>
                  <Select
                    showSearch
                    filterOption={(input, option) =>
                      (option?.label as string)?.toLowerCase().includes(input.toLowerCase())
                    }
                    options={parts?.map((p: { id: string; code: string; name: string }) => ({ value: p.id, label: `${p.code} - ${p.name}` }))}
                  />
                </Form.Item>
              )
            }
          </Form.Item>
          <Form.Item name="description" label={t('description')} rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="quantity" label={t('quantity')} rules={[{ required: true }]}>
            <InputNumber min={0.01} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="unitPrice" label={t('unitPrice')} rules={[{ required: true }]}>
            <InputNumber min={0} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={addItemMutation.isPending}>{tc('save')}</Button>
              <Button onClick={() => setAddItemOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>

      <Modal title={t('transition')} open={transitionOpen} onCancel={() => setTransitionOpen(false)} footer={null}>
        <Form form={transitionForm} layout="vertical" onFinish={(v) => transitionMutation.mutate(v)}>
          <Form.Item name="targetStatus" label={tc('status')} rules={[{ required: true }]}>
            <Select options={nextStatuses.map((s) => ({ value: s, label: t(`status.${s}` as keyof typeof t) }))} />
          </Form.Item>
          <Form.Item name="notes" label={t('notes')}>
            <Input.TextArea rows={3} />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={transitionMutation.isPending}>{tc('confirm')}</Button>
              <Button onClick={() => setTransitionOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>

      <Modal title={t('assignTechnician')} open={assignOpen} onCancel={() => setAssignOpen(false)} footer={null}>
        <Form form={assignForm} layout="vertical" onFinish={(v) => assignMutation.mutate(v)}>
          <Form.Item name="technicianId" label={t('technician')} rules={[{ required: true }]}>
            <Select options={technicians?.map((u: { id: string; fullName: string }) => ({ value: u.id, label: u.fullName }))} />
          </Form.Item>
          <Form.Item>
            <Space>
              <Button type="primary" htmlType="submit" loading={assignMutation.isPending}>{tc('save')}</Button>
              <Button onClick={() => setAssignOpen(false)}>{tc('cancel')}</Button>
            </Space>
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
