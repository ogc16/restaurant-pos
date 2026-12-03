using Xunit;

namespace RestaurantPOS.Tests;

public class OrderServiceTests
{
    [Fact]
    public void CalculateTotals_NoDiscount_ComputesTaxAndTotal()
    {
        var oldRate = LocaleService.TaxRate;
        try
        {
            LocaleService.Apply("TaxRate", "0.10");
            var lines = new List<CartLine>
            {
                new() { MenuItemId = 1, ItemName = "Burger", UnitPrice = 10.00m, Quantity = 2 },
                new() { MenuItemId = 2, ItemName = "Fries", UnitPrice = 5.00m, Quantity = 1 }
            };

            OrderTotals totals = OrderService.CalculateTotals(lines, 0m);

            Assert.Equal(25.00m, totals.SubTotal);
            Assert.Equal(0.00m, totals.Discount);
            Assert.Equal(2.50m, totals.Tax);
            Assert.Equal(27.50m, totals.Total);
        }
        finally
        {
            LocaleService.Apply("TaxRate", oldRate.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void CalculateTotals_DiscountClampedToSubtotal()
    {
        var oldRate = LocaleService.TaxRate;
        try
        {
            LocaleService.Apply("TaxRate", "0.10");
            var lines = new List<CartLine> { new() { MenuItemId = 1, ItemName = "Tea", UnitPrice = 4.00m, Quantity = 1 } };

            OrderTotals totals = OrderService.CalculateTotals(lines, 100m);

            Assert.Equal(4.00m, totals.SubTotal);
            Assert.Equal(4.00m, totals.Discount);
            Assert.Equal(0.00m, totals.Tax);
            Assert.Equal(0.00m, totals.Total);
        }
        finally
        {
            LocaleService.Apply("TaxRate", oldRate.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void CalculateTotals_RoundsValues()
    {
        var oldRate = LocaleService.TaxRate;
        try
        {
            LocaleService.Apply("TaxRate", "0.0825");
            var lines = new List<CartLine> { new() { MenuItemId = 1, ItemName = "Item", UnitPrice = 3.33m, Quantity = 3 } };

            OrderTotals totals = OrderService.CalculateTotals(lines, 0m);

            Assert.Equal(9.99m, totals.SubTotal);
            Assert.Equal(0.82m, totals.Tax);
            Assert.Equal(10.81m, totals.Total);
        }
        finally
        {
            LocaleService.Apply("TaxRate", oldRate.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
