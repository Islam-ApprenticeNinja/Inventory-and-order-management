import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Edit2, History, Plus, Search, Trash2 } from 'lucide-react'
import { customersApi } from '@/api/endpoints'
import { extractErrorMessage } from '@/api/client'
import { useAuth } from '@/context/AuthContext'
import { formatCurrency, formatDate } from '@/lib/utils'
import type { Customer } from '@/types/api'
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
  Textarea,
  orderStatusVariant,
} from '@/components/ui/primitives'

const customerSchema = z.object({
  fullName: z.string().min(1, 'Name is required').max(140),
  email: z.string().email('Valid email required').max(180),
  phone: z.string().max(40).optional(),
  companyName: z.string().max(160).optional(),
  address: z.string().max(250).optional(),
  city: z.string().max(100).optional(),
  country: z.string().max(100).optional(),
  notes: z.string().max(1000).optional(),
  isActive: z.boolean(),
})

type CustomerValues = z.infer<typeof customerSchema>

export function CustomersPage() {
  const { isAdmin } = useAuth()
  const queryClient = useQueryClient()
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<Customer | null>(null)
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null)
  const [banner, setBanner] = useState<{ type: 'error' | 'success'; message: string } | null>(null)

  const { data: customersData, isLoading } = useQuery({
    queryKey: ['customers', { search, page }],
    queryFn: () => customersApi.list({ search: search || undefined, page, pageSize: 12 }),
  })

  const { data: customerOrders = [] } = useQuery({
    queryKey: ['customer-orders', selectedCustomer?.id],
    queryFn: () => customersApi.orders(selectedCustomer!.id),
    enabled: selectedCustomer !== null,
  })

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CustomerValues>({ resolver: zodResolver(customerSchema) })

  const openCreate = () => {
    setEditing(null)
    reset({ fullName: '', email: '', phone: '', companyName: '', address: '', city: '', country: '', notes: '', isActive: true })
    setDialogOpen(true)
  }

  const openEdit = (c: Customer) => {
    setEditing(c)
    reset({
      fullName: c.fullName,
      email: c.email,
      phone: c.phone ?? '',
      companyName: c.companyName ?? '',
      address: c.address ?? '',
      city: c.city ?? '',
      country: c.country ?? '',
      notes: c.notes ?? '',
      isActive: c.isActive,
    })
    setDialogOpen(true)
  }

  const saveMutation = useMutation({
    mutationFn: (v: CustomerValues) =>
      editing ? customersApi.update(editing.id, v) : customersApi.create(v),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customers'] })
      setDialogOpen(false)
      setBanner({ type: 'success', message: editing ? 'Customer updated.' : 'Customer created.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  const deleteMutation = useMutation({
    mutationFn: customersApi.remove,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customers'] })
      setBanner({ type: 'success', message: 'Customer deleted.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  return (
    <div className="space-y-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">Customers</h2>
          <p className="text-xs text-slate-500">Manage customer accounts, contact records, and order history</p>
        </div>
        <Button onClick={openCreate}>
          <Plus className="h-4 w-4" />
          Add Customer
        </Button>
      </div>

      {banner && <AlertBanner type={banner.type} message={banner.message} onDismiss={() => setBanner(null)} />}

      <Card>
        <div className="border-b border-slate-100 p-4">
          <div className="relative max-w-sm">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input
              value={search}
              onChange={(e) => {
                setSearch(e.target.value)
                setPage(1)
              }}
              placeholder="Search customers by name, company, or email..."
              className="pl-9"
            />
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
              <tr>
                <th className="px-6 py-3">Customer</th>
                <th className="px-4 py-3">Company</th>
                <th className="px-4 py-3">Location</th>
                <th className="px-4 py-3 text-center">Orders</th>
                <th className="px-4 py-3 text-right">Total Spent</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-6 py-3 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading && (
                <tr>
                  <td colSpan={7} className="px-6 py-8 text-center text-xs text-slate-500">
                    Loading customers...
                  </td>
                </tr>
              )}
              {customersData?.items.map((c) => (
                <tr key={c.id} className="hover:bg-slate-50/70">
                  <td className="px-6 py-3.5">
                    <p className="font-medium text-slate-900">{c.fullName}</p>
                    <p className="text-xs text-slate-500">{c.email}</p>
                  </td>
                  <td className="px-4 py-3.5 text-slate-600">{c.companyName || '—'}</td>
                  <td className="px-4 py-3.5 text-slate-500">
                    {[c.city, c.country].filter(Boolean).join(', ') || '—'}
                  </td>
                  <td className="px-4 py-3.5 text-center font-medium text-slate-700">{c.orderCount}</td>
                  <td className="px-4 py-3.5 text-right font-semibold text-slate-900">
                    {formatCurrency(c.totalSpent)}
                  </td>
                  <td className="px-4 py-3.5">
                    <Badge variant={c.isActive ? 'success' : 'secondary'}>
                      {c.isActive ? 'Active' : 'Inactive'}
                    </Badge>
                  </td>
                  <td className="px-6 py-3.5 text-right">
                    <div className="inline-flex items-center gap-1">
                      <Button variant="ghost" size="sm" onClick={() => setSelectedCustomer(c)} title="Order history">
                        <History className="h-3.5 w-3.5" />
                      </Button>
                      <Button variant="ghost" size="sm" onClick={() => openEdit(c)} title="Edit customer">
                        <Edit2 className="h-3.5 w-3.5" />
                      </Button>
                      {isAdmin && (
                        <Button
                          variant="ghost"
                          size="sm"
                          className="text-rose-600 hover:bg-rose-50"
                          onClick={() => {
                            if (window.confirm(`Delete customer "${c.fullName}"?`)) {
                              deleteMutation.mutate(c.id)
                            }
                          }}
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </Button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {customersData && (
          <Pagination
            page={customersData.page}
            totalPages={customersData.totalPages}
            totalCount={customersData.totalCount}
            onPageChange={setPage}
          />
        )}
      </Card>

      {/* Add/Edit Customer Modal */}
      <Dialog
        open={dialogOpen}
        onClose={() => setDialogOpen(false)}
        title={editing ? 'Edit Customer' : 'Add Customer'}
        maxWidth="max-w-xl"
      >
        <form onSubmit={handleSubmit((v) => saveMutation.mutate(v))} className="space-y-4">
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <Label>Full Name</Label>
              <Input {...register('fullName')} />
              <FieldError message={errors.fullName?.message} />
            </div>
            <div>
              <Label>Email</Label>
              <Input type="email" {...register('email')} />
              <FieldError message={errors.email?.message} />
            </div>
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <Label>Company Name</Label>
              <Input {...register('companyName')} />
            </div>
            <div>
              <Label>Phone</Label>
              <Input {...register('phone')} />
            </div>
          </div>

          <div className="grid gap-4 sm:grid-cols-3">
            <div>
              <Label>Address</Label>
              <Input {...register('address')} />
            </div>
            <div>
              <Label>City</Label>
              <Input {...register('city')} />
            </div>
            <div>
              <Label>Country</Label>
              <Input {...register('country')} />
            </div>
          </div>

          <div>
            <Label>Notes</Label>
            <Textarea {...register('notes')} />
          </div>

          <label className="inline-flex items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" {...register('isActive')} className="rounded border-slate-300 text-blue-600" />
            Active customer
          </label>

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" onClick={() => setDialogOpen(false)}>
              Cancel
            </Button>
            <Button type="submit" disabled={saveMutation.isPending}>
              {saveMutation.isPending ? 'Saving...' : 'Save Customer'}
            </Button>
          </div>
        </form>
      </Dialog>

      {/* Customer Profile & Order History Modal */}
      <Dialog
        open={selectedCustomer !== null}
        onClose={() => setSelectedCustomer(null)}
        title={selectedCustomer?.fullName || 'Customer Profile'}
        description={selectedCustomer?.companyName || selectedCustomer?.email}
        maxWidth="max-w-2xl"
      >
        {selectedCustomer && (
          <div className="space-y-4">
            <div className="grid grid-cols-2 gap-3 rounded-xl bg-slate-50 p-4 text-xs">
              <div>
                <p className="text-slate-500">Email</p>
                <p className="font-medium text-slate-900">{selectedCustomer.email}</p>
              </div>
              <div>
                <p className="text-slate-500">Phone</p>
                <p className="font-medium text-slate-900">{selectedCustomer.phone || '—'}</p>
              </div>
              <div>
                <p className="text-slate-500">Address</p>
                <p className="font-medium text-slate-900">
                  {[selectedCustomer.address, selectedCustomer.city, selectedCustomer.country].filter(Boolean).join(', ') || '—'}
                </p>
              </div>
              <div>
                <p className="text-slate-500">Lifetime Spend</p>
                <p className="font-semibold text-slate-900">{formatCurrency(selectedCustomer.totalSpent)}</p>
              </div>
            </div>

            <div>
              <h4 className="text-xs font-semibold uppercase tracking-wider text-slate-500 mb-2">Order History</h4>
              <div className="divide-y divide-slate-100 rounded-xl border border-slate-200">
                {customerOrders.map((o) => (
                  <Link
                    key={o.id}
                    to={`/orders/${o.id}`}
                    className="flex items-center justify-between px-4 py-3 text-sm hover:bg-slate-50"
                  >
                    <div>
                      <p className="font-medium text-blue-600">{o.orderNumber}</p>
                      <p className="text-xs text-slate-500">{formatDate(o.orderDate)} · {o.itemCount} items</p>
                    </div>
                    <div className="flex items-center gap-3">
                      <span className="font-semibold text-slate-900">{formatCurrency(o.grandTotal)}</span>
                      <Badge variant={orderStatusVariant(o.status)}>{o.status}</Badge>
                    </div>
                  </Link>
                ))}
                {customerOrders.length === 0 && (
                  <p className="px-4 py-6 text-center text-xs text-slate-500">No orders placed yet.</p>
                )}
              </div>
            </div>
          </div>
        )}
      </Dialog>
    </div>
  )
}
