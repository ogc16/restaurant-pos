using System.Data;

namespace RestaurantPOS;

public sealed class DashboardForm : Form
{
    private readonly Label _salesToday = StatValue();
    private readonly Label _ordersToday = StatValue();
    private readonly Label _openOrders = StatValue();
    private readonly Label _lowStock = StatValue();
    private readonly DataGridView _recentOrders = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false };

    public DashboardForm()
    {
        Text = "Dashboard";
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => RefreshData();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Background };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        TableLayoutPanel cards = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 0, 0, 10) };
        for (int i = 0; i < 4; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        cards.Controls.Add(StatCard("Sales Today", _salesToday, Theme.Success), 0, 0);
        cards.Controls.Add(StatCard("Orders Today", _ordersToday, Theme.Primary), 1, 0);
        cards.Controls.Add(StatCard("Open Orders", _openOrders, Theme.Warning), 2, 0);
        cards.Controls.Add(StatCard("Low Stock Items", _lowStock, Theme.Danger), 3, 0);
        root.Controls.Add(cards, 0, 0);

        Panel panel = Theme.CardPanel();
        panel.Dock = DockStyle.Fill;
        panel.Padding = new Padding(16);
        Label title = new() { Text = "Recent Orders", Font = Theme.HeadingFont, ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 34 };
        Theme.StyleGrid(_recentOrders);
        _recentOrders.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Order", DataPropertyName = "OrderNo", Width = 150 });
        _recentOrders.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Table", DataPropertyName = "TableNumber", Width = 90 });
        _recentOrders.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", Width = 120 });
        _recentOrders.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "Total", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _recentOrders.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Created", DataPropertyName = "CreatedAt", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        panel.Controls.Add(_recentOrders);
        panel.Controls.Add(title);
        root.Controls.Add(panel, 0, 1);
        Controls.Add(root);
    }

    private static Label StatValue() => new() { Text = "-", Font = Theme.Sans(20F, FontStyle.Bold), ForeColor = Theme.Ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

    private static Panel StatCard(string caption, Label value, Color accent)
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 10, 0);
        card.Padding = new Padding(14);
        Panel bar = new() { Dock = DockStyle.Left, Width = 4, BackColor = accent };
        Label cap = new() { Text = caption.ToUpperInvariant(), Font = Theme.SectionFont, ForeColor = Theme.Muted, Dock = DockStyle.Top, Height = 22 };
        value.Dock = DockStyle.Fill;
        card.Controls.Add(value);
        card.Controls.Add(cap);
        card.Controls.Add(bar);
        return card;
    }

    private void RefreshData()
    {
        try
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            object sales = Database.Scalar("SELECT IFNULL(SUM(Total),0) FROM Orders WHERE date(CreatedAt)=@d AND Status NOT IN ('Cancelled')", c => c.Parameters.AddWithValue("@d", today));
            object orders = Database.Scalar("SELECT COUNT(*) FROM Orders WHERE date(CreatedAt)=@d", c => c.Parameters.AddWithValue("@d", today));
            object open = Database.Scalar("SELECT COUNT(*) FROM Orders WHERE Status NOT IN ('Completed','Cancelled')");
            object low = Database.Scalar("SELECT COUNT(*) FROM InventoryItems WHERE Quantity <= LowStockThreshold");

            _salesToday.Text = LocaleService.Money(Convert.ToDecimal(sales ?? 0m));
            _ordersToday.Text = Convert.ToString(orders ?? 0);
            _openOrders.Text = Convert.ToString(open ?? 0);
            _lowStock.Text = Convert.ToString(low ?? 0);

            DataTable dt = Database.Query(@"SELECT OrderNo, TableNumber, Status, Total, CreatedAt FROM (
                                                SELECT o.OrderNo, t.TableNumber, o.Status, o.Total, o.CreatedAt
                                                FROM Orders o JOIN DiningTables t ON t.Id=o.TableId
                                                ORDER BY o.CreatedAt DESC LIMIT 12) x");
            _recentOrders.DataSource = dt;
        }
        catch (Exception ex)
        {
            _statusSafe(ex.Message);
        }
    }

    private void _statusSafe(string msg)
    {
        if (MainForm.Current != null) { /* ignore */ }
        System.Diagnostics.Debug.WriteLine(msg);
    }
}
