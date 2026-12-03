using System.Data;
using System.Globalization;

namespace RestaurantPOS;

public static class LocaleService
{
    private static CultureInfo _culture = CultureInfo.GetCultureInfo("en-US");

    public static string ShopName { get; private set; } = "RestaurantPOS";
    public static string TaxId { get; private set; } = string.Empty;
    public static string Address { get; private set; } = string.Empty;
    public static string Phone { get; private set; } = string.Empty;
    public static string LocaleCode { get; private set; } = "en-US";
    public static string CurrencySymbol { get; private set; } = "$";
    public static string CurrencyCode { get; private set; } = "USD";
    public static decimal TaxRate { get; private set; } = 0.08m;
    public static string ReceiptFooter { get; private set; } = "Thank you for dining with us!";
    public static IReadOnlyList<string> PaymentMethods { get; private set; } = PaymentMethodsDefaults.Defaults;

    public static string TaxLabel => "Tax " + (TaxRate * 100m).ToString("0.##", _culture) + "%";
    public static string Money(decimal value) => CurrencySymbol + value.ToString("N2", _culture);
    public static string Money0(decimal value) => CurrencySymbol + value.ToString("N0", _culture);
    public static string FormatDate(DateTime value) => value.ToString("dd MMM yyyy", _culture);
    public static string FormatDateTime(DateTime value) => value.ToString("dd MMM yyyy HH:mm", _culture);
    public static string FormatTime(DateTime value) => value.ToString("HH:mm:ss", _culture);

    public static void Reload()
    {
        try
        {
            DataTable table = Database.Query("SELECT Key, Value FROM Settings");
            foreach (DataRow row in table.Rows)
                Apply(Convert.ToString(row["Key"]) ?? string.Empty, Convert.ToString(row["Value"]) ?? string.Empty);
        }
        catch
        {
            // Defaults keep the app usable before settings exist.
        }
    }

    public static void SaveSettings(IEnumerable<KeyValuePair<string, string>> settings)
    {
        foreach (KeyValuePair<string, string> setting in settings)
        {
            Database.Execute(@"INSERT INTO Settings(Key, Value) VALUES(@k, @v)
                               ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value", command =>
            {
                command.Parameters.AddWithValue("@k", setting.Key);
                command.Parameters.AddWithValue("@v", setting.Value ?? string.Empty);
            });
        }
        Reload();
    }

    public static void Apply(string key, string value)
    {
        switch (key)
        {
            case "ShopName": if (!string.IsNullOrWhiteSpace(value)) ShopName = value.Trim(); break;
            case "TaxId": TaxId = value?.Trim() ?? string.Empty; break;
            case "Address": Address = value?.Trim() ?? string.Empty; break;
            case "Phone": Phone = value?.Trim() ?? string.Empty; break;
            case "Locale":
            case "Culture":
                if (!string.IsNullOrWhiteSpace(value))
                {
                    LocaleCode = value.Trim();
                    try { _culture = CultureInfo.GetCultureInfo(LocaleCode); } catch { _culture = CultureInfo.GetCultureInfo("en-US"); }
                }
                break;
            case "CurrencySymbol": if (!string.IsNullOrWhiteSpace(value)) CurrencySymbol = value.Trim(); break;
            case "CurrencyCode": if (!string.IsNullOrWhiteSpace(value)) CurrencyCode = value.Trim().ToUpperInvariant(); break;
            case "TaxRate":
                if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal rate) && rate >= 0 && rate < 1)
                    TaxRate = rate;
                break;
            case "ReceiptFooter": if (!string.IsNullOrWhiteSpace(value)) ReceiptFooter = value.Trim(); break;
            case "PaymentMethods":
                List<string> methods = new();
                foreach (string part in (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!methods.Contains(part, StringComparer.OrdinalIgnoreCase)) methods.Add(part);
                }
                if (methods.Count > 0) PaymentMethods = methods;
                break;
        }
    }
}

internal static class PaymentMethodsDefaults
{
    public static readonly string[] Defaults = { "Cash", "Credit Card", "Debit Card", "Mobile Money" };
}
