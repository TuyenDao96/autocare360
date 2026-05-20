import { useQuery } from '@tanstack/react-query';
import { Card, Table, Typography, Space, Progress, Tag, Alert } from 'antd';
import { WarningOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title } = Typography;

interface TenantUsage {
  tenantId: string;
  tenantName: string;
  planName: string;
  branches: number;
  maxBranches: number;
  users: number;
  maxUsers: number;
  ordersThisMonth: number;
  maxOrdersPerMonth: number;
  storageMb: number;
  maxStorageMb: number;
}

function usagePercent(used: number, max: number) {
  if (max <= 0) return 0;
  return Math.min(100, Math.round((used / max) * 100));
}

function usageColor(pct: number) {
  if (pct >= 90) return '#f5222d';
  if (pct >= 75) return '#faad14';
  return '#52c41a';
}

export default function UsageOverviewPage() {
  const { data: usageList = [], isLoading } = useQuery<TenantUsage[]>({
    queryKey: ['platform-usage'],
    queryFn: () => apiClient.get('/platform/usage').then((r) => r.data),
  });

  const approachingLimit = usageList.filter((u) =>
    usagePercent(u.branches, u.maxBranches) >= 80 ||
    usagePercent(u.users, u.maxUsers) >= 80 ||
    usagePercent(u.ordersThisMonth, u.maxOrdersPerMonth) >= 80
  );

  const columns = [
    { title: 'Tenant', dataIndex: 'tenantName', key: 'tenantName' },
    {
      title: 'Plan',
      dataIndex: 'planName',
      key: 'planName',
      render: (v: string) => <Tag color="blue">{v}</Tag>,
    },
    {
      title: 'Branches',
      key: 'branches',
      render: (_: unknown, r: TenantUsage) => {
        const pct = usagePercent(r.branches, r.maxBranches);
        return (
          <Space direction="vertical" size={2} style={{ width: 120 }}>
            <span>{r.branches}/{r.maxBranches}</span>
            <Progress percent={pct} strokeColor={usageColor(pct)} size="small" showInfo={false} />
          </Space>
        );
      },
    },
    {
      title: 'Users',
      key: 'users',
      render: (_: unknown, r: TenantUsage) => {
        const pct = usagePercent(r.users, r.maxUsers);
        return (
          <Space direction="vertical" size={2} style={{ width: 120 }}>
            <span>{r.users}/{r.maxUsers}</span>
            <Progress percent={pct} strokeColor={usageColor(pct)} size="small" showInfo={false} />
          </Space>
        );
      },
    },
    {
      title: 'Orders/Month',
      key: 'orders',
      render: (_: unknown, r: TenantUsage) => {
        const pct = usagePercent(r.ordersThisMonth, r.maxOrdersPerMonth);
        return (
          <Space direction="vertical" size={2} style={{ width: 120 }}>
            <span>{r.ordersThisMonth}/{r.maxOrdersPerMonth}</span>
            <Progress percent={pct} strokeColor={usageColor(pct)} size="small" showInfo={false} />
          </Space>
        );
      },
    },
    {
      title: 'Storage',
      key: 'storage',
      render: (_: unknown, r: TenantUsage) => {
        const pct = usagePercent(r.storageMb, r.maxStorageMb);
        const label = r.storageMb >= 1024 ? `${(r.storageMb / 1024).toFixed(1)} GB` : `${r.storageMb} MB`;
        const maxLabel = r.maxStorageMb >= 1024 ? `${(r.maxStorageMb / 1024).toFixed(0)} GB` : `${r.maxStorageMb} MB`;
        return (
          <Space direction="vertical" size={2} style={{ width: 140 }}>
            <span>{label}/{maxLabel}</span>
            <Progress percent={pct} strokeColor={usageColor(pct)} size="small" showInfo={false} />
          </Space>
        );
      },
    },
  ];

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Usage Overview</Title>

      {approachingLimit.length > 0 && (
        <Alert
          type="warning"
          icon={<WarningOutlined />}
          message={`${approachingLimit.length} tenant(s) approaching plan limits`}
          description={approachingLimit.map((u) => u.tenantName).join(', ')}
          showIcon
        />
      )}

      <Card>
        <Table
          dataSource={usageList}
          columns={columns}
          rowKey="tenantId"
          loading={isLoading}
        />
      </Card>
    </Space>
  );
}
