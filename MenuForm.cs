namespace RestaurantPOS;

public sealed class MenuForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };
    private readonly TextBox _name = new() { Width = 180 };
    private readonly TextBox _desc = new() { Width = 260 };
    private readonly ComboBox _category = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly NumericUpDown _price = new() { DecimalPlaces = 2, Maximum = 100000, Width = 100 };
    private readonly NumericUpDown _cost = new() { DecimalPlaces = 2, Maximum = 100000, Width = 100 };
    private readonly NumericUpDown _prep = new() { Maximum = 600, Width = 80 };
    private readonly CheckBox _available = new() { Text = "Available", Checked = true, AutoSize = true, Margin = new Padding(8, 22, 8, 0) };
    private readonly CheckBox _special = new() { Text = "Daily Special", AutoSize = true, Margin = new Padding(8, 22, 8, 0) };
    private int _selectedId;

    public MenuForm()
    {
        Text = "Menu";
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => { LoadCategories(); RefreshGrid(); };
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel card = Theme.CardPanel(); card.Dock = DockStyle.Fill; card.Padding = new Padding(12);
        FlowLayoutPanel form = new() { Dock = DockStyle.Fill, AutoScroll = true };
        form.Controls.Add(Labeled("Name", _name));
        form.Controls.Add(Labeled("Description", _desc));
        form.Controls.Add(Labeled("Category", _category));
        form.Controls.Add(Labeled("Price", _price));
        form.Controls.Add(Labeled("Cost", _cost));
        form.Controls.Add(Labeled("Prep (min)", _prep));
        form.Controls.Add(_available);
        form.Controls.Add(_special);
        Button save = Theme.ActionButton("Save", "add", true); save.Margin = new Padding(8, 18, 8, 0); save.Click += (_, _) => SaveItem();
        Button clear = Theme.ActionButton("Clear", "edit"); clear.Margin = new Padding(8, 18, 8, 0); clear.Click += (_, _) => ClearForm();
        Button del = Theme.ActionButton("Delete", "delete"); del.Margin = new Padding(8, 18, 8, 0); del.Click += (_, _) => DeleteItem();
        form.Controls.Add(save); form.Controls.Add(clear); form.Controls.Add(del);
        card.Controls.Add(form);
        root.Controls.Add(card, 0, 0);

        Panel gridCard = Theme.CardPanel(); gridCard.Dock = DockStyle.Fill; gridCard.Padding = new Padding(12);
        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Category", DataPropertyName = "CategoryName", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Price", DataPropertyName = "Price", Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Available", DataPropertyName = "IsAvailable", Width = 80 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Special", DataPropertyName = "IsDailySpecial", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Description", DataPropertyName = "Description", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.SelectionChanged += (_, _) => LoadSelected();
        gridCard.Controls.Add(_grid);
        root.Controls.Add(gridCard, 0, 1);
        Controls.Add(root);
    }

    private static Control Labeled(string label, Control c)
    {
        Panel p = new() { Width = Math.Max(100, c.Width + 20), Height = 56, Margin = new Padding(4) };
        p.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 18, Font = Theme.SmallFont, ForeColor = Theme.Muted });
        c.Dock = DockStyle.Top; p.Controls.Add(c); return p;
    }

    private void LoadCategories()
    {
        _category.DataSource = Database.GetCategories();
        _category.DisplayMember = "Name";
        _category.ValueMember = "Id";
    }

    private void RefreshGrid() => _grid.DataSource = Database.GetMenuItems();

    private void LoadSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MenuItem m) return;
        _selectedId = m.Id;
        _name.Text = m.Name; _desc.Text = m.Description; _category.SelectedValue = m.CategoryId;
        _price.Value = Math.Clamp(m.Price, 0, 100000); _cost.Value = Math.Clamp(m.Cost, 0, 100000);
        _prep.Value = Math.Clamp(m.PrepTimeMinutes, 0, 600);
        _available.Checked = m.IsAvailable; _special.Checked = m.IsDailySpecial;
    }

    private void ClearForm()
    {
        _selectedId = 0; _name.Clear(); _desc.Clear(); _price.Value = 0; _cost.Value = 0; _prep.Value = 0;
        _available.Checked = true; _special.Checked = false; if (_category.Items.Count > 0) _category.SelectedIndex = 0;
        _grid.ClearSelection();
    }

    private void SaveItem()
    {
        if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Name is required."); return; }
        if (_category.SelectedValue is not int catId) { MessageBox.Show("Category is required."); return; }
        Database.SaveMenuItem(new MenuItem
        {
            Id = _selectedId, Name = _name.Text.Trim(), Description = _desc.Text.Trim(), CategoryId = catId,
            Price = _price.Value, Cost = _cost.Value, PrepTimeMinutes = (int)_prep.Value,
            IsAvailable = _available.Checked, IsDailySpecial = _special.Checked
        });
        ClearForm(); RefreshGrid();
    }

    private void DeleteItem()
    {
        if (_selectedId == 0) return;
        if (MessageBox.Show("Delete selected menu item?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { Database.DeleteMenuItem(_selectedId); ClearForm(); RefreshGrid(); }
        catch (Exception ex) { MessageBox.Show("Could not delete item: " + ex.Message); }
    }
}
