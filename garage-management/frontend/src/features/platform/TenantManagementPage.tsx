import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Card, Table, Typography, Space, Button, Tag, Popconfirm, message, Modal, Select,
} from 'antd';
import { StopOutlined, CheckOutlined, DeleteOutlined, CrownOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface Tenant {
  id: string;
  name: string;
  slug: string;
  status: string;
  contactEmail?: string;
  planName?: string;
  subscriptionStatus?: string;
  createdAt: string;
}

interface Plan {
  id: string;
  name: string;
}

export default function TenantManagementPage() {
  const queryClient = useQueryClient();
  const [assignPlanModal, setAssignPlanModal] = useState<{ open: boolean; tenantId: string | null }>({ open: false, tenantId: null });
  const [selectedPlanId, setSelectedPlanId] = useState<string>('');

  const { data: tenants = [], isLoading } = useQuery<Tenant[]>({
    queryKey: ['platform-tenants'],
    queryFn: () => apiClient.get('/platform/tenants').then((r) => r.data),
  });

  const { data: plans = [] } = useQuery<Plan[]>({
    queryKey: ['platform-plans'],
    queryFn: () => apiClient.get('/platform/plans').then((r) => r.data),
  });

  const suspendMutation = useMutation({
    mutationFn: (id: string) => apiClient.post(`/platform/tenants/${id}/suspend`),
    onSuccess: () => { message.success('Tenant suspended'); queryClient.invalidateQueries({ queryKey: ['platform-tenants'] }); },
    onError: () => message.error('Failed to suspend tenant'),
  });

  const reactivateMutation = useMutation({
    mutationFn: (id: string) => apiClient.post(`/platform/tenants/${id}/reactivate`),
    onSuccess: () => { message.success('Tenant reactivated'); queryClient.invalidateQueries({ queryKey: ['platform-tenants'] }); },
    onError: () => message.error('Failed to reactivate tenant'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => apiClient.delete(`/platform/tenants/${id}`),
    onSuccess: () => { message.success('Tenant deleted'); queryClient.invalidateQueries({ queryKey: ['platform-tenants'] }); },
    onError: () => message.error('Failed to delete tenant'),
  });

  const assignPlanMutation = useMutation({
    mutationFn: ({ tenantId, planId }: { tenantId: string; planId: string }) =>
      apiClient.post(`/platform/tenants/${tenantId}/subscription`, { planId }),
    onSuccess: () => {
      message.success('Plan assigned');
      queryClient.invalidateQueries({ queryKey: ['platform-tenants'] });
      setAssignPlanModal({ open: false, tenantId: null });
    },
    onError: () => message.error('Failed to assign plan'),
  });

  const columns = [
    { title: 'Name', dataIndex: 'name', key: 'name' },
    { title: 'Slug', dataIndex: 'slug', key: 'slug' },
    { title: 'Email', dataIndex: 'contactEmail', key: 'contactEmail' },
    {
      title: 'Plan',
      dataIndex: 'planName',
      key: 'planName',
      render: (v?: string) => v ? <Tag color="blue">{v}</Tag> : <Tag>No Plan</Tag>,
    },
    {
      title: 'Status',
      dataIndex: 'status',
      key: 'status',
      render: (v: string) => (
        <Tag color={v === 'Active' ? 'green' : v === 'Suspended' ? 'red' : 'orange'}>{v}</Tag>
      ),
    },
    {
      title: 'Joined',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (v: string) => new Date(v).toLocaleDateString(),
    },
    {
      title: 'Actions',
      key: 'actions',
      render: (_: unknown, record: Tenant) => (
        <Space>
          <Button
            size="small"
            icon={<CrownOutlined />}
            onClick={() => { setAssignPlanModal({ open: true, tenantId: record.id }); setSelectedPlanId(''); }}
          >
            Plan
          </Button>
          {record.status === 'Active' ? (
            <Popconfirm title="Suspend this tenant?" onConfirm={() => suspendMutation.mutate(record.id)}>
              <Button size="small" danger icon={<StopOutlined />}>Suspend</Button>
            </Popconfirm>
          ) : (
            <Popconfirm title="Reactivate this tenant?" onConfirm={() => reactivateMutation.mutate(record.id)}>
              <Button size="small" icon={<CheckOutlined />} style={{ color: '#52c41a' }}>Reactivate</Button>
            </Popconfirm>
          )}
          <Popconfirm title="Delete this tenant? This cannot be undone." onConfirm={() => deleteMutation.mutate(record.id)}>
            <Button size="small" danger icon={<DeleteOutlined />}>Delete</Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Tenant Management</Title>

      <Card>
        <Table dataSource={tenants} columns={columns} rowKey="id" loading={isLoading} />
      </Card>

      <Modal
        title="Assign Subscription Plan"
        open={assignPlanModal.open}
        onCancel={() => setAssignPlanModal({ open: false, tenantId: null })}
        onOk={() => {
          if (assignPlanModal.tenantId && selectedPlanId) {
            assignPlanMutation.mutate({ tenantId: assignPlanModal.tenantId, planId: selectedPlanId });
          }
        }}
        confirmLoading={assignPlanMutation.isPending}
        okButtonProps={{ disabled: !selectedPlanId }}
      >
        <Select
          style={{ width: '100%' }}
          placeholder="Select a plan"
          value={selectedPlanId || undefined}
          onChange={setSelectedPlanId}
          options={plans.map((p) => ({ value: p.id, label: p.name }))}
        />
      </Modal>
    </Space>
  );
}
