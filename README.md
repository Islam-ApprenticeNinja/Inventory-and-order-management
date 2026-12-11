# InventoryFlow — Inventory & Order Management System

A full-stack, production-minded **Inventory & Order Management System** built with **ASP.NET Core (.NET 10 LTS)**, **Entity Framework Core + SQLite**, and **React + TypeScript + Tailwind CSS**. Designed as a clean, runnable portfolio project demonstrating Clean Architecture, transactional stock integrity, role-based JWT authentication, automated testing, and a modern SaaS operations dashboard.

---

## Key Features

- **Authentication & Role-Based Authorization**
  - User registration (`Employee` role by default), login, PBKDF2 password hashing, and JWT Bearer authentication.
  - Role-based access control (`Admin` vs `Employee`) across API endpoints and UI controls, including an Admin team access management panel.
- **Zero-Config Local SQLite Database**
  - Automatically creates the SQLite directory and file outside the repository (`%LocalAppData%\InventoryManagement\inventory.db` on Windows, `~/.local/share/InventoryManagement/inventory.db` on Linux/macOS), applies pending EF Core migrations at startup, and seeds demo data only when the database is empty.
- **Product & Category Management**
  - Full CRUD with SKU uniqueness enforcement, purchase/selling pricing, minimum stock alert thresholds, search, category filtering, sorting, pagination, and safe category deletion guards.
- **Multi-Warehouse Inventory Control**
  - Track stock quantities per warehouse while keeping `Product.CurrentStock` synchronized atomically inside database transactions.
  - Record **Stock In**, **Stock Out**, **Stock Adjustments**, and **Inter-Warehouse Transfers** with an immutable `StockMovement` audit log.
  - Prevents negative inventory and handles concurrent stock updates with optimistic concurrency tokens.
- **Customers & Sales Order Lifecycle**
  - Customer CRUD and per-customer order history.
  - Multi-item sales orders with **server-side price, discount, and total calculation**.
  - Enforced lifecycle transitions (`Pending` → `Confirmed` → `Shipped` → `Delivered`, or `Cancelled`).
  - Confirming an order validates and deducts warehouse stock atomically; cancelling a confirmed order restores stock automatically.
- **Live SaaS Dashboard & Analytics**
  - Real-time KPI summary cards, interactive daily/weekly/monthly revenue and order trend charts (Recharts), low-stock alerts, recent activity feed, global search, and valuation reports.

---

## Technology Stack

### Backend
- **C# / ASP.NET Core Web API (.NET 10 LTS)**
- **Entity Framework Core** + **SQLite**
- **JWT Bearer Authentication** + ASP.NET Core `PasswordHasher<User>`
- **FluentValidation**
- **Swashbuckle / Swagger OpenAPI**
- **xUnit**, **Moq**, and **Microsoft.AspNetCore.Mvc.Testing** (Unit & Integration Tests)

### Frontend
- **React 18** + **TypeScript** + **Vite**
- **Tailwind CSS** + custom shadcn-style UI primitives
- **TanStack Query** (API state & caching)
- **React Hook Form** + **Zod** validation
- **React Router**
- **Recharts** + **Lucide Icons**

---

## Architecture Overview

The backend follows a simplified **Clean Architecture** with strict inward dependencies:

```text
backend/
├── InventoryManagement.slnx
├── src/
│   ├── Inventory.Domain/          # Entities, Enums, Domain Exceptions, Business Invariants
│   ├── Inventory.Application/     # DTOs, Service Interfaces & Use Cases, FluentValidation
│   ├── Inventory.Infrastructure/  # EF Core DbContext, Configurations, Migrations, Repositories, Seeder
│   └── Inventory.API/             # REST Controllers, JWT Auth, Global Exception Middleware, Swagger
└── tests/
    ├── Inventory.UnitTests/       # Domain invariant & mocked service tests
    └── Inventory.IntegrationTests/# End-to-end API tests with isolated SQLite databases
frontend/                          # React + TypeScript + Vite SaaS Dashboard
docs/                              # Architecture decisions (ADR) & Database Schema
scripts/                           # Cross-platform setup & run scripts
```

See [docs/architecture.md](docs/architecture.md) for detailed Architecture Decision Records (ADRs).

---

## Database ERD

```mermaid
erDiagram
    USERS ||--o{ STOCK_MOVEMENTS : records
    USERS ||--o{ ORDERS : creates
    CATEGORIES ||--o{ PRODUCTS : categorizes
    PRODUCTS ||--o{ WAREHOUSE_STOCKS : stocked_in
    WAREHOUSES ||--o{ WAREHOUSE_STOCKS : holds
    PRODUCTS ||--o{ STOCK_MOVEMENTS : tracks
    WAREHOUSES ||--o{ STOCK_MOVEMENTS : occurs_at
    PRODUCTS ||--o{ ORDER_ITEMS : included_in
    WAREHOUSES ||--o{ ORDER_ITEMS : fulfilled_from
    CUSTOMERS ||--o{ ORDERS : places
    ORDERS ||--|{ ORDER_ITEMS : contains
```

Full table definitions, constraints, and delete behaviors are documented in [docs/database-schema.md](docs/database-schema.md).

---

## Prerequisites

