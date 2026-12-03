namespace RestaurantPOS;

public sealed class POSForm : Form
{
    private readonly ComboBox _tableSelect = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly ComboBox _customerSelect = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly TextBox _waiter = new() { Width = 160, Text = AppSession.DisplayName };
    private readonly NumericUpDown _seat = new() { Minimum = 1, Maximum = 50, Value = 1, Width = 80 };
    private readonly TextBox _notes = new() { Width = 320 };
    private readonly ComboBox _categoryFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly DataGridView _menuGrid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true };
    private readonly DataGridView _cartGrid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = false };
    private readonly Label _subtotalLbl = new() { Text = LocaleService.Money(0), Font = Theme.HeadingFont, AutoSize = true };
    private readonly Label _taxLbl = new() { Text = LocaleService.Money(0), Font = Theme.BodyFont, AutoSize = true };
    private readonly Label _totalLbl = new() { Text = LocaleService.Money(0), Font = Theme.TotalFont, AutoSize = true };
    private readonly NumericUpDown _discount = new() { DecimalPlaces = 2, Maximum = 100000, Width = 120, Value = 0 };

    private readonly List<CartLine> _cart = new();

    public POSForm()
    {
        Text = "New Order (POS)";
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => { LoadTables(); LoadCustomers(); LoadCategories(); RefreshMenu(); RefreshCart(); };
    }

    private void BuildUi()
    {
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

        // Left: order context + menu
        TableLayoutPanel left = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel ctx = Theme.CardPanel(); ctx.Dock = DockStyle.Fill; ctx.Padding = new Padding(12);
        FlowLayoutPanel ctxForm = new() { Dock = DockStyle.Fill, AutoScroll = true };
        ctxForm.Controls.Add(Labeled("Table", _tableSelect));
        ctxForm.Controls.Add(Labeled("Customer", _customerSelect));
        ctxForm.Controls.Add(Labeled("Waiter", _waiter));
        ctxForm.Controls.Add(Labeled("Seat #", _seat));
        ctxForm.Controls.Add(Labeled("Notes", _notes));
        ctx.Controls.Add(ctxForm);
        left.Controls.Add(ctx, 0, 0);

        Panel catBar = Theme.CardPanel(); catBar.Dock = DockStyle.Fill; catBar.Padding = new Padding(10);
        FlowLayoutPanel cf = new() { Dock = DockStyle.Fill };
        cf.Controls.Add(new Label { Text = "Category:", AutoSize = true, Margin = new Padding(0, 8, 8, 0), ForeColor = Theme.Muted });
        _categoryFilter.SelectedIndexChanged += (_, _) => RefreshMenu();
        cf.Controls.Add(_categoryFilter);
        Button refreshMenu = Theme.ActionButton("Refresh", "report"); refreshMenu.Click += (_, _) => RefreshMenu();
        cf.Controls.Add(refreshMenu);
        catBar.Controls.Add(cf);
        left.Controls.Add(catBar, 0, 1);

        Panel menuCard = Theme.CardPanel(); menuCard.Dock = DockStyle.Fill; menuCard.Padding = new Padding(12);
        Theme.StyleGrid(_menuGrid);
        _menuGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Item", DataPropertyName = "Name", Width = 200 });
        _menuGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Category", DataPropertyName = "CategoryName", Width = 120 });
        _menuGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Price", DataPropertyName = "Price", Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _menuGrid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Avail", DataPropertyName = "IsAvailable", Width = 60 });
        _menuGrid.CellDoubleClick += (_, _) => AddSelectedToCart();
        Button addToCart = Theme.ActionButton("Add to Cart", "add", true);
        addToCart.Dock = DockStyle.Bottom;
        addToCart.Click += (_, _) => AddSelectedToCart();
        menuCard.Controls.Add(_menuGrid);
        menuCard.Controls.Add(addToCart);
        left.Controls.Add(menuCard, 0, 2);

        root.Controls.Add(left, 0, 0);

        // Right: cart
        TableLayoutPanel right = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));

        Panel cartCard = Theme.CardPanel(); cartCard.Dock = DockStyle.Fill; cartCard.Padding = new Padding(12);
        Label cartTitle = new() { Text = "Cart", Font = Theme.HeadingFont, ForeColor = Theme.Ink, Dock = DockStyle.Top, Height = 30 };
        Theme.StyleGrid(_cartGrid);
        _cartGrid.AutoGenerateColumns = false;
        _cartGrid.ReadOnly = false;
        _cartGrid.AllowUserToAddRows = false;
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Item", DataPropertyName = "ItemName", ReadOnly = true, Width = 160 });
        var qtyCol = new DataGridViewTextBoxColumn { HeaderText = "Qty", DataPropertyName = "Quantity", Width = 60 };
        _cartGrid.Columns.Add(qtyCol);
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unit", DataPropertyName = "UnitPrice", ReadOnly = true, Width = 80, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _cartGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Line", DataPropertyName = "LineTotal", ReadOnly = true, Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _cartGrid.CellEndEdit += (_, _) => { RefreshCart(); };
        Button removeItem = Theme.ActionButton("Remove Selected", "delete");
        removeItem.Dock = DockStyle.Bottom;
        removeItem.Click += (_, _) => RemoveSelectedCartItem();
        cartCard.Controls.Add(_cartGrid); cartCard.Controls.Add(removeItem); cartCard.Controls.Add(cartTitle);
        right.Controls.Add(cartCard, 0, 0);

        Panel totalsCard = Theme.CardPanel(); totalsCard.Dock = DockStyle.Fill; totalsCard.Padding = new Padding(12);
        FlowLayoutPanel totalsFlow = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        totalsFlow.Controls.Add(MakeTotalRow("Subtotal", _subtotalLbl));
        FlowLayoutPanel discRow = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
        discRow.Controls.Add(new Label { Text = "Discount", Width = 100, ForeColor = Theme.Muted });
        _discount.ValueChanged += (_, _) => RefreshCartTotals();
        discRow.Controls.Add(_discount);
        totalsFlow.Controls.Add(discRow);
        totalsFlow.Controls.Add(MakeTotalRow("Tax", _taxLbl));
        totalsFlow.Controls.Add(MakeTotalRow("Total", _totalLbl));
        totalsCard.Controls.Add(totalsFlow);
        right.Controls.Add(totalsCard, 0, 1);

        Panel actions = new() { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        FlowLayoutPanel actFlow = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        Button pay = Theme.ActionButton("Create & Pay", "sale", true); pay.Height = 44; pay.Click += (_, _) => CreateAndPay();
        Button create = Theme.ActionButton("Create Order", "add"); create.Height = 44; create.Click += (_, _) => CreateOrderOnly();
        actFlow.Controls.Add(pay); actFlow.Controls.Add(create);
        actions.Controls.Add(actFlow);
        right.Controls.Add(actions, 0, 2);

        root.Controls.Add(right, 1, 0);
        Controls.Add(root);
    }

    private static Control Labeled(string label, Control c)
    {
        Panel p = new() { Width = Math.Max(120, c.Width + 20), Height = 56, Margin = new Padding(4) };
        p.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 18, Font = Theme.SmallFont, ForeColor = Theme.Muted });
        c.Dock = DockStyle.Top; p.Controls.Add(c); return p;
    }

    private static Panel MakeTotalRow(string label, Label value)
    {
        Panel p = new() { Width = 360, Height = 28, Margin = new Padding(0, 2, 0, 2) };
        p.Controls.Add(new Label { Text = label, Width = 140, Dock = DockStyle.Left, ForeColor = Theme.Muted });
        value.Dock = DockStyle.Fill; value.TextAlign = ContentAlignment.MiddleRight;
        p.Controls.Add(value);
        return p;
    }

    private void LoadTables()
    {
        var tables = Database.GetTables().Where(t => !t.Status.Equals("OutOfService", StringComparison.OrdinalIgnoreCase)).ToList();
        _tableSelect.DataSource = tables;
        _tableSelect.DisplayMember = "TableNumber";
        _tableSelect.ValueMember = "Id";
    }

    private void LoadCustomers()
    {
        var customers = Database.GetCustomers("");
        customers.Insert(0, new Customer { Id = 0, FullName = "(Walk-in)" });
        _customerSelect.DataSource = customers;
        _customerSelect.DisplayMember = "FullName";
        _customerSelect.ValueMember = "Id";
    }

    private void LoadCategories()
    {
        var cats = Database.GetCategories();
        cats.Insert(0, new Category { Id = 0, Name = "All" });
        _categoryFilter.DataSource = cats;
        _categoryFilter.DisplayMember = "Name";
        _categoryFilter.ValueMember = "Id";
    }

    private void RefreshMenu()
    {
        int cat = _categoryFilter.SelectedValue is int id ? id : 0;
        _menuGrid.DataSource = Database.GetMenuItems("", cat, false).Where(m => m.IsAvailable).ToList();
    }

    private void AddSelectedToCart()
    {
        if (_menuGrid.CurrentRow?.DataBoundItem is not MenuItem m) return;
        var existing = _cart.FirstOrDefault(c => c.MenuItemId == m.Id);
        if (existing != null) existing.Quantity += 1;
        else _cart.Add(new CartLine { MenuItemId = m.Id, ItemName = m.Name, UnitPrice = m.Price, Quantity = 1 });
        RefreshCart();
    }

    private void RefreshCart()
    {
        _cartGrid.DataSource = null;
        _cartGrid.DataSource = new List<CartLine>(_cart);
        RefreshCartTotals();
    }

    private void RefreshCartTotals()
    {
        var totals = OrderService.CalculateTotals(_cart, _discount.Value);
        _subtotalLbl.Text = LocaleService.Money(totals.SubTotal);
        _taxLbl.Text = LocaleService.Money(totals.Tax);
        _totalLbl.Text = LocaleService.Money(totals.Total);
    }

    private void RemoveSelectedCartItem()
    {
        if (_cartGrid.CurrentRow?.DataBoundItem is not CartLine line) return;
        _cart.RemoveAll(c => c.MenuItemId == line.MenuItemId && c.Quantity == line.Quantity && Math.Abs(c.UnitPrice - line.UnitPrice) < 0.001m);
        RefreshCart();
    }

    private long CreateOrderInternal()
    {
        if (_tableSelect.SelectedValue is not int tableId) throw new InvalidOperationException("Please select a table.");
        int? customerId = _customerSelect.SelectedValue is int cid && cid > 0 ? cid : null;
        if (_cart.Count == 0) throw new InvalidOperationException("Cart is empty. Add at least one item.");
        return OrderService.CreateOrder(tableId, customerId, _waiter.Text.Trim(), (int)_seat.Value, _notes.Text.Trim(), _cart, _discount.Value);
    }

    private void CreateOrderOnly()
    {
        try
        {
            long id = CreateOrderInternal();
            MessageBox.Show($"Order created (ID: {id}).", "POS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _cart.Clear(); _discount.Value = 0; _notes.Clear(); RefreshCart(); LoadTables();
        }
        catch (Exception ex) { MessageBox.Show("Could not create order: " + ex.Message); }
    }

    private void CreateAndPay()
    {
        try
        {
            long id = CreateOrderInternal();
            var order = Database.GetOrder(id);
            if (order == null) { MessageBox.Show("Order not found."); return; }
            using var dlg = new PaymentDialog(order.Total);
            if (dlg.ShowDialog(this) != DialogResult.OK) { MessageBox.Show($"Order {order.OrderNo} created (unpaid)."); _cart.Clear(); RefreshCart(); LoadTables(); return; }
            OrderService.AddPayment(id, dlg.Amount, dlg.Tip, dlg.Method);
            // If fully paid, complete
            decimal paid = OrderService.GetPaidAmount(id);
            if (paid + 0.001m >= order.Total)
            {
                OrderService.CompleteOrderWithInventoryDeduction(id);
                MessageBox.Show($"Order {order.OrderNo} completed. Paid {LocaleService.Money(paid)}.", "Payment Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show($"Payment recorded. Remaining: {LocaleService.Money(Math.Max(0, order.Total - paid))}", "Payment", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            _cart.Clear(); _discount.Value = 0; _notes.Clear(); RefreshCart(); LoadTables();
        }
        catch (Exception ex) { MessageBox.Show("Could not process: " + ex.Message); }
    }
}
