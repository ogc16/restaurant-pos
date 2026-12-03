namespace RestaurantPOS;

public sealed class MainForm : Form
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr handle);

    public static MainForm Current { get; private set; }

    private readonly Panel _contentHost = new() { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(20, 18, 20, 18) };
    private readonly Label _pageTitle = new() { Text = "Dashboard", Font = Theme.Sans(18F, FontStyle.Bold), ForeColor = Theme.Ink, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _pageSubtitle = new() { Text = "Today at a glance", Font = Theme.SmallFont, ForeColor = Theme.Muted, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _statusText = new() { Text = "Ready", Font = Theme.SmallFont, ForeColor = Theme.Muted, AutoSize = true, Location = new Point(22, 7) };
    private readonly Label _clock = new() { Font = Theme.SectionFont, ForeColor = Theme.Primary, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
    private readonly Label _topDate = new() { Font = Theme.SmallFont, ForeColor = Theme.Muted, AutoSize = false, Width = 160, Height = 24, TextAlign = ContentAlignment.MiddleRight, Anchor = AnchorStyles.Top | AnchorStyles.Right };

    private readonly Dictionary<Type, Form> _openForms = new();
    private readonly Dictionary<string, Button> _navButtons = new();
    private readonly Dictionary<string, string> _navIconKeys = new();
    private readonly Dictionary<Type, string> _navKeys = new()
    {
        [typeof(DashboardForm)] = "dashboard",
        [typeof(POSForm)] = "pos",
        [typeof(OrdersForm)] = "orders",
        [typeof(TablesForm)] = "tables",
        [typeof(MenuForm)] = "menu",
        [typeof(CustomersForm)] = "customers",
        [typeof(InventoryForm)] = "inventory",
        [typeof(ReportsForm)] = "reports",
        [typeof(StaffForm)] = "staff",
        [typeof(SettingsForm)] = "settings",
    };
    private readonly Dictionary<Type, string> _subtitles = new()
    {
        [typeof(DashboardForm)] = "Today at a glance",
        [typeof(POSForm)] = "Create orders, assign tables, and send to kitchen",
        [typeof(OrdersForm)] = "Track order status and manage active tickets",
        [typeof(TablesForm)] = "Manage dining tables and seating availability",
        [typeof(MenuForm)] = "Maintain menu items, categories, and pricing",
        [typeof(CustomersForm)] = "Customer profiles, loyalty, and visit history",
        [typeof(InventoryForm)] = "Track stock levels, restocks, and low-stock alerts",
        [typeof(ReportsForm)] = "Sales, top items, and operational reports",
        [typeof(StaffForm)] = "Manage staff accounts and roles",
        [typeof(SettingsForm)] = "Store settings, tax, and receipt configuration",
    };

    private readonly System.Windows.Forms.Timer _clockTimer = new() { Interval = 1000 };
    private readonly string _captureDirectory;
    private readonly string[] _captureSteps = { "dashboard", "pos", "orders", "tables", "menu", "customers", "inventory", "reports" };
    private System.Windows.Forms.Timer _captureTimer;
    private int _captureStep;
    private TableLayoutPanel _root;
    private bool _collapsed;

    public bool SignOutRequested { get; private set; }

    public MainForm(string captureDirectory = null)
    {
        Current = this;
        _captureDirectory = captureDirectory;
        Text = "RestaurantPOS";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 700);
        Font = Theme.BodyFont;
        BackColor = Theme.Background;
        ShowIcon = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        DoubleBuffered = true;
        BuildShell();
        if (_captureDirectory != null)
        {
            Directory.CreateDirectory(_captureDirectory);
            _captureTimer = new System.Windows.Forms.Timer { Interval = 1200 };
            _captureTimer.Tick += CaptureTick;
            _captureTimer.Start();
        }
    }

    public Form OpenChild<T>() where T : Form, new() => OpenChild(new T());

    public Form OpenChild(Form child)
    {
        Type type = child.GetType();
        if (type == typeof(ReportsForm) && !AppSession.IsAdmin)
        {
            child.Dispose();
            _statusText.Text = "Reports require an Admin sign-in.";
            return null;
        }
        if (type == typeof(StaffForm) && !AppSession.IsAdmin)
        {
            child.Dispose();
            _statusText.Text = "Staff management requires an Admin sign-in.";
            return null;
        }

        _openForms.TryGetValue(type, out Form existing);
        if (existing != null)
        {
            child.Dispose();
            ShowForm(existing);
            return existing;
        }

        child.TopLevel = false;
        child.FormBorderStyle = FormBorderStyle.None;
        child.Dock = DockStyle.Fill;
        child.BackColor = Theme.Background;
        _openForms[type] = child;
        _contentHost.Controls.Add(child);
        ShowForm(child);
        return child;
    }

    public void RefreshChild<T>() where T : Form, new()
    {
        if (_openForms.TryGetValue(typeof(T), out Form f))
        {
            _contentHost.Controls.Remove(f);
            f.Dispose();
            _openForms.Remove(typeof(T));
        }
        OpenChild<T>();
    }

    private void ShowForm(Form form)
    {
        foreach (Form open in _openForms.Values)
            if (open != form) open.Hide();
        form.Show();
        form.BringToFront();
        _pageTitle.Text = form.Text;
        _pageSubtitle.Text = _subtitles.TryGetValue(form.GetType(), out string sub) ? sub : "RestaurantPOS workspace";
        _statusText.Text = "Opened: " + form.Text;
        if (_navKeys.TryGetValue(form.GetType(), out string key)) SetActiveNav(key);
    }

    private void BuildShell()
    {
        _root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Background, Margin = Padding.Empty, Padding = Padding.Empty };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 224));
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _root.Controls.Add(BuildSidebar(), 0, 0);

        TableLayoutPanel workspace = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.Background, Margin = Padding.Empty, Padding = Padding.Empty };
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        workspace.Controls.Add(BuildAppBar(), 0, 0);
        workspace.Controls.Add(_contentHost, 0, 1);
        workspace.Controls.Add(BuildStatusBar(), 0, 2);
        _root.Controls.Add(workspace, 1, 0);
        Controls.Add(_root);

        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();
        OpenChild<DashboardForm>();
    }

    private Panel BuildAppBar()
    {
        Panel bar = new() { Dock = DockStyle.Fill, BackColor = Theme.Paper, Padding = new Padding(24, 10, 24, 6), Margin = Padding.Empty };
        bar.Paint += (_, e) => { using Pen pen = new(Theme.Border); e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1); };

        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Theme.Paper, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        FlowLayoutPanel brand = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Theme.Paper, Margin = Padding.Empty };
        Button menuBtn = new() { Text = "≡", Font = Theme.UiFont, ForeColor = Theme.Ink, FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, Size = new Size(36, 36), Margin = new Padding(0, 6, 8, 0) };
        menuBtn.FlatAppearance.BorderSize = 0;
        menuBtn.Click += (_, _) => ToggleSidebar();
        Label brandLabel = new() { Text = "RestaurantPOS", Font = Theme.SectionFont, ForeColor = Theme.Maroon, AutoSize = true, Margin = new Padding(0, 13, 0, 0) };
        brand.Controls.Add(menuBtn);
        brand.Controls.Add(brandLabel);

        TableLayoutPanel titleStack = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Paper, Margin = Padding.Empty, Padding = new Padding(10, 0, 10, 0) };
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        titleStack.Controls.Add(_pageTitle, 0, 0);
        titleStack.Controls.Add(_pageSubtitle, 0, 1);

        FlowLayoutPanel actions = new() { Dock = DockStyle.Right, Width = 420, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Theme.Paper, Margin = Padding.Empty };
        Button newOrder = Theme.ActionButton("+ New Order", "add", true);
        newOrder.Image = null;
        newOrder.BackColor = Theme.Maroon;
        newOrder.FlatAppearance.BorderColor = Theme.MaroonDark;
        newOrder.Font = Theme.TouchFont;
        newOrder.AutoSize = false;
        newOrder.Size = new Size(160, 44);
        newOrder.Margin = new Padding(8, 6, 0, 0);
        newOrder.Click += (_, _) => OpenChild<POSForm>();

        Label identity = new() { Text = AppSession.DisplayName + "  •  " + AppSession.Role, Width = 150, Height = 40, Font = Theme.SmallFont, ForeColor = Theme.Ink, BackColor = Theme.PaperAlt, BorderStyle = BorderStyle.FixedSingle, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Margin = new Padding(8, 8, 0, 0) };
        Button signOut = new() { Text = "Sign out", Font = Theme.SmallFont, AutoSize = false, Size = new Size(76, 40), FlatStyle = FlatStyle.Flat, BackColor = Theme.Paper, ForeColor = Theme.Muted, Cursor = Cursors.Hand, Margin = new Padding(8, 8, 0, 0) };
        signOut.FlatAppearance.BorderColor = Theme.Border;
        signOut.Click += (_, _) => RequestSignOut();
        actions.Controls.Add(newOrder);
        actions.Controls.Add(identity);
        actions.Controls.Add(signOut);

        layout.Controls.Add(brand, 0, 0);
        layout.Controls.Add(titleStack, 1, 0);
        layout.Controls.Add(actions, 2, 0);
        bar.Controls.Add(layout);
        return bar;
    }

    private void ToggleSidebar()
    {
        _collapsed = !_collapsed;
        if (_root != null) _root.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, _collapsed ? 60 : 224);
    }

    private void RequestSignOut()
    {
        if (MessageBox.Show("Sign out of RestaurantPOS on this terminal?", "Sign out", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        SignOutRequested = true;
        Close();
    }

    private Panel BuildSidebar()
    {
        Panel sidebar = new() { Dock = DockStyle.Fill, BackColor = Theme.Nav };
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.Nav, Padding = new Padding(14, 16, 14, 12), Margin = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));

        layout.Controls.Add(BuildBrand(), 0, 0);

        FlowLayoutPanel nav = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Theme.Nav, Margin = Padding.Empty, Padding = Padding.Empty };
        nav.Controls.Add(NavSection("Workspace", 6));
        nav.Controls.Add(NavItem("dashboard", "Dashboard", "dashboard", () => OpenChild<DashboardForm>()));
        nav.Controls.Add(NavItem("pos", "New Order", "sale", () => OpenChild<POSForm>()));
        nav.Controls.Add(NavItem("orders", "Orders", "receipt", () => OpenChild<OrdersForm>()));
        nav.Controls.Add(NavItem("tables", "Tables", "table", () => OpenChild<TablesForm>()));
        nav.Controls.Add(NavItem("menu", "Menu", "product", () => OpenChild<MenuForm>()));
        nav.Controls.Add(NavItem("customers", "Customers", "customer", () => OpenChild<CustomersForm>()));

        nav.Controls.Add(NavSection("Operations", 14));
        nav.Controls.Add(NavItem("inventory", "Inventory", "restock", () => OpenChild<InventoryForm>()));
        Button reportsNav = NavItem("reports", "Reports", "report", () => OpenChild<ReportsForm>());
        reportsNav.Visible = AppSession.IsAdmin;
        nav.Controls.Add(reportsNav);
        Button staffNav = NavItem("staff", "Staff", "customer", () => OpenChild<StaffForm>());
        staffNav.Visible = AppSession.IsAdmin;
        nav.Controls.Add(staffNav);

        nav.Controls.Add(NavSection("System", 14));
        nav.Controls.Add(NavItem("settings", "Settings", "settings", () => OpenChild<SettingsForm>()));
        nav.Controls.Add(NavItem("help", "Help", "help", () => OpenChild<HelpForm>()));
        nav.Controls.Add(NavItem("exit", "Exit", "exit", () => Close()));

        layout.Controls.Add(nav, 0, 1);
        layout.Controls.Add(BuildSidebarFooter(), 0, 2);
        sidebar.Controls.Add(layout);
        return sidebar;
    }

    private static Panel BuildBrand()
    {
        Panel brand = new() { Dock = DockStyle.Fill, BackColor = Theme.Nav, Margin = Padding.Empty };
        Panel mark = new() { Location = new Point(0, 2), Size = new Size(40, 40), BackColor = Theme.Accent };
        mark.Paint += (_, e) => { using Font font = Theme.Sans(18F, FontStyle.Bold); using StringFormat sf = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }; e.Graphics.DrawString("R", font, Brushes.White, new RectangleF(0, 0, mark.Width, mark.Height), sf); };
        Label wordmark = new() { Text = "RESTAURANT", Font = Theme.Sans(11F, FontStyle.Bold), ForeColor = Theme.NavText, Location = new Point(50, 2), Size = new Size(140, 24), TextAlign = ContentAlignment.MiddleLeft };
        Label caption = new() { Text = "POINT OF SALE", Font = Theme.Sans(7F, FontStyle.Bold), ForeColor = Theme.NavMuted, Location = new Point(52, 26), Size = new Size(140, 16) };
        Label rule = new() { BackColor = Color.FromArgb(78, 84, 68), Location = new Point(0, 54), Size = new Size(196, 1) };
        brand.Controls.AddRange(new Control[] { mark, wordmark, caption, rule });
        return brand;
    }

    private static Label NavSection(string text, int topGap) => new() { Text = text.ToUpperInvariant(), Font = Theme.Sans(7.5F, FontStyle.Bold), ForeColor = Theme.NavMuted, Margin = new Padding(4, topGap, 0, 8), AutoSize = true };

    private Button NavItem(string key, string text, string iconKey, Action onClick)
    {
        Button button = new()
        {
            Text = "  " + text,
            Image = Theme.NavIcon(iconKey, 18, Theme.NavInactive),
            ImageAlign = ContentAlignment.MiddleLeft,
            TextAlign = ContentAlignment.MiddleLeft,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            Font = Theme.NavFont,
            BackColor = Theme.Nav,
            ForeColor = Theme.NavInactive,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(196, 40),
            Margin = new Padding(0, 0, 0, 3),
            Padding = new Padding(10, 0, 8, 0),
            Cursor = Cursors.Hand,
            FlatAppearance = { BorderSize = 0, MouseOverBackColor = Theme.NavElevated, MouseDownBackColor = Theme.NavElevated }
        };
        button.Click += (_, _) => { onClick(); if (_navButtons.ContainsKey(key)) SetActiveNav(key); };
        _navButtons[key] = button;
        _navIconKeys[key] = iconKey;
        return button;
    }

    private void SetActiveNav(string key)
    {
        foreach (var pair in _navButtons)
        {
            bool active = pair.Key == key;
            pair.Value.BackColor = active ? Theme.Maroon : Theme.Nav;
            pair.Value.ForeColor = active ? Color.White : Theme.NavInactive;
            pair.Value.Font = active ? Theme.NavFontBold : Theme.NavFont;
            pair.Value.Image = Theme.NavIcon(_navIconKeys[pair.Key], 18, active ? Color.White : Theme.NavInactive);
        }
    }

    private static Panel BuildSidebarFooter()
    {
        Panel footer = new() { Dock = DockStyle.Fill, BackColor = Theme.Nav, Margin = Padding.Empty };
        Panel card = new() { Dock = DockStyle.Fill, BackColor = Theme.NavElevated, Padding = new Padding(10, 8, 10, 8) };
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Theme.NavElevated, Margin = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.Controls.Add(new Label { Text = AppSession.DisplayName + "  •  " + AppSession.Role, Font = Theme.Sans(9F, FontStyle.Bold), ForeColor = Theme.NavText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        layout.Controls.Add(new Label { Text = "Local terminal  •  Shift active", Font = Theme.SmallFont, ForeColor = Theme.NavInactive, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        layout.Controls.Add(new Label { Text = "SQLite  •  restaurantpos.db", Font = Theme.SmallFont, ForeColor = Theme.NavInactive, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        card.Controls.Add(layout);
        footer.Controls.Add(card);
        return footer;
    }

    private Panel BuildStatusBar()
    {
        Panel bar = new() { Dock = DockStyle.Fill, BackColor = Theme.PaperAlt, Padding = new Padding(22, 0, 22, 0), Margin = Padding.Empty };
        bar.Paint += (_, e) => { using Pen pen = new(Theme.Border); e.Graphics.DrawLine(pen, 0, 0, bar.Width, 0); };

        Label db = new() { Text = "Local database  |  SQLite", Font = Theme.SmallFont, ForeColor = Theme.Muted, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        _topDate.Text = DateTime.Now.ToString("ddd, dd MMM yyyy");
        bar.Controls.AddRange(new Control[] { _statusText, _clock, db, _topDate });

        void Place()
        {
            _clock.Location = new Point(bar.Width - _clock.Width - 22, 7);
            db.Location = new Point(_clock.Left - db.Width - 18, 7);
            _topDate.Location = new Point(db.Left - _topDate.Width - 18, 5);
        }
        bar.Resize += (_, _) => Place();
        bar.HandleCreated += (_, _) => Place();
        return bar;
    }

    private void UpdateClock()
    {
        _clock.Text = LocaleService.FormatTime(DateTime.Now);
        _topDate.Text = LocaleService.FormatDate(DateTime.Now);
    }

    private void CaptureTick(object sender, EventArgs e)
    {
        _captureTimer.Stop();
        if (_captureStep > 0)
        {
            Activate();
            SetForegroundWindow(Handle);
            Application.DoEvents();
            CaptureWindow(_captureSteps[_captureStep - 1]);
        }

        if (_captureStep >= _captureSteps.Length)
        {
            _captureTimer.Dispose();
            _clockTimer.Dispose();
            Application.Exit();
            return;
        }

        string step = _captureSteps[_captureStep];
        switch (step)
        {
            case "dashboard": OpenChild<DashboardForm>(); break;
            case "pos": OpenChild<POSForm>(); break;
            case "orders": OpenChild<OrdersForm>(); break;
            case "tables": OpenChild<TablesForm>(); break;
            case "menu": OpenChild<MenuForm>(); break;
            case "customers": OpenChild<CustomersForm>(); break;
            case "inventory": OpenChild<InventoryForm>(); break;
            case "reports": OpenChild<ReportsForm>(); break;
        }
        _captureStep++;
        _captureTimer.Start();
    }

    private void CaptureWindow(string name)
    {
        Rectangle bounds = Bounds;
        using Bitmap bitmap = new(bounds.Width, bounds.Height);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size);
        }
        string path = Path.Combine(_captureDirectory, $"{_captureStep:00}_{name}.png");
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }
}
