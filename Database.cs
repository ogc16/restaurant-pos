using System.Data;
using System.Reflection;
using Microsoft.Data.Sqlite;

namespace RestaurantPOS;

public static class Database
{
    private static readonly string DataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
    public static string DatabasePath { get; } = Path.Combine(DataDirectory, "restaurantpos.db");
    public static string ConnectionString => $"Data Source={DatabasePath};Foreign Keys=True;Pooling=True;";

    public static SqliteConnection Open()
    {
        SqliteConnection connection = new(ConnectionString);
        connection.Open();
        return connection;
    }

    public static void Initialize()
    {
        Directory.CreateDirectory(DataDirectory);
        using SqliteConnection connection = Open();

        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("RestaurantPOS.schema.sql")
            ?? throw new InvalidOperationException("Embedded schema.sql was not found.");
        using StreamReader reader = new(stream);
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = reader.ReadToEnd();
            command.ExecuteNonQuery();
        }

        ApplyMigrations(connection);
        SeedDefaults(connection);
        AuthService.EnsureSeedUsers();
    }

    private static void ApplyMigrations(SqliteConnection connection)
    {
        void Try(string sql)
        {
            try { using var cmd = connection.CreateCommand(); cmd.CommandText = sql; cmd.ExecuteNonQuery(); }
            catch { /* idempotent */ }
        }

        Try("ALTER TABLE MenuItems ADD COLUMN ImagePath TEXT NOT NULL DEFAULT '';");
        Try("ALTER TABLE MenuItems ADD COLUMN KotStation TEXT NOT NULL DEFAULT 'Kitchen';");
        Try("ALTER TABLE Orders ADD COLUMN OrderMode TEXT NOT NULL DEFAULT 'DineIn';");
        Try("ALTER TABLE Orders ADD COLUMN DiscountReason TEXT NOT NULL DEFAULT '';");
        Try("ALTER TABLE Orders ADD COLUMN TaxRate REAL NOT NULL DEFAULT 0;");
        Try("ALTER TABLE Orders ADD COLUMN ShiftId INTEGER NOT NULL DEFAULT 0;");
        Try("ALTER TABLE OrderItems ADD COLUMN TaxAmount REAL NOT NULL DEFAULT 0;");
        Try("ALTER TABLE OrderItems ADD COLUMN DiscountAmount REAL NOT NULL DEFAULT 0;");
        Try("ALTER TABLE OrderItems ADD COLUMN ModifiersJson TEXT NOT NULL DEFAULT '[]';");
        Try("ALTER TABLE OrderItems ADD COLUMN KotStation TEXT NOT NULL DEFAULT 'Kitchen';");
        Try("ALTER TABLE OrderItems ADD COLUMN Course TEXT NOT NULL DEFAULT '';");
        Try("ALTER TABLE OrderItems ADD COLUMN VoidReason TEXT NOT NULL DEFAULT '';");
        Try("ALTER TABLE Payments ADD COLUMN Provider TEXT NOT NULL DEFAULT 'Internal';");
        Try("ALTER TABLE Payments ADD COLUMN ExternalRef TEXT NOT NULL DEFAULT '';");

        Try(@"CREATE TABLE IF NOT EXISTS MenuItemModifiers (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, MenuItemId INTEGER NOT NULL REFERENCES MenuItems(Id) ON DELETE CASCADE,
            Name TEXT NOT NULL, PriceDelta REAL NOT NULL DEFAULT 0, IsRequired INTEGER NOT NULL DEFAULT 0, GroupName TEXT NOT NULL DEFAULT '');");
        Try(@"CREATE TABLE IF NOT EXISTS OrderItemModifiers (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderItemId INTEGER NOT NULL REFERENCES OrderItems(Id) ON DELETE CASCADE,
            Name TEXT NOT NULL, PriceDelta REAL NOT NULL DEFAULT 0);");
        Try(@"CREATE TABLE IF NOT EXISTS Shifts (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, RegisterId INTEGER NOT NULL DEFAULT 1, Cashier TEXT NOT NULL,
            OpenedAt TEXT NOT NULL, ClosedAt TEXT NOT NULL DEFAULT '', OpeningFloat REAL NOT NULL DEFAULT 0,
            ClosingCash REAL NOT NULL DEFAULT 0, ExpectedCash REAL NOT NULL DEFAULT 0, Status TEXT NOT NULL DEFAULT 'Open', Notes TEXT NOT NULL DEFAULT '');");
        Try(@"CREATE TABLE IF NOT EXISTS CashDrawerEvents (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, ShiftId INTEGER NOT NULL REFERENCES Shifts(Id), Type TEXT NOT NULL,
            Amount REAL NOT NULL DEFAULT 0, Reason TEXT NOT NULL DEFAULT '', Cashier TEXT NOT NULL, CreatedAt TEXT NOT NULL);");
        Try(@"CREATE TABLE IF NOT EXISTS PaymentExceptions (
            Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderId INTEGER NOT NULL DEFAULT 0, PaymentId INTEGER NOT NULL DEFAULT 0,
            Type TEXT NOT NULL, Amount REAL NOT NULL DEFAULT 0, Reason TEXT NOT NULL DEFAULT '', ApprovedBy TEXT NOT NULL DEFAULT '', CreatedAt TEXT NOT NULL);");
        Try("CREATE INDEX IF NOT EXISTS idx_shifts_status ON Shifts(Status);");
        Try("CREATE INDEX IF NOT EXISTS idx_drawer_shift ON CashDrawerEvents(ShiftId);");
    }

    private static void SeedDefaults(SqliteConnection connection)
    {
        void Exec(string sql)
        {
            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        Exec("INSERT OR IGNORE INTO Categories(Id, Name) VALUES(1,'Starters'),(2,'Mains'),(3,'Desserts'),(4,'Drinks'),(5,'Sides'),(6,'Specials');");

        long menuCount = Convert.ToInt64(ScalarOn(connection, "SELECT COUNT(*) FROM MenuItems"));
        if (menuCount == 0)
        {
            Exec(@"INSERT INTO MenuItems(Name,Description,CategoryId,Price,Cost,IsAvailable,IsDailySpecial,PrepTimeMinutes,ImageKey) VALUES
            ('Bruschetta','Toasted bread with tomatoes, garlic, and basil',1,8.99,3.20,1,0,10,'product'),
            ('Caesar Salad','Romaine lettuce with Caesar dressing and parmesan',1,9.49,3.50,1,0,8,'product'),
            ('Spring Rolls','Crispy vegetable spring rolls with sweet chili sauce',1,7.99,2.80,1,0,12,'product'),
            ('Soup of the Day','Chef''s seasonal soup selection',1,6.99,2.10,1,1,5,'product'),
            ('Grilled Salmon','Atlantic salmon with lemon butter sauce',2,22.99,11.00,1,0,20,'product'),
            ('Ribeye Steak','12oz ribeye with garlic mashed potatoes',2,28.99,14.50,1,0,25,'product'),
            ('Chicken Parmesan','Breaded chicken with marinara and mozzarella',2,17.99,7.80,1,0,18,'product'),
            ('Mushroom Risotto','Creamy arborio rice with wild mushrooms',2,15.99,6.20,1,0,22,'product'),
            ('Fish & Chips','Beer-battered cod with tartar sauce and fries',2,16.99,7.00,1,0,15,'product'),
            ('Tiramisu','Classic Italian coffee-flavored dessert',3,9.99,3.60,1,0,5,'product'),
            ('Chocolate Lava Cake','Warm chocolate cake with molten center',3,11.49,4.10,1,0,15,'product'),
            ('Cheesecake','New York style with berry compote',3,8.99,3.20,1,0,5,'product'),
            ('Coca-Cola','Classic soft drink',4,2.99,0.60,1,0,1,'drink'),
            ('Fresh Lemonade','House-made lemonade',4,4.49,1.00,1,0,3,'drink'),
            ('House Red Wine','Glass of house red',4,7.99,2.80,1,0,1,'drink'),
            ('Espresso','Double shot espresso',4,3.99,0.80,1,0,3,'drink');");
        }

        long tableCount = Convert.ToInt64(ScalarOn(connection, "SELECT COUNT(*) FROM DiningTables"));
        if (tableCount == 0)
        {
            Exec(@"INSERT INTO DiningTables(TableNumber,Capacity,Seats,Section,Status) VALUES
            ('T1',2,2,'Indoor','Available'),
            ('T2',4,4,'Indoor','Available'),
            ('T3',6,6,'Indoor','Available'),
            ('T4',4,4,'Outdoor','Available'),
            ('T5',8,8,'Outdoor','Available'),
            ('T6',2,2,'Bar','Available'),
            ('T7',4,4,'VIP','Available'),
            ('T8',6,6,'VIP','Available');");
        }

        long invCount = Convert.ToInt64(ScalarOn(connection, "SELECT COUNT(*) FROM InventoryItems"));
        if (invCount == 0)
        {
            Exec(@"INSERT INTO InventoryItems(Name,Description,Quantity,Unit,LowStockThreshold,CostPerUnit,SupplierName,SupplierContact) VALUES
            ('Salmon Fillet','Fresh salmon',50,'pieces',10,8.50,'SeaFresh Co',''),
            ('Ribeye Steak','Prime ribeye',30,'pieces',8,12.00,'Prime Meats',''),
            ('Chicken Breast','Boneless chicken',40,'pieces',10,4.50,'Prime Meats',''),
            ('Pasta','Dry pasta',100,'portions',20,0.80,'Italian Imports',''),
            ('Rice','Arborio rice',200,'kg',25,2.00,'Grain Supply',''),
            ('Bread','Artisan bread',60,'loaves',15,1.50,'Bakery Direct',''),
            ('Olive Oil','Extra virgin',30,'liters',5,8.00,'Italian Imports',''),
            ('Tomatoes','Fresh tomatoes',80,'kg',15,3.00,'Fresh Farms',''),
            ('Mozzarella','Fresh mozzarella',25,'kg',5,6.00,'Dairy Best',''),
            ('Eggs','Large eggs',200,'pieces',30,0.30,'Fresh Farms','');");
        }

        long linkCount = Convert.ToInt64(ScalarOn(connection, "SELECT COUNT(*) FROM MenuItemIngredients"));
        if (linkCount == 0)
        {
            Exec(@"INSERT OR IGNORE INTO MenuItemIngredients(MenuItemId,InventoryItemId,QuantityRequired) VALUES
            (1,6,1),(1,8,1),(2,8,1),(3,8,1),(4,8,1),
            (5,1,1),(6,2,1),(7,3,1),(7,9,1),(8,4,1),(8,5,1),(9,3,1),
            (10,10,1),(11,10,2),(12,9,1);");
        }
    }

    private static object ScalarOn(SqliteConnection connection, string sql)
    {
        using SqliteCommand cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    public static DataTable Query(string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);
        using SqliteDataReader reader = command.ExecuteReader();
        DataTable table = new();
        table.Load(reader);
        return table;
    }

    public static object Scalar(string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);
        return command.ExecuteScalar();
    }

    public static int Execute(string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);
        return command.ExecuteNonQuery();
    }

    public static List<Category> GetCategories()
    {
        DataTable table = Query("SELECT Id, Name FROM Categories ORDER BY Name");
        return table.Rows.Cast<DataRow>().Select(r => new Category { Id = Convert.ToInt32(r["Id"]), Name = Convert.ToString(r["Name"]) ?? "" }).ToList();
    }

    public static List<MenuItem> GetMenuItems(string search = "", int categoryId = 0, bool includeUnavailable = true)
    {
        string sql = @"SELECT m.*, c.Name AS CategoryName FROM MenuItems m
                       JOIN Categories c ON c.Id = m.CategoryId
                       WHERE (@s = '' OR m.Name LIKE '%'||@s||'%' OR m.Description LIKE '%'||@s||'%')
                         AND (@cat = 0 OR m.CategoryId = @cat)
                         AND (@all = 1 OR m.IsAvailable = 1)
                       ORDER BY c.Name, m.Name";
        DataTable dt = Query(sql, c =>
        {
            c.Parameters.AddWithValue("@s", search ?? "");
            c.Parameters.AddWithValue("@cat", categoryId);
            c.Parameters.AddWithValue("@all", includeUnavailable ? 1 : 0);
        });
        return dt.Rows.Cast<DataRow>().Select(MapMenuItem).ToList();
    }

    private static MenuItem MapMenuItem(DataRow r) => new()
    {
        Id = Convert.ToInt32(r["Id"]),
        Name = Convert.ToString(r["Name"]) ?? "",
        Description = Convert.ToString(r["Description"]) ?? "",
        CategoryId = Convert.ToInt32(r["CategoryId"]),
        CategoryName = r.Table.Columns.Contains("CategoryName") ? Convert.ToString(r["CategoryName"]) ?? "" : "",
        Price = Convert.ToDecimal(r["Price"]),
        Cost = Convert.ToDecimal(r["Cost"]),
        IsAvailable = Convert.ToInt32(r["IsAvailable"]) == 1,
        IsDailySpecial = Convert.ToInt32(r["IsDailySpecial"]) == 1,
        PrepTimeMinutes = Convert.ToInt32(r["PrepTimeMinutes"]),
        ImageKey = Convert.ToString(r["ImageKey"]) ?? "product",
        ImagePath = r.Table.Columns.Contains("ImagePath") ? Convert.ToString(r["ImagePath"]) ?? "" : ""
    };

    public static void SaveMenuItem(MenuItem item)
    {
        if (item.Id == 0)
        {
            Execute(@"INSERT INTO MenuItems(Name,Description,CategoryId,Price,Cost,IsAvailable,IsDailySpecial,PrepTimeMinutes,ImageKey,ImagePath)
                      VALUES(@n,@d,@c,@p,@cost,@a,@ds,@pt,@img,@path)", cmd => BindMenuItem(cmd, item));
            item.Id = Convert.ToInt32(Scalar("SELECT last_insert_rowid()"));
        }
        else
        {
            Execute(@"UPDATE MenuItems SET Name=@n,Description=@d,CategoryId=@c,Price=@p,Cost=@cost,IsAvailable=@a,IsDailySpecial=@ds,PrepTimeMinutes=@pt,ImageKey=@img,ImagePath=@path WHERE Id=@id",
                cmd => { BindMenuItem(cmd, item); cmd.Parameters.AddWithValue("@id", item.Id); });
        }
    }

    private static void BindMenuItem(SqliteCommand cmd, MenuItem item)
    {
        cmd.Parameters.AddWithValue("@n", item.Name ?? "");
        cmd.Parameters.AddWithValue("@d", item.Description ?? "");
        cmd.Parameters.AddWithValue("@c", item.CategoryId);
        cmd.Parameters.AddWithValue("@p", item.Price);
        cmd.Parameters.AddWithValue("@cost", item.Cost);
        cmd.Parameters.AddWithValue("@a", item.IsAvailable ? 1 : 0);
        cmd.Parameters.AddWithValue("@ds", item.IsDailySpecial ? 1 : 0);
        cmd.Parameters.AddWithValue("@pt", item.PrepTimeMinutes);
        cmd.Parameters.AddWithValue("@img", item.ImageKey ?? "product");
        cmd.Parameters.AddWithValue("@path", item.ImagePath ?? "");
    }

    public static string MenuImagesDirectory => Path.Combine(AppContext.BaseDirectory, "Data", "Images", "Menu");

    public static string ResolveMenuImagePath(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return string.Empty;
        if (Path.IsPathRooted(imagePath)) return imagePath;
        return Path.Combine(AppContext.BaseDirectory, imagePath.Replace('/', Path.DirectorySeparatorChar));
    }

    public static void DeleteMenuItem(int id) => Execute("DELETE FROM MenuItems WHERE Id=@id", c => c.Parameters.AddWithValue("@id", id));

    public static List<DiningTable> GetTables()
    {
        DataTable dt = Query("SELECT * FROM DiningTables ORDER BY TableNumber");
        return dt.Rows.Cast<DataRow>().Select(r => new DiningTable
        {
            Id = Convert.ToInt32(r["Id"]),
            TableNumber = Convert.ToString(r["TableNumber"]) ?? "",
            Capacity = Convert.ToInt32(r["Capacity"]),
            Seats = Convert.ToInt32(r["Seats"]),
            Section = Convert.ToString(r["Section"]) ?? "",
            Status = Convert.ToString(r["Status"]) ?? "Available"
        }).ToList();
    }

    public static void SaveTable(DiningTable t)
    {
        if (t.Id == 0)
            Execute("INSERT INTO DiningTables(TableNumber,Capacity,Seats,Section,Status) VALUES(@n,@c,@s,@sec,@st)", c => BindTable(c, t));
        else
            Execute("UPDATE DiningTables SET TableNumber=@n,Capacity=@c,Seats=@s,Section=@sec,Status=@st WHERE Id=@id", c => { BindTable(c, t); c.Parameters.AddWithValue("@id", t.Id); });
    }

    private static void BindTable(SqliteCommand c, DiningTable t)
    {
        c.Parameters.AddWithValue("@n", t.TableNumber ?? "");
        c.Parameters.AddWithValue("@c", t.Capacity);
        c.Parameters.AddWithValue("@s", t.Seats);
        c.Parameters.AddWithValue("@sec", t.Section ?? "");
        c.Parameters.AddWithValue("@st", t.Status ?? "Available");
    }

    public static void UpdateTableStatus(int tableId, string status)
    {
        Execute("UPDATE DiningTables SET Status=@s WHERE Id=@id", c => { c.Parameters.AddWithValue("@s", status); c.Parameters.AddWithValue("@id", tableId); });
    }

    public static List<Customer> GetCustomers(string search = "")
    {
        string sql = @"SELECT c.*, IFNULL(SUM(o.Total),0) AS TotalSpend
                       FROM Customers c LEFT JOIN Orders o ON o.CustomerId=c.Id
                       WHERE (@s='' OR c.FullName LIKE '%'||@s||'%' OR c.Phone LIKE '%'||@s||'%' OR c.Email LIKE '%'||@s||'%')
                       GROUP BY c.Id ORDER BY c.FullName";
        DataTable dt = Query(sql, c => c.Parameters.AddWithValue("@s", search ?? ""));
        return dt.Rows.Cast<DataRow>().Select(r => new Customer
        {
            Id = Convert.ToInt32(r["Id"]),
            FullName = Convert.ToString(r["FullName"]) ?? "",
            Phone = Convert.ToString(r["Phone"]) ?? "",
            Email = Convert.ToString(r["Email"]) ?? "",
            LoyaltyPoints = Convert.ToInt32(r["LoyaltyPoints"]),
            PreferredNotes = Convert.ToString(r["PreferredNotes"]) ?? "",
            CreatedAt = Convert.ToString(r["CreatedAt"]) ?? "",
            TotalSpend = Convert.ToDecimal(r["TotalSpend"])
        }).ToList();
    }

    public static void SaveCustomer(Customer cst)
    {
        if (cst.Id == 0)
        {
            Execute(@"INSERT INTO Customers(FullName,Phone,Email,LoyaltyPoints,PreferredNotes,CreatedAt)
                      VALUES(@n,@p,@e,@lp,@notes,@now)", c =>
            {
                c.Parameters.AddWithValue("@n", cst.FullName ?? "");
                c.Parameters.AddWithValue("@p", cst.Phone ?? "");
                c.Parameters.AddWithValue("@e", cst.Email ?? "");
                c.Parameters.AddWithValue("@lp", cst.LoyaltyPoints);
                c.Parameters.AddWithValue("@notes", cst.PreferredNotes ?? "");
                c.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            });
            cst.Id = Convert.ToInt32(Scalar("SELECT last_insert_rowid()"));
        }
        else
        {
            Execute(@"UPDATE Customers SET FullName=@n,Phone=@p,Email=@e,LoyaltyPoints=@lp,PreferredNotes=@notes WHERE Id=@id", c =>
            {
                c.Parameters.AddWithValue("@n", cst.FullName ?? "");
                c.Parameters.AddWithValue("@p", cst.Phone ?? "");
                c.Parameters.AddWithValue("@e", cst.Email ?? "");
                c.Parameters.AddWithValue("@lp", cst.LoyaltyPoints);
                c.Parameters.AddWithValue("@notes", cst.PreferredNotes ?? "");
                c.Parameters.AddWithValue("@id", cst.Id);
            });
        }
    }

    public static void DeleteCustomer(int id) => Execute("DELETE FROM Customers WHERE Id=@id", c => c.Parameters.AddWithValue("@id", id));

    public static List<InventoryItem> GetInventoryItems(string search = "")
    {
        DataTable dt = Query(@"SELECT * FROM InventoryItems
                               WHERE (@s='' OR Name LIKE '%'||@s||'%' OR SupplierName LIKE '%'||@s||'%')
                               ORDER BY Name", c => c.Parameters.AddWithValue("@s", search ?? ""));
        return dt.Rows.Cast<DataRow>().Select(r => new InventoryItem
        {
            Id = Convert.ToInt32(r["Id"]),
            Name = Convert.ToString(r["Name"]) ?? "",
            Description = Convert.ToString(r["Description"]) ?? "",
            Quantity = Convert.ToInt32(r["Quantity"]),
            Unit = Convert.ToString(r["Unit"]) ?? "",
            LowStockThreshold = Convert.ToInt32(r["LowStockThreshold"]),
            CostPerUnit = Convert.ToDecimal(r["CostPerUnit"]),
            SupplierName = Convert.ToString(r["SupplierName"]) ?? "",
            SupplierContact = Convert.ToString(r["SupplierContact"]) ?? ""
        }).ToList();
    }

    public static void SaveInventoryItem(InventoryItem item)
    {
        if (item.Id == 0)
            Execute(@"INSERT INTO InventoryItems(Name,Description,Quantity,Unit,LowStockThreshold,CostPerUnit,SupplierName,SupplierContact)
                      VALUES(@n,@d,@q,@u,@t,@cpu,@sn,@sc)", c => BindInv(c, item));
        else
            Execute(@"UPDATE InventoryItems SET Name=@n,Description=@d,Quantity=@q,Unit=@u,LowStockThreshold=@t,CostPerUnit=@cpu,SupplierName=@sn,SupplierContact=@sc WHERE Id=@id",
                c => { BindInv(c, item); c.Parameters.AddWithValue("@id", item.Id); });
    }

    private static void BindInv(SqliteCommand c, InventoryItem i)
    {
        c.Parameters.AddWithValue("@n", i.Name ?? "");
        c.Parameters.AddWithValue("@d", i.Description ?? "");
        c.Parameters.AddWithValue("@q", i.Quantity);
        c.Parameters.AddWithValue("@u", i.Unit ?? "pieces");
        c.Parameters.AddWithValue("@t", i.LowStockThreshold);
        c.Parameters.AddWithValue("@cpu", i.CostPerUnit);
        c.Parameters.AddWithValue("@sn", i.SupplierName ?? "");
        c.Parameters.AddWithValue("@sc", i.SupplierContact ?? "");
    }

    public static void RestockItem(int inventoryItemId, int quantityAdded, decimal costPerUnit, string supplier, string notes, string by)
    {
        using SqliteConnection conn = Open();
        using SqliteTransaction tx = conn.BeginTransaction();
        try
        {
            using (SqliteCommand up = conn.CreateCommand())
            {
                up.Transaction = tx;
                up.CommandText = "UPDATE InventoryItems SET Quantity = Quantity + @q, CostPerUnit=@cpu, SupplierName=CASE WHEN @sn='' THEN SupplierName ELSE @sn END WHERE Id=@id";
                up.Parameters.AddWithValue("@q", quantityAdded);
                up.Parameters.AddWithValue("@cpu", costPerUnit);
                up.Parameters.AddWithValue("@sn", supplier ?? "");
                up.Parameters.AddWithValue("@id", inventoryItemId);
                up.ExecuteNonQuery();
            }
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            using (SqliteCommand log = conn.CreateCommand())
            {
                log.Transaction = tx;
                log.CommandText = @"INSERT INTO RestockLogs(InventoryItemId,QuantityAdded,CostPerUnit,SupplierName,Notes,RestockedBy,CreatedAt)
                                    VALUES(@id,@q,@cpu,@sn,@notes,@by,@now)";
                log.Parameters.AddWithValue("@id", inventoryItemId);
                log.Parameters.AddWithValue("@q", quantityAdded);
                log.Parameters.AddWithValue("@cpu", costPerUnit);
                log.Parameters.AddWithValue("@sn", supplier ?? "");
                log.Parameters.AddWithValue("@notes", notes ?? "");
                log.Parameters.AddWithValue("@by", by ?? "");
                log.Parameters.AddWithValue("@now", now);
                log.ExecuteNonQuery();
            }
            using (SqliteCommand mv = conn.CreateCommand())
            {
                mv.Transaction = tx;
                mv.CommandText = "INSERT INTO StockMovements(InventoryItemId,Change,Reason,Reference,CreatedAt) VALUES(@id,@q,'Restock','',@now)";
                mv.Parameters.AddWithValue("@id", inventoryItemId);
                mv.Parameters.AddWithValue("@q", quantityAdded);
                mv.Parameters.AddWithValue("@now", now);
                mv.ExecuteNonQuery();
            }
            tx.Commit();
        }
        catch { tx.Rollback(); throw; }
    }

    public static List<Promotion> GetPromotions()
    {
        DataTable dt = Query("SELECT * FROM Promotions ORDER BY Code");
        return dt.Rows.Cast<DataRow>().Select(r => new Promotion
        {
            Id = Convert.ToInt32(r["Id"]),
            Code = Convert.ToString(r["Code"]) ?? "",
            Description = Convert.ToString(r["Description"]) ?? "",
            DiscountPercent = Convert.ToDecimal(r["DiscountPercent"]),
            DiscountAmount = Convert.ToDecimal(r["DiscountAmount"]),
            IsPercentBased = Convert.ToInt32(r["IsPercentBased"]) == 1,
            ValidFrom = DateTime.TryParse(Convert.ToString(r["ValidFrom"]), out var vf) ? vf : DateTime.Today,
            ValidUntil = DateTime.TryParse(Convert.ToString(r["ValidUntil"]), out var vu) ? vu : DateTime.Today,
            MaxUses = r["MaxUses"] == DBNull.Value ? null : Convert.ToInt32(r["MaxUses"]),
            CurrentUses = Convert.ToInt32(r["CurrentUses"]),
            IsActiveFlag = Convert.ToInt32(r["IsActive"]) == 1
        }).ToList();
    }

    public static void SavePromotion(Promotion p)
    {
        if (p.Id == 0)
            Execute(@"INSERT INTO Promotions(Code,Description,DiscountPercent,DiscountAmount,IsPercentBased,ValidFrom,ValidUntil,MaxUses,CurrentUses,IsActive)
                      VALUES(@c,@d,@dp,@da,@ip,@vf,@vu,@mu,@cu,@a)", cmd => BindPromo(cmd, p));
        else
            Execute(@"UPDATE Promotions SET Code=@c,Description=@d,DiscountPercent=@dp,DiscountAmount=@da,IsPercentBased=@ip,ValidFrom=@vf,ValidUntil=@vu,MaxUses=@mu,CurrentUses=@cu,IsActive=@a WHERE Id=@id",
                cmd => { BindPromo(cmd, p); cmd.Parameters.AddWithValue("@id", p.Id); });
    }
    private static void BindPromo(SqliteCommand c, Promotion p)
    {
        c.Parameters.AddWithValue("@c", p.Code ?? "");
        c.Parameters.AddWithValue("@d", p.Description ?? "");
        c.Parameters.AddWithValue("@dp", p.DiscountPercent);
        c.Parameters.AddWithValue("@da", p.DiscountAmount);
        c.Parameters.AddWithValue("@ip", p.IsPercentBased ? 1 : 0);
        c.Parameters.AddWithValue("@vf", p.ValidFrom.ToString("yyyy-MM-dd HH:mm:ss"));
        c.Parameters.AddWithValue("@vu", p.ValidUntil.ToString("yyyy-MM-dd HH:mm:ss"));
        c.Parameters.AddWithValue("@mu", (object)p.MaxUses ?? DBNull.Value);
        c.Parameters.AddWithValue("@cu", p.CurrentUses);
        c.Parameters.AddWithValue("@a", p.IsActiveFlag ? 1 : 0);
    }
    public static void DeletePromotion(int id) => Execute("DELETE FROM Promotions WHERE Id=@id", c => c.Parameters.AddWithValue("@id", id));

    public static string NextOrderNo()
    {
        string prefix = "ORD-" + DateTime.Today.ToString("yyyyMMdd") + "-";
        long count = Convert.ToInt64(Scalar("SELECT COUNT(*) FROM Orders WHERE OrderNo LIKE @p", c => c.Parameters.AddWithValue("@p", prefix + "%")));
        return prefix + (count + 1).ToString("D3");
    }

    public static List<Order> GetOrders(string status = "", string search = "", int limit = 200)
    {
        string sql = @"SELECT o.*, t.TableNumber, c.FullName AS CustomerName
                       FROM Orders o
                       JOIN DiningTables t ON t.Id=o.TableId
                       LEFT JOIN Customers c ON c.Id=o.CustomerId
                       WHERE (@st='' OR o.Status=@st)
                         AND (@s='' OR o.OrderNo LIKE '%'||@s||'%' OR t.TableNumber LIKE '%'||@s||'%' OR IFNULL(c.FullName,'') LIKE '%'||@s||'%')
                       ORDER BY o.CreatedAt DESC LIMIT @lim";
        DataTable dt = Query(sql, c =>
        {
            c.Parameters.AddWithValue("@st", status ?? "");
            c.Parameters.AddWithValue("@s", search ?? "");
            c.Parameters.AddWithValue("@lim", limit);
        });
        return dt.Rows.Cast<DataRow>().Select(MapOrder).ToList();
    }

    public static Order GetOrder(long id)
    {
        DataTable dt = Query(@"SELECT o.*, t.TableNumber, c.FullName AS CustomerName
                               FROM Orders o JOIN DiningTables t ON t.Id=o.TableId
                               LEFT JOIN Customers c ON c.Id=o.CustomerId WHERE o.Id=@id", c => c.Parameters.AddWithValue("@id", id));
        return dt.Rows.Count == 0 ? null : MapOrder(dt.Rows[0]);
    }

    private static Order MapOrder(DataRow r) => new()
    {
        Id = Convert.ToInt64(r["Id"]),
        OrderNo = Convert.ToString(r["OrderNo"]) ?? "",
        TableId = Convert.ToInt32(r["TableId"]),
        TableNumber = r.Table.Columns.Contains("TableNumber") ? Convert.ToString(r["TableNumber"]) ?? "" : "",
        CustomerId = r["CustomerId"] == DBNull.Value ? null : Convert.ToInt32(r["CustomerId"]),
        CustomerName = r.Table.Columns.Contains("CustomerName") ? Convert.ToString(r["CustomerName"]) ?? "" : "",
        Waiter = Convert.ToString(r["Waiter"]) ?? "",
        SeatNumber = Convert.ToInt32(r["SeatNumber"]),
        Status = Convert.ToString(r["Status"]) ?? "Pending",
        SubTotal = Convert.ToDecimal(r["SubTotal"]),
        Tax = Convert.ToDecimal(r["Tax"]),
        Discount = Convert.ToDecimal(r["Discount"]),
        Tip = Convert.ToDecimal(r["Tip"]),
        Total = Convert.ToDecimal(r["Total"]),
        Notes = Convert.ToString(r["Notes"]) ?? "",
        CreatedAt = DateTime.TryParse(Convert.ToString(r["CreatedAt"]), out var ca) ? ca : DateTime.Now,
        UpdatedAt = DateTime.TryParse(Convert.ToString(r["UpdatedAt"]), out var ua) ? ua : null
    };

    public static List<OrderItem> GetOrderItems(long orderId)
    {
        DataTable dt = Query("SELECT * FROM OrderItems WHERE OrderId=@id ORDER BY Id", c => c.Parameters.AddWithValue("@id", orderId));
        return dt.Rows.Cast<DataRow>().Select(r => new OrderItem
        {
            Id = Convert.ToInt64(r["Id"]),
            OrderId = Convert.ToInt64(r["OrderId"]),
            MenuItemId = Convert.ToInt32(r["MenuItemId"]),
            ItemName = Convert.ToString(r["ItemName"]) ?? "",
            UnitPrice = Convert.ToDecimal(r["UnitPrice"]),
            Quantity = Convert.ToInt32(r["Quantity"]),
            LineTotal = Convert.ToDecimal(r["LineTotal"]),
            SpecialInstructions = Convert.ToString(r["SpecialInstructions"]) ?? "",
            IsVoided = Convert.ToInt32(r["IsVoided"]) == 1
        }).ToList();
    }

    public static List<Payment> GetPaymentsForOrder(long orderId)
    {
        DataTable dt = Query("SELECT * FROM Payments WHERE OrderId=@id ORDER BY Id", c => c.Parameters.AddWithValue("@id", orderId));
        return dt.Rows.Cast<DataRow>().Select(r => new Payment
        {
            Id = Convert.ToInt64(r["Id"]),
            OrderId = Convert.ToInt64(r["OrderId"]),
            Amount = Convert.ToDecimal(r["Amount"]),
            Tip = Convert.ToDecimal(r["Tip"]),
            Method = Convert.ToString(r["Method"]) ?? "",
            Status = Convert.ToString(r["Status"]) ?? "",
            TransactionId = Convert.ToString(r["TransactionId"]) ?? "",
            Reference = Convert.ToString(r["Reference"]) ?? "",
            PaidAt = DateTime.TryParse(Convert.ToString(r["PaidAt"]), out var p) ? p : DateTime.Now
        }).ToList();
    }
}
