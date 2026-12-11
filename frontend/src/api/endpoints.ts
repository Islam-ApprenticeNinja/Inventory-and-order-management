import { apiClient } from './client'
import type {
  AuthResponse,
  Category,
  Customer,
  DashboardSummary,
  GlobalSearchItem,
  LowStockProduct,
  OrderDetail,
  OrderSummary,
  PagedResult,
  Product,
  ProductDetail,
  ReportsOverview,
  RevenueTrendPoint,
  StockMovement,
  User,
  Warehouse,
  WarehouseStockItem,
} from '@/types/api'

export const authApi = {
  login: (payload: { email: string; password: string }) =>
    apiClient.post<AuthResponse>('/auth/login', payload).then((r) => r.data),
  register: (payload: { fullName: string; email: string; password: string }) =>
    apiClient.post<AuthResponse>('/auth/register', payload).then((r) => r.data),
  me: () => apiClient.get<User>('/auth/me').then((r) => r.data),
  users: () => apiClient.get<User[]>('/auth/users').then((r) => r.data),
  updateUserAccess: (id: number, payload: { role: number; isActive: boolean }) =>
    apiClient.put<User>(`/auth/users/${id}/access`, payload).then((r) => r.data),
}

export const dashboardApi = {
  summary: () => apiClient.get<DashboardSummary>('/dashboard/summary').then((r) => r.data),
  revenue: (period: 'daily' | 'weekly' | 'monthly') =>
    apiClient.get<RevenueTrendPoint[]>('/dashboard/revenue', { params: { period } }).then((r) => r.data),
  recentOrders: (limit = 6) =>
    apiClient.get<OrderSummary[]>('/dashboard/recent-orders', { params: { limit } }).then((r) => r.data),
  lowStock: (limit = 8) =>
    apiClient.get<LowStockProduct[]>('/dashboard/low-stock', { params: { limit } }).then((r) => r.data),
  recentActivity: (limit = 8) =>
    apiClient.get<StockMovement[]>('/dashboard/recent-activity', { params: { limit } }).then((r) => r.data),
  search: (q: string) =>
    apiClient.get<{ items: GlobalSearchItem[] }>('/dashboard/search', { params: { q } }).then((r) => r.data),
}

export const reportsApi = {
  overview: () => apiClient.get<ReportsOverview>('/reports/overview').then((r) => r.data),
}

export const categoriesApi = {
  list: () => apiClient.get<Category[]>('/categories').then((r) => r.data),
  create: (payload: { name: string; description?: string }) =>
    apiClient.post<Category>('/categories', payload).then((r) => r.data),
  update: (id: number, payload: { name: string; description?: string }) =>
    apiClient.put<Category>(`/categories/${id}`, payload).then((r) => r.data),
  remove: (id: number) => apiClient.delete(`/categories/${id}`),
}

export const productsApi = {
  list: (params: Record<string, unknown>) =>
    apiClient.get<PagedResult<Product>>('/products', { params }).then((r) => r.data),
  get: (id: number) => apiClient.get<ProductDetail>(`/products/${id}`).then((r) => r.data),
  create: (payload: Record<string, unknown>) =>
    apiClient.post<Product>('/products', payload).then((r) => r.data),
  update: (id: number, payload: Record<string, unknown>) =>
    apiClient.put<Product>(`/products/${id}`, payload).then((r) => r.data),
  remove: (id: number) => apiClient.delete(`/products/${id}`),
}

export const warehousesApi = {
  list: (isActive?: boolean) =>
    apiClient.get<Warehouse[]>('/warehouses', { params: isActive !== undefined ? { isActive } : {} }).then((r) => r.data),
  create: (payload: Record<string, unknown>) =>
    apiClient.post<Warehouse>('/warehouses', payload).then((r) => r.data),
  update: (id: number, payload: Record<string, unknown>) =>
    apiClient.put<Warehouse>(`/warehouses/${id}`, payload).then((r) => r.data),
  remove: (id: number) => apiClient.delete(`/warehouses/${id}`),
}

export const inventoryApi = {
  list: (params: Record<string, unknown>) =>
    apiClient.get<PagedResult<WarehouseStockItem>>('/inventory', { params }).then((r) => r.data),
  movements: (params: Record<string, unknown>) =>
    apiClient.get<PagedResult<StockMovement>>('/inventory/movements', { params }).then((r) => r.data),
  stockIn: (payload: { productId: number; warehouseId: number; quantity: number; reason?: string }) =>
    apiClient.post('/inventory/stock-in', payload).then((r) => r.data),
  stockOut: (payload: { productId: number; warehouseId: number; quantity: number; reason?: string }) =>
    apiClient.post('/inventory/stock-out', payload).then((r) => r.data),
  adjust: (payload: { productId: number; warehouseId: number; newQuantity: number; reason: string }) =>
    apiClient.post('/inventory/adjustments', payload).then((r) => r.data),
  transfer: (payload: {
    productId: number
    sourceWarehouseId: number
    destinationWarehouseId: number
    quantity: number
    reason?: string
  }) => apiClient.post('/inventory/transfers', payload).then((r) => r.data),
}

export const customersApi = {
  list: (params: Record<string, unknown>) =>
    apiClient.get<PagedResult<Customer>>('/customers', { params }).then((r) => r.data),
  get: (id: number) => apiClient.get<Customer>(`/customers/${id}`).then((r) => r.data),
  orders: (id: number) => apiClient.get<OrderSummary[]>(`/customers/${id}/orders`).then((r) => r.data),
  create: (payload: Record<string, unknown>) =>
    apiClient.post<Customer>('/customers', payload).then((r) => r.data),
  update: (id: number, payload: Record<string, unknown>) =>
    apiClient.put<Customer>(`/customers/${id}`, payload).then((r) => r.data),
  remove: (id: number) => apiClient.delete(`/customers/${id}`),
}

export const ordersApi = {
  list: (params: Record<string, unknown>) =>
    apiClient.get<PagedResult<OrderSummary>>('/orders', { params }).then((r) => r.data),
  get: (id: number) => apiClient.get<OrderDetail>(`/orders/${id}`).then((r) => r.data),
  create: (payload: {
    customerId: number
    discountPercentage: number
    notes?: string
    items: { productId: number; warehouseId?: number; quantity: number }[]
  }) => apiClient.post<OrderDetail>('/orders', payload).then((r) => r.data),
  confirm: (id: number) => apiClient.post<OrderDetail>(`/orders/${id}/confirm`).then((r) => r.data),
  ship: (id: number) => apiClient.post<OrderDetail>(`/orders/${id}/ship`).then((r) => r.data),
  deliver: (id: number) => apiClient.post<OrderDetail>(`/orders/${id}/deliver`).then((r) => r.data),
  cancel: (id: number) => apiClient.post<OrderDetail>(`/orders/${id}/cancel`).then((r) => r.data),
}
