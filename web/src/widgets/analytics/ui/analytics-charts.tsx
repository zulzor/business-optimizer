import {
  Legend,
  Pie,
  PieChart,
  Tooltip,
  ResponsiveContainer,
  Cell,
  BarChart,
  CartesianGrid,
  XAxis,
  YAxis,
  Bar,
  LineChart,
  Line,
} from "recharts";
import type { PieLabelRenderProps } from "recharts";

export type AnalyticsSlice = {
  name: string;
  value: number;
};

export type ChartMode = "pie" | "columns" | "trend";

const COLORS = ["#6366f1", "#8b5cf6", "#f97316", "#10b981", "#facc15", "#f43f5e"];

export function AnalyticsCharts({
  mode,
  slices,
  trend,
}: {
  mode: ChartMode;
  slices: AnalyticsSlice[];
  trend: { date: string; value: number }[];
}) {
  if (mode === "columns") {
    return (
      <ResponsiveContainer width="100%" height={320}>
        <BarChart data={slices}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis
            dataKey="name"
            hide={slices.length > 6}
            angle={slices.length > 6 ? -30 : 0}
            textAnchor="end"
            height={80}
            interval={0}
          />
          <YAxis />
          <Tooltip
            formatter={(value: number) =>
              value.toLocaleString("ru-RU", { style: "currency", currency: "RUB" })
            }
          />
          <Bar dataKey="value" radius={[8, 8, 0, 0]}>
            {slices.map((_, index) => (
              <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
            ))}
          </Bar>
        </BarChart>
      </ResponsiveContainer>
    );
  }

  if (mode === "trend") {
    return (
      <ResponsiveContainer width="100%" height={320}>
        <LineChart data={trend} margin={{ left: 16, right: 16 }}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis dataKey="date" />
          <YAxis />
          <Tooltip
            formatter={(value: number) =>
              value.toLocaleString("ru-RU", { style: "currency", currency: "RUB" })
            }
          />
          <Line type="monotone" dataKey="value" stroke="#6366f1" strokeWidth={3} dot={false} />
        </LineChart>
      </ResponsiveContainer>
    );
  }

  return (
    <ResponsiveContainer width="100%" height={320}>
      <PieChart>
        <Pie
          dataKey="value"
          data={slices}
          cx="50%"
          cy="50%"
          outerRadius={110}
          paddingAngle={4}
          label={({ name, percent }: PieLabelRenderProps) => {
            const title = name ?? "—";
            const numericPercent =
              typeof percent === "number" ? percent : Number(percent ?? 0);
            const ratio = (numericPercent * 100).toFixed(1);
            return `${title.toString()}: ${ratio}%`;
          }}
        >
          {slices.map((_, index) => (
            <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
          ))}
        </Pie>
        <Tooltip
          formatter={(value: number) =>
            value.toLocaleString("ru-RU", { style: "currency", currency: "RUB" })
          }
        />
        <Legend />
      </PieChart>
    </ResponsiveContainer>
  );
}
