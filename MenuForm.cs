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
    private readonly PictureBox _imagePreview = new() { Width = 120, Height = 120, BorderStyle = BorderStyle.FixedSingle, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
    private readonly Label _imagePathLabel = new() { Width = 220, Height = 36, AutoEllipsis = true, ForeColor = Theme.Muted, Text = "No image selected" };
    private string _imagePath = string.Empty;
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel card = Theme.CardPanel(); card.Dock = DockStyle.Fill; card.Padding = new Padding(12);
        TableLayoutPanel top = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));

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
        top.Controls.Add(form, 0, 0);

        Panel imagePanel = new() { Dock = DockStyle.Fill, Padding = new Padding(8) };
        FlowLayoutPanel imgFlow = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        imgFlow.Controls.Add(new Label { Text = "Item Image", Font = Theme.SmallFont, ForeColor = Theme.Muted, AutoSize = true });
        imgFlow.Controls.Add(_imagePreview);
        _imagePathLabel.Margin = new Padding(0, 4, 0, 0);
        imgFlow.Controls.Add(_imagePathLabel);
        FlowLayoutPanel imgBtns = new() { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        Button browse = Theme.ActionButton("Browse", "add"); browse.Margin = new Padding(0, 4, 6, 0); browse.Click += (_, _) => BrowseImage();
        Button removeImg = Theme.ActionButton("Remove", "delete"); removeImg.Margin = new Padding(0, 4, 0, 0); removeImg.Click += (_, _) => RemoveImage();
        imgBtns.Controls.Add(browse); imgBtns.Controls.Add(removeImg);
        imgFlow.Controls.Add(imgBtns);
        imagePanel.Controls.Add(imgFlow);
        top.Controls.Add(imagePanel, 1, 0);

        card.Controls.Add(top);
        root.Controls.Add(card, 0, 0);

        Panel gridCard = Theme.CardPanel(); gridCard.Dock = DockStyle.Fill; gridCard.Padding = new Padding(12);
        Theme.StyleGrid(_grid);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Category", DataPropertyName = "CategoryName", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Price", DataPropertyName = "Price", Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" } });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Available", DataPropertyName = "IsAvailable", Width = 80 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Special", DataPropertyName = "IsDailySpecial", Width = 70 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Image", DataPropertyName = "ImagePath", Width = 180 });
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
        SetImage(m.ImagePath);
    }

    private void ClearForm()
    {
        _selectedId = 0; _name.Clear(); _desc.Clear(); _price.Value = 0; _cost.Value = 0; _prep.Value = 0;
        _available.Checked = true; _special.Checked = false; if (_category.Items.Count > 0) _category.SelectedIndex = 0;
        SetImage(string.Empty);
        _grid.ClearSelection();
    }

    private void BrowseImage()
    {
        using OpenFileDialog dlg = new()
        {
            Title = "Select menu item image",
            Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All Files|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        SetImage(dlg.FileName, fromPicker: true);
    }

    private void RemoveImage() => SetImage(string.Empty);

    private void SetImage(string path, bool fromPicker = false)
    {
        _imagePath = path ?? string.Empty;
        _imagePathLabel.Text = string.IsNullOrWhiteSpace(_imagePath) ? "No image selected" : Path.GetFileName(_imagePath);

        Image old = _imagePreview.Image;
        _imagePreview.Image = null;
        old?.Dispose();

        string full = fromPicker ? _imagePath : Database.ResolveMenuImagePath(_imagePath);
        if (!string.IsNullOrWhiteSpace(full) && File.Exists(full))
        {
            try
            {
                using var fs = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var img = Image.FromStream(fs);
                _imagePreview.Image = new Bitmap(img);
            }
            catch { /* ignore bad image */ }
        }
    }

    private string PersistImageIfNeeded(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath)) return string.Empty;
        string fullSource = Path.GetFullPath(sourcePath);
        string imagesDir = Database.MenuImagesDirectory;
        Directory.CreateDirectory(imagesDir);

        string imagesDirFull = Path.GetFullPath(imagesDir) + Path.DirectorySeparatorChar;
        if (fullSource.StartsWith(imagesDirFull, StringComparison.OrdinalIgnoreCase))
        {
            string rel = Path.GetRelativePath(AppContext.BaseDirectory, fullSource);
            return rel.Replace('\\', '/');
        }

        if (!File.Exists(fullSource)) return sourcePath;
        string ext = Path.GetExtension(fullSource);
        if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
        string safeName = string.Join("_", (_name.Text.Trim().Length > 0 ? _name.Text.Trim() : "menu-item").Split(Path.GetInvalidFileNameChars()));
        string fileName = $"{safeName}_{DateTime.Now:yyyyMMddHHmmssfff}{ext}";
        string dest = Path.Combine(imagesDir, fileName);
        File.Copy(fullSource, dest, true);
        return Path.GetRelativePath(AppContext.BaseDirectory, dest).Replace('\\', '/');
    }

    private void SaveItem()
    {
        if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Name is required."); return; }
        if (_category.SelectedValue is not int catId) { MessageBox.Show("Category is required."); return; }
        try
        {
            string storedPath = PersistImageIfNeeded(_imagePath);
            Database.SaveMenuItem(new MenuItem
            {
                Id = _selectedId, Name = _name.Text.Trim(), Description = _desc.Text.Trim(), CategoryId = catId,
                Price = _price.Value, Cost = _cost.Value, PrepTimeMinutes = (int)_prep.Value,
                IsAvailable = _available.Checked, IsDailySpecial = _special.Checked, ImagePath = storedPath
            });
            ClearForm(); RefreshGrid();
        }
        catch (Exception ex) { MessageBox.Show("Could not save item: " + ex.Message); }
    }

    private void DeleteItem()
    {
        if (_selectedId == 0) return;
        if (MessageBox.Show("Delete selected menu item?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { Database.DeleteMenuItem(_selectedId); ClearForm(); RefreshGrid(); }
        catch (Exception ex) { MessageBox.Show("Could not delete item: " + ex.Message); }
    }
}
