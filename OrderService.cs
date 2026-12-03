using System.Data;
using Microsoft.Data.Sqlite;

namespace RestaurantPOS;

public sealed class OrderTotals
{
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

public static class OrderService
{
    public static OrderTotals CalculateTotals(IEnumerable<CartLine> lines, decimal discount = 0m)
    {
        decimal sub = Math.Round(lines.Sum(l => l.LineTotal), 2);
        discount = Math.Round(Math.Clamp(discount, 0m, sub), 2);
        decimal taxable = sub - discount;
        decimal tax = Math.Round(taxable * LocaleService.TaxRate, 2);
        decimal total = Math.Round(taxable + tax, 2);
        return new OrderTotals { SubTotal = sub, Discount = discount, Tax = tax, Total = total };
    }

    public static long CreateOrder(int tableId, int? customerId, string waiter, int seatNumber, string notes, IList<CartLine> lines, decimal discount = 0m)
    {
        if (lines == null || lines.Count == 0) throw new InvalidOperationException("Order must have at least one item.");
        if (lines.Any(l => l.Quantity <= 0)) throw new InvalidOperationException("Item quantities must be positive.");

        OrderTotals totals = CalculateTotals(lines, discount);
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string orderNo = Database.NextOrderNo();

        using SqliteConnection conn = Database.Open();
        using SqliteTransaction tx = conn.BeginTransaction();
        try
        {
            long orderId;
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"INSERT INTO Orders(OrderNo,TableId,CustomerId,Waiter,SeatNumber,Status,SubTotal,Tax,Discount,Tip,Total,Notes,CreatedAt,UpdatedAt)
                                    VALUES(@no,@table,@cust,@waiter,@seat,'Pending',@sub,@tax,@disc,0,@total,@notes,@now,@now);
                                    SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("@no", orderNo);
                cmd.Parameters.AddWithValue("@table", tableId);
                cmd.Parameters.AddWithValue("@cust", (object)customerId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@waiter", waiter ?? "");
                cmd.Parameters.AddWithValue("@seat", seatNumber < 1 ? 1 : seatNumber);
                cmd.Parameters.AddWithValue("@sub", totals.SubTotal);
                cmd.Parameters.AddWithValue("@tax", totals.Tax);
                cmd.Parameters.AddWithValue("@disc", totals.Discount);
                cmd.Parameters.AddWithValue("@total", totals.Total);
                cmd.Parameters.AddWithValue("@notes", notes ?? "");
                cmd.Parameters.AddWithValue("@now", now);
                orderId = Convert.ToInt64(cmd.ExecuteScalar());
            }

            foreach (CartLine line in lines)
            {
                using SqliteCommand item = conn.CreateCommand();
                item.Transaction = tx;
                item.CommandText = @"INSERT INTO OrderItems(OrderId,MenuItemId,ItemName,UnitPrice,Quantity,LineTotal,SpecialInstructions,IsVoided)
                                     VALUES(@oid,@mid,@name,@price,@qty,@lt,@si,0)";
                item.Parameters.AddWithValue("@oid", orderId);
                item.Parameters.AddWithValue("@mid", line.MenuItemId);
                item.Parameters.AddWithValue("@name", line.ItemName ?? "");
                item.Parameters.AddWithValue("@price", line.UnitPrice);
                item.Parameters.AddWithValue("@qty", line.Quantity);
                item.Parameters.AddWithValue("@lt", line.LineTotal);
                item.Parameters.AddWithValue("@si", line.SpecialInstructions ?? "");
                item.ExecuteNonQuery();
            }

            using (SqliteCommand tbl = conn.CreateCommand())
            {
                tbl.Transaction = tx;
                tbl.CommandText = "UPDATE DiningTables SET Status='Occupied' WHERE Id=@id";
                tbl.Parameters.AddWithValue("@id", tableId);
                tbl.ExecuteNonQuery();
            }

            tx.Commit();
            AuditService.Log("Order", orderId.ToString(), "Create", AppSession.DisplayName, afterJson: $"{{\"orderNo\":\"{orderNo}\",\"total\":{totals.Total}}}");
            return orderId;
        }
        catch { tx.Rollback(); throw; }
    }

