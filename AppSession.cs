namespace RestaurantPOS;

public static class AppSession
{
    public static int UserId { get; set; }
    public static string Username { get; set; } = "admin";
    public static string DisplayName { get; set; } = "Admin";
    public static string Role { get; set; } = "Admin";

    public static string CashierName
    {
        get => DisplayName;
        set
        {
            if (!string.IsNullOrWhiteSpace(value)) DisplayName = value.Trim();
        }
    }

    public static bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);

    public static void SignIn(UserAccount user)
    {
        if (user == null) return;
        UserId = user.Id;
        Username = user.Username;
        DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Username : user.DisplayName;
        Role = string.IsNullOrWhiteSpace(user.Role) ? "Cashier" : user.Role;
    }

    public static void Reset()
    {
        UserId = 0;
        Username = string.Empty;
        DisplayName = "Guest";
        Role = "Cashier";
    }
}
