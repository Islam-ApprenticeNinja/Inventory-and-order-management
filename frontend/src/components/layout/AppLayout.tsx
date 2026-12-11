import { useEffect, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  AlertTriangle,
  BarChart3,
  Bell,
  Boxes,
  ChevronRight,
  FolderTree,
  LayoutDashboard,
  LogOut,
  Menu,
  Package,
  Search,
  Settings,
  ShoppingCart,
  Users,
  Warehouse,
  X,
} from 'lucide-react'
import { useAuth } from '@/context/AuthContext'
import { dashboardApi } from '@/api/endpoints'
import { cn } from '@/lib/utils'
import { Badge } from '@/components/ui/primitives'

const navItems = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard, end: true },
  { to: '/products', label: 'Products', icon: Package },
  { to: '/categories', label: 'Categories', icon: FolderTree },
  { to: '/inventory', label: 'Inventory', icon: Boxes },
  { to: '/warehouses', label: 'Warehouses', icon: Warehouse },
  { to: '/orders', label: 'Orders', icon: ShoppingCart },
  { to: '/customers', label: 'Customers', icon: Users },
  { to: '/reports', label: 'Reports', icon: BarChart3 },
  { to: '/settings', label: 'Settings', icon: Settings },
]

function resolvePageMeta(pathname: string): { title: string; crumbs: string[] } {
  if (pathname === '/') return { title: 'Dashboard', crumbs: ['Overview'] }
  if (pathname.startsWith('/orders/')) return { title: 'Order Details', crumbs: ['Orders', 'Details'] }
  const match = navItems.find((item) => item.to !== '/' && pathname.startsWith(item.to))
  if (match) return { title: match.label, crumbs: ['Workspace', match.label] }
  return { title: 'InventoryFlow', crumbs: ['Workspace'] }
}

