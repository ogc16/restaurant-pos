namespace RestaurantPOS;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Preparing = 2,
    Ready = 3,
    Served = 4,
    Completed = 5,
    Cancelled = 6
}

public enum TableStatus
{
    Available = 0,
    Occupied = 1,
    Reserved = 2,
    OutOfService = 3
}

public enum PaymentStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2,
    Refunded = 3
}

public static class PaymentMethods
{
    public static readonly string[] Defaults = { "Cash", "Credit Card", "Debit Card", "Mobile Money" };
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public override string ToString() => Name;
}

public class MenuItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsDailySpecial { get; set; }
    public int PrepTimeMinutes { get; set; }
    public string ImageKey { get; set; } = "product";
    public string ImagePath { get; set; } = string.Empty;
    public override string ToString() => Name;
}

public class DiningTable
{
    public int Id { get; set; }
    public string TableNumber { get; set; } = string.Empty;
    public int Capacity { get; set; } = 2;
    public int Seats { get; set; } = 2;
    public string Section { get; set; } = "Indoor";
    public string Status { get; set; } = "Available";
    public TableStatus StatusEnum
    {
        get => Enum.TryParse<TableStatus>(Status, true, out var s) ? s : TableStatus.Available;
        set => Status = value.ToString();
    }
    public override string ToString() => $"{TableNumber} ({Status})";
}

public class Customer
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int LoyaltyPoints { get; set; }
    public string PreferredNotes { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public decimal TotalSpend { get; set; }
    public override string ToString() => FullName;
}

public class UserAccount
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = "Cashier";
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
}

public class Order
{
    public long Id { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public int TableId { get; set; }
    public string TableNumber { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Waiter { get; set; } = string.Empty;
    public int SeatNumber { get; set; } = 1;
    public string Status { get; set; } = "Pending";
    public decimal SubTotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal Tip { get; set; }
    public decimal Total { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public OrderStatus StatusEnum
    {
        get => Enum.TryParse<OrderStatus>(Status, true, out var s) ? s : OrderStatus.Pending;
        set => Status = value.ToString();
    }
}

public class OrderItem
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int MenuItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public string SpecialInstructions { get; set; } = string.Empty;
    public bool IsVoided { get; set; }
}

public class Payment
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public decimal Amount { get; set; }
    public decimal Tip { get; set; }
    public string Method { get; set; } = "Cash";
    public string Status { get; set; } = "Completed";
    public string TransactionId { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
    public decimal TotalPaid => Amount + Tip;
}

public class InventoryItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Unit { get; set; } = "pieces";
    public int LowStockThreshold { get; set; } = 10;
    public decimal CostPerUnit { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string SupplierContact { get; set; } = string.Empty;
    public bool IsLowStock => Quantity > 0 && Quantity <= LowStockThreshold;
    public bool IsOutOfStock => Quantity <= 0;
}

public class RestockLog
{
    public long Id { get; set; }
    public int InventoryItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public int QuantityAdded { get; set; }
    public decimal CostPerUnit { get; set; }
    public decimal TotalCost => QuantityAdded * CostPerUnit;
    public string SupplierName { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string RestockedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class Promotion
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public bool IsPercentBased { get; set; } = true;
    public DateTime ValidFrom { get; set; }
    public DateTime ValidUntil { get; set; }
    public int? MaxUses { get; set; }
    public int CurrentUses { get; set; }
    public bool IsActiveFlag { get; set; } = true;
    public bool IsCurrentlyActive => IsActiveFlag && DateTime.UtcNow >= ValidFrom.ToUniversalTime() && DateTime.UtcNow <= ValidUntil.ToUniversalTime() && (!MaxUses.HasValue || CurrentUses < MaxUses.Value);
}

public class CartLine
{
    public int MenuItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public string SpecialInstructions { get; set; } = string.Empty;
    public decimal LineTotal => Math.Round(UnitPrice * Quantity, 2);
}

public class AuditEntry
{
    public long Id { get; set; }
    public string Entity { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public string BeforeJson { get; set; } = string.Empty;
    public string AfterJson { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
