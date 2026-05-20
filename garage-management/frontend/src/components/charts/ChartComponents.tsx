import {
  BarChart, Bar, LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend,
  ResponsiveContainer, PieChart, Pie, Cell
} from 'recharts';

const COLORS = ['#1890ff', '#52c41a', '#faad14', '#f5222d', '#722ed1', '#13c2c2'];

interface RevenueChartProps {
  data: Array<{ period?: string; branchName?: string; revenue: number; orderCount: number }>;
  xKey: string;
  type?: 'bar' | 'line';
}

export function RevenueChart({ data, xKey, type = 'bar' }: RevenueChartProps) {
  if (type === 'line') {
    return (
      <ResponsiveContainer width="100%" height={300}>
        <LineChart data={data}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis dataKey={xKey} />
          <YAxis />
          <Tooltip formatter={(v: unknown) => typeof v === 'number' ? `${v.toLocaleString()} VND` : String(v)} />
          <Legend />
          <Line type="monotone" dataKey="revenue" stroke="#1890ff" name="Revenue" />
          <Line type="monotone" dataKey="orderCount" stroke="#52c41a" name="Orders" yAxisId={1} />
        </LineChart>
      </ResponsiveContainer>
    );
  }

  return (
    <ResponsiveContainer width="100%" height={300}>
      <BarChart data={data}>
        <CartesianGrid strokeDasharray="3 3" />
        <XAxis dataKey={xKey} />
        <YAxis />
        <Tooltip formatter={(v: unknown) => typeof v === 'number' ? `${v.toLocaleString()} VND` : String(v)} />
        <Legend />
        <Bar dataKey="revenue" fill="#1890ff" name="Revenue" />
        <Bar dataKey="orderCount" fill="#52c41a" name="Orders" />
      </BarChart>
    </ResponsiveContainer>
  );
}

interface PieChartProps {
  data: Array<{ name: string; value: number }>;
}

export function SimplePieChart({ data }: PieChartProps) {
  return (
    <ResponsiveContainer width="100%" height={300}>
      <PieChart>
        <Pie data={data} dataKey="value" nameKey="name" cx="50%" cy="50%" outerRadius={100} label>
          {data.map((_, index) => (
            <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
          ))}
        </Pie>
        <Tooltip />
        <Legend />
      </PieChart>
    </ResponsiveContainer>
  );
}

interface KpiCardProps {
  title: string;
  value: string | number;
  suffix?: string;
  color?: string;
}

export function KpiCard({ title, value, suffix, color = '#1890ff' }: KpiCardProps) {
  return (
    <div style={{
      background: '#fff',
      borderRadius: 8,
      padding: '20px 24px',
      boxShadow: '0 1px 4px rgba(0,0,0,0.1)',
      borderLeft: `4px solid ${color}`
    }}>
      <div style={{ color: '#888', fontSize: 13, marginBottom: 8 }}>{title}</div>
      <div style={{ fontSize: 28, fontWeight: 700, color }}>
        {typeof value === 'number' ? value.toLocaleString() : value}
        {suffix && <span style={{ fontSize: 14, fontWeight: 400, marginLeft: 4 }}>{suffix}</span>}
      </div>
    </div>
  );
}
