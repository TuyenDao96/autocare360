import { useEffect, useState } from 'react';
import { useNavigate, useSearchParams, Link } from 'react-router-dom';
import { Card, Typography, Space, Spin, Alert, Button } from 'antd';
import { CheckCircleOutlined, CloseCircleOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title, Paragraph } = Typography;

export default function VerifyEmailPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const token = searchParams.get('token');

  const [status, setStatus] = useState<'loading' | 'success' | 'error'>('loading');
  const [errorMessage, setErrorMessage] = useState<string>('');

  useEffect(() => {
    if (!token) {
      setStatus('error');
      setErrorMessage('No verification token provided.');
      return;
    }

    apiClient
      .get('/verify-email', { params: { token } })
      .then(() => setStatus('success'))
      .catch((err: unknown) => {
        const axiosErr = err as { response?: { data?: { message?: string } } };
        setStatus('error');
        setErrorMessage(axiosErr.response?.data?.message || 'Verification failed. The link may have expired.');
      });
  }, [token]);

  return (
    <div style={{ minHeight: '100vh', display: 'flex', alignItems: 'center', justifyContent: 'center', background: '#f0f2f5' }}>
      <Card style={{ width: 480, textAlign: 'center' }}>
        <Space direction="vertical" size="large" style={{ width: '100%' }}>
          {status === 'loading' && (
            <>
              <Spin size="large" />
              <Title level={4}>Verifying your email...</Title>
            </>
          )}

          {status === 'success' && (
            <>
              <CheckCircleOutlined style={{ fontSize: 64, color: '#52c41a' }} />
              <Title level={3} style={{ color: '#52c41a' }}>Email Verified!</Title>
              <Paragraph>
                Your account has been activated. You can now log in and start your 14-day Pro trial.
              </Paragraph>
              <Button type="primary" size="large" onClick={() => navigate('/login')}>
                Go to Login
              </Button>
            </>
          )}

          {status === 'error' && (
            <>
              <CloseCircleOutlined style={{ fontSize: 64, color: '#f5222d' }} />
              <Title level={3} style={{ color: '#f5222d' }}>Verification Failed</Title>
              <Alert type="error" message={errorMessage} showIcon />
              <Space>
                <Button onClick={() => navigate('/register')}>Register Again</Button>
                <Link to="/login">Back to Login</Link>
              </Space>
            </>
          )}
        </Space>
      </Card>
    </div>
  );
}
