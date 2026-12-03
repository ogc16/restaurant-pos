using System.Data;

namespace RestaurantPOS;

public sealed class TablesForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };
    private readonly TextBox _number = new() { Width = 120 };
    private readonly NumericUpDown _capacity = new() { Minimum = 1, Maximum = 50, Value = 4, Width = 80 };
    private readonly NumericUpDown _seats = new() { Minimum = 1, Maximum = 50, Value = 4, Width = 80 };
    private readonly TextBox _section = new() { Width = 140, Text = "Indoor" };
    private readonly ComboBox _status = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };

    public TablesForm()
    {
        Text = "Tables";
        BackColor = Theme.Background;
        _status.Items.AddRange(new object[] { "Available", "Occupied", "Reserved", "OutOfService" });
        _status.SelectedIndex = 0;
        BuildUi();
        Load += (_, _) => RefreshGrid();
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(12);
        FlowLayoutPanel form = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = true, AutoScroll = true };
        form.Controls.Add(Labeled("Table No", _number));
        form.Controls.Add(Labeled("Capacity", _capacity));
        form.Controls.Add(Labeled("Seats", _seats));
        form.Controls.Add(Labeled("Section", _section));
        form.Controls.Add(Labeled("Status", _status));
        Button add = Theme.ActionButton("Add / Update", "add", true);
        add.Margin = new Padding(8, 18, 8, 0);
        add.Click += (_, _) => Save();
        Button clear = Theme.ActionButton("Clear", "edit");
        clear.Margin = new Padding(8, 18, 8, 0);
        clear.Click += (_, _) => ClearForm();
        form.Controls.Add(add); form.Controls.Add(clear);
        card.Controls.Add(form);
        root.Controls.Add(card, 0, 0);

        Panel gridCard = Theme.CardPanel();
        gridCard.Dock = DockStyle.Fill;
        gridCard.Padding = new Padding(12);
        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 60 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Table", DataPropertyName = "TableNumber", Width = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Capacity", DataPropertyName = "Capacity", Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Seats", DataPropertyName = "Seats", Width = 80 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Section", DataPropertyName = "Section", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.SelectionChanged += (_, _) => LoadSelected();
        gridCard.Controls.Add(_grid);
        root.Controls.Add(gridCard, 0, 1);
        Controls.Add(root);
    }

    private static Control Labeled(string label, Control c)
    {
        Panel p = new() { Width = Math.Max(100, c.Width + 20), Height = 56, Margin = new Padding(4) };
        p.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 18, Font = Theme.SmallFont, ForeColor = Theme.Muted });
        c.Dock = DockStyle.Top;
        p.Controls.Add(c);
        return p;
    }

    private int _selectedId;
    private void RefreshGrid() => _grid.DataSource = Database.GetTables();

    private void LoadSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DiningTable t) return;
        _selectedId = t.Id;
        _number.Text = t.TableNumber;
        _capacity.Value = Math.Clamp(t.Capacity, 1, 50);
        _seats.Value = Math.Clamp(t.Seats, 1, 50);
        _section.Text = t.Section;
        _status.SelectedItem = t.Status;
    }

    private void ClearForm() { _selectedId = 0; _number.Clear(); _capacity.Value = 4; _seats.Value = 4; _section.Text = "Indoor"; _status.SelectedIndex = 0; _grid.ClearSelection(); }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_number.Text)) { MessageBox.Show("Table number is required."); return; }
        Database.SaveTable(new DiningTable { Id = _selectedId, TableNumber = _number.Text.Trim(), Capacity = (int)_capacity.Value, Seats = (int)_seats.Value, Section = _section.Text.Trim(), Status = Convert.ToString(_status.SelectedItem) ?? "Available" });
        ClearForm();
        RefreshGrid();
    }
}
