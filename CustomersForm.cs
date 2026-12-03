namespace RestaurantPOS;

public sealed class CustomersForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };
    private readonly TextBox _search = Theme.SearchBox("Search customers...");
    private readonly TextBox _name = new() { Width = 180 };
    private readonly TextBox _phone = new() { Width = 140 };
    private readonly TextBox _email = new() { Width = 200 };
    private readonly NumericUpDown _points = new() { Maximum = 1000000, Width = 100 };
    private readonly TextBox _notes = new() { Width = 260 };
    private int _selectedId;

    public CustomersForm()
    {
        Text = "Customers";
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => RefreshGrid();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel top = Theme.CardPanel(); top.Dock = DockStyle.Fill; top.Padding = new Padding(10);
        _search.Dock = DockStyle.Fill;
        _search.TextChanged += (_, _) => RefreshGrid();
        top.Controls.Add(_search);
        root.Controls.Add(top, 0, 0);

        Panel card = Theme.CardPanel(); card.Dock = DockStyle.Fill; card.Padding = new Padding(12);
        FlowLayoutPanel form = new() { Dock = DockStyle.Fill, AutoScroll = true };
        form.Controls.Add(Labeled("Full Name", _name));
        form.Controls.Add(Labeled("Phone", _phone));
        form.Controls.Add(Labeled("Email", _email));
        form.Controls.Add(Labeled("Loyalty Points", _points));
        form.Controls.Add(Labeled("Notes", _notes));
        Button save = Theme.ActionButton("Save", "add", true); save.Margin = new Padding(8, 18, 8, 0); save.Click += (_, _) => SaveCustomer();
        Button clear = Theme.ActionButton("Clear", "edit"); clear.Margin = new Padding(8, 18, 8, 0); clear.Click += (_, _) => ClearForm();
        Button del = Theme.ActionButton("Delete", "delete"); del.Margin = new Padding(8, 18, 8, 0); del.Click += (_, _) => DeleteCustomer();
        form.Controls.Add(save); form.Controls.Add(clear); form.Controls.Add(del);
        card.Controls.Add(form);
        root.Controls.Add(card, 0, 1);

        Panel gridCard = Theme.CardPanel(); gridCard.Dock = DockStyle.Fill; gridCard.Padding = new Padding(12);
        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "FullName", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Phone", DataPropertyName = "Phone", Width = 130 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Email", DataPropertyName = "Email", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Points", DataPropertyName = "LoyaltyPoints", Width = 80 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total Spend", DataPropertyName = "TotalSpend", Width = 110, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Notes", DataPropertyName = "PreferredNotes", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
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

    private void RefreshGrid() => _grid.DataSource = Database.GetCustomers(_search.Text.Trim());

    private void LoadSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Customer c) return;
        _selectedId = c.Id; _name.Text = c.FullName; _phone.Text = c.Phone; _email.Text = c.Email; _points.Value = Math.Clamp(c.LoyaltyPoints, 0, 1000000); _notes.Text = c.PreferredNotes;
    }

    private void ClearForm() { _selectedId = 0; _name.Clear(); _phone.Clear(); _email.Clear(); _points.Value = 0; _notes.Clear(); _grid.ClearSelection(); }

    private void SaveCustomer()
    {
        if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Customer name is required."); return; }
        Database.SaveCustomer(new Customer { Id = _selectedId, FullName = _name.Text.Trim(), Phone = _phone.Text.Trim(), Email = _email.Text.Trim(), LoyaltyPoints = (int)_points.Value, PreferredNotes = _notes.Text.Trim() });
        ClearForm(); RefreshGrid();
    }

    private void DeleteCustomer()
    {
        if (_selectedId == 0) return;
        if (MessageBox.Show("Delete selected customer?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { Database.DeleteCustomer(_selectedId); ClearForm(); RefreshGrid(); }
        catch (Exception ex) { MessageBox.Show("Could not delete customer: " + ex.Message); }
    }
}