export function AppLayout() {
  const { user, logout } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()
  const [sidebarOpen, setSidebarOpen] = useState(false)
  const [searchQuery, setSearchQuery] = useState('')
  const [searchOpen, setSearchOpen] = useState(false)
  const [notifOpen, setNotifOpen] = useState(false)
  const searchRef = useRef<HTMLDivElement>(null)
  const notifRef = useRef<HTMLDivElement>(null)

  const pageMeta = resolvePageMeta(location.pathname)

  const { data: summary } = useQuery({
    queryKey: ['dashboard-summary'],
    queryFn: dashboardApi.summary,
    refetchInterval: 60_000,
  })

  const { data: lowStock } = useQuery({
    queryKey: ['dashboard-low-stock-nav'],
    queryFn: () => dashboardApi.lowStock(5),
    refetchInterval: 60_000,
  })

  const { data: searchResults } = useQuery({
    queryKey: ['global-search', searchQuery],
    queryFn: () => dashboardApi.search(searchQuery),
    enabled: searchQuery.trim().length >= 2,
  })

  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (searchRef.current && !searchRef.current.contains(e.target as Node)) {
        setSearchOpen(false)
      }
      if (notifRef.current && !notifRef.current.contains(e.target as Node)) {
        setNotifOpen(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  const alertCount = (summary?.lowStockItems ?? 0) + (summary?.pendingOrders ?? 0)

  const renderSidebar = (mobile = false) => (
    <div className="flex h-full flex-col bg-white border-r border-slate-200 w-64">
      <div className="flex h-16 items-center justify-between px-5 border-b border-slate-100">
        <Link to="/" className="flex items-center gap-2.5" onClick={() => setSidebarOpen(false)}>
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-blue-600 text-white shadow-sm">
            <Boxes className="h-5 w-5" />
          </div>
          <div>
            <span className="text-sm font-bold tracking-tight text-slate-900">InventoryFlow</span>
            <p className="text-[11px] text-slate-400 leading-none mt-0.5">Operations Suite</p>
          </div>
        </Link>
        {mobile && (
          <button
            type="button"
            onClick={() => setSidebarOpen(false)}
            className="rounded-lg p-1 text-slate-500 hover:bg-slate-100 lg:hidden"
          >
            <X className="h-5 w-5" />
          </button>
        )}
      </div>

      <nav className="flex-1 space-y-1 px-3 py-4 overflow-y-auto">
        {navItems.map((item) => {
          const Icon = item.icon
          return (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              onClick={() => setSidebarOpen(false)}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors',
                  isActive
                    ? 'bg-blue-50 text-blue-700'
                    : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'
                )
              }
            >
              <Icon className="h-4 w-4 shrink-0" />
              <span className="flex-1">{item.label}</span>
              {item.to === '/orders' && (summary?.pendingOrders ?? 0) > 0 && (
                <span className="rounded-full bg-amber-100 px-2 py-0.5 text-[11px] font-semibold text-amber-800">
                  {summary?.pendingOrders}
                </span>
              )}
              {item.to === '/inventory' && (summary?.lowStockItems ?? 0) > 0 && (
                <span className="rounded-full bg-rose-100 px-2 py-0.5 text-[11px] font-semibold text-rose-700">
                  {summary?.lowStockItems}
                </span>
              )}
            </NavLink>
          )
        })}
      </nav>

      <div className="border-t border-slate-100 p-4">
        <div className="flex items-center gap-3 rounded-xl bg-slate-50 p-3">
          <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-blue-600 text-xs font-semibold text-white">
            {user?.fullName
              ?.split(' ')
              .map((n) => n[0])
              .join('')
              .slice(0, 2)
              .toUpperCase() || 'U'}
          </div>
          <div className="min-w-0 flex-1">
            <p className="truncate text-xs font-semibold text-slate-900">{user?.fullName}</p>
            <p className="truncate text-[11px] text-slate-500">{user?.role}</p>
          </div>
          <button
            type="button"
            onClick={() => {
              logout()
              navigate('/login')
            }}
            title="Sign out"
            className="rounded-lg p-1.5 text-slate-400 hover:bg-white hover:text-rose-600"
          >
            <LogOut className="h-4 w-4" />
          </button>
        </div>
      </div>
    </div>
  )

  return (
    <div className="flex min-h-screen bg-slate-50">
      {/* Desktop Sidebar */}
      <aside className="hidden lg:block shrink-0">{renderSidebar()}</aside>

      {/* Mobile Drawer */}
      {sidebarOpen && (
        <div className="fixed inset-0 z-50 flex lg:hidden">
          <div className="fixed inset-0 bg-slate-900/40" onClick={() => setSidebarOpen(false)} />
          <div className="relative z-10">{renderSidebar(true)}</div>
        </div>
      )}

      {/* Main Content */}
      <div className="flex flex-1 flex-col min-w-0">
        <header className="sticky top-0 z-30 flex h-16 items-center justify-between gap-4 border-b border-slate-200 bg-white/95 backdrop-blur px-4 sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setSidebarOpen(true)}
              className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 lg:hidden"
            >
              <Menu className="h-5 w-5" />
            </button>
            <div>
              <div className="flex items-center gap-1.5 text-[11px] text-slate-400">
                <span>InventoryFlow</span>
                {pageMeta.crumbs.map((c) => (
                  <span key={c} className="flex items-center gap-1.5">
                    <ChevronRight className="h-3 w-3" />
                    <span>{c}</span>
                  </span>
                ))}
              </div>
              <h1 className="text-base font-semibold text-slate-900 leading-tight">{pageMeta.title}</h1>
            </div>
          </div>

          <div className="flex items-center gap-3">
            {/* Global Search */}
            <div ref={searchRef} className="relative hidden md:block w-72">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="text"
                value={searchQuery}
                onFocus={() => setSearchOpen(true)}
                onChange={(e) => {
                  setSearchQuery(e.target.value)
                  setSearchOpen(true)
                }}
                placeholder="Search SKUs, orders, customers..."
                className="h-9 w-full rounded-lg border border-slate-200 bg-slate-50 pl-9 pr-3 text-sm text-slate-900 placeholder:text-slate-400 focus:border-blue-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-blue-500/20"
              />
              {searchOpen && searchQuery.trim().length >= 2 && (
                <div className="absolute right-0 mt-1.5 w-80 rounded-xl border border-slate-200 bg-white p-2 shadow-lg z-40">
                  {searchResults?.items.length ? (
                    <div className="space-y-1">
                      {searchResults.items.map((item) => (
                        <button
                          key={`${item.kind}-${item.id}`}
                          type="button"
                          onClick={() => {
                            setSearchOpen(false)
                            setSearchQuery('')
                            navigate(item.route)
                          }}
                          className="flex w-full items-center justify-between rounded-lg px-3 py-2 text-left hover:bg-slate-50"
                        >
                          <div className="min-w-0">
                            <p className="truncate text-xs font-medium text-slate-900">{item.title}</p>
                            <p className="truncate text-[11px] text-slate-500">{item.subtitle}</p>
                          </div>
                          <Badge variant="secondary" className="ml-2 shrink-0 text-[10px]">
                            {item.kind}
                          </Badge>
                        </button>
                      ))}
                    </div>
                  ) : (
                    <p className="px-3 py-4 text-center text-xs text-slate-500">No matching records found.</p>
                  )}
                </div>
              )}
            </div>

            {/* Notifications */}
            <div ref={notifRef} className="relative">
              <button
                type="button"
                onClick={() => setNotifOpen((prev) => !prev)}
                className="relative rounded-lg border border-slate-200 bg-white p-2 text-slate-600 hover:bg-slate-50"
                title="Alerts & Notifications"
              >
                <Bell className="h-4 w-4" />
                {alertCount > 0 && (
                  <span className="absolute -right-1 -top-1 flex h-4 min-w-[16px] items-center justify-center rounded-full bg-rose-600 px-1 text-[10px] font-bold text-white">
                    {alertCount}
                  </span>
                )}
              </button>

              {notifOpen && (
                <div className="absolute right-0 mt-2 w-80 rounded-xl border border-slate-200 bg-white shadow-lg z-40">
                  <div className="border-b border-slate-100 px-4 py-3">
                    <p className="text-xs font-semibold text-slate-900">Operational Alerts</p>
                  </div>
                  <div className="max-h-72 overflow-y-auto divide-y divide-slate-100">
                    {(summary?.pendingOrders ?? 0) > 0 && (
                      <button
                        type="button"
                        onClick={() => {
                          setNotifOpen(false)
                          navigate('/orders')
                        }}
                        className="flex w-full items-start gap-3 px-4 py-3 text-left hover:bg-slate-50"
                      >
                        <ShoppingCart className="mt-0.5 h-4 w-4 text-amber-600 shrink-0" />
                        <div>
                          <p className="text-xs font-medium text-slate-900">
                            {summary?.pendingOrders} Pending Order(s)
                          </p>
                          <p className="text-[11px] text-slate-500">Awaiting stock confirmation</p>
                        </div>
                      </button>
                    )}
                    {lowStock?.map((item) => (
                      <button
                        key={item.id}
                        type="button"
                        onClick={() => {
                          setNotifOpen(false)
                          navigate('/inventory')
                        }}
                        className="flex w-full items-start gap-3 px-4 py-3 text-left hover:bg-slate-50"
                      >
                        <AlertTriangle className="mt-0.5 h-4 w-4 text-rose-500 shrink-0" />
                        <div className="min-w-0">
                          <p className="truncate text-xs font-medium text-slate-900">{item.name}</p>
                          <p className="text-[11px] text-slate-500">
                            {item.sku} · {item.currentStock} left (min {item.minimumStockLevel})
                          </p>
                        </div>
                      </button>
                    ))}
                    {alertCount === 0 && (
                      <p className="px-4 py-6 text-center text-xs text-slate-500">All systems healthy.</p>
                    )}
                  </div>
                </div>
              )}
            </div>

            {/* User Pill */}
            <Link
              to="/settings"
              className="hidden sm:flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-2.5 py-1.5 hover:bg-slate-50"
            >
              <div className="flex h-6 w-6 items-center justify-center rounded-full bg-blue-100 text-[11px] font-semibold text-blue-700">
                {user?.fullName?.[0]?.toUpperCase() || 'U'}
              </div>
              <span className="text-xs font-medium text-slate-700">{user?.fullName}</span>
            </Link>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6 max-w-[1440px] w-full mx-auto">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
