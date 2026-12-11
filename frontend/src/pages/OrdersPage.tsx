import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useFieldArray, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Eye, Plus, Search, Trash2 } from 'lucide-react'
import { customersApi, ordersApi, productsApi, warehousesApi } from '@/api/endpoints'
import { extractErrorMessage } from '@/api/client'
import { formatCurrency, formatDate } from '@/lib/utils'
import {
  AlertBanner,
  Badge,
  Button,
  Card,
  Dialog,
  FieldError,
  Input,
  Label,
  Pagination,
  Select,
  Textarea,
  orderStatusVariant,
} from '@/components/ui/primitives'

const orderSchema = z.object({
  customerId: z.coerce.number().int().positive('Select a customer'),
  discountPercentage: z.coerce.number().min(0, 'Min 0%').max(100, 'Max 100%'),
  notes: z.string().max(1000).optional(),
  items: z
    .array(
      z.object({
        productId: z.coerce.number().int().positive('Select product'),
        warehouseId: z.coerce.number().int().positive('Select warehouse'),
        quantity: z.coerce.number().int().min(1, 'Min qty 1'),
      })
    )
    .min(1, 'Add at least one item'),
})

type OrderFormValues = z.infer<typeof orderSchema>

export function OrdersPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const [createOpen, setCreateOpen] = useState(false)
  const [banner, setBanner] = useState<{ type: 'error' | 'success'; message: string } | null>(null)

  const { data: ordersData, isLoading } = useQuery({
    queryKey: ['orders', { search, status, page }],
    queryFn: () =>
      ordersApi.list({
        search: search || undefined,
        status: status || undefined,
        page,
        pageSize: 12,
      }),
  })

  const { data: customersData } = useQuery({
    queryKey: ['customers-lookup'],
    queryFn: () => customersApi.list({ isActive: true, page: 1, pageSize: 100 }),
  })
  const { data: productsData } = useQuery({
    queryKey: ['products-active-lookup'],
    queryFn: () => productsApi.list({ isActive: true, page: 1, pageSize: 100 }),
  })
  const { data: warehouses = [] } = useQuery({
    queryKey: ['warehouses-active'],
    queryFn: () => warehousesApi.list(true),
  })

  const {
    register,
    control,
    handleSubmit,
    watch,
    reset,
    formState: { errors },
  } = useForm<OrderFormValues>({
    resolver: zodResolver(orderSchema),
    defaultValues: {
      customerId: 0,
      discountPercentage: 0,
      notes: '',
      items: [{ productId: 0, warehouseId: 0, quantity: 1 }],
    },
  })

  const { fields, append, remove } = useFieldArray({ control, name: 'items' })
  const watchedItems = watch('items')
  const watchedDiscount = Number(watch('discountPercentage') || 0)

  const productsById = new Map((productsData?.items ?? []).map((p) => [p.id, p]))
  const estimatedSubtotal = watchedItems.reduce((sum, item) => {
    const prod = productsById.get(Number(item.productId))
    return sum + (prod ? prod.sellingPrice * Number(item.quantity || 0) : 0)
  }, 0)
  const estimatedDiscount = estimatedSubtotal * (Math.min(100, Math.max(0, watchedDiscount)) / 100)
  const estimatedTotal = Math.max(0, estimatedSubtotal - estimatedDiscount)

  const openCreateModal = () => {
    const defaultWh = warehouses.find((w) => w.isDefault)?.id ?? warehouses[0]?.id ?? 0
    const firstProd = productsData?.items[0]?.id ?? 0
    const firstCustomer = customersData?.items[0]?.id ?? 0
    reset({
      customerId: firstCustomer,
      discountPercentage: 0,
      notes: '',
      items: [{ productId: firstProd, warehouseId: defaultWh, quantity: 1 }],
    })
    setCreateOpen(true)
  }

  const createMutation = useMutation({
    mutationFn: ordersApi.create,
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: ['orders'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
      setCreateOpen(false)
      navigate(`/orders/${created.id}`)
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  return (
    <div className="space-y-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">Sales Orders</h2>
          <p className="text-xs text-slate-500">Create orders, confirm stock allocation, and manage fulfillment lifecycle</p>
        </div>
        <Button onClick={openCreateModal}>
          <Plus className="h-4 w-4" />
          Create Order
        </Button>
      </div>

      {banner && <AlertBanner type={banner.type} message={banner.message} onDismiss={() => setBanner(null)} />}

      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-slate-100 p-4">
          <div className="relative flex-1 min-w-[220px]">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input
              value={search}
              onChange={(e) => {
                setSearch(e.target.value)
                setPage(1)
              }}
              placeholder="Search by order number or customer..."
              className="pl-9"
            />
          </div>

          <Select
            value={status}
            onChange={(e) => {
              setStatus(e.target.value)
              setPage(1)
            }}
            className="w-44"
          >
            <option value="">All Statuses</option>
            <option value="Pending">Pending</option>
            <option value="Confirmed">Confirmed</option>
            <option value="Shipped">Shipped</option>
            <option value="Delivered">Delivered</option>
            <option value="Cancelled">Cancelled</option>
          </Select>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
              <tr>
                <th className="px-6 py-3">Order #</th>
                <th className="px-4 py-3">Customer</th>
                <th className="px-4 py-3">Date</th>
                <th className="px-4 py-3 text-center">Items</th>
                <th className="px-4 py-3 text-right">Discount</th>
                <th className="px-4 py-3 text-right">Grand Total</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-6 py-3 text-right">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading && (
                <tr>
                  <td colSpan={8} className="px-6 py-10 text-center text-xs text-slate-500">
                    Loading orders...
                  </td>
                </tr>
              )}
              {ordersData?.items.map((o) => (
                <tr key={o.id} className="hover:bg-slate-50/70">
                  <td className="px-6 py-3.5 font-medium text-blue-600">
                    <Link to={`/orders/${o.id}`} className="hover:underline">
                      {o.orderNumber}
                    </Link>
                  </td>
                  <td className="px-4 py-3.5">
                    <p className="font-medium text-slate-900">{o.customerName}</p>
                    <p className="text-xs text-slate-500">{o.customerCompany || o.customerEmail}</p>
                  </td>
                  <td className="px-4 py-3.5 text-slate-500">{formatDate(o.orderDate)}</td>
                  <td className="px-4 py-3.5 text-center text-slate-700">{o.itemCount}</td>
                  <td className="px-4 py-3.5 text-right text-slate-500">
                    {o.discountPercentage > 0 ? `${o.discountPercentage}%` : '—'}
                  </td>
                  <td className="px-4 py-3.5 text-right font-semibold text-slate-900">
                    {formatCurrency(o.grandTotal)}
                  </td>
                  <td className="px-4 py-3.5">
                    <Badge variant={orderStatusVariant(o.status)}>{o.status}</Badge>
                  </td>
                  <td className="px-6 py-3.5 text-right">
                    <Link to={`/orders/${o.id}`}>
                      <Button variant="outline" size="sm">
                        <Eye className="h-3.5 w-3.5" />
                        View
                      </Button>
                    </Link>
                  </td>
                </tr>
              ))}
              {!isLoading && ordersData?.items.length === 0 && (
                <tr>
                  <td colSpan={8} className="px-6 py-10 text-center text-xs text-slate-500">
                    No orders found.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        {ordersData && (
          <Pagination
            page={ordersData.page}
            totalPages={ordersData.totalPages}
            totalCount={ordersData.totalCount}
            onPageChange={setPage}
          />
        )}
      </Card>

      <Dialog
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        title="Create Sales Order"
        description="Totals are calculated authoritatively on the server from product catalog prices"
        maxWidth="max-w-3xl"
      >
        <form onSubmit={handleSubmit((v) => createMutation.mutate(v))} className="space-y-5">
          {banner?.type === 'error' && (
            <AlertBanner type="error" message={banner.message} onDismiss={() => setBanner(null)} />
          )}

          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <Label>Customer</Label>
              <Select {...register('customerId')}>
                <option value="">Select customer...</option>
                {customersData?.items.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.fullName} {c.companyName ? `(${c.companyName})` : ''}
                  </option>
                ))}
              </Select>
              <FieldError message={errors.customerId?.message} />
            </div>
            <div>
              <Label>Discount (%)</Label>
              <Input type="number" step="0.01" min={0} max={100} {...register('discountPercentage')} />
              <FieldError message={errors.discountPercentage?.message} />
            </div>
          </div>

          <div className="space-y-2">
            <div className="flex items-center justify-between">
              <Label className="mb-0">Order Line Items</Label>
              <Button
                variant="outline"
                size="sm"
                onClick={() =>
                  append({
                    productId: productsData?.items[0]?.id ?? 0,
                    warehouseId: warehouses.find((w) => w.isDefault)?.id ?? warehouses[0]?.id ?? 0,
                    quantity: 1,
                  })
                }
              >
                <Plus className="h-3.5 w-3.5" />
                Add Line
              </Button>
            </div>

            <div className="space-y-2 rounded-xl border border-slate-200 bg-slate-50 p-3">
              {fields.map((field, index) => (
                <div key={field.id} className="grid gap-2 sm:grid-cols-12 items-start">
                  <div className="sm:col-span-5">
                    <Select {...register(`items.${index}.productId`)}>
                      {productsData?.items.map((p) => (
                        <option key={p.id} value={p.id}>
                          {p.sku} — {p.name} ({formatCurrency(p.sellingPrice)} · Avail: {p.currentStock})
                        </option>
                      ))}
                    </Select>
                  </div>
                  <div className="sm:col-span-4">
                    <Select {...register(`items.${index}.warehouseId`)}>
                      {warehouses.map((w) => (
                        <option key={w.id} value={w.id}>
                          {w.name} ({w.code})
                        </option>
                      ))}
                    </Select>
                  </div>
                  <div className="sm:col-span-2">
                    <Input type="number" min={1} {...register(`items.${index}.quantity`)} />
                  </div>
                  <div className="sm:col-span-1 flex justify-end">
                    <Button
                      variant="ghost"
                      size="sm"
                      disabled={fields.length === 1}
                      onClick={() => remove(index)}
                      className="text-rose-600"
                    >
                      <Trash2 className="h-4 w-4" />
                    </Button>
                  </div>
                </div>
              ))}
            </div>
            <FieldError message={errors.items?.message} />
          </div>

          <div>
            <Label>Order Notes (optional)</Label>
            <Textarea placeholder="Delivery instructions or PO reference..." {...register('notes')} />
          </div>

          <div className="rounded-xl border border-slate-200 bg-slate-50 p-4 space-y-1.5 text-sm">
            <div className="flex justify-between text-slate-600">
              <span>Estimated Subtotal</span>
              <span>{formatCurrency(estimatedSubtotal)}</span>
            </div>
            <div className="flex justify-between text-slate-600">
              <span>Discount ({watchedDiscount}%)</span>
              <span>-{formatCurrency(estimatedDiscount)}</span>
            </div>
            <div className="flex justify-between border-t border-slate-200 pt-2 font-semibold text-slate-900">
              <span>Estimated Grand Total</span>
              <span>{formatCurrency(estimatedTotal)}</span>
            </div>
          </div>

          <div className="flex justify-end gap-2">
            <Button variant="outline" onClick={() => setCreateOpen(false)}>
              Cancel
            </Button>
            <Button type="submit" disabled={createMutation.isPending}>
              {createMutation.isPending ? 'Creating...' : 'Create Pending Order'}
            </Button>
          </div>
        </form>
      </Dialog>
    </div>
  )
}
