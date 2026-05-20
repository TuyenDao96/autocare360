import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Card, Row, Col, Typography, Space, Select, DatePicker, Form } from 'antd';
import { RevenueChart } from '../../components/charts/ChartComponents';
import apiClient from '../../lib/apiClient';
import dayjs from 'dayjs';

const { Title } = Typography;
const { Option } = Select;
const { RangePicker } = DatePicker;

export default function RevenueReportPage() {
  const [groupBy, setGroupBy] = useState('period');
  const [period, setPeriod] = useState('monthly');
  const [dateRange, setDateRange] = useState<[dayjs.Dayjs, dayjs.Dayjs] | null>(null);

  const { data: revenueData = [] } = useQuery({
    queryKey: ['reports-revenue', groupBy, period, dateRange],
    queryFn: () => apiClient.get('/reports/revenue', {
      params: {
        group_by: groupBy,
        period,
        from: dateRange?.[0]?.format('YYYY-MM-DD'),
        to: dateRange?.[1]?.format('YYYY-MM-DD'),
      }
    }).then((r) => r.data),
  });

  const xKey = groupBy === 'branch' ? 'branchName' : 'period';

  const chartData = revenueData.map((d: Record<string, unknown>) => ({
    ...d,
    period: d.period ? new Date(d.period as string).toLocaleDateString('en', { month: 'short', year: '2-digit' }) : d.period,
  }));

  return (
    <Space direction="vertical" style={{ width: '100%' }} size="large">
      <Title level={3}>Revenue Report</Title>

      <Card>
        <Row gutter={16} style={{ marginBottom: 16 }}>
          <Col>
            <Form.Item label="Group By" style={{ marginBottom: 0 }}>
              <Select value={groupBy} onChange={setGroupBy} style={{ width: 140 }}>
                <Option value="period">By Period</Option>
                <Option value="branch">By Branch</Option>
              </Select>
            </Form.Item>
          </Col>
          {groupBy === 'period' && (
            <Col>
              <Form.Item label="Period" style={{ marginBottom: 0 }}>
                <Select value={period} onChange={setPeriod} style={{ width: 120 }}>
                  <Option value="daily">Daily</Option>
                  <Option value="monthly">Monthly</Option>
                </Select>
              </Form.Item>
            </Col>
          )}
          <Col>
            <Form.Item label="Date Range" style={{ marginBottom: 0 }}>
              <RangePicker onChange={(v) => setDateRange(v as [dayjs.Dayjs, dayjs.Dayjs] | null)} />
            </Form.Item>
          </Col>
        </Row>

        <RevenueChart data={chartData} xKey={xKey} type={groupBy === 'period' ? 'line' : 'bar'} />
      </Card>
    </Space>
  );
}
