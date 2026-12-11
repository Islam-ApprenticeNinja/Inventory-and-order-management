# Database Schema & Entity Relationships

## 1. Entity Relationship Diagram (ERD)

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

    USERS {
        int Id PK
        string FullName
        string Email UK
        string PasswordHash
        string Role
        bool IsActive
        datetime CreatedAt
    }

    CATEGORIES {
        int Id PK
        string Name UK
        string Description
        datetime CreatedAt
        datetime UpdatedAt
    }

    PRODUCTS {
        int Id PK
        string Sku UK
        string Name
        string Description
        int CategoryId FK
        decimal PurchasePrice
        decimal SellingPrice
        int CurrentStock
        int MinimumStockLevel
        string ImageUrl
        bool IsActive
        string ConcurrencyStamp
        datetime CreatedAt
        datetime UpdatedAt
    }

    WAREHOUSES {
        int Id PK
        string Code UK
        string Name UK
        string Address
        string City
        string Country
        string Phone
        bool IsDefault
        bool IsActive
        datetime CreatedAt
    }

    WAREHOUSE_STOCKS {
        int Id PK
        int ProductId FK
        int WarehouseId FK
        int Quantity
        string ConcurrencyStamp
        datetime UpdatedAt
    }

    STOCK_MOVEMENTS {
        int Id PK
        int ProductId FK
        int WarehouseId FK
        int RelatedWarehouseId FK
        string MovementType
        int QuantityChange
        int QuantityBefore
        int QuantityAfter
        string ReferenceType
        int ReferenceId
        string Reason
        int UserId FK
        datetime CreatedAt
    }

    CUSTOMERS {
        int Id PK
        string FullName
        string Email UK
        string Phone
        string CompanyName
        string Address
        string City
        string Country
        string Notes
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
    }

    ORDERS {
        int Id PK
        string OrderNumber UK
        int CustomerId FK
        int CreatedByUserId FK
        string Status
        datetime OrderDate
        decimal Subtotal
        decimal DiscountPercentage
        decimal DiscountAmount
        decimal GrandTotal
        string Notes
        datetime ConfirmedAt
        datetime CancelledAt
        datetime CreatedAt
        datetime UpdatedAt
    }

    ORDER_ITEMS {
        int Id PK
        int OrderId FK
        int ProductId FK
        int WarehouseId FK
        int Quantity
        decimal UnitPrice
        decimal LineTotal
    }
```

## 2. Table Constraints & Business Invariants

| Table | Key Constraints & Indexes | Delete Behavior |
|---|---|---|
| `Users` | Unique `Email`; `Role` stored as string (`Admin`, `Employee`) | `Restrict` on dependent Orders / StockMovements |
| `Categories` | Unique `Name` | `Restrict` when Products exist (enforced at both API & DB) |
| `Products` | Unique `Sku`, Index on `Name`, `CategoryId`, `IsActive`; Check `PurchasePrice >= 0`, `SellingPrice >= 0`, `CurrentStock >= 0`, `MinimumStockLevel >= 0` | `Restrict` when OrderItems exist |
| `Warehouses` | Unique `Code`, Unique `Name` | `Restrict` when WarehouseStocks or OrderItems exist |
| `WarehouseStocks` | Unique `(ProductId, WarehouseId)`, Check `Quantity >= 0` | `Cascade` from Product? No — `Restrict` to protect audit integrity |
| `StockMovements` | Indexes on `(ProductId, CreatedAt)`, `(WarehouseId, CreatedAt)`, `MovementType` | Immutable audit log (`Restrict`) |
| `Customers` | Unique `Email`, Index on `FullName` | `Restrict` when Orders exist |
| `Orders` | Unique `OrderNumber`, Indexes on `CustomerId`, `Status`, `OrderDate`; Check `DiscountPercentage BETWEEN 0 AND 100`, `GrandTotal >= 0` | `Cascade` to `OrderItems` |
| `OrderItems` | Indexes on `OrderId`, `ProductId`; Check `Quantity > 0`, `UnitPrice >= 0` | `Cascade` when parent Order deleted (only drafts if ever deleted), `Restrict` on Product/Warehouse |

## 3. Concurrency & Consistency Strategy

- `WarehouseStocks.ConcurrencyStamp` and `Products.ConcurrencyStamp` act as EF Core concurrency tokens (`IsConcurrencyToken()`), refreshed on every stock-mutating transaction.
- All stock mutations (`StockIn`, `StockOut`, `Adjustment`, `Transfer`, `ConfirmOrder`, `CancelOrder`) execute inside explicit `BeginTransactionAsync` blocks.
- `Product.CurrentStock` always equals `SUM(WarehouseStocks.Quantity)` for that product, updated atomically in the same transaction.