    public static void UpdateStatus(long orderId, string status)
    {
        string[] allowed = { "Pending", "Confirmed", "Preparing", "Ready", "Served", "Completed", "Cancelled" };
        if (!allowed.Contains(status, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid order status.");

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        using SqliteConnection conn = Database.Open();
        using SqliteTransaction tx = conn.BeginTransaction();
        try
        {
            int tableId = 0;
            using (SqliteCommand get = conn.CreateCommand())
            {
                get.Transaction = tx;
                get.CommandText = "SELECT TableId FROM Orders WHERE Id=@id";
                get.Parameters.AddWithValue("@id", orderId);
                object val = get.ExecuteScalar();
                if (val == null || val == DBNull.Value) throw new InvalidOperationException("Order not found.");
                tableId = Convert.ToInt32(val);
            }

            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE Orders SET Status=@s, UpdatedAt=@now WHERE Id=@id";
                cmd.Parameters.AddWithValue("@s", status);
                cmd.Parameters.AddWithValue("@now", now);
                cmd.Parameters.AddWithValue("@id", orderId);
                cmd.ExecuteNonQuery();
            }

            if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                using SqliteCommand chk = conn.CreateCommand();
                chk.Transaction = tx;
                chk.CommandText = "SELECT COUNT(*) FROM Orders WHERE TableId=@tid AND Status NOT IN ('Completed','Cancelled')";
                chk.Parameters.AddWithValue("@tid", tableId);
                long active = Convert.ToInt64(chk.ExecuteScalar());
                if (active == 0)
                {
                    using SqliteCommand tbl = conn.CreateCommand();
                    tbl.Transaction = tx;
                    tbl.CommandText = "UPDATE DiningTables SET Status='Available' WHERE Id=@tid";
                    tbl.Parameters.AddWithValue("@tid", tableId);
                    tbl.ExecuteNonQuery();
                }
            }
            tx.Commit();
            AuditService.Log("Order", orderId.ToString(), "Status", AppSession.DisplayName, afterJson: status);
        }
        catch { tx.Rollback(); throw; }
    }

    public static void AddPayment(long orderId, decimal amount, decimal tip, string method, string reference = "")
    {
        if (amount <= 0) throw new InvalidOperationException("Payment amount must be greater than zero.");
        var provider = PaymentProviderFactory.GetProvider(method);
        PaymentResult result = provider.Process(amount, tip, method, reference);
        if (!result.Success) throw new InvalidOperationException(result.Error);

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        using SqliteConnection conn = Database.Open();
        using SqliteTransaction tx = conn.BeginTransaction();
        try
        {
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"INSERT INTO Payments(OrderId,Amount,Tip,Method,Status,TransactionId,Reference,Provider,ExternalRef,PaidAt)
                                    VALUES(@oid,@amt,@tip,@m,'Completed',@txid,@ref,@prov,@ext,@now)";
                cmd.Parameters.AddWithValue("@oid", orderId);
                cmd.Parameters.AddWithValue("@amt", amount);
                cmd.Parameters.AddWithValue("@tip", Math.Max(0, tip));
                cmd.Parameters.AddWithValue("@m", string.IsNullOrWhiteSpace(method) ? "Cash" : method);
                cmd.Parameters.AddWithValue("@txid", result.TransactionId);
                cmd.Parameters.AddWithValue("@ref", reference ?? "");
                cmd.Parameters.AddWithValue("@prov", result.Provider ?? "Internal");
                cmd.Parameters.AddWithValue("@ext", result.ExternalRef ?? "");
                cmd.Parameters.AddWithValue("@now", now);
                cmd.ExecuteNonQuery();
            }

            using (SqliteCommand up = conn.CreateCommand())
            {
                up.Transaction = tx;
                up.CommandText = "UPDATE Orders SET Tip = (SELECT IFNULL(SUM(Tip),0) FROM Payments WHERE OrderId=@oid AND Status='Completed'), UpdatedAt=@now WHERE Id=@oid";
                up.Parameters.AddWithValue("@oid", orderId);
                up.Parameters.AddWithValue("@now", now);
                up.ExecuteNonQuery();
            }

            tx.Commit();
            AuditService.Log("Payment", orderId.ToString(), "Create", AppSession.DisplayName, afterJson: $"{method}:{amount}+{tip}");
        }
        catch { tx.Rollback(); throw; }
    }

