namespace RestaurantPOS;

public sealed class SettingsForm : Form
{
    private readonly TextBox _shop = new() { Width = 260 };
    private readonly TextBox _address = new() { Width = 260 };
    private readonly TextBox _phone = new() { Width = 200 };
    private readonly TextBox _taxId = new() { Width = 160 };
    private readonly NumericUpDown _taxRate = new() { DecimalPlaces = 2, Maximum = 100, Width = 100 };
    private readonly TextBox _currency = new() { Width = 80 };
    private readonly TextBox _currencyCode = new() { Width = 80 };
    private readonly TextBox _footer = new() { Width = 320 };

    public SettingsForm()
    {
        Text = "Settings";
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => LoadSettings();
    }

    private void BuildUi()
    {
        Panel card = Theme.CardPanel();
        card.Dock = DockStyle.Top;
        card.Height = 320;
        card.Padding = new Padding(16);

        FlowLayoutPanel form = new() { Dock = DockStyle.Fill, AutoScroll = true };
        form.Controls.Add(Labeled("Shop Name", _shop));
        form.Controls.Add(Labeled("Address", _address));
        form.Controls.Add(Labeled("Phone", _phone));
        form.Controls.Add(Labeled("Tax ID", _taxId));
        form.Controls.Add(Labeled("Tax Rate (%)", _taxRate));
        form.Controls.Add(Labeled("Currency Symbol", _currency));
        form.Controls.Add(Labeled("Currency Code", _currencyCode));
        form.Controls.Add(Labeled("Receipt Footer", _footer));
        Button save = Theme.ActionButton("Save Settings", "add", true);
        save.Margin = new Padding(8, 18, 8, 0);
        save.Click += (_, _) => Save();
        form.Controls.Add(save);
        card.Controls.Add(form);
        Controls.Add(card);
    }

    private static Control Labeled(string label, Control c)
    {
        Panel p = new() { Width = Math.Max(120, c.Width + 20), Height = 56, Margin = new Padding(4) };
        p.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 18, Font = Theme.SmallFont, ForeColor = Theme.Muted });
        c.Dock = DockStyle.Top; p.Controls.Add(c); return p;
    }

    private void LoadSettings()
    {
        _shop.Text = LocaleService.ShopName;
        _address.Text = LocaleService.Address;
        _phone.Text = LocaleService.Phone;
        _taxId.Text = LocaleService.TaxId;
        _taxRate.Value = Math.Clamp(LocaleService.TaxRate * 100m, 0, 100);
        _currency.Text = LocaleService.CurrencySymbol;
        _currencyCode.Text = LocaleService.CurrencyCode;
        _footer.Text = LocaleService.ReceiptFooter;
    }

    private void Save()
    {
        var settings = new Dictionary<string, string>
        {
            ["ShopName"] = _shop.Text.Trim(),
            ["Address"] = _address.Text.Trim(),
            ["Phone"] = _phone.Text.Trim(),
            ["TaxId"] = _taxId.Text.Trim(),
            ["TaxRate"] = (_taxRate.Value / 100m).ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["CurrencySymbol"] = string.IsNullOrWhiteSpace(_currency.Text) ? "$" : _currency.Text.Trim(),
            ["CurrencyCode"] = string.IsNullOrWhiteSpace(_currencyCode.Text) ? "USD" : _currencyCode.Text.Trim().ToUpperInvariant(),
            ["ReceiptFooter"] = _footer.Text.Trim(),
        };
        LocaleService.SaveSettings(settings);
        MessageBox.Show("Settings saved.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
