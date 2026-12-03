namespace RestaurantPOS;

public sealed class PaymentResult
{
    public bool Success { get; set; }
    public string Provider { get; set; } = "Internal";
    public string TransactionId { get; set; } = string.Empty;
    public string ExternalRef { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public interface IPaymentProvider
{
    string Name { get; }
    PaymentResult Process(decimal amount, decimal tip, string method, string reference);
}

public sealed class InternalPaymentProvider : IPaymentProvider
{
    public string Name => "Internal";

    public PaymentResult Process(decimal amount, decimal tip, string method, string reference)
    {
        if (amount <= 0) return new PaymentResult { Success = false, Provider = Name, Error = "Amount must be greater than zero." };
        if (string.IsNullOrWhiteSpace(method)) return new PaymentResult { Success = false, Provider = Name, Error = "Payment method is required." };

        // Do not store sensitive card data; keep only non-sensitive reference.
        string safeRef = (reference ?? string.Empty).Trim();
        return new PaymentResult
        {
            Success = true,
            Provider = Name,
            TransactionId = "TXN-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
            ExternalRef = safeRef
        };
    }
}

public static class PaymentProviderFactory
{
    public static IPaymentProvider GetProvider(string method)
    {
        // Abstraction point for cash/card/mobile money/wallet providers.
        return method?.Trim().ToLowerInvariant() switch
        {
            "mobile money" => new InternalPaymentProvider(),
            "cash" => new InternalPaymentProvider(),
            "credit card" => new InternalPaymentProvider(),
            "debit card" => new InternalPaymentProvider(),
            _ => new InternalPaymentProvider()
        };
    }
}
