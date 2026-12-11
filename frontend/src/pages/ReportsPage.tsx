import { useQuery } from '@tanstack/react-query'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { reportsApi } from '@/api/endpoints'
import { formatCurrency } from '@/lib/utils'
import { Badge, Card, CardContent, CardHeader, CardTitle } from '@/components/ui/primitives'

export function ReportsPage() {
  const { data: report, isLoading } = useQuery({
    queryKey: ['reports-overview'],
    queryFn: reportsApi.overview,
  })

  if (isLoading || !report) {
    return <p className="text-sm text-slate-500">Loading analytics reports...</p>
  }

  const grossMarginPotential = report.totalInventoryValuation - report.totalInventoryCost

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-lg font-semibold text-slate-900">Business &amp; Valuation Reports</h2>
        <p className="text-xs text-slate-500">Revenue performance, top-moving SKUs, warehouse valuation, and movement audit summary</p>
      </div>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Card>
          <CardContent className="p-5">
            <p className="text-xs font-medium text-slate-500">Recognized Revenue</p>
            <p className="mt-2 text-2xl font-bold text-slate-900">{formatCurrency(report.totalRecognizedRevenue)}</p>
            <p className="mt-1 text-xs text-slate-500">Non-cancelled sales orders</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-5">
            <p className="text-xs font-medium text-slate-500">Retail Inventory Valuation</p>
            <p className="mt-2 text-2xl font-bold text-slate-900">{formatCurrency(report.totalInventoryValuation)}</p>
            <p className="mt-1 text-xs text-slate-500">At current selling prices</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-5">
            <p className="text-xs font-medium text-slate-500">Inventory Cost Basis</p>
            <p className="mt-2 text-2xl font-bold text-slate-900">{formatCurrency(report.totalInventoryCost)}</p>
            <p className="mt-1 text-xs text-slate-500">At purchase cost</p>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-5">
            <p className="text-xs font-medium text-slate-500">Potential Gross Margin</p>
            <p className="mt-2 text-2xl font-bold text-emerald-600">{formatCurrency(grossMarginPotential)}</p>
            <p className="mt-1 text-xs text-slate-500">Projected on-hand stock profit</p>
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Category Valuation &amp; Sales</CardTitle>
          </CardHeader>
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={report.categoryBreakdown} margin={{ top: 10, right: 16, left: 0, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" vertical={false} />
                <XAxis dataKey="categoryName" tick={{ fontSize: 11, fill: '#64748b' }} axisLine={false} tickLine={false} />
                <YAxis tick={{ fontSize: 11, fill: '#64748b' }} axisLine={false} tickLine={false} tickFormatter={(v) => `$${v}`} />
                <Tooltip
                  formatter={(v: number) => formatCurrency(v)}
                  contentStyle={{ borderRadius: '0.75rem', border: '1px solid #e2e8f0', fontSize: '12px' }}
                />
                <Bar dataKey="valuation" name="Stock Value" fill="#2563eb" radius={[6, 6, 0, 0]} />
                <Bar dataKey="salesRevenue" name="Sales Revenue" fill="#10b981" radius={[6, 6, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card className="overflow-hidden">
          <CardHeader>
            <CardTitle>Best-Selling Products</CardTitle>
          </CardHeader>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                <tr>
                  <th className="px-6 py-3">Product</th>
                  <th className="px-4 py-3 text-right">Units Sold</th>
                  <th className="px-6 py-3 text-right">Revenue</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {report.bestSellingProducts.map((p) => (
                  <tr key={p.productId}>
                    <td className="px-6 py-3">
                      <p className="font-medium text-slate-900">{p.name}</p>
                      <p className="font-mono text-[11px] text-slate-400">{p.sku}</p>
                    </td>
                    <td className="px-4 py-3 text-right font-medium text-slate-700">{p.unitsSold}</td>
                    <td className="px-6 py-3 text-right font-semibold text-slate-900">{formatCurrency(p.revenue)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        <Card className="overflow-hidden">
          <CardHeader>
            <CardTitle>Warehouse Stock Valuation</CardTitle>
          </CardHeader>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                <tr>
                  <th className="px-6 py-3">Warehouse</th>
                  <th className="px-4 py-3 text-right">Units</th>
                  <th className="px-6 py-3 text-right">Valuation</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {report.warehouseValuation.map((w) => (
                  <tr key={w.warehouseId}>
                    <td className="px-6 py-3 font-medium text-slate-900">
                      {w.warehouseName} <span className="text-xs text-slate-400">({w.warehouseCode})</span>
                    </td>
                    <td className="px-4 py-3 text-right text-slate-700">{w.totalUnits}</td>
                    <td className="px-6 py-3 text-right font-semibold text-slate-900">{formatCurrency(w.valuation)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>

        <Card className="overflow-hidden">
          <CardHeader>
            <CardTitle>Stock Movement Summary</CardTitle>
          </CardHeader>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                <tr>
                  <th className="px-6 py-3">Movement Type</th>
                  <th className="px-4 py-3 text-right">Events</th>
                  <th className="px-6 py-3 text-right">Net Units</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {report.movementSummary.map((m) => (
                  <tr key={m.movementType}>
                    <td className="px-6 py-3">
                      <Badge variant="secondary">{m.movementType}</Badge>
                    </td>
                    <td className="px-4 py-3 text-right text-slate-700">{m.eventCount}</td>
                    <td
                      className={`px-6 py-3 text-right font-semibold ${
                        m.totalUnitsDelta >= 0 ? 'text-emerald-600' : 'text-rose-600'
                      }`}
                    >
                      {m.totalUnitsDelta >= 0 ? `+${m.totalUnitsDelta}` : m.totalUnitsDelta}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      </div>
    </div>
  )
}
