namespace RestaurantPOS;

public sealed class StaffForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };
    private readonly TextBox _username = new() { Width = 140 };
    private readonly TextBox _display = new() { Width = 160 };
    private readonly TextBox _pin = new() { Width = 100, UseSystemPasswordChar = true };
    private readonly ComboBox _role = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };

    public StaffForm()
    {
        Text = "Staff";
        BackColor = Theme.Background;
        _role.Items.AddRange(new object[] { "Admin", "Cashier", "Waiter" });
        _role.SelectedIndex = 1;
        BuildUi();
        Load += (_, _) => RefreshGrid();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel card = Theme.CardPanel(); card.Dock = DockStyle.Fill; card.Padding = new Padding(12);
        FlowLayoutPanel form = new() { Dock = DockStyle.Fill, AutoScroll = true };
        form.Controls.Add(Labeled("Username", _username));
        form.Controls.Add(Labeled("Display Name", _display));
        form.Controls.Add(Labeled("PIN", _pin));
        form.Controls.Add(Labeled("Role", _role));
        Button add = Theme.ActionButton("Add User", "add", true); add.Margin = new Padding(8, 18, 8, 0); add.Click += (_, _) => AddUser();
        Button toggle = Theme.ActionButton("Activate/Deactivate", "edit"); toggle.Margin = new Padding(8, 18, 8, 0); toggle.Click += (_, _) => ToggleActive();
        form.Controls.Add(add); form.Controls.Add(toggle);
        card.Controls.Add(form);
        root.Controls.Add(card, 0, 0);

        Panel gridCard = Theme.CardPanel(); gridCard.Dock = DockStyle.Fill; gridCard.Padding = new Padding(12);
        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Username", DataPropertyName = "Username", Width = 140 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Display Name", DataPropertyName = "DisplayName", Width = 160 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Role", DataPropertyName = "Role", Width = 100 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Active", DataPropertyName = "IsActive", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Last Login", DataPropertyName = "LastLoginAt", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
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

    private void RefreshGrid() => _grid.DataSource = AuthService.GetUsers();

    private void AddUser()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_pin.Text)) { MessageBox.Show("Username and PIN are required."); return; }
            AuthService.CreateUser(_username.Text.Trim(), _display.Text.Trim(), _pin.Text, Convert.ToString(_role.SelectedItem) ?? "Cashier");
            _username.Clear(); _display.Clear(); _pin.Clear();
            RefreshGrid();
        }
        catch (Exception ex) { MessageBox.Show("Could not create user: " + ex.Message); }
    }

    private void ToggleActive()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserAccount u) return;
        if (u.Id == AppSession.UserId) { MessageBox.Show("You cannot deactivate your own account."); return; }
        AuthService.SetActive(u.Id, !u.IsActive);
        RefreshGrid();
    }
}
