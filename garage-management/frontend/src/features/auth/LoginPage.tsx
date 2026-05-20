import { useState, useEffect, useRef } from 'react';
import { Form, Input, Button, Card, Typography, message, Tabs, Space } from 'antd';
import { UserOutlined, LockOutlined, PhoneOutlined, SafetyOutlined } from '@ant-design/icons';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import { useAuthStore, requestOtp } from '../../store/authStore';

const { Title, Text } = Typography;

const OTP_COUNTDOWN_SECONDS = 60;

function EmailLoginForm() {
  const { t } = useTranslation('auth');
  const navigate = useNavigate();
  const { login } = useAuthStore();
  const [form] = Form.useForm();

  const handleSubmit = async (values: { email: string; password: string }) => {
    try {
      await login(values.email, values.password);
      navigate('/');
    } catch {
      message.error(t('invalidCredentials'));
    }
  };

  return (
    <Form form={form} onFinish={handleSubmit} layout="vertical" size="large">
      <Form.Item
        name="email"
        rules={[{ required: true, message: t('email') + ' is required' }, { type: 'email' }]}
      >
        <Input prefix={<UserOutlined />} placeholder={t('email')} />
      </Form.Item>
      <Form.Item
        name="password"
        rules={[{ required: true, message: t('password') + ' is required' }]}
      >
        <Input.Password prefix={<LockOutlined />} placeholder={t('password')} />
      </Form.Item>
      <Form.Item>
        <Button type="primary" htmlType="submit" block>
          {t('loginButton')}
        </Button>
      </Form.Item>
    </Form>
  );
}

function OtpLoginForm() {
  const { t } = useTranslation('auth');
  const navigate = useNavigate();
  const { loginWithOtp } = useAuthStore();

  const [step, setStep] = useState<'phone' | 'otp'>('phone');
  const [phone, setPhone] = useState('');
  const [otp, setOtp] = useState('');
  const [sendingOtp, setSendingOtp] = useState(false);
  const [verifying, setVerifying] = useState(false);
  const [countdown, setCountdown] = useState(0);
  const timerRef = useRef<ReturnType<typeof setInterval> | null>(null);

  useEffect(() => {
    return () => {
      if (timerRef.current) clearInterval(timerRef.current);
    };
  }, []);

  const startCountdown = () => {
    setCountdown(OTP_COUNTDOWN_SECONDS);
    timerRef.current = setInterval(() => {
      setCountdown((prev) => {
        if (prev <= 1) {
          clearInterval(timerRef.current!);
          timerRef.current = null;
          return 0;
        }
        return prev - 1;
      });
    }, 1000);
  };

  const handleSendOtp = async () => {
    if (!phone.trim()) return;
    setSendingOtp(true);
    try {
      await requestOtp(phone.trim());
      message.success(t('otpSent', { phone: phone.trim() }));
      setStep('otp');
      startCountdown();
    } catch {
      message.error(t('otpRequestFailed'));
    } finally {
      setSendingOtp(false);
    }
  };

  const handleResendOtp = async () => {
    if (countdown > 0) return;
    setSendingOtp(true);
    try {
      await requestOtp(phone.trim());
      message.success(t('otpSent', { phone: phone.trim() }));
      startCountdown();
    } catch {
      message.error(t('otpRequestFailed'));
    } finally {
      setSendingOtp(false);
    }
  };

  const handleVerifyOtp = async () => {
    if (!otp.trim()) return;
    setVerifying(true);
    try {
      await loginWithOtp(phone.trim(), otp.trim());
      navigate('/');
    } catch {
      message.error(t('invalidOtp'));
    } finally {
      setVerifying(false);
    }
  };

  if (step === 'phone') {
    return (
      <Space direction="vertical" style={{ width: '100%' }} size="middle">
        <Input
          size="large"
          prefix={<PhoneOutlined />}
          placeholder={t('phoneNumber')}
          value={phone}
          onChange={(e) => setPhone(e.target.value)}
          onPressEnter={handleSendOtp}
        />
        <Button
          type="primary"
          block
          size="large"
          loading={sendingOtp}
          disabled={!phone.trim()}
          onClick={handleSendOtp}
        >
          {t('sendOtp')}
        </Button>
      </Space>
    );
  }

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="middle">
      <Input
        size="large"
        prefix={<PhoneOutlined />}
        value={phone}
        disabled
      />
      <Input
        size="large"
        prefix={<SafetyOutlined />}
        placeholder={t('otp')}
        value={otp}
        onChange={(e) => setOtp(e.target.value)}
        onPressEnter={handleVerifyOtp}
        maxLength={6}
      />
      <div style={{ textAlign: 'right' }}>
        {countdown > 0 ? (
          <Text type="secondary">{t('otpCountdown', { seconds: countdown })}</Text>
        ) : (
          <Button type="link" size="small" loading={sendingOtp} onClick={handleResendOtp} style={{ padding: 0 }}>
            {t('resendOtp')}
          </Button>
        )}
      </div>
      <Button
        type="primary"
        block
        size="large"
        loading={verifying}
        disabled={!otp.trim()}
        onClick={handleVerifyOtp}
      >
        {t('confirmOtp')}
      </Button>
    </Space>
  );
}

export default function LoginPage() {
  const { t } = useTranslation('auth');

  const tabItems = [
    {
      key: 'email',
      label: t('tabEmail'),
      children: <EmailLoginForm />,
    },
    {
      key: 'phone',
      label: t('tabPhone'),
      children: <OtpLoginForm />,
    },
  ];

  return (
    <div style={{
      minHeight: '100vh',
      display: 'flex',
      alignItems: 'center',
      justifyContent: 'center',
      background: '#f0f2f5',
    }}>
      <Card style={{ width: 400, boxShadow: '0 4px 12px rgba(0,0,0,0.1)' }}>
        <div style={{ textAlign: 'center', marginBottom: 24 }}>
          <Title level={3}>{t('welcomeBack')}</Title>
          <Text type="secondary">{t('enterCredentials')}</Text>
        </div>
        <Tabs defaultActiveKey="email" items={tabItems} />
      </Card>
    </div>
  );
}
