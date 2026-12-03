namespace RestaurantPOS;

public sealed class InventoryForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };
    private readonly TextBox _search = Theme.SearchBox("Search inventory...");
    private readonly TextBox _name = new() { Width = 160 };
    private readonly TextBox _unit = new() { Width = 100, Text = "pieces" };
    private readonly NumericUpDown _qty = new() { Maximum = 1000000, Width = 90 };
    private readonly NumericUpDown _threshold = new() { Maximum = 100000, Width = 90, Value = 10 };
    private readonly NumericUpDown _cost = new() { DecimalPlaces = 2, Maximum = 100000, Width = 100 };
    private readonly TextBox _supplier = new() { Width = 150 };
    private readonly NumericUpDown _restockQty = new() { Minimum = 1, Maximum = 100000, Value = 1, Width = 90 };
    private int _selectedId;

    public InventoryForm()
    {
        Text = "Inventory";
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => RefreshGrid();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel top = Theme.CardPanel(); top.Dock = DockStyle.Fill; top.Padding = new Padding(10);
        _search.Dock = DockStyle.Fill; _search.TextChanged += (_, _) => RefreshGrid();
        top.Controls.Add(_search);
        root.Controls.Add(top, 0, 0);

        Panel card = Theme.CardPanel(); card.Dock = DockStyle.Fill; card.Padding = new Padding(12);
        FlowLayoutPanel form = new() { Dock = DockStyle.Fill, AutoScroll = true };
        form.Controls.Add(Labeled("Name", _name));
        form.Controls.Add(Labeled("Unit", _unit));
        form.Controls.Add(Labeled("Qty", _qty));
        form.Controls.Add(Labeled("Low Stock", _threshold));
        form.Controls.Add(Labeled("Cost/Unit", _cost));
        form.Controls.Add(Labeled("Supplier", _supplier));
        form.Controls.Add(Labeled("Restock Qty", _restockQty));
        Button save = Theme.ActionButton("Save", "add", true); save.Margin = new Padding(8, 18, 8, 0); save.Click += (_, _) => SaveItem();
        Button restock = Theme.ActionButton("Restock", "restock", true); restock.Margin = new Padding(8, 18, 8, 0); restock.Click += (_, _) => Restock();
        Button clear = Theme.ActionButton("Clear", "edit"); clear.Margin = new Padding(8, 18, 8, 0); clear.Click += (_, _) => ClearForm();
        form.Controls.Add(save); form.Controls.Add(restock); form.Controls.Add(clear);
        card.Controls.Add(form);
        root.Controls.Add(card, 0, 1);

        Panel gridCard = Theme.CardPanel(); gridCard.Dock = DockStyle.Fill; gridCard.Padding = new Padding(12);
        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 160 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Qty", DataPropertyName = "Quantity", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unit", DataPropertyName = "Unit", Width = 80 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Low Stock", DataPropertyName = "LowStockThreshold", Width = 80 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cost/Unit", DataPropertyName = "CostPerUnit", Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Supplier", DataPropertyName = "SupplierName", Width = 140 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Description", DataPropertyName = "Description", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.SelectionChanged += (_, _) => LoadSelected();
        gridCard.Controls.Add(_grid);
        root.Controls.Add(gridCard, 0, 2);
        Controls.Add(root);
    }

    private static Control Labeled(string label, Control c)
    {
        Panel p = new() { Width = Math.Max(100, c.Width + 20), Height = 56, Margin = new Padding(4) };
        p.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 18, Font = Theme.SmallFont, ForeColor = Theme.Muted });
        c.Dock = DockStyle.Top; p.Controls.Add(c); return p;
    }

    private void RefreshGrid() => _grid.DataSource = Database.GetInventoryItems(_search.Text.Trim());

    private void LoadSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not InventoryItem i) return;
        _selectedId = i.Id; _name.Text = i.Name; _unit.Text = i.Unit; _qty.Value = Math.Clamp(i.Quantity, 0, 1000000);
        _threshold.Value = Math.Clamp(i.LowStockThreshold, 0, 100000); _cost.Value = Math.Clamp(i.CostPerUnit, 0, 100000); _supplier.Text = i.SupplierName;
    }

    private void ClearForm() { _selectedId = 0; _name.Clear(); _unit.Text = "pieces"; _qty.Value = 0; _threshold.Value = 10; _cost.Value = 0; _supplier.Clear(); _restockQty.Value = 1; _grid.ClearSelection(); }

    private void SaveItem()
    {
        if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Name is required."); return; }
        Database.SaveInventoryItem(new InventoryItem { Id = _selectedId, Name = _name.Text.Trim(), Unit = _unit.Text.Trim(), Quantity = (int)_qty.Value, LowStockThreshold = (int)_threshold.Value, CostPerUnit = _cost.Value, SupplierName = _supplier.Text.Trim() });
        ClearForm(); RefreshGrid();
    }

    private void Restock()
    {
        if (_selectedId == 0) { MessageBox.Show("Select an inventory item first."); return; }
        try
        {
            Database.RestockItem(_selectedId, (int)_restockQty.Value, _cost.Value, _supplier.Text.Trim(), "Manual restock", AppSession.DisplayName);
            RefreshGrid();
            MessageBox.Show("Restock recorded.", "Inventory", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show("Restock failed: " + ex.Message); }
    }
}
