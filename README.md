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
