-- Restaurant POS - relational schema (SQLite). Executed on first run by Database.Initialize().
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Categories (
    Id   INTEGER PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS MenuItems (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    Name            TEXT    NOT NULL,
    Description     TEXT    NOT NULL DEFAULT '',
    CategoryId      INTEGER NOT NULL REFERENCES Categories(Id),
    Price           REAL    NOT NULL CHECK (Price >= 0),
    Cost            REAL    NOT NULL DEFAULT 0 CHECK (Cost >= 0),
    IsAvailable     INTEGER NOT NULL DEFAULT 1,
    IsDailySpecial  INTEGER NOT NULL DEFAULT 0,
    PrepTimeMinutes INTEGER NOT NULL DEFAULT 0,
    ImageKey        TEXT    NOT NULL DEFAULT 'product',
    ImagePath       TEXT    NOT NULL DEFAULT '',
    KotStation      TEXT    NOT NULL DEFAULT 'Kitchen'
);

CREATE TABLE IF NOT EXISTS DiningTables (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    TableNumber TEXT    NOT NULL UNIQUE,
    Capacity    INTEGER NOT NULL DEFAULT 2,
    Seats       INTEGER NOT NULL DEFAULT 2,
    Section     TEXT    NOT NULL DEFAULT 'Indoor',
    Status      TEXT    NOT NULL DEFAULT 'Available'
);

CREATE TABLE IF NOT EXISTS Customers (
    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName       TEXT    NOT NULL,
    Phone          TEXT    NOT NULL DEFAULT '',
    Email          TEXT    NOT NULL DEFAULT '',
    LoyaltyPoints  INTEGER NOT NULL DEFAULT 0,
    PreferredNotes TEXT    NOT NULL DEFAULT '',
    CreatedAt      TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS Users (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Username    TEXT    NOT NULL UNIQUE,
    DisplayName TEXT    NOT NULL DEFAULT '',
    PinHash     TEXT    NOT NULL,
    Role        TEXT    NOT NULL DEFAULT 'Cashier',
    IsActive    INTEGER NOT NULL DEFAULT 1,
    LastLoginAt TEXT    NOT NULL DEFAULT '',
    CreatedAt   TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS Orders (
    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderNo        TEXT    NOT NULL UNIQUE,
    TableId        INTEGER NOT NULL REFERENCES DiningTables(Id),
    CustomerId     INTEGER REFERENCES Customers(Id),
    Waiter         TEXT    NOT NULL DEFAULT '',
    SeatNumber     INTEGER NOT NULL DEFAULT 1,
    Status         TEXT    NOT NULL DEFAULT 'Pending',
    OrderMode      TEXT    NOT NULL DEFAULT 'DineIn',
    SubTotal       REAL    NOT NULL DEFAULT 0,
    Tax            REAL    NOT NULL DEFAULT 0,
    Discount       REAL    NOT NULL DEFAULT 0,
    DiscountReason TEXT    NOT NULL DEFAULT '',
    TaxRate        REAL    NOT NULL DEFAULT 0,
    Tip            REAL    NOT NULL DEFAULT 0,
    Total          REAL    NOT NULL DEFAULT 0,
    Notes          TEXT    NOT NULL DEFAULT '',
    ShiftId        INTEGER NOT NULL DEFAULT 0,
    CreatedAt      TEXT    NOT NULL,
    UpdatedAt      TEXT    NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS OrderItems (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId             INTEGER NOT NULL REFERENCES Orders(Id) ON DELETE CASCADE,
    MenuItemId          INTEGER NOT NULL REFERENCES MenuItems(Id),
    ItemName            TEXT    NOT NULL,
    UnitPrice           REAL    NOT NULL,
    Quantity            INTEGER NOT NULL CHECK (Quantity > 0),
    LineTotal           REAL    NOT NULL,
    TaxAmount           REAL    NOT NULL DEFAULT 0,
    DiscountAmount      REAL    NOT NULL DEFAULT 0,
    ModifiersJson       TEXT    NOT NULL DEFAULT '[]',
    KotStation          TEXT    NOT NULL DEFAULT 'Kitchen',
    Course              TEXT    NOT NULL DEFAULT '',
    SpecialInstructions TEXT    NOT NULL DEFAULT '',
    IsVoided            INTEGER NOT NULL DEFAULT 0,
    VoidReason          TEXT    NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS Payments (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId       INTEGER NOT NULL REFERENCES Orders(Id) ON DELETE CASCADE,
    Amount        REAL    NOT NULL CHECK (Amount >= 0),
    Tip           REAL    NOT NULL DEFAULT 0,
    Method        TEXT    NOT NULL,
    Status        TEXT    NOT NULL DEFAULT 'Completed',
    TransactionId TEXT    NOT NULL DEFAULT '',
    Reference     TEXT    NOT NULL DEFAULT '',
    Provider      TEXT    NOT NULL DEFAULT 'Internal',
    ExternalRef   TEXT    NOT NULL DEFAULT '',
    PaidAt        TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS InventoryItems (
    Id                INTEGER PRIMARY KEY AUTOINCREMENT,
    Name              TEXT    NOT NULL,
    Description       TEXT    NOT NULL DEFAULT '',
    Quantity          INTEGER NOT NULL DEFAULT 0,
    Unit              TEXT    NOT NULL DEFAULT 'pieces',
    LowStockThreshold INTEGER NOT NULL DEFAULT 10,
    CostPerUnit       REAL    NOT NULL DEFAULT 0,
    SupplierName      TEXT    NOT NULL DEFAULT '',
    SupplierContact   TEXT    NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS MenuItemIngredients (
    MenuItemId       INTEGER NOT NULL REFERENCES MenuItems(Id) ON DELETE CASCADE,
    InventoryItemId  INTEGER NOT NULL REFERENCES InventoryItems(Id) ON DELETE CASCADE,
    QuantityRequired REAL    NOT NULL DEFAULT 1,
    PRIMARY KEY (MenuItemId, InventoryItemId)
);

CREATE TABLE IF NOT EXISTS StockMovements (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    InventoryItemId INTEGER NOT NULL REFERENCES InventoryItems(Id),
    Change          INTEGER NOT NULL,
    Reason          TEXT    NOT NULL,
    Reference       TEXT    NOT NULL DEFAULT '',
    CreatedAt       TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS RestockLogs (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    InventoryItemId INTEGER NOT NULL REFERENCES InventoryItems(Id),
    QuantityAdded   INTEGER NOT NULL CHECK (QuantityAdded > 0),
    CostPerUnit     REAL    NOT NULL DEFAULT 0,
    SupplierName    TEXT    NOT NULL DEFAULT '',
    Notes           TEXT    NOT NULL DEFAULT '',
    RestockedBy     TEXT    NOT NULL DEFAULT '',
    CreatedAt       TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS Promotions (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    Code            TEXT    NOT NULL UNIQUE,
    Description     TEXT    NOT NULL DEFAULT '',
    DiscountPercent REAL    NOT NULL DEFAULT 0,
    DiscountAmount  REAL    NOT NULL DEFAULT 0,
    IsPercentBased  INTEGER NOT NULL DEFAULT 1,
    ValidFrom       TEXT    NOT NULL,
    ValidUntil      TEXT    NOT NULL,
    MaxUses         INTEGER,
    CurrentUses     INTEGER NOT NULL DEFAULT 0,
    IsActive        INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Settings (
    Key   TEXT PRIMARY KEY,
    Value TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS AuditLog (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Entity    TEXT NOT NULL,
    EntityId  TEXT NOT NULL DEFAULT '',
    Action    TEXT NOT NULL,
    Actor     TEXT NOT NULL,
    BeforeJson TEXT NOT NULL DEFAULT '',
    AfterJson  TEXT NOT NULL DEFAULT '',
    Reason    TEXT NOT NULL DEFAULT '',
    CreatedAt TEXT NOT NULL
);

INSERT OR IGNORE INTO Settings(Key, Value) VALUES
    ('ShopName', 'RestaurantPOS'),
    ('TaxId', ''),
    ('Address', ''),
    ('Phone', ''),
    ('Locale', 'en-US'),
    ('CurrencySymbol', '$'),
    ('CurrencyCode', 'USD'),
    ('TaxRate', '0.08'),
    ('ReceiptFooter', 'Thank you for dining with us!'),
    ('PaymentMethods', 'Cash,Credit Card,Debit Card,Mobile Money');

CREATE TABLE IF NOT EXISTS MenuItemModifiers (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    MenuItemId  INTEGER NOT NULL REFERENCES MenuItems(Id) ON DELETE CASCADE,
    Name        TEXT    NOT NULL,
    PriceDelta  REAL    NOT NULL DEFAULT 0,
    IsRequired  INTEGER NOT NULL DEFAULT 0,
    GroupName   TEXT    NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS OrderItemModifiers (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderItemId INTEGER NOT NULL REFERENCES OrderItems(Id) ON DELETE CASCADE,
    Name        TEXT    NOT NULL,
    PriceDelta  REAL    NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS Shifts (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    RegisterId    INTEGER NOT NULL DEFAULT 1,
    Cashier       TEXT    NOT NULL,
    OpenedAt      TEXT    NOT NULL,
    ClosedAt      TEXT    NOT NULL DEFAULT '',
    OpeningFloat  REAL    NOT NULL DEFAULT 0,
    ClosingCash   REAL    NOT NULL DEFAULT 0,
    ExpectedCash  REAL    NOT NULL DEFAULT 0,
    Status        TEXT    NOT NULL DEFAULT 'Open',
    Notes         TEXT    NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS CashDrawerEvents (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    ShiftId   INTEGER NOT NULL REFERENCES Shifts(Id),
    Type      TEXT    NOT NULL,
    Amount    REAL    NOT NULL DEFAULT 0,
    Reason    TEXT    NOT NULL DEFAULT '',
    Cashier   TEXT    NOT NULL,
    CreatedAt TEXT    NOT NULL
);

CREATE TABLE IF NOT EXISTS PaymentExceptions (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId   INTEGER NOT NULL DEFAULT 0,
    PaymentId INTEGER NOT NULL DEFAULT 0,
    Type      TEXT    NOT NULL,
    Amount    REAL    NOT NULL DEFAULT 0,
    Reason    TEXT    NOT NULL DEFAULT '',
    ApprovedBy TEXT   NOT NULL DEFAULT '',
    CreatedAt TEXT    NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_menuitems_category ON MenuItems(CategoryId);
CREATE INDEX IF NOT EXISTS idx_orders_table ON Orders(TableId);
CREATE INDEX IF NOT EXISTS idx_orders_status ON Orders(Status);
CREATE INDEX IF NOT EXISTS idx_orderitems_order ON OrderItems(OrderId);
CREATE INDEX IF NOT EXISTS idx_payments_order ON Payments(OrderId);
CREATE INDEX IF NOT EXISTS idx_stockmovements_item ON StockMovements(InventoryItemId);
CREATE INDEX IF NOT EXISTS idx_audit_entity ON AuditLog(Entity, EntityId);
