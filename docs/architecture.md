# Architecture & Requirements Analysis

## 1. System Overview

The **Inventory & Order Management System** is a full-stack SaaS web application built with an **ASP.NET Core (.NET 10 LTS)** backend and a **React + TypeScript + Vite** frontend, backed by **SQLite** with zero external database dependencies.

### Target User Personas & Roles
- **Admin**: Full system access — manage users/settings, warehouses, categories, products, inventory adjustments, transfers, customers, orders, and reports.
- **Employee**: Operational access — view dashboard & reports, manage products, record stock movements/transfers, manage customers, create/confirm/cancel orders (restricted from admin-only user/system destructive actions where appropriate, e.g., deleting warehouses/categories or managing roles).

## 2. Solution & Folder Structure

```text
InventoryOrderManagement/
├── backend/
│   ├── InventoryManagement.sln
│   ├── src/
│   │   ├── Inventory.Domain/           # Entities, Enums, Domain Exceptions, Business Rule helpers
│   │   ├── Inventory.Application/      # DTOs, Service Interfaces, Services, FluentValidation Validators
│   │   ├── Inventory.Infrastructure/   # EF Core DbContext, Configurations, Migrations, Repositories/UoW, Seeder
│   │   └── Inventory.API/              # Controllers, Auth/JWT setup, Middleware, Program.cs, Swagger
│   └── tests/
│       ├── Inventory.UnitTests/        # Domain & Application service unit tests (xUnit)
│       └── Inventory.IntegrationTests/ # WebApplicationFactory + isolated SQLite API tests (xUnit)
├── frontend/                           # React + TypeScript + Vite + Tailwind + shadcn/ui
├── docs/                               # Architecture decisions, Database ERD, API notes
├── scripts/                            # Setup & run scripts (PowerShell + bash)
├── .editorconfig
├── .gitignore
├── LICENSE
└── README.md
```

## 3. Clean Architecture Layer Responsibilities

Dependency flow strictly points inward:
`Inventory.API` -> `Inventory.Application` -> `Inventory.Domain`
`Inventory.Infrastructure` -> `Inventory.Application` -> `Inventory.Domain`
`Inventory.API` references `Inventory.Infrastructure` solely for DI registration and startup initialization.

1. **Inventory.Domain** (Zero external package dependencies)
   - Entities (`User`, `Category`, `Product`, `Warehouse`, `WarehouseStock`, `StockMovement`, `Customer`, `Order`, `OrderItem`)
   - Enums (`UserRole`, `OrderStatus`, `StockMovementType`)
   - Domain exceptions (`DomainException`, `NotFoundException`, `ConflictException`, `InsufficientStockException`, `ValidationDomainException`)
   - Core invariant enforcement inside entity/domain methods (e.g., stock non-negativity, order status transitions, server-side subtotal/discount/total calculation).

2. **Inventory.Application**
   - Request/Response DTOs and `PagedResult<T>` / `ApiResponse<T>` contracts
   - Service interfaces (`IAuthService`, `IProductService`, `ICategoryService`, `IWarehouseService`, `IInventoryService`, `ICustomerService`, `IOrderService`, `IDashboardService`, `IReportService`)
   - Application services orchestrating use cases and transactions via `IUnitOfWork` / `IApplicationDbContext` abstraction or repositories
   - `FluentValidation` validators for all write DTOs

3. **Inventory.Infrastructure**
   - `InventoryDbContext` (EF Core + SQLite)
   - Fluent API `IEntityTypeConfiguration<T>` classes
   - EF Core Migrations
   - `DatabaseInitializer` (directory creation, `MigrateAsync()`, idempotent `DataSeeder`)
   - Cross-platform OS AppData SQLite path resolution (`LocalApplicationData` -> `InventoryManagement/inventory.db`) with `Database:ConnectionString` / `Database:Path` override support
   - Password hashing (`BCrypt` or ASP.NET Core `PasswordHasher<User>`) and JWT token generation service

