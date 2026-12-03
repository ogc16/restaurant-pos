namespace RestaurantPOS;

public sealed class HelpForm : Form
{
    public HelpForm()
    {
        Text = "Help";
        BackColor = Theme.Background;
        BuildUi();
    }

    private void BuildUi()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(20);

        Label title = new() { Text = "RestaurantPOS Help", Font = Theme.HeadingFont, ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 36 };
        TextBox body = new()
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Paper,
            Font = Theme.BodyFont,
            Text = string.Join(Environment.NewLine, new[]
            {
                "Quick Guide",
                "",
                "1. Sign in with your staff PIN.",
                "2. Use Tables to manage seating availability.",
                "3. Use Menu to add or update menu items and categories.",
                "4. Use New Order / POS to create orders for a table, add items, and take payments.",
                "5. Use Orders to track status (Pending -> Confirmed -> Preparing -> Ready -> Served -> Completed).",
                "6. Use Inventory to track stock and record restocks.",
                "7. Use Customers to manage customer profiles and loyalty points.",
                "8. Use Reports for daily/weekly/monthly sales summaries (Admin/Cashier).",
                "9. Use Staff to manage users and roles (Admin only).",
                "",
                "Default accounts: admin/1234, cashier/1111, waiter/2222"
            })
        };
        card.Controls.Add(body);
        card.Controls.Add(title);
        Controls.Add(card);
    }
}
