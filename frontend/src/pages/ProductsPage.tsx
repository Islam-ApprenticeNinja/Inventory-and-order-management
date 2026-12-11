import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Edit2, Package, Plus, Search, Trash2 } from 'lucide-react'
import { categoriesApi, productsApi, warehousesApi } from '@/api/endpoints'
import { extractErrorMessage } from '@/api/client'
import { useAuth } from '@/context/AuthContext'
import { formatCurrency } from '@/lib/utils'
import type { Product } from '@/types/api'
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
} from '@/components/ui/primitives'

const productSchema = z.object({
  sku: z.string().min(1, 'SKU is required').max(64),
  name: z.string().min(1, 'Product name is required').max(180),
  description: z.string().max(1500).optional(),
  categoryId: z.coerce.number().int().positive('Select a category'),
  purchasePrice: z.coerce.number().min(0, 'Must be >= 0'),
  sellingPrice: z.coerce.number().min(0, 'Must be >= 0'),
  minimumStockLevel: z.coerce.number().int().min(0, 'Must be >= 0'),
  imageUrl: z.string().max(500).optional(),
  isActive: z.boolean(),
  initialStock: z.coerce.number().int().min(0).optional(),
  initialWarehouseId: z.coerce.number().int().optional(),
})

type ProductFormValues = z.infer<typeof productSchema>

