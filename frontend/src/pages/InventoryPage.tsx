import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowLeftRight, ArrowDownCircle, ArrowUpCircle, Search, SlidersHorizontal } from 'lucide-react'
import { categoriesApi, inventoryApi, productsApi, warehousesApi } from '@/api/endpoints'
import { extractErrorMessage } from '@/api/client'
import { formatDateTime } from '@/lib/utils'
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
} from '@/components/ui/primitives'

type ModalAction = 'stock-in' | 'stock-out' | 'adjust' | 'transfer' | null

const stockMutationSchema = z.object({
  productId: z.coerce.number().int().positive('Select a product'),
  warehouseId: z.coerce.number().int().positive('Select a warehouse'),
  destinationWarehouseId: z.coerce.number().int().optional(),
  quantity: z.coerce.number().int().min(0, 'Must be 0 or greater'),
  reason: z.string().max(500).optional(),
})

type StockMutationValues = z.infer<typeof stockMutationSchema>

export function InventoryPage() {
  const queryClient = useQueryClient()
  const [tab, setTab] = useState<'levels' | 'movements'>('levels')
  const [search, setSearch] = useState('')
  const [warehouseId, setWarehouseId] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [lowStockOnly, setLowStockOnly] = useState(false)
  const [page, setPage] = useState(1)
  const [movementsPage, setMovementsPage] = useState(1)
  const [modalAction, setModalAction] = useState<ModalAction>(null)
  const [banner, setBanner] = useState<{ type: 'error' | 'success'; message: string } | null>(null)

  const { data: warehouses = [] } = useQuery({ queryKey: ['warehouses'], queryFn: () => warehousesApi.list() })
  const { data: categories = [] } = useQuery({ queryKey: ['categories'], queryFn: categoriesApi.list })
  const { data: allProducts } = useQuery({
    queryKey: ['products-lookup'],
    queryFn: () => productsApi.list({ page: 1, pageSize: 100 }),
  })

  const { data: inventoryData, isLoading } = useQuery({
    queryKey: ['inventory-levels', { search, warehouseId, categoryId, lowStockOnly, page }],
    queryFn: () =>
      inventoryApi.list({
        search: search || undefined,
        warehouseId: warehouseId ? Number(warehouseId) : undefined,
        categoryId: categoryId ? Number(categoryId) : undefined,
        lowStockOnly: lowStockOnly || undefined,
        page,
        pageSize: 15,
      }),
  })

  const { data: movementsData } = useQuery({
    queryKey: ['inventory-movements', { warehouseId, movementsPage }],
    queryFn: () =>
      inventoryApi.movements({
        warehouseId: warehouseId ? Number(warehouseId) : undefined,
        page: movementsPage,
        pageSize: 20,
      }),
    enabled: tab === 'movements',
  })

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<StockMutationValues>({
    resolver: zodResolver(stockMutationSchema),
  })

  const openModal = (action: ModalAction, presetProductId?: number, presetWarehouseId?: number) => {
    setModalAction(action)
    reset({
      productId: presetProductId ?? allProducts?.items[0]?.id ?? 0,
      warehouseId: presetWarehouseId ?? warehouses[0]?.id ?? 0,
      destinationWarehouseId: warehouses[1]?.id ?? warehouses[0]?.id ?? 0,
      quantity: action === 'adjust' ? 0 : 1,
      reason: '',
    })
  }

  const mutation = useMutation({
    mutationFn: async (values: StockMutationValues) => {
      if (modalAction === 'stock-in') {
        return inventoryApi.stockIn({
          productId: values.productId,
          warehouseId: values.warehouseId,
          quantity: values.quantity,
          reason: values.reason,
        })
      }
      if (modalAction === 'stock-out') {
        return inventoryApi.stockOut({
          productId: values.productId,
          warehouseId: values.warehouseId,
          quantity: values.quantity,
          reason: values.reason,
        })
      }
      if (modalAction === 'adjust') {
        return inventoryApi.adjust({
          productId: values.productId,
          warehouseId: values.warehouseId,
          newQuantity: values.quantity,
          reason: values.reason || 'Cycle count adjustment',
        })
      }
      if (modalAction === 'transfer') {
        return inventoryApi.transfer({
          productId: values.productId,
          sourceWarehouseId: values.warehouseId,
          destinationWarehouseId: values.destinationWarehouseId || 0,
          quantity: values.quantity,
          reason: values.reason,
        })
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['inventory-levels'] })
      queryClient.invalidateQueries({ queryKey: ['inventory-movements'] })
      queryClient.invalidateQueries({ queryKey: ['products'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard-recent-activity'] })
      setModalAction(null)
      setBanner({ type: 'success', message: 'Inventory updated and movement logged.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  return (
    <div className="space-y-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">Inventory &amp; Stock Control</h2>
          <p className="text-xs text-slate-500">Track warehouse quantities, adjustments, transfers, and full audit trail</p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Button variant="primary" size="sm" onClick={() => openModal('stock-in')}>
            <ArrowUpCircle className="h-4 w-4" />
            Stock In
          </Button>
          <Button variant="outline" size="sm" onClick={() => openModal('stock-out')}>
            <ArrowDownCircle className="h-4 w-4" />
            Stock Out
          </Button>
          <Button variant="outline" size="sm" onClick={() => openModal('adjust')}>
            <SlidersHorizontal className="h-4 w-4" />
            Adjust
          </Button>
          <Button variant="outline" size="sm" onClick={() => openModal('transfer')}>
            <ArrowLeftRight className="h-4 w-4" />
            Transfer
          </Button>
        </div>
      </div>

      {banner && <AlertBanner type={banner.type} message={banner.message} onDismiss={() => setBanner(null)} />}

      {/* Tabs + Filters */}
      <Card>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 px-4 py-3">
          <div className="inline-flex rounded-lg border border-slate-200 bg-slate-50 p-0.5">
            <button
              type="button"
              onClick={() => setTab('levels')}
              className={`rounded-md px-3 py-1.5 text-xs font-medium ${
                tab === 'levels' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-500 hover:text-slate-900'
              }`}
            >
              Warehouse Stock Levels
            </button>
            <button
              type="button"
              onClick={() => setTab('movements')}
              className={`rounded-md px-3 py-1.5 text-xs font-medium ${
                tab === 'movements' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-500 hover:text-slate-900'
              }`}
            >
              Stock Movement History
            </button>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            {tab === 'levels' && (
              <div className="relative w-56">
                <Search className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-slate-400" />
                <Input
                  value={search}
                  onChange={(e) => {
                    setSearch(e.target.value)
                    setPage(1)
                  }}
                  placeholder="Filter SKU or product..."
                  className="pl-8 h-8 text-xs"
                />
              </div>
            )}

            <Select
              value={warehouseId}
              onChange={(e) => {
                setWarehouseId(e.target.value)
                setPage(1)
                setMovementsPage(1)
              }}
              className="w-48 h-8 text-xs"
            >
              <option value="">All Warehouses</option>
              {warehouses.map((w) => (
                <option key={w.id} value={w.id}>
                  {w.name}
                </option>
              ))}
            </Select>

            {tab === 'levels' && (
              <>
                <Select
                  value={categoryId}
                  onChange={(e) => {
                    setCategoryId(e.target.value)
                    setPage(1)
                  }}
                  className="w-40 h-8 text-xs"
                >
                  <option value="">All Categories</option>
                  {categories.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                    </option>
                  ))}
                </Select>

                <label className="inline-flex items-center gap-1.5 text-xs font-medium text-slate-600 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={lowStockOnly}
                    onChange={(e) => {
                      setLowStockOnly(e.target.checked)
                      setPage(1)
                    }}
                    className="rounded border-slate-300 text-blue-600"
                  />
                  Low Stock
                </label>
              </>
            )}
          </div>
        </div>

        {tab === 'levels' ? (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                  <tr>
                    <th className="px-6 py-3">Product</th>
                    <th className="px-4 py-3">SKU</th>
                    <th className="px-4 py-3">Warehouse</th>
                    <th className="px-4 py-3 text-right">Warehouse Qty</th>
                    <th className="px-4 py-3 text-right">Total Stock</th>
                    <th className="px-4 py-3">Status</th>
                    <th className="px-6 py-3 text-right">Quick Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {isLoading && (
                    <tr>
                      <td colSpan={7} className="px-6 py-8 text-center text-xs text-slate-500">
                        Loading inventory...
                      </td>
                    </tr>
                  )}
                  {inventoryData?.items.map((item) => (
                    <tr key={item.id} className="hover:bg-slate-50/70">
                      <td className="px-6 py-3.5 font-medium text-slate-900">{item.productName}</td>
                      <td className="px-4 py-3.5 font-mono text-xs text-slate-600">{item.sku}</td>
                      <td className="px-4 py-3.5 text-slate-600">
                        {item.warehouseName}{' '}
                        <span className="text-xs text-slate-400">({item.warehouseCode})</span>
                      </td>
                      <td className="px-4 py-3.5 text-right font-semibold text-slate-900">{item.quantity}</td>
                      <td className="px-4 py-3.5 text-right text-slate-600">
                        {item.totalProductStock} <span className="text-xs text-slate-400">/ min {item.minimumStockLevel}</span>
                      </td>
                      <td className="px-4 py-3.5">
                        <Badge variant={item.quantity === 0 ? 'danger' : item.isLowStock ? 'warning' : 'success'}>
                          {item.quantity === 0 ? 'Empty' : item.isLowStock ? 'Low Stock' : 'Healthy'}
                        </Badge>
                      </td>
                      <td className="px-6 py-3.5 text-right">
                        <div className="inline-flex gap-1">
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() => openModal('stock-in', item.productId, item.warehouseId)}
                          >
                            + In
                          </Button>
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() => openModal('transfer', item.productId, item.warehouseId)}
                          >
                            Transfer
                          </Button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {inventoryData && (
              <Pagination
                page={inventoryData.page}
                totalPages={inventoryData.totalPages}
                totalCount={inventoryData.totalCount}
                onPageChange={setPage}
              />
            )}
          </>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                  <tr>
                    <th className="px-6 py-3">Timestamp</th>
                    <th className="px-4 py-3">Product</th>
                    <th className="px-4 py-3">Warehouse</th>
                    <th className="px-4 py-3">Type</th>
                    <th className="px-4 py-3 text-right">Delta</th>
                    <th className="px-4 py-3 text-right">Before → After</th>
                    <th className="px-4 py-3">Reason</th>
                    <th className="px-6 py-3">User</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {movementsData?.items.map((m) => (
                    <tr key={m.id} className="hover:bg-slate-50/70">
                      <td className="px-6 py-3 text-xs text-slate-500">{formatDateTime(m.createdAt)}</td>
                      <td className="px-4 py-3">
                        <p className="font-medium text-slate-900">{m.productName}</p>
                        <p className="font-mono text-[11px] text-slate-400">{m.sku}</p>
                      </td>
                      <td className="px-4 py-3 text-slate-600">{m.warehouseName}</td>
                      <td className="px-4 py-3">
                        <Badge variant={m.quantityChange >= 0 ? 'success' : 'warning'}>{m.movementType}</Badge>
                      </td>
                      <td
                        className={`px-4 py-3 text-right font-semibold ${
                          m.quantityChange >= 0 ? 'text-emerald-600' : 'text-rose-600'
                        }`}
                      >
                        {m.quantityChange >= 0 ? `+${m.quantityChange}` : m.quantityChange}
                      </td>
                      <td className="px-4 py-3 text-right text-xs text-slate-500">
                        {m.quantityBefore} → <strong className="text-slate-900">{m.quantityAfter}</strong>
                      </td>
                      <td className="px-4 py-3 text-xs text-slate-500 max-w-[220px] truncate">{m.reason}</td>
                      <td className="px-6 py-3 text-xs text-slate-700">{m.userName}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {movementsData && (
              <Pagination
                page={movementsData.page}
                totalPages={movementsData.totalPages}
                totalCount={movementsData.totalCount}
                onPageChange={setMovementsPage}
              />
            )}
          </>
        )}
      </Card>

      <Dialog
        open={modalAction !== null}
        onClose={() => setModalAction(null)}
        title={
          modalAction === 'stock-in'
            ? 'Record Stock In'
            : modalAction === 'stock-out'
              ? 'Record Stock Out'
              : modalAction === 'adjust'
                ? 'Adjust Warehouse Stock'
                : 'Transfer Between Warehouses'
        }
      >
        <form onSubmit={handleSubmit((v) => mutation.mutate(v))} className="space-y-4">
          <div>
            <Label>Product</Label>
            <Select {...register('productId')}>
              {allProducts?.items.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.sku} — {p.name} (Total: {p.currentStock})
                </option>
              ))}
            </Select>
            <FieldError message={errors.productId?.message} />
          </div>

          <div>
            <Label>{modalAction === 'transfer' ? 'Source Warehouse' : 'Warehouse'}</Label>
            <Select {...register('warehouseId')}>
              {warehouses.map((w) => (
                <option key={w.id} value={w.id}>
                  {w.name} ({w.code})
                </option>
              ))}
            </Select>
            <FieldError message={errors.warehouseId?.message} />
          </div>

          {modalAction === 'transfer' && (
            <div>
              <Label>Destination Warehouse</Label>
              <Select {...register('destinationWarehouseId')}>
                {warehouses.map((w) => (
                  <option key={w.id} value={w.id}>
                    {w.name} ({w.code})
                  </option>
                ))}
              </Select>
            </div>
          )}

          <div>
            <Label>{modalAction === 'adjust' ? 'New Exact Quantity' : 'Quantity'}</Label>
            <Input type="number" min={modalAction === 'adjust' ? 0 : 1} {...register('quantity')} />
            <FieldError message={errors.quantity?.message} />
          </div>

          <div>
            <Label>Reason / Note {modalAction === 'adjust' && '(Required)'}</Label>
            <Input placeholder="e.g., Supplier PO #402, Cycle count..." {...register('reason')} />
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" onClick={() => setModalAction(null)}>
              Cancel
            </Button>
            <Button type="submit" disabled={mutation.isPending}>
              {mutation.isPending ? 'Processing...' : 'Confirm Operation'}
            </Button>
          </div>
        </form>
      </Dialog>
    </div>
  )
}
