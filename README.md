# RestaurantPOS

A desktop Restaurant Point of Sale system rebuilt in the same single-project WinForms style as NexaMartPOS.

## Tech Stack

| Layer | Technology |
|-------|-----------|
| UI | .NET 10 WinForms |
| Data | SQLite (`Microsoft.Data.Sqlite`) |
| Architecture | Single-project desktop app (Forms + Services + Database) |
| Storage | Local `restaurantpos.db` in `Data/` |

## Features

- **Authentication**: PIN-based local staff sign-in with hashed PINs and roles (Admin, Cashier, Waiter)
- **Dashboard**: Daily sales, order counts, open orders, low-stock alerts, recent orders
- **POS / New Order**: Select table/customer, add menu items to cart, discount, create order, process payment
- **Orders**: View orders, inspect items, advance status workflow, cancel orders
- **Tables**: Manage dining tables, capacity, section, and status
- **Menu**: Manage categories/menu items, pricing, availability, daily specials
- **Customers**: Customer profiles, contact info, loyalty points, spend history
- **Inventory**: Stock tracking, low-stock thresholds, manual restock logging
- **Reports**: Sales summary and top-selling items by period (Admin)
- **Staff**: Create users, assign roles, activate/deactivate accounts (Admin)
- **Settings**: Shop identity, tax rate, currency, receipt footer

## Screenshots

| Dashboard | POS / New Order |
|---|---|
| ![Dashboard](Screenshots/01_dashboard.png) | ![POS](Screenshots/02_pos.png) |

| Orders | Tables |
|---|---|
| ![Orders](Screenshots/03_orders.png) | ![Tables](Screenshots/04_tables.png) |

| Menu | Customers |
|---|---|
| ![Menu](Screenshots/05_menu.png) | ![Customers](Screenshots/06_customers.png) |

| Inventory | Reports |
|---|---|
| ![Inventory](Screenshots/07_inventory.png) | ![Reports](Screenshots/08_reports.png) |

## UML Diagrams

### Component Diagram

```mermaid
flowchart TB
    subgraph UI["WinForms UI"]
        Login[LoginForm]
        Main[MainForm Shell]
        Dash[DashboardForm]
        POS[POSForm]
        Orders[OrdersForm]
        Tables[TablesForm]
        Menu[MenuForm]
        Customers[CustomersForm]
        Inventory[InventoryForm]
        Reports[ReportsForm]
        Staff[StaffForm]
        Settings[SettingsForm]
        PayDlg[PaymentDialog]
    end

    subgraph Services["Services / App Logic"]
        Auth[AuthService]
        OrderSvc[OrderService]
        Audit[AuditService]
        Locale[LocaleService]
        Session[AppSession]
        Theme[Theme]
    end

    subgraph Data["Data Layer"]
        DB[Database]
        Schema[schema.sql]
        SQLite[(SQLite\nrestaurantpos.db)]
    end

    Login --> Auth
    Main --> Dash
    Main --> POS
    Main --> Orders
    Main --> Tables
    Main --> Menu
    Main --> Customers
    Main --> Inventory
    Main --> Reports
    Main --> Staff
    Main --> Settings
    POS --> PayDlg
    POS --> OrderSvc
    Orders --> OrderSvc
    UI --> Session
    UI --> Theme
    UI --> Locale
    Services --> DB
    DB --> Schema
    DB --> SQLite
```

### Domain Class Diagram

```mermaid
classDiagram
    class MenuItem {
        +int Id
        +string Name
        +string Description
        +int CategoryId
        +decimal Price
        +decimal Cost
        +bool IsAvailable
        +bool IsDailySpecial
        +string ImagePath
    }

    class Category {
        +int Id
        +string Name
    }

    class DiningTable {
        +int Id
        +string TableNumber
        +int Capacity
        +int Seats
        +string Section
        +string Status
    }

    class Customer {
        +int Id
        +string FullName
        +string Phone
        +string Email
        +int LoyaltyPoints
    }

    class Order {
        +long Id
        +string OrderNo
        +int TableId
        +int? CustomerId
        +string Waiter
        +string Status
        +decimal SubTotal
        +decimal Tax
        +decimal Discount
        +decimal Total
    }

    class OrderItem {
        +long Id
        +long OrderId
        +int MenuItemId
        +string ItemName
        +int Quantity
        +decimal UnitPrice
        +decimal LineTotal
        +bool IsVoided
    }

    class Payment {
        +long Id
        +long OrderId
        +decimal Amount
        +decimal Tip
        +string Method
        +string Status
    }

    class InventoryItem {
        +int Id
        +string Name
        +int Quantity
        +string Unit
        +int LowStockThreshold
        +decimal CostPerUnit
    }

    class UserAccount {
        +int Id
        +string Username
        +string DisplayName
        +string Role
        +bool IsActive
    }

    Category "1" --> "many" MenuItem : categorizes
    DiningTable "1" --> "many" Order : hosts
    Customer "0..1" --> "many" Order : places
    Order "1" --> "many" OrderItem : contains
    MenuItem "1" --> "many" OrderItem : ordered as
    Order "1" --> "many" Payment : paid by
    UserAccount "1" --> "many" Order : waiter
```

### Order Flow Sequence

```mermaid
sequenceDiagram
    actor Staff
    participant POS as POSForm
    participant Pay as PaymentDialog
    participant OS as OrderService
    participant DB as Database
    participant SQLite as SQLite DB

    Staff->>POS: Select table/customer/items
    Staff->>POS: Click Create & Pay
    POS->>OS: CreateOrder(...)
    OS->>DB: Insert Order + OrderItems
    DB->>SQLite: BEGIN/INSERT/COMMIT
    OS-->>POS: orderId
    POS->>Pay: Show PaymentDialog(total)
    Staff->>Pay: Confirm amount/method/tip
    Pay-->>POS: Payment details
    POS->>OS: AddPayment(orderId,...)
    OS->>DB: Insert Payment
    POS->>OS: CompleteOrderWithInventoryDeduction(orderId)
    OS->>DB: Deduct inventory + stock movements
    OS->>DB: Update order status = Completed
    OS-->>POS: Completed
    POS-->>Staff: Confirmation message
```

## Project Structure

```
RestaurantPOS/
├── RestaurantPOS.csproj
├── Program.cs
├── schema.sql
├── Database.cs
├── Models.cs
├── Theme.cs
├── LocaleService.cs
├── AuthService.cs
├── AuditService.cs
├── AppSession.cs
├── OrderService.cs
├── MainForm.cs
├── LoginForm.cs
├── DashboardForm.cs
├── POSForm.cs
├── OrdersForm.cs
├── TablesForm.cs
├── MenuForm.cs
├── CustomersForm.cs
├── InventoryForm.cs
├── ReportsForm.cs
├── StaffForm.cs
├── SettingsForm.cs
├── HelpForm.cs
├── PaymentDialog.cs
└── locales/
```

## Getting Started

### Prerequisites

- .NET 10 SDK (Windows)

### Run

```powershell
dotnet run --project RestaurantPOS.csproj
```

### Build

```powershell
dotnet build RestaurantPOS.csproj
```

## Default Accounts

| Username | PIN | Role |
|----------|-----|------|
| admin | 1234 | Admin |
| cashier | 1111 | Cashier |
| waiter | 2222 | Waiter |

## Notes

- The app creates a local SQLite database on first run at `bin/.../Data/restaurantpos.db`.
- Seed data includes default categories, menu items, tables, inventory items, and staff accounts.
- This rebuild follows the NexaMartPOS desktop style: single WinForms project, embedded schema, direct SQLite data access, and form-based navigation.
