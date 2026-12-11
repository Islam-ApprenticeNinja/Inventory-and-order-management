import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Edit2, MapPin, Plus, Trash2, Warehouse as WarehouseIcon } from 'lucide-react'
import { warehousesApi } from '@/api/endpoints'
import { extractErrorMessage } from '@/api/client'
import { useAuth } from '@/context/AuthContext'
import type { Warehouse } from '@/types/api'
import {
  AlertBanner,
  Badge,
  Button,
  Card,
  CardContent,
  Dialog,
  FieldError,
  Input,
  Label,
} from '@/components/ui/primitives'

const warehouseSchema = z.object({
  code: z.string().min(1, 'Warehouse code is required').max(32),
  name: z.string().min(1, 'Warehouse name is required').max(120),
  address: z.string().max(250).optional(),
  city: z.string().max(100).optional(),
  country: z.string().max(100).optional(),
  phone: z.string().max(40).optional(),
  isDefault: z.boolean(),
  isActive: z.boolean(),
})

type WarehouseValues = z.infer<typeof warehouseSchema>

export function WarehousesPage() {
  const { isAdmin } = useAuth()
  const queryClient = useQueryClient()
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<Warehouse | null>(null)
  const [banner, setBanner] = useState<{ type: 'error' | 'success'; message: string } | null>(null)

  const { data: warehouses = [], isLoading } = useQuery({
    queryKey: ['warehouses'],
    queryFn: () => warehousesApi.list(),
  })

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<WarehouseValues>({ resolver: zodResolver(warehouseSchema) })

  const openCreate = () => {
    setEditing(null)
    reset({ code: '', name: '', address: '', city: '', country: '', phone: '', isDefault: false, isActive: true })
    setDialogOpen(true)
  }

  const openEdit = (w: Warehouse) => {
    setEditing(w)
    reset({
      code: w.code,
      name: w.name,
      address: w.address ?? '',
      city: w.city ?? '',
      country: w.country ?? '',
      phone: w.phone ?? '',
      isDefault: w.isDefault,
      isActive: w.isActive,
    })
    setDialogOpen(true)
  }

  const saveMutation = useMutation({
    mutationFn: (v: WarehouseValues) =>
      editing ? warehousesApi.update(editing.id, v) : warehousesApi.create(v),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['warehouses'] })
      setDialogOpen(false)
      setBanner({ type: 'success', message: editing ? 'Warehouse updated.' : 'Warehouse created.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  const deleteMutation = useMutation({
    mutationFn: warehousesApi.remove,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['warehouses'] })
      setBanner({ type: 'success', message: 'Warehouse deleted.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  return (
    <div className="space-y-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">Warehouses</h2>
          <p className="text-xs text-slate-500">Multi-location fulfillment hubs and stored inventory units</p>
        </div>
        {isAdmin && (
          <Button onClick={openCreate}>
            <Plus className="h-4 w-4" />
            Add Warehouse
          </Button>
        )}
      </div>

      {banner && <AlertBanner type={banner.type} message={banner.message} onDismiss={() => setBanner(null)} />}

      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        {isLoading && <p className="text-sm text-slate-500">Loading warehouses...</p>}
        {warehouses.map((wh) => (
          <Card key={wh.id}>
            <CardContent className="p-5 space-y-4">
              <div className="flex items-start justify-between">
                <div className="flex items-center gap-3">
                  <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600">
                    <WarehouseIcon className="h-5 w-5" />
                  </div>
                  <div>
                    <div className="flex items-center gap-2">
                      <h3 className="text-sm font-semibold text-slate-900">{wh.name}</h3>
                      {wh.isDefault && <Badge variant="info">Default</Badge>}
                    </div>
                    <p className="font-mono text-xs text-slate-500">{wh.code}</p>
                  </div>
                </div>
                {isAdmin && (
                  <div className="flex items-center gap-1">
                    <Button variant="ghost" size="sm" onClick={() => openEdit(wh)}>
                      <Edit2 className="h-3.5 w-3.5" />
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      className="text-rose-600 hover:bg-rose-50"
                      onClick={() => {
                        if (window.confirm(`Delete warehouse "${wh.name}"?`)) {
                          deleteMutation.mutate(wh.id)
                        }
                      }}
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </Button>
                  </div>
                )}
              </div>

              <div className="flex items-start gap-2 text-xs text-slate-500">
                <MapPin className="h-3.5 w-3.5 mt-0.5 shrink-0 text-slate-400" />
                <span>{[wh.address, wh.city, wh.country].filter(Boolean).join(', ') || 'No address set'}</span>
              </div>

              <div className="grid grid-cols-3 gap-2 rounded-lg bg-slate-50 p-3 text-center">
                <div>
                  <p className="text-[11px] text-slate-500">SKUs</p>
                  <p className="text-sm font-semibold text-slate-900">{wh.productCount}</p>
                </div>
                <div>
                  <p className="text-[11px] text-slate-500">Total Units</p>
                  <p className="text-sm font-semibold text-slate-900">{wh.totalUnits}</p>
                </div>
                <div>
                  <p className="text-[11px] text-slate-500">Status</p>
                  <Badge variant={wh.isActive ? 'success' : 'secondary'} className="mt-0.5">
                    {wh.isActive ? 'Active' : 'Inactive'}
                  </Badge>
                </div>
              </div>
            </CardContent>
          </Card>
        ))}
      </div>

      <Dialog
        open={dialogOpen}
        onClose={() => setDialogOpen(false)}
        title={editing ? 'Edit Warehouse' : 'New Warehouse'}
      >
        <form onSubmit={handleSubmit((v) => saveMutation.mutate(v))} className="space-y-4">
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <Label>Warehouse Code</Label>
              <Input placeholder="WH-SOUTH" {...register('code')} />
              <FieldError message={errors.code?.message} />
            </div>
            <div>
              <Label>Name</Label>
              <Input placeholder="Southern Hub" {...register('name')} />
              <FieldError message={errors.name?.message} />
            </div>
          </div>

          <div>
            <Label>Address</Label>
            <Input placeholder="Street address" {...register('address')} />
          </div>

          <div className="grid gap-4 sm:grid-cols-3">
            <div>
              <Label>City</Label>
              <Input placeholder="Dallas" {...register('city')} />
            </div>
            <div>
              <Label>Country</Label>
              <Input placeholder="United States" {...register('country')} />
            </div>
            <div>
              <Label>Phone</Label>
              <Input placeholder="+1..." {...register('phone')} />
            </div>
          </div>

          <div className="flex items-center gap-6">
            <label className="inline-flex items-center gap-2 text-sm text-slate-700">
              <input type="checkbox" {...register('isDefault')} className="rounded border-slate-300 text-blue-600" />
              Default Fulfillment Warehouse
            </label>
            <label className="inline-flex items-center gap-2 text-sm text-slate-700">
              <input type="checkbox" {...register('isActive')} className="rounded border-slate-300 text-blue-600" />
              Active
            </label>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" onClick={() => setDialogOpen(false)}>
              Cancel
            </Button>
            <Button type="submit" disabled={saveMutation.isPending}>
              {saveMutation.isPending ? 'Saving...' : 'Save Warehouse'}
            </Button>
          </div>
        </form>
      </Dialog>
    </div>
  )
}
