import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Card, Typography, Space, Progress, Row, Col, Statistic, Button, Tag, Alert, Popconfirm, message } from 'antd';
import { CrownOutlined, WarningOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title, Paragraph } = Typography;

interface UsageData {
  planName: string;
  subscriptionStatus: string;
  trialEndsAt?: string;
  currentPeriodEnd?: string;
  branches: number;
  maxBranches: number;
  users: number;
  maxUsers: number;
  ordersThisMonth: number;
  maxOrdersPerMonth: number;
  storageMb: number;
  maxStorageMb: number;
}

interface Plan {
  id: string;
  name: string;
  priceMonthly: number;
  maxBranches: number;
  maxUsers: number;
  maxOrdersPerMonth: number;
}

function usagePct(used: number, max: number) {
  return max > 0 ? Math.min(100, Math.round((used / max) * 100)) : 0;
}

function pctColor(pct: number) {
  if (pct >= 90) return '#f5222d';
  if (pct >= 75) return '#faad14';
  return '#52c41a';
}

export default function SubscriptionPage() {
  const queryClient = useQueryClient();

  const { data: usage, isLoading } = useQuery<UsageData>({
    queryKey: ['usage'],
    queryFn: () => apiClient.get('/usage').then((r) => r.data),
  });

  const { data: plans = [] } = useQuery<Plan[]>({
    queryKey: ['available-plans'],
    queryFn: () => apiClient.get('/subscription/plans').then((r) => r.data),
  });

  const changePlanMutation = useMutation({
    mutationFn: (planId: string) => apiClient.post('/subscription/change-plan', { planId }),
    onSuccess: () => {
      message.success('Plan changed successfully');
      queryClient.invalidateQueries({ queryKey: ['usage'] });
    },
    onError: (err: unknown) => {
      const axiosErr = err as { response?: { data?: { message?: string } } };
      message.error(axiosErr.response?.data?.message || 'Failed to change plan');
    },
  });

  const isTrial = usage?.subscriptionStatus === 'Trial';
  const trialDaysLeft = usage?.trialEndsAt
    ? Math.max(0, Math.ceil((new Date(usage.trialEndsAt).getTime() - Date.now()) / 86400000))
    : 0;

  const branchPct = usagePct(usage?.branches ?? 0, usage?.maxBranches ?? 1);
  const userPct = usagePct(usage?.users ?? 0, usage?.maxUsers ?? 1);
  const orderPct = usagePct(usage?.ordersThisMonth ?? 0, usage?.maxOrdersPerMonth ?? 1);
  const storagePct = usagePct(usage?.storageMb ?? 0, usage?.maxStorageMb ?? 1);

  const approachingLimit = branchPct >= 80 || userPct >= 80 || orderPct >= 80 || storagePct >= 80;

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Subscription & Usage</Title>

      {isTrial && (
        <Alert
          type="info"
          icon={<CrownOutlined />}
          message={`Pro Trial — ${trialDaysLeft} days remaining`}
          description="You're on a free Pro trial. Upgrade to a paid plan before the trial ends to keep all features."
          showIcon
        />
      )}

      {approachingLimit && (
        <Alert
          type="warning"
          icon={<WarningOutlined />}
          message="Approaching plan limits"
          description="You're using 80% or more of one or more plan limits. Consider upgrading your plan."
          showIcon
        />
      )}

      <Card title="Current Plan" loading={isLoading}>
        <Row gutter={16} align="middle">
          <Col>
            <Statistic
              title="Plan"
              value={usage?.planName ?? '-'}
              prefix={<CrownOutlined />}
            />
          </Col>
          <Col>
            <Tag color={usage?.subscriptionStatus === 'Active' ? 'green' : usage?.subscriptionStatus === 'Trial' ? 'blue' : 'orange'}>
              {usage?.subscriptionStatus}
            </Tag>
          </Col>
          {usage?.currentPeriodEnd && (
            <Col>
              <Paragraph type="secondary" style={{ marginBottom: 0 }}>
                Renews: {new Date(usage.currentPeriodEnd).toLocaleDateString()}
              </Paragraph>
            </Col>
          )}
        </Row>
      </Card>

      <Card title="Usage" loading={isLoading}>
        <Row gutter={[24, 24]}>
          <Col xs={24} sm={12}>
            <Space direction="vertical" style={{ width: '100%' }}>
              <span>Branches: {usage?.branches}/{usage?.maxBranches}</span>
              <Progress percent={branchPct} strokeColor={pctColor(branchPct)} />
            </Space>
          </Col>
          <Col xs={24} sm={12}>
            <Space direction="vertical" style={{ width: '100%' }}>
              <span>Users: {usage?.users}/{usage?.maxUsers}</span>
              <Progress percent={userPct} strokeColor={pctColor(userPct)} />
            </Space>
          </Col>
          <Col xs={24} sm={12}>
            <Space direction="vertical" style={{ width: '100%' }}>
              <span>Orders this month: {usage?.ordersThisMonth}/{usage?.maxOrdersPerMonth}</span>
              <Progress percent={orderPct} strokeColor={pctColor(orderPct)} />
            </Space>
          </Col>
          <Col xs={24} sm={12}>
            <Space direction="vertical" style={{ width: '100%' }}>
              <span>
                Storage: {(usage?.storageMb ?? 0) >= 1024 ? `${((usage?.storageMb ?? 0) / 1024).toFixed(1)} GB` : `${usage?.storageMb ?? 0} MB`}
                {' / '}
                {(usage?.maxStorageMb ?? 0) >= 1024 ? `${((usage?.maxStorageMb ?? 0) / 1024).toFixed(0)} GB` : `${usage?.maxStorageMb ?? 0} MB`}
              </span>
              <Progress percent={storagePct} strokeColor={pctColor(storagePct)} />
            </Space>
          </Col>
        </Row>
      </Card>

      <Card title="Available Plans">
        <Row gutter={[16, 16]}>
          {plans.map((plan) => (
            <Col xs={24} sm={12} lg={8} key={plan.id}>
              <Card
                size="small"
                title={<Tag color="blue">{plan.name}</Tag>}
                extra={
                  plan.name !== usage?.planName ? (
                    <Popconfirm
                      title={`Switch to ${plan.name} plan?`}
                      onConfirm={() => changePlanMutation.mutate(plan.id)}
                    >
                      <Button size="small" type="primary">Select</Button>
                    </Popconfirm>
                  ) : (
                    <Tag color="green">Current</Tag>
                  )
                }
              >
                <Space direction="vertical" size={2}>
                  <span>{plan.maxBranches} branches</span>
                  <span>{plan.maxUsers} users</span>
                  <span>{plan.maxOrdersPerMonth} orders/month</span>
                  <strong>{plan.priceMonthly.toLocaleString()} VND/month</strong>
                </Space>
              </Card>
            </Col>
          ))}
        </Row>
      </Card>
    </Space>
  );
}
