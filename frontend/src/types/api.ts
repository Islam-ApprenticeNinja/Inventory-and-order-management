export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasPreviousPage: boolean
  hasNextPage: boolean
}

export interface User {
  id: number
  fullName: string
  email: string
  role: 'Admin' | 'Employee'
  isActive: boolean
  createdAt: string
}

export interface AuthResponse {
  token: string
  expiresAt: string
  user: User
}

export interface Category {
  id: number
  name: string
  description?: string | null
  productCount: number
  createdAt: string
  updatedAt: string
}

export interface Product {
  id: number
  sku: string
  name: string
  description?: string | null
  categoryId: number
  categoryName: string
  purchasePrice: number
  sellingPrice: number
  currentStock: number
  minimumStockLevel: number
  isLowStock: boolean
  imageUrl?: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string
}

export interface ProductDetail extends Product {
  warehouseStocks: {
    warehouseId: number
    warehouseCode: string
    warehouseName: string
    quantity: number
  }[]
}

export interface Warehouse {
  id: number
  code: string
  name: string
  address?: string | null
  city?: string | null
  country?: string | null
  phone?: string | null
  isDefault: boolean
  isActive: boolean
  productCount: number
  totalUnits: number
  createdAt: string
}

export interface WarehouseStockItem {
  id: number
  productId: number
  sku: string
  productName: string
  categoryName: string
  warehouseId: number
  warehouseCode: string
  warehouseName: string
  quantity: number
  minimumStockLevel: number
  totalProductStock: number
  isLowStock: boolean
  sellingPrice: number
  updatedAt: string
}

export interface StockMovement {
  id: number
  productId: number
  sku: string
  productName: string
  warehouseId: number
  warehouseName: string
  relatedWarehouseId?: number | null
  relatedWarehouseName?: string | null
  movementType: string
  quantityChange: number
  quantityBefore: number
  quantityAfter: number
  referenceType?: string | null
  referenceId?: number | null
  reason?: string | null
  userId: number
  userName: string
  createdAt: string
}

export interface Customer {
  id: number
  fullName: string
  email: string
  phone?: string | null
  companyName?: string | null
  address?: string | null
  city?: string | null
  country?: string | null
  notes?: string | null
  isActive: boolean
  orderCount: number
  totalSpent: number
  createdAt: string
}

export type OrderStatus = 'Pending' | 'Confirmed' | 'Shipped' | 'Delivered' | 'Cancelled'

export interface OrderSummary {
  id: number
  orderNumber: string
  customerId: number
  customerName: string
  customerEmail: string
  customerCompany?: string | null
  status: OrderStatus
  orderDate: string
  subtotal: number
  discountPercentage: number
  discountAmount: number
  grandTotal: number
  itemCount: number
  createdByName: string
}

export interface OrderItem {
  id: number
  productId: number
  productSku: string
  productName: string
  warehouseId: number
  warehouseName: string
  quantity: number
  unitPrice: number
  lineTotal: number
}

export interface OrderDetail extends OrderSummary {
  notes?: string | null
  confirmedAt?: string | null
  cancelledAt?: string | null
  createdAt: string
  items: OrderItem[]
}

export interface DashboardSummary {
  totalProducts: number
  activeProducts: number
  totalOrders: number
  pendingOrders: number
  totalRevenue: number
  lowStockItems: number
  inventoryValuation: number
}

export interface RevenueTrendPoint {
  label: string
  revenue: number
  ordersCount: number
}

export interface LowStockProduct {
  id: number
  sku: string
  name: string
  categoryName: string
  currentStock: number
  minimumStockLevel: number
  stockStatus: string
}

export interface ReportsOverview {
  totalRecognizedRevenue: number
  totalInventoryValuation: number
  totalInventoryCost: number
  bestSellingProducts: {
    productId: number
    sku: string
    name: string
    unitsSold: number
    revenue: number
  }[]
  categoryBreakdown: {
    categoryName: string
    productCount: number
    totalUnits: number
    valuation: number
    salesRevenue: number
  }[]
  warehouseValuation: {
    warehouseId: number
    warehouseCode: string
    warehouseName: string
    totalUnits: number
    valuation: number
  }[]
  movementSummary: {
    movementType: string
    eventCount: number
    totalUnitsDelta: number
  }[]
}

export interface GlobalSearchItem {
  kind: string
  id: number
  title: string
  subtitle: string
  route: string
}