export function ProductsPage() {
  const { isAdmin } = useAuth()
  const queryClient = useQueryClient()
  const [search, setSearch] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [lowStockOnly, setLowStockOnly] = useState(false)
  const [sortBy, setSortBy] = useState('name')
  const [page, setPage] = useState(1)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<Product | null>(null)
  const [banner, setBanner] = useState<{ type: 'error' | 'success'; message: string } | null>(null)

  const { data: categories = [] } = useQuery({ queryKey: ['categories'], queryFn: categoriesApi.list })
  const { data: warehouses = [] } = useQuery({
    queryKey: ['warehouses-active'],
    queryFn: () => warehousesApi.list(true),
  })

  const { data: productsData, isLoading } = useQuery({
    queryKey: ['products', { search, categoryId, lowStockOnly, sortBy, page }],
    queryFn: () =>
      productsApi.list({
        search: search || undefined,
        categoryId: categoryId ? Number(categoryId) : undefined,
        lowStockOnly: lowStockOnly || undefined,
        sortBy,
        page,
        pageSize: 10,
      }),
  })

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ProductFormValues>({
    resolver: zodResolver(productSchema),
  })

  const openCreate = () => {
    setEditing(null)
    reset({
      sku: '',
      name: '',
      description: '',
      categoryId: categories[0]?.id ?? 0,
      purchasePrice: 0,
      sellingPrice: 0,
      minimumStockLevel: 5,
      imageUrl: '',
      isActive: true,
      initialStock: 0,
      initialWarehouseId: warehouses.find((w) => w.isDefault)?.id ?? warehouses[0]?.id ?? 0,
    })
    setDialogOpen(true)
  }

  const openEdit = (p: Product) => {
    setEditing(p)
    reset({
      sku: p.sku,
      name: p.name,
      description: p.description ?? '',
      categoryId: p.categoryId,
      purchasePrice: p.purchasePrice,
      sellingPrice: p.sellingPrice,
      minimumStockLevel: p.minimumStockLevel,
      imageUrl: p.imageUrl ?? '',
      isActive: p.isActive,
    })
    setDialogOpen(true)
  }

  const saveMutation = useMutation({
    mutationFn: (values: ProductFormValues) =>
      editing ? productsApi.update(editing.id, values) : productsApi.create(values),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['products'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
      setDialogOpen(false)
      setBanner({ type: 'success', message: editing ? 'Product updated.' : 'Product created.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  const deleteMutation = useMutation({
    mutationFn: productsApi.remove,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['products'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
      setBanner({ type: 'success', message: 'Product deleted.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  return (
    <div className="space-y-5">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">Product Catalog</h2>
          <p className="text-xs text-slate-500">Manage SKUs, pricing, stock thresholds, and active status</p>
        </div>
        <Button onClick={openCreate}>
          <Plus className="h-4 w-4" />
          Add Product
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
              placeholder="Search by product name or SKU..."
              className="pl-9"
            />
          </div>

          <Select
            value={categoryId}
            onChange={(e) => {
              setCategoryId(e.target.value)
              setPage(1)
            }}
            className="w-48"
          >
            <option value="">All Categories</option>
            {categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </Select>

          <Select value={sortBy} onChange={(e) => setSortBy(e.target.value)} className="w-40">
            <option value="name">Sort: Name</option>
            <option value="sku">Sort: SKU</option>
            <option value="sellingPrice">Sort: Price</option>
            <option value="currentStock">Sort: Stock</option>
          </Select>

          <label className="inline-flex items-center gap-2 text-xs font-medium text-slate-600 cursor-pointer select-none">
            <input
              type="checkbox"
              checked={lowStockOnly}
              onChange={(e) => {
                setLowStockOnly(e.target.checked)
                setPage(1)
              }}
              className="rounded border-slate-300 text-blue-600 focus:ring-blue-500"
            />
            Low Stock Only
          </label>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
              <tr>
                <th className="px-6 py-3">Product</th>
                <th className="px-4 py-3">SKU</th>
                <th className="px-4 py-3">Category</th>
                <th className="px-4 py-3 text-right">Purchase</th>
                <th className="px-4 py-3 text-right">Selling</th>
                <th className="px-4 py-3 text-right">Stock</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-6 py-3 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading && (
                <tr>
                  <td colSpan={8} className="px-6 py-10 text-center text-xs text-slate-500">
                    Loading products...
                  </td>
                </tr>
              )}
              {productsData?.items.map((p) => (
                <tr key={p.id} className="hover:bg-slate-50/70">
                  <td className="px-6 py-3.5">
                    <div className="flex items-center gap-3">
                      {p.imageUrl ? (
                        <img
                          src={p.imageUrl}
                          alt={p.name}
                          className="h-10 w-10 rounded-lg border border-slate-200 object-cover bg-slate-100 shrink-0"
                        />
                      ) : (
                        <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-lg border border-slate-200 bg-slate-50 text-slate-400">
                          <Package className="h-4 w-4" />
                        </div>
                      )}
                      <div className="min-w-0">
                        <p className="font-medium text-slate-900 truncate max-w-[240px]">{p.name}</p>
                        {p.description && (
                          <p className="text-xs text-slate-500 truncate max-w-[240px]">{p.description}</p>
                        )}
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3.5 font-mono text-xs text-slate-600">{p.sku}</td>
                  <td className="px-4 py-3.5 text-slate-600">{p.categoryName}</td>
                  <td className="px-4 py-3.5 text-right text-slate-500">{formatCurrency(p.purchasePrice)}</td>
                  <td className="px-4 py-3.5 text-right font-medium text-slate-900">
                    {formatCurrency(p.sellingPrice)}
                  </td>
                  <td className="px-4 py-3.5 text-right">
                    <span className={`font-semibold ${p.isLowStock ? 'text-rose-600' : 'text-slate-900'}`}>
                      {p.currentStock}
                    </span>
                    <span className="text-xs text-slate-400"> / min {p.minimumStockLevel}</span>
                  </td>
                  <td className="px-4 py-3.5">
                    <div className="flex flex-wrap gap-1">
                      <Badge variant={p.isActive ? 'success' : 'secondary'}>
                        {p.isActive ? 'Active' : 'Inactive'}
                      </Badge>
                      {p.isLowStock && <Badge variant="warning">Low</Badge>}
                    </div>
                  </td>
                  <td className="px-6 py-3.5 text-right">
                    <div className="inline-flex items-center gap-1">
                      <Button variant="ghost" size="sm" onClick={() => openEdit(p)} title="Edit product">
                        <Edit2 className="h-3.5 w-3.5" />
                      </Button>
                      {isAdmin && (
                        <Button
                          variant="ghost"
                          size="sm"
                          className="text-rose-600 hover:bg-rose-50 hover:text-rose-700"
                          onClick={() => {
                            if (window.confirm(`Delete product "${p.name}"?`)) {
                              deleteMutation.mutate(p.id)
                            }
                          }}
                          title="Delete product"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </Button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
              {!isLoading && productsData?.items.length === 0 && (
                <tr>
                  <td colSpan={8} className="px-6 py-10 text-center text-xs text-slate-500">
                    No products match your filter criteria.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        {productsData && (
          <Pagination
            page={productsData.page}
            totalPages={productsData.totalPages}
            totalCount={productsData.totalCount}
            onPageChange={setPage}
          />
        )}
      </Card>

      <Dialog
        open={dialogOpen}
        onClose={() => setDialogOpen(false)}
        title={editing ? 'Edit Product' : 'Add New Product'}
        description={editing ? 'Update product catalog details' : 'Create a new SKU and optionally assign opening stock'}
        maxWidth="max-w-xl"
      >
        <form onSubmit={handleSubmit((v) => saveMutation.mutate(v))} className="space-y-4">
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <Label>SKU</Label>
              <Input placeholder="ELC-NEW-01" {...register('sku')} />
              <FieldError message={errors.sku?.message} />
            </div>
            <div>
              <Label>Category</Label>
              <Select {...register('categoryId')}>
                <option value="">Select category</option>
                {categories.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </Select>
              <FieldError message={errors.categoryId?.message} />
            </div>
          </div>

          <div>
            <Label>Product Name</Label>
            <Input placeholder="e.g., Wireless Ergonomic Keyboard" {...register('name')} />
            <FieldError message={errors.name?.message} />
          </div>

          <div>
            <Label>Description</Label>
            <Textarea placeholder="Key product specifications..." {...register('description')} />
            <FieldError message={errors.description?.message} />
          </div>

          <div className="grid gap-4 sm:grid-cols-3">
            <div>
              <Label>Purchase Price ($)</Label>
              <Input type="number" step="0.01" {...register('purchasePrice')} />
              <FieldError message={errors.purchasePrice?.message} />
            </div>
            <div>
              <Label>Selling Price ($)</Label>
              <Input type="number" step="0.01" {...register('sellingPrice')} />
              <FieldError message={errors.sellingPrice?.message} />
            </div>
            <div>
              <Label>Min Stock Alert</Label>
              <Input type="number" {...register('minimumStockLevel')} />
              <FieldError message={errors.minimumStockLevel?.message} />
            </div>
          </div>

          {!editing && (
            <div className="grid gap-4 sm:grid-cols-2 rounded-lg border border-slate-200 bg-slate-50 p-3">
              <div>
                <Label>Opening Stock (optional)</Label>
                <Input type="number" {...register('initialStock')} />
              </div>
              <div>
                <Label>Initial Warehouse</Label>
                <Select {...register('initialWarehouseId')}>
                  {warehouses.map((w) => (
                    <option key={w.id} value={w.id}>
                      {w.name} ({w.code})
                    </option>
                  ))}
                </Select>
              </div>
            </div>
          )}

          <div>
            <Label>Image URL (optional)</Label>
            <Input placeholder="https://..." {...register('imageUrl')} />
          </div>

          <label className="inline-flex items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" {...register('isActive')} className="rounded border-slate-300 text-blue-600" />
            Active for sales and inventory
          </label>

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" onClick={() => setDialogOpen(false)}>
              Cancel
            </Button>
            <Button type="submit" disabled={saveMutation.isPending}>
              {saveMutation.isPending ? 'Saving...' : editing ? 'Save Changes' : 'Create Product'}
            </Button>
          </div>
        </form>
      </Dialog>
    </div>
  )
}