4. **Inventory.API**
   - RESTful Controllers (`/api/auth`, `/api/products`, `/api/categories`, `/api/warehouses`, `/api/inventory`, `/api/customers`, `/api/orders`, `/api/dashboard`, `/api/reports`, `/api/settings`)
   - Global exception handling middleware returning RFC 7807 `ProblemDetails` / consistent JSON error payloads
   - JWT Bearer authentication + `[Authorize(Roles = ...)]`
   - Swagger / OpenAPI with Bearer auth security definition
   - CORS policy for Vite dev server (`http://localhost:5173`)

## 4. Key Architectural Decisions (ADRs)

### ADR-001: SQLite Storage Outside Repository
- **Decision**: Default SQLite DB path resolves to `Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)/InventoryManagement/inventory.db` (Windows: `%LocalAppData%\InventoryManagement\inventory.db`, Linux: `~/.local/share/InventoryManagement/inventory.db`, macOS: `~/Library/Application Support/InventoryManagement/inventory.db`).
- **Override**: `Database:Path` or `ConnectionStrings:DefaultConnection` in configuration overrides the default (used by integration tests for isolated per-test/per-run temp SQLite files).
- **Rationale**: Prevents accidental git commits of user data or binary `.db` files while ensuring zero-config startup.

### ADR-002: Custom Lightweight Auth vs Full ASP.NET Core Identity
- **Decision**: Implement a dedicated `User` entity with ASP.NET Core's `IPasswordHasher<User>` (PBKDF2-HMAC-SHA256/512) and `Microsoft.AspNetCore.Authentication.JwtBearer`.
- **Rationale**: Keeps the schema clean, avoids 7+ unused Identity tables while maintaining industry-standard cryptographic password hashing, role claims (`Admin`, `Employee`), and clean `/api/auth/register`, `/api/auth/login`, `/api/auth/me` endpoints.

### ADR-003: Multi-Warehouse Stock Synchronization
- **Decision**: Track stock per warehouse in `WarehouseStock (ProductId, WarehouseId, Quantity)` and maintain `Product.CurrentStock` as the synchronized aggregate across all warehouses, updated atomically within EF Core database transactions alongside `StockMovement` audit records.
- **Concurrency**: Use SQLite `BEGIN IMMEDIATE` / EF Core transactions + `RowVersion` / optimistic concurrency token (`ConcurrencyStamp` Guid updated on stock mutations) to prevent lost updates under concurrent requests.
- **Order Deduction Warehouse Rule**: When creating/confirming a sales order, each `OrderItem` specifies a `WarehouseId` (defaulting to the primary/selected warehouse if specified at order or item level) so inventory deduction and cancellation restoration map cleanly to exact `WarehouseStock` rows and `StockMovement` logs.

### ADR-004: Order Lifecycle & Stock Reservation
- **Statuses**: `Pending` -> `Confirmed` -> `Shipped` -> `Delivered` (or `Pending`/`Confirmed` -> `Cancelled`).
- **Stock Rule**:
  - `Pending`: Validates available stock exists without deducting yet (or deducts on `Confirm` — let's make stock deduction happen atomically on `Confirm` AND validate availability both on creation and confirmation!Wait: if order is created as `Pending`, confirming it deducts stock; cancelling a `Confirmed` (or `Shipped` if allowed, though standard rule is `Confirmed` before delivery) restores stock. Let's disallow cancelling `Delivered` or already `Cancelled` orders, and restore stock when cancelling `Confirmed` orders; cancelling `Pending` orders transitions to `Cancelled` cleanly without needing stock restoration since stock wasn't deducted yet).
  - Server always computes `UnitPrice` (from `Product.SellingPrice`), `LineTotal`, `Subtotal`, `DiscountAmount`, and `GrandTotal`.

### ADR-005: Consistent API Response & Error Contract
- Standard JSON responses for resources and paginated lists (`PagedResponse<T>`: `items`, `page`, `pageSize`, `totalCount`, `totalPages`).
- Global exception middleware maps `NotFoundException` -> 404, `ValidationException`/`ValidationDomainException` -> 400, `InsufficientStockException`/`ConflictException` -> 409, `UnauthorizedAccessException` -> 401, unhandled -> 500 with `ProblemDetails`-compatible payload (`status`, `title`, `detail`, `errors`).
