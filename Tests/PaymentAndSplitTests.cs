using Xunit;

namespace RestaurantPOS.Tests;

public class PaymentAndSplitTests
{
    [Fact]
    public void InternalPaymentProvider_ValidPayment_ReturnsSuccess()
    {
        var provider = new InternalPaymentProvider();
        PaymentResult result = provider.Process(25.00m, 2.00m, "Cash", "");

        Assert.True(result.Success);
        Assert.Equal("Internal", result.Provider);
        Assert.StartsWith("TXN-", result.TransactionId);
    }

    [Fact]
    public void InternalPaymentProvider_InvalidAmount_Fails()
    {
        var provider = new InternalPaymentProvider();
        PaymentResult result = provider.Process(0m, 0m, "Cash", "");

        Assert.False(result.Success);
        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void SplitEvenly_DistributesRemainderCents()
    {
        var parts = OrderService.SplitEvenly(10.00m, 3);

        Assert.Equal(3, parts.Count);
        Assert.Equal(3.34m, parts[0]);
        Assert.Equal(3.33m, parts[1]);
        Assert.Equal(3.33m, parts[2]);
        Assert.Equal(10.00m, parts.Sum());
    }

    [Fact]
    public void SplitEvenly_SinglePart_ReturnsTotal()
    {
        var parts = OrderService.SplitEvenly(12.34m, 1);
        Assert.Single(parts);
        Assert.Equal(12.34m, parts[0]);
    }
}
