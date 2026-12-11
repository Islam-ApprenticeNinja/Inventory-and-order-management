import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft, CheckCircle2, PackageCheck, Truck, XCircle } from 'lucide-react'
import { ordersApi } from '@/api/endpoints'
import { extractErrorMessage } from '@/api/client'
import { formatCurrency, formatDateTime } from '@/lib/utils'
import {
  AlertBanner,
  Badge,
  Button,
  Card,
  CardContent,
  CardHeader,
  CardTitle,
  orderStatusVariant,
} from '@/components/ui/primitives'

export function OrderDetailPage() {
  const { id } = useParams()
  const orderId = Number(id)
  const queryClient = useQueryClient()
  const [banner, setBanner] = useState<{ type: 'error' | 'success'; message: string } | null>(null)

  const { data: order, isLoading } = useQuery({
    queryKey: ['order', orderId],
    queryFn: () => ordersApi.get(orderId),
    enabled: Number.isFinite(orderId) && orderId > 0,
  })

  const refreshAll = (msg: string) => {
    queryClient.invalidateQueries({ queryKey: ['order', orderId] })
    queryClient.invalidateQueries({ queryKey: ['orders'] })
    queryClient.invalidateQueries({ queryKey: ['products'] })
    queryClient.invalidateQueries({ queryKey: ['inventory-levels'] })
    queryClient.invalidateQueries({ queryKey: ['inventory-movements'] })
    queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
    setBanner({ type: 'success', message: msg })
  }

  const confirmMutation = useMutation({
    mutationFn: () => ordersApi.confirm(orderId),
    onSuccess: () => refreshAll('Order confirmed and warehouse inventory deducted.'),
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  const shipMutation = useMutation({
    mutationFn: () => ordersApi.ship(orderId),
    onSuccess: () => refreshAll('Order marked as shipped.'),
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  const deliverMutation = useMutation({
    mutationFn: () => ordersApi.deliver(orderId),
    onSuccess: () => refreshAll('Order marked as delivered.'),
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  const cancelMutation = useMutation({
    mutationFn: () => ordersApi.cancel(orderId),
    onSuccess: () => refreshAll('Order cancelled (confirmed stock restored automatically).'),
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  if (isLoading) return <p className="text-sm text-slate-500">Loading order details...</p>
  if (!order) return <p className="text-sm text-rose-600">Order not found.</p>

  const busy =
    confirmMutation.isPending || shipMutation.isPending || deliverMutation.isPending || cancelMutation.isPending

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3">
          <Link to="/orders">
            <Button variant="outline" size="sm">
              <ArrowLeft className="h-4 w-4" />
              Back
            </Button>
          </Link>
          <div>
            <div className="flex items-center gap-2.5">
              <h2 className="text-lg font-bold text-slate-900">{order.orderNumber}</h2>
              <Badge variant={orderStatusVariant(order.status)}>{order.status}</Badge>
            </div>
            <p className="text-xs text-slate-500">
              Placed on {formatDateTime(order.orderDate)} by {order.createdByName}
            </p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {order.status === 'Pending' && (
            <Button onClick={() => confirmMutation.mutate()} disabled={busy}>
              <CheckCircle2 className="h-4 w-4" />
              Confirm &amp; Deduct Stock
            </Button>
          )}
          {order.status === 'Confirmed' && (
            <Button onClick={() => shipMutation.mutate()} disabled={busy}>
              <Truck className="h-4 w-4" />
              Mark Shipped
            </Button>
          )}
          {order.status === 'Shipped' && (
            <Button onClick={() => deliverMutation.mutate()} disabled={busy}>
              <PackageCheck className="h-4 w-4" />
              Mark Delivered
            </Button>
          )}
          {(order.status === 'Pending' || order.status === 'Confirmed') && (
            <Button
              variant="destructive"
              disabled={busy}
              onClick={() => {
                if (window.confirm(`Cancel order ${order.orderNumber}?`)) {
                  cancelMutation.mutate()
                }
              }}
            >
              <XCircle className="h-4 w-4" />
              Cancel Order
            </Button>
          )}
        </div>
      </div>

      {banner && <AlertBanner type={banner.type} message={banner.message} onDismiss={() => setBanner(null)} />}

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2 overflow-hidden">
          <CardHeader>
            <CardTitle>Order Line Items</CardTitle>
            <span className="text-xs text-slate-500">{order.items.length} item(s)</span>
          </CardHeader>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                <tr>
                  <th className="px-6 py-3">Product</th>
                  <th className="px-4 py-3">Warehouse</th>
                  <th className="px-4 py-3 text-right">Qty</th>
                  <th className="px-4 py-3 text-right">Unit Price</th>
                  <th className="px-6 py-3 text-right">Line Total</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {order.items.map((item) => (
                  <tr key={item.id}>
                    <td className="px-6 py-3.5">
                      <p className="font-medium text-slate-900">{item.productName}</p>
                      <p className="font-mono text-xs text-slate-400">{item.productSku}</p>
                    </td>
                    <td className="px-4 py-3.5 text-slate-600">{item.warehouseName}</td>
                    <td className="px-4 py-3.5 text-right text-slate-900">{item.quantity}</td>
                    <td className="px-4 py-3.5 text-right text-slate-600">{formatCurrency(item.unitPrice)}</td>
                    <td className="px-6 py-3.5 text-right font-semibold text-slate-900">
                      {formatCurrency(item.lineTotal)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>

        <div className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle>Order Summary</CardTitle>
            </CardHeader>
            <CardContent className="space-y-2.5 text-sm">
              <div className="flex justify-between text-slate-600">
                <span>Subtotal</span>
                <span>{formatCurrency(order.subtotal)}</span>
              </div>
              <div className="flex justify-between text-slate-600">
                <span>Discount ({order.discountPercentage}%)</span>
                <span>-{formatCurrency(order.discountAmount)}</span>
              </div>
              <div className="flex justify-between border-t border-slate-100 pt-2.5 text-base font-bold text-slate-900">
                <span>Grand Total</span>
                <span>{formatCurrency(order.grandTotal)}</span>
              </div>
              {order.confirmedAt && (
                <p className="pt-2 text-xs text-slate-500">Confirmed: {formatDateTime(order.confirmedAt)}</p>
              )}
              {order.cancelledAt && (
                <p className="pt-2 text-xs text-rose-600">Cancelled: {formatDateTime(order.cancelledAt)}</p>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Customer</CardTitle>
            </CardHeader>
            <CardContent className="space-y-1.5 text-sm">
              <p className="font-semibold text-slate-900">{order.customerName}</p>
              {order.customerCompany && <p className="text-xs text-slate-600">{order.customerCompany}</p>}
              <p className="text-xs text-slate-500">{order.customerEmail}</p>
              {order.notes && (
                <div className="mt-3 rounded-lg bg-slate-50 p-3 text-xs text-slate-600">
                  <strong className="block text-slate-700 mb-1">Order Notes</strong>
                  {order.notes}
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  )
}