- **.NET 10 SDK** (or newer SDK with .NET 10 runtime)
- **Node.js LTS** and **npm**

No SQL Server, Docker, or external database server is required.

---

## Installation & Running Instructions

### Option 1: Quick Setup & Start Scripts

**Windows (PowerShell):**
```powershell
.\scripts\setup.ps1
.\scripts\start.ps1
```

**macOS / Linux (Bash):**
```bash
chmod +x scripts/setup.sh scripts/start.sh
./scripts/setup.sh
./scripts/start.sh
```

### Option 2: Manual Commands

**1. Start the Backend API:**
```bash
cd backend
dotnet restore InventoryManagement.slnx
dotnet run --project src/Inventory.API/Inventory.API.csproj --launch-profile http
```
On first startup, the API automatically creates the SQLite database in your OS local app data directory, applies EF Core migrations, and seeds initial demo data.

- Override database path if desired: `--Database:Path=/custom/path/inventory.db` or set `ConnectionStrings__DefaultConnection`.
- In `Development`, if `Jwt:SecretKey` is empty, a local signing key is generated in your OS app data directory (`InventoryManagement/jwt-dev.key`) outside the repository. In `Production`, set `Jwt__SecretKey` via environment variables.

**2. Start the Frontend (in a separate terminal):**
```bash
cd frontend
npm install
npm run dev
```

### Access URLs
- **Web Dashboard:** http://localhost:5173
- **Backend API:** http://localhost:5126
- **Swagger UI:** http://localhost:5126/swagger
- **Health Check:** http://localhost:5126/api/health

---

## Demo Credentials

The initial database seed creates two demo accounts (also available via one-click fill buttons on the Login page):

| Role | Email | Password |
|---|---|---|
| **Admin** | `admin@inventoryflow.local` | `Admin123!` |
| **Employee** | `employee@inventoryflow.local` | `Employee123!` |

---

## API Endpoints Overview

| Group | Endpoints |
|---|---|
| **Auth** | `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me`, `GET /api/auth/users` (Admin), `PUT /api/auth/users/{id}/access` (Admin) |
| **Products** | `GET /api/products`, `GET /api/products/{id}`, `POST /api/products`, `PUT /api/products/{id}`, `DELETE /api/products/{id}` (Admin) |
| **Categories** | `GET /api/categories`, `GET /api/categories/{id}`, `POST /api/categories`, `PUT /api/categories/{id}`, `DELETE /api/categories/{id}` (Admin) |
| **Warehouses** | `GET /api/warehouses`, `GET /api/warehouses/{id}`, `POST /api/warehouses` (Admin), `PUT /api/warehouses/{id}` (Admin), `DELETE /api/warehouses/{id}` (Admin) |
| **Inventory** | `GET /api/inventory`, `GET /api/inventory/movements`, `POST /api/inventory/stock-in`, `POST /api/inventory/stock-out`, `POST /api/inventory/adjustments`, `POST /api/inventory/transfers` |
| **Customers** | `GET /api/customers`, `GET /api/customers/{id}`, `GET /api/customers/{id}/orders`, `POST /api/customers`, `PUT /api/customers/{id}`, `DELETE /api/customers/{id}` (Admin) |
| **Orders** | `GET /api/orders`, `GET /api/orders/{id}`, `POST /api/orders`, `POST /api/orders/{id}/confirm`, `POST /api/orders/{id}/ship`, `POST /api/orders/{id}/deliver`, `POST /api/orders/{id}/cancel` |
| **Dashboard & Reports** | `GET /api/dashboard/summary`, `GET /api/dashboard/revenue`, `GET /api/dashboard/recent-orders`, `GET /api/dashboard/low-stock`, `GET /api/dashboard/recent-activity`, `GET /api/dashboard/search`, `GET /api/reports/overview` |

Interactive request/response schemas and live testing are available at `/swagger`.

---

## Running Automated Tests

```bash
cd backend
dotnet test InventoryManagement.slnx
```

- `Inventory.UnitTests`: Tests domain invariants (non-negative stock, server-side order pricing, status transitions) and application services.
- `Inventory.IntegrationTests`: Uses `WebApplicationFactory<Program>` with isolated temporary SQLite databases to verify end-to-end HTTP endpoints, JWT auth/roles, transactional order confirmation/cancellation, and persistence.

---

## Screenshots / UI Views

After running the application, the React dashboard includes:
- **Executive Dashboard**: KPI summary cards, Daily/Weekly/Monthly Revenue line chart, Order Statistics bar chart, Recent Orders table, Low Stock alerts, and Inventory Activity feed.
- **Catalog & Inventory Views**: Paginated Products table with thumbnails, Categories manager, Warehouse stock breakdown, Stock In/Out/Adjustment/Transfer modals, and Stock Movement audit history.
- **Order Workflow & Reports**: Multi-item Create Order modal with live catalog lookup, Order Detail lifecycle actions, Customer order history drawer, and Valuation & Best-Selling Products reports.

---

## Known Limitations

- Designed for single-node local or small-team deployment using SQLite (WAL mode enabled); high-concurrency multi-instance deployments would switch the EF Core provider in `Inventory.Infrastructure` to PostgreSQL or SQL Server.
- Product images use external URLs rather than binary file upload storage.
- Currency formatting assumes USD (`$`).
