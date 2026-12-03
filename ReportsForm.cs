using System.Data;

namespace RestaurantPOS;

public sealed class ReportsForm : Form
{
    private readonly ComboBox _period = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly Label _totalSales = Stat();
    private readonly Label _orderCount = Stat();
    private readonly Label _avgOrder = Stat();
    private readonly DataGridView _topItems = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };

    public ReportsForm()
    {
        Text = "Reports";
        BackColor = Theme.Background;
        _period.Items.AddRange(new object[] { "Today", "Last 7 Days", "Last 30 Days" });
        _period.SelectedIndex = 0;
        _period.SelectedIndexChanged += (_, _) => RefreshReport();
        BuildUi();
        Load += (_, _) => RefreshReport();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel top = Theme.CardPanel(); top.Dock = DockStyle.Fill; top.Padding = new Padding(10);
        FlowLayoutPanel bar = new() { Dock = DockStyle.Fill };
        bar.Controls.Add(new Label { Text = "Period:", AutoSize = true, Margin = new Padding(0, 8, 8, 0), ForeColor = Theme.Muted });
        bar.Controls.Add(_period);
        Button refresh = Theme.ActionButton("Refresh", "report"); refresh.Margin = new Padding(8, 0, 0, 0); refresh.Click += (_, _) => RefreshReport();
        bar.Controls.Add(refresh);
        top.Controls.Add(bar);
        root.Controls.Add(top, 0, 0);

        TableLayoutPanel cards = new() { Dock = DockStyle.Fill, ColumnCount = 3 };
        for (int i = 0; i < 3; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        cards.Controls.Add(Card("Total Sales", _totalSales), 0, 0);
        cards.Controls.Add(Card("Orders", _orderCount), 1, 0);
        cards.Controls.Add(Card("Average Order", _avgOrder), 2, 0);
        root.Controls.Add(cards, 0, 1);

        Panel gridCard = Theme.CardPanel(); gridCard.Dock = DockStyle.Fill; gridCard.Padding = new Padding(12);
        Label t = new() { Text = "Top Selling Items", Font = Theme.HeadingFont, ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 32 };
        Theme.StyleGrid(_topItems);
        _topItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Item", DataPropertyName = "ItemName", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _topItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Qty Sold", DataPropertyName = "Qty", Width = 100 });
        _topItems.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Revenue", DataPropertyName = "Revenue", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        gridCard.Controls.Add(_topItems); gridCard.Controls.Add(t);
        root.Controls.Add(gridCard, 0, 2);
        Controls.Add(root);
    }

    private static Label Stat() => new() { Text = "-", Font = Theme.Sans(20F, FontStyle.Bold), ForeColor = Theme.Ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private static Panel Card(string title, Label value)
    {
        Panel c = Theme.CardPanel(); c.Dock = DockStyle.Fill; c.Margin = new Padding(0, 0, 10, 0); c.Padding = new Padding(14);
        c.Controls.Add(value);
        c.Controls.Add(new Label { Text = title.ToUpperInvariant(), Font = Theme.SectionFont, ForeColor = Theme.Muted, Dock = DockStyle.Top, Height = 22 });
        return c;
    }

    private void RefreshReport()
    {
        int days = _period.SelectedIndex switch { 1 => 7, 2 => 30, _ => 1 };
        DateTime from = DateTime.Today.AddDays(-(days - 1));
        string fromStr = from.ToString("yyyy-MM-dd");

        DataTable summary = Database.Query(@"SELECT IFNULL(SUM(Total),0) AS Sales, COUNT(*) AS Cnt
                                             FROM Orders WHERE date(CreatedAt)>=@f AND Status NOT IN ('Cancelled')",
            c => c.Parameters.AddWithValue("@f", fromStr));
        decimal sales = summary.Rows.Count > 0 ? Convert.ToDecimal(summary.Rows[0]["Sales"]) : 0m;
        int cnt = summary.Rows.Count > 0 ? Convert.ToInt32(summary.Rows[0]["Cnt"]) : 0;
        _totalSales.Text = LocaleService.Money(sales);
        _orderCount.Text = cnt.ToString();
        _avgOrder.Text = LocaleService.Money(cnt == 0 ? 0m : sales / cnt);

        DataTable top = Database.Query(@"SELECT oi.ItemName, SUM(oi.Quantity) AS Qty, SUM(oi.LineTotal) AS Revenue
                                         FROM OrderItems oi
                                         JOIN Orders o ON o.Id = oi.OrderId
                                         WHERE date(o.CreatedAt)>=@f AND o.Status NOT IN ('Cancelled') AND oi.IsVoided=0
                                         GROUP BY oi.ItemName
                                         ORDER BY Qty DESC LIMIT 10",
            c => c.Parameters.AddWithValue("@f", fromStr));
        _topItems.DataSource = top;
    }
}