    public static void CompleteOrderWithInventoryDeduction(long orderId)
    {
        using SqliteConnection conn = Database.Open();
        using SqliteTransaction tx = conn.BeginTransaction();
        try
        {
            // deduct ingredients
            using (SqliteCommand items = conn.CreateCommand())
            {
                items.Transaction = tx;
                items.CommandText = @"SELECT oi.MenuItemId, oi.Quantity FROM OrderItems oi WHERE oi.OrderId=@oid AND oi.IsVoided=0";
                items.Parameters.AddWithValue("@oid", orderId);
                using SqliteDataReader reader = items.ExecuteReader();
                List<(int menuItemId, int qty)> orderItems = new();
                while (reader.Read()) orderItems.Add((reader.GetInt32(0), reader.GetInt32(1)));
                reader.Close();

                foreach (var (menuItemId, qty) in orderItems)
                {
                    using SqliteCommand ing = conn.CreateCommand();
                    ing.Transaction = tx;
                    ing.CommandText = "SELECT InventoryItemId, QuantityRequired FROM MenuItemIngredients WHERE MenuItemId=@mid";
                    ing.Parameters.AddWithValue("@mid", menuItemId);
                    using SqliteDataReader ir = ing.ExecuteReader();
                    List<(int invId, decimal req)> ings = new();
                    while (ir.Read()) ings.Add((ir.GetInt32(0), Convert.ToDecimal(ir.GetValue(1))));
                    ir.Close();
                    foreach (var (invId, req) in ings)
                    {
                        int deduct = (int)Math.Ceiling(req * qty);
                        using SqliteCommand up = conn.CreateCommand();
                        up.Transaction = tx;
                        up.CommandText = "UPDATE InventoryItems SET Quantity = MAX(0, Quantity - @d) WHERE Id=@id";
                        up.Parameters.AddWithValue("@d", deduct);
                        up.Parameters.AddWithValue("@id", invId);
                        up.ExecuteNonQuery();
                        using SqliteCommand mv = conn.CreateCommand();
                        mv.Transaction = tx;
                        mv.CommandText = "INSERT INTO StockMovements(InventoryItemId,Change,Reason,Reference,CreatedAt) VALUES(@id,@chg,'Order Deduction',@ref,@now)";
                        mv.Parameters.AddWithValue("@id", invId);
                        mv.Parameters.AddWithValue("@chg", -deduct);
                        mv.Parameters.AddWithValue("@ref", orderId.ToString());
                        mv.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        mv.ExecuteNonQuery();
                    }
                }
            }

            tx.Commit();
        }
        catch { tx.Rollback(); throw; }

        UpdateStatus(orderId, "Completed");
    }

    public static decimal GetPaidAmount(long orderId)
    {
        object val = Database.Scalar("SELECT IFNULL(SUM(Amount+Tip),0) FROM Payments WHERE OrderId=@id AND Status='Completed'", c => c.Parameters.AddWithValue("@id", orderId));
        return val == null || val == DBNull.Value ? 0m : Convert.ToDecimal(val);
    }

    public static List<decimal> SplitEvenly(decimal total, int parts)
    {
        if (parts <= 0) throw new ArgumentOutOfRangeException(nameof(parts));
        total = Math.Round(total, 2);
        long totalCents = (long)Math.Round(total * 100m, 0, MidpointRounding.AwayFromZero);
        long baseCents = totalCents / parts;
        long remainder = totalCents % parts;
        var result = new List<decimal>(parts);
        for (int i = 0; i < parts; i++)
        {
            long cents = baseCents + (i < remainder ? 1 : 0);
            result.Add(cents / 100m);
        }
        return result;
    }

    public static decimal GetRemainingAmount(long orderId)
    {
        Order order = Database.GetOrder(orderId) ?? throw new InvalidOperationException("Order not found.");
        decimal paid = GetPaidAmount(orderId);
        return Math.Max(0m, Math.Round(order.Total - paid, 2));
    }
}
