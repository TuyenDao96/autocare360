import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Card, Typography, Space, Button, Alert, Descriptions, Tag, Popconfirm, message } from 'antd';
import { LinkOutlined, DisconnectOutlined, CheckCircleOutlined, CloseCircleOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title, Paragraph } = Typography;

interface ZaloStatus {
  isConnected: boolean;
  oaId?: string;
  connectedAt?: string;
  tokenExpiresAt?: string;
}

export default function ZaloSettingsPage() {
  const queryClient = useQueryClient();

  const { data: status, isLoading } = useQuery<ZaloStatus>({
    queryKey: ['zalo-status'],
    queryFn: () => apiClient.get('/zalo/status').then((r) => r.data),
  });

  const connectMutation = useMutation({
    mutationFn: () => apiClient.post('/zalo/connect').then((r) => r.data),
    onSuccess: (data: { authorizationUrl: string }) => {
      window.location.href = data.authorizationUrl;
    },
    onError: () => message.error('Failed to initiate Zalo connection'),
  });

  const disconnectMutation = useMutation({
    mutationFn: () => apiClient.delete('/zalo/disconnect'),
    onSuccess: () => {
      message.success('Zalo OA disconnected');
      queryClient.invalidateQueries({ queryKey: ['zalo-status'] });
    },
    onError: () => message.error('Failed to disconnect Zalo OA'),
  });

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Zalo OA Integration</Title>

      <Card loading={isLoading}>
        {status?.isConnected ? (
          <Space direction="vertical" style={{ width: '100%' }}>
            <Alert
              type="success"
              icon={<CheckCircleOutlined />}
              message="Zalo OA Connected"
              description="Your Zalo Official Account is connected. Automated messages will be sent to customers."
              showIcon
            />
            <Descriptions bordered column={2} style={{ marginTop: 16 }}>
              <Descriptions.Item label="OA ID">{status.oaId}</Descriptions.Item>
              <Descriptions.Item label="Status">
                <Tag color="green">Active</Tag>
              </Descriptions.Item>
              <Descriptions.Item label="Connected At">
                {status.connectedAt ? new Date(status.connectedAt).toLocaleString() : '-'}
              </Descriptions.Item>
              <Descriptions.Item label="Token Expires">
                {status.tokenExpiresAt ? new Date(status.tokenExpiresAt).toLocaleString() : '-'}
              </Descriptions.Item>
            </Descriptions>
            <Popconfirm
              title="Disconnect Zalo OA?"
              description="This will stop all automated Zalo messages. You can reconnect later."
              onConfirm={() => disconnectMutation.mutate()}
              okText="Disconnect"
              okButtonProps={{ danger: true }}
            >
              <Button
                danger
                icon={<DisconnectOutlined />}
                loading={disconnectMutation.isPending}
              >
                Disconnect Zalo OA
              </Button>
            </Popconfirm>
          </Space>
        ) : (
          <Space direction="vertical" style={{ width: '100%' }}>
            <Alert
              type="warning"
              icon={<CloseCircleOutlined />}
              message="Zalo OA Not Connected"
              description="Connect your Zalo Official Account to enable automated customer notifications for repair order updates, maintenance reminders, and debt reminders."
              showIcon
            />
            <Paragraph style={{ marginTop: 16 }}>
              To connect, you need a Zalo Official Account. Click the button below to authorize
              this application to send messages on behalf of your OA.
            </Paragraph>
            <Button
              type="primary"
              icon={<LinkOutlined />}
              loading={connectMutation.isPending}
              onClick={() => connectMutation.mutate()}
            >
              Connect Zalo OA
            </Button>
          </Space>
        )}
      </Card>
    </Space>
  );
}
