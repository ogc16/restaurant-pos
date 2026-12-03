using System.Data;

namespace RestaurantPOS;

public sealed class OrdersForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };
    private readonly ComboBox _statusFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly TextBox _search = Theme.SearchBox("Search order/table/customer...");
    private readonly DataGridView _items = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };

    public OrdersForm()
    {
        Text = "Orders";
        BackColor = Theme.Background;
        _statusFilter.Items.AddRange(new object[] { "All", "Pending", "Confirmed", "Preparing", "Ready", "Served", "Completed", "Cancelled" });
        _statusFilter.SelectedIndex = 0;
        _statusFilter.SelectedIndexChanged += (_, _) => RefreshGrid();
        _search.TextChanged += (_, _) => RefreshGrid();
        BuildUi();
        Load += (_, _) => RefreshGrid();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

        Panel top = Theme.CardPanel(); top.Dock = DockStyle.Fill; top.Padding = new Padding(10);
        FlowLayoutPanel bar = new() { Dock = DockStyle.Fill };
        bar.Controls.Add(new Label { Text = "Status:", AutoSize = true, Margin = new Padding(0, 8, 8, 0), ForeColor = Theme.Muted });
        bar.Controls.Add(_statusFilter);
        _search.Width = 280; _search.Margin = new Padding(10, 2, 0, 0);
        bar.Controls.Add(_search);
        Button refresh = Theme.ActionButton("Refresh", "report"); refresh.Margin = new Padding(8, 0, 0, 0); refresh.Click += (_, _) => RefreshGrid();
        Button next = Theme.ActionButton("Advance Status", "edit", true); next.Margin = new Padding(8, 0, 0, 0); next.Click += (_, _) => AdvanceStatus();
        Button cancel = Theme.ActionButton("Cancel", "delete"); cancel.Margin = new Padding(8, 0, 0, 0); cancel.Click += (_, _) => CancelOrder();
        bar.Controls.Add(refresh); bar.Controls.Add(next); bar.Controls.Add(cancel);
        top.Controls.Add(bar);
        root.Controls.Add(top, 0, 0);

        Panel gridCard = Theme.CardPanel(); gridCard.Dock = DockStyle.Fill; gridCard.Padding = new Padding(12);
        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Order", DataPropertyName = "OrderNo", Width = 150 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Table", DataPropertyName = "TableNumber", Width = 80 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Waiter", DataPropertyName = "Waiter", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", Width = 110 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "Total", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Created", DataPropertyName = "CreatedAt", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.SelectionChanged += (_, _) => LoadItems();
        gridCard.Controls.Add(_grid);
        root.Controls.Add(gridCard, 0, 1);

        Panel itemsCard = Theme.CardPanel(); itemsCard.Dock = DockStyle.Fill; itemsCard.Padding = new Padding(12);
        Label t = new() { Text = "Order Items", Font = Theme.HeadingFont, ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 30 };
        Theme.StyleGrid(_items);
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Item", DataPropertyName = "ItemName", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Qty", DataPropertyName = "Quantity", Width = 60 });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unit", DataPropertyName = "UnitPrice", Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _items.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "LineTotal", Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _items.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Voided", DataPropertyName = "IsVoided", Width = 60 });
        itemsCard.Controls.Add(_items); itemsCard.Controls.Add(t);
        root.Controls.Add(itemsCard, 0, 2);
        Controls.Add(root);
    }

    private void RefreshGrid()
    {
        string status = Convert.ToString(_statusFilter.SelectedItem) ?? "All";
        if (status == "All") status = "";
        _grid.DataSource = Database.GetOrders(status, _search.Text.Trim());
        LoadItems();
    }

    private void LoadItems()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Order o) { _items.DataSource = null; return; }
        _items.DataSource = Database.GetOrderItems(o.Id);
    }

    private Order SelectedOrder() => _grid.CurrentRow?.DataBoundItem as Order;

    private void AdvanceStatus()
    {
        Order o = SelectedOrder();
        if (o == null) return;
        string next = o.Status switch
        {
            "Pending" => "Confirmed",
            "Confirmed" => "Preparing",
            "Preparing" => "Ready",
            "Ready" => "Served",
            "Served" => "Completed",
            _ => null
        };
        if (next == null) { MessageBox.Show("Order cannot be advanced from status: " + o.Status); return; }
        try
        {
            if (next == "Completed") OrderService.CompleteOrderWithInventoryDeduction(o.Id);
            else OrderService.UpdateStatus(o.Id, next);
            RefreshGrid();
        }
        catch (Exception ex) { MessageBox.Show("Could not update status: " + ex.Message); }
    }

    private void CancelOrder()
    {
        Order o = SelectedOrder();
        if (o == null) return;
        if (o.Status is "Completed" or "Cancelled") { MessageBox.Show("Order cannot be cancelled."); return; }
        if (MessageBox.Show($"Cancel {o.OrderNo}?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { OrderService.UpdateStatus(o.Id, "Cancelled"); RefreshGrid(); }
        catch (Exception ex) { MessageBox.Show("Could not cancel: " + ex.Message); }
    }
}
