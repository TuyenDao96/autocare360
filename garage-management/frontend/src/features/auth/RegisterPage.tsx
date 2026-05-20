import { useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { Card, Form, Input, Button, Typography, Space, Alert, Steps } from 'antd';
import { UserOutlined, MailOutlined, LockOutlined, ShopOutlined } from '@ant-design/icons';
import apiClient from '../../lib/apiClient';

const { Title, Paragraph } = Typography;

interface RegisterForm {
  tenantName: string;
  slug: string;
  contactEmail: string;
  adminFullName: string;
  password: string;
  confirmPassword: string;
}

export default function RegisterPage() {
  const navigate = useNavigate();
  const [form] = Form.useForm<RegisterForm>();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState(false);

  const handleSubmit = async (values: RegisterForm) => {
    setLoading(true);
    setError(null);
    try {
      await apiClient.post('/register', {
        tenantName: values.tenantName,
        slug: values.slug,
        contactEmail: values.contactEmail,
        adminFullName: values.adminFullName,
        password: values.password,
      });
      setSuccess(true);
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { message?: string } } };
      setError(axiosErr.response?.data?.message || 'Registration failed. Please try again.');
    } finally {
      setLoading(false);
    }
  };

  if (success) {
    return (
      <div style={{ minHeight: '100vh', display: 'flex', alignItems: 'center', justifyContent: 'center', background: '#f0f2f5' }}>
        <Card style={{ width: 480, textAlign: 'center' }}>
          <Space direction="vertical" size="large" style={{ width: '100%' }}>
            <Title level={3} style={{ color: '#52c41a' }}>Registration Successful!</Title>
            <Paragraph>
              We've sent a verification email to your address. Please check your inbox and click
              the verification link to activate your account.
            </Paragraph>
            <Paragraph type="secondary">
              After verification, you'll be able to log in and start your 14-day Pro trial.
            </Paragraph>
            <Button type="primary" onClick={() => navigate('/login')}>Go to Login</Button>
          </Space>
        </Card>
      </div>
    );
  }

  return (
    <div style={{ minHeight: '100vh', display: 'flex', alignItems: 'center', justifyContent: 'center', background: '#f0f2f5' }}>
      <Card style={{ width: 520 }}>
        <Space direction="vertical" size="large" style={{ width: '100%' }}>
          <div style={{ textAlign: 'center' }}>
            <Title level={2}>Create Your Garage</Title>
            <Paragraph type="secondary">Start your 14-day Pro trial — no credit card required</Paragraph>
          </div>

          <Steps
            size="small"
            current={0}
            items={[
              { title: 'Register' },
              { title: 'Verify Email' },
              { title: 'Start Using' },
            ]}
          />

          {error && <Alert type="error" message={error} showIcon />}

          <Form form={form} layout="vertical" onFinish={handleSubmit}>
            <Form.Item name="tenantName" label="Garage Name" rules={[{ required: true, message: 'Please enter your garage name' }]}>
              <Input prefix={<ShopOutlined />} placeholder="My Auto Garage" />
            </Form.Item>
            <Form.Item
              name="slug"
              label="Subdomain"
              rules={[
                { required: true, message: 'Please enter a subdomain' },
                { pattern: /^[a-z0-9-]+$/, message: 'Only lowercase letters, numbers, and hyphens' },
              ]}
            >
              <Input prefix={<ShopOutlined />} placeholder="my-garage" addonAfter=".garage.app" />
            </Form.Item>
            <Form.Item name="contactEmail" label="Email" rules={[{ required: true, type: 'email' }]}>
              <Input prefix={<MailOutlined />} placeholder="admin@mygarage.com" />
            </Form.Item>
            <Form.Item name="adminFullName" label="Your Name" rules={[{ required: true }]}>
              <Input prefix={<UserOutlined />} placeholder="Full Name" />
            </Form.Item>
            <Form.Item name="password" label="Password" rules={[{ required: true, min: 8, message: 'Password must be at least 8 characters' }]}>
              <Input.Password prefix={<LockOutlined />} placeholder="At least 8 characters" />
            </Form.Item>
            <Form.Item
              name="confirmPassword"
              label="Confirm Password"
              dependencies={['password']}
              rules={[
                { required: true },
                ({ getFieldValue }) => ({
                  validator(_, value) {
                    if (!value || getFieldValue('password') === value) return Promise.resolve();
                    return Promise.reject(new Error('Passwords do not match'));
                  },
                }),
              ]}
            >
              <Input.Password prefix={<LockOutlined />} placeholder="Repeat password" />
            </Form.Item>
            <Form.Item>
              <Button type="primary" htmlType="submit" loading={loading} block size="large">
                Create Account
              </Button>
            </Form.Item>
          </Form>

          <div style={{ textAlign: 'center' }}>
            Already have an account? <Link to="/login">Sign in</Link>
          </div>
        </Space>
      </Card>
    </div>
  );
}
