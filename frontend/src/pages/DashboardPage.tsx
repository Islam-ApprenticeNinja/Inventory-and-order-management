import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  AlertTriangle,
  ArrowDownRight,
  ArrowUpRight,
  DollarSign,
  Package,
  ShoppingCart,
} from 'lucide-react'
import {
  Bar,
  BarChart,
  CartesianGrid,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import { dashboardApi } from '@/api/endpoints'
import { formatCurrency, formatDate, formatDateTime } from '@/lib/utils'
import { Badge, Card, CardContent, CardHeader, CardTitle, orderStatusVariant } from '@/components/ui/primitives'

export function DashboardPage() {
  const [period, setPeriod] = useState<'daily' | 'weekly' | 'monthly'>('daily')

  const { data: summary } = useQuery({
    queryKey: ['dashboard-summary'],
    queryFn: dashboardApi.summary,
  })

  const { data: revenueTrends = [] } = useQuery({
    queryKey: ['dashboard-revenue', period],
    queryFn: () => dashboardApi.revenue(period),
  })

  const { data: recentOrders = [] } = useQuery({
    queryKey: ['dashboard-recent-orders'],
    queryFn: () => dashboardApi.recentOrders(6),
  })

  const { data: lowStockProducts = [] } = useQuery({
    queryKey: ['dashboard-low-stock'],
    queryFn: () => dashboardApi.lowStock(6),
  })

  const { data: recentActivity = [] } = useQuery({
    queryKey: ['dashboard-recent-activity'],
    queryFn: () => dashboardApi.recentActivity(6),
  })

  const kpis = [
    {
      label: 'Total Products',
      value: summary?.totalProducts ?? 0,
      sub: `${summary?.activeProducts ?? 0} active SKUs`,
      icon: Package,
      tone: 'bg-blue-50 text-blue-600',
    },
    {
      label: 'Total Orders',
      value: summary?.totalOrders ?? 0,
      sub: `${summary?.pendingOrders ?? 0} pending confirmation`,
      icon: ShoppingCart,
      tone: 'bg-indigo-50 text-indigo-600',
    },
    {
      label: 'Total Revenue',
      value: formatCurrency(summary?.totalRevenue ?? 0),
      sub: `Valuation ${formatCurrency(summary?.inventoryValuation ?? 0)}`,
      icon: DollarSign,
      tone: 'bg-emerald-50 text-emerald-600',
    },
    {
      label: 'Low Stock Items',
      value: summary?.lowStockItems ?? 0,
      sub: 'At or below minimum threshold',
      icon: AlertTriangle,
      tone: 'bg-rose-50 text-rose-600',
    },
  ]

  return (
    <div className="space-y-6">
      {/* KPI Cards */}
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {kpis.map((kpi) => {
          const Icon = kpi.icon
          return (
            <Card key={kpi.label}>
              <CardContent className="p-5 flex items-start justify-between">
                <div>
                  <p className="text-xs font-medium text-slate-500">{kpi.label}</p>
                  <p className="mt-2 text-2xl font-bold tracking-tight text-slate-900">{kpi.value}</p>
                  <p className="mt-1 text-xs text-slate-500">{kpi.sub}</p>
                </div>
                <div className={`rounded-xl p-2.5 ${kpi.tone}`}>
                  <Icon className="h-5 w-5" />
                </div>
              </CardContent>
            </Card>
          )
        })}
      </div>

      {/* Charts */}
      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader>
            <div>
              <CardTitle>Revenue Overview</CardTitle>
              <p className="text-xs text-slate-500 mt-0.5">Recognized sales revenue across periods</p>
            </div>
            <div className="inline-flex rounded-lg border border-slate-200 bg-slate-50 p-0.5">
              {(['daily', 'weekly', 'monthly'] as const).map((p) => (
                <button
                  key={p}
                  type="button"
                  onClick={() => setPeriod(p)}
                  className={`rounded-md px-3 py-1 text-xs font-medium capitalize transition-colors ${
                    period === p ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-500 hover:text-slate-900'
                  }`}
                >
                  {p}
                </button>
              ))}
            </div>
          </CardHeader>
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <LineChart data={revenueTrends} margin={{ top: 10, right: 16, left: 0, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" vertical={false} />
                <XAxis dataKey="label" tick={{ fontSize: 11, fill: '#64748b' }} axisLine={false} tickLine={false} />
                <YAxis
                  tick={{ fontSize: 11, fill: '#64748b' }}
                  axisLine={false}
                  tickLine={false}
                  tickFormatter={(v) => `$${v}`}
                />
                <Tooltip
                  formatter={(value: number) => [formatCurrency(value), 'Revenue']}
                  contentStyle={{ borderRadius: '0.75rem', border: '1px solid #e2e8f0', fontSize: '12px' }}
                />
                <Line
                  type="monotone"
                  dataKey="revenue"
                  stroke="#2563eb"
                  strokeWidth={2.5}
                  dot={{ r: 3, fill: '#2563eb' }}
                  activeDot={{ r: 5 }}
                />
              </LineChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <div>
              <CardTitle>Order Statistics</CardTitle>
              <p className="text-xs text-slate-500 mt-0.5">Order volume ({period})</p>
            </div>
          </CardHeader>
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={revenueTrends} margin={{ top: 10, right: 8, left: -16, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" vertical={false} />
                <XAxis dataKey="label" tick={{ fontSize: 11, fill: '#64748b' }} axisLine={false} tickLine={false} />
                <YAxis allowDecimals={false} tick={{ fontSize: 11, fill: '#64748b' }} axisLine={false} tickLine={false} />
                <Tooltip
                  formatter={(value: number) => [value, 'Orders']}
                  contentStyle={{ borderRadius: '0.75rem', border: '1px solid #e2e8f0', fontSize: '12px' }}
                />
                <Bar dataKey="ordersCount" fill="#4f46e5" radius={[6, 6, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      </div>

      {/* Bottom Tables & Activity */}
      <div className="grid gap-6 xl:grid-cols-3">
        {/* Recent Orders */}
        <Card className="xl:col-span-2 overflow-hidden">
          <CardHeader>
            <CardTitle>Recent Orders</CardTitle>
            <Link to="/orders" className="text-xs font-medium text-blue-600 hover:underline">
              View all orders
            </Link>
          </CardHeader>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                <tr>
                  <th className="px-6 py-3">Order ID</th>
                  <th className="px-6 py-3">Customer</th>
                  <th className="px-6 py-3">Date</th>
                  <th className="px-6 py-3 text-right">Amount</th>
                  <th className="px-6 py-3">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {recentOrders.map((order) => (
                  <tr key={order.id} className="hover:bg-slate-50/70">
                    <td className="px-6 py-3.5 font-medium text-blue-600">
                      <Link to={`/orders/${order.id}`} className="hover:underline">
                        {order.orderNumber}
                      </Link>
                    </td>
                    <td className="px-6 py-3.5 text-slate-700">{order.customerName}</td>
                    <td className="px-6 py-3.5 text-slate-500">{formatDate(order.orderDate)}</td>
                    <td className="px-6 py-3.5 text-right font-medium text-slate-900">
                      {formatCurrency(order.grandTotal)}
                    </td>
                    <td className="px-6 py-3.5">
                      <Badge variant={orderStatusVariant(order.status)}>{order.status}</Badge>
                    </td>
                  </tr>
                ))}
                {recentOrders.length === 0 && (
                  <tr>
                    <td colSpan={5} className="px-6 py-8 text-center text-xs text-slate-500">
                      No orders yet.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </Card>

        {/* Low Stock Products */}
        <Card>
          <CardHeader>
            <CardTitle>Low Stock Alerts</CardTitle>
            <Link to="/inventory" className="text-xs font-medium text-blue-600 hover:underline">
              Restock
            </Link>
          </CardHeader>
          <CardContent className="p-0 divide-y divide-slate-100">
            {lowStockProducts.map((item) => (
              <div key={item.id} className="flex items-center justify-between px-6 py-3.5">
                <div className="min-w-0 pr-3">
                  <p className="truncate text-sm font-medium text-slate-900">{item.name}</p>
                  <p className="text-xs text-slate-500">
                    {item.sku} · Min {item.minimumStockLevel}
                  </p>
                </div>
                <div className="text-right shrink-0">
                  <Badge variant={item.currentStock === 0 ? 'danger' : 'warning'}>
                    {item.currentStock} left
                  </Badge>
                </div>
              </div>
            ))}
            {lowStockProducts.length === 0 && (
              <p className="px-6 py-8 text-center text-xs text-slate-500">All products are adequately stocked.</p>
            )}
          </CardContent>
        </Card>
      </div>

      {/* Recent Inventory Activity */}
      <Card>
        <CardHeader>
          <CardTitle>Recent Inventory Activity</CardTitle>
          <Link to="/inventory" className="text-xs font-medium text-blue-600 hover:underline">
            Movement history
          </Link>
        </CardHeader>
        <CardContent className="p-0 divide-y divide-slate-100">
          {recentActivity.map((act) => {
            const isPositive = act.quantityChange >= 0
            return (
              <div key={act.id} className="flex items-center justify-between gap-4 px-6 py-3.5">
                <div className="flex items-center gap-3 min-w-0">
                  <div
                    className={`flex h-8 w-8 shrink-0 items-center justify-center rounded-lg ${
                      isPositive ? 'bg-emerald-50 text-emerald-600' : 'bg-amber-50 text-amber-600'
                    }`}
                  >
                    {isPositive ? <ArrowUpRight className="h-4 w-4" /> : <ArrowDownRight className="h-4 w-4" />}
                  </div>
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium text-slate-900">
                      {act.productName}{' '}
                      <span className="text-xs font-normal text-slate-500">({act.warehouseName})</span>
                    </p>
                    <p className="truncate text-xs text-slate-500">
                      {act.movementType} · {act.reason || 'Inventory update'} · by {act.userName}
                    </p>
                  </div>
                </div>
                <div className="text-right shrink-0">
                  <p className={`text-sm font-semibold ${isPositive ? 'text-emerald-600' : 'text-rose-600'}`}>
                    {isPositive ? `+${act.quantityChange}` : act.quantityChange}
                  </p>
                  <p className="text-[11px] text-slate-400">{formatDateTime(act.createdAt)}</p>
                </div>
              </div>
            )
          })}
        </CardContent>
      </Card>
    </div>
  )
}
