namespace RestaurantPOS;

public sealed class PaymentDialog : Form
{
    private readonly decimal _totalDue;
    private readonly NumericUpDown _amount = new() { DecimalPlaces = 2, Maximum = 1000000, Width = 140 };
    private readonly NumericUpDown _tip = new() { DecimalPlaces = 2, Maximum = 100000, Width = 140 };
    private readonly ComboBox _method = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };

    public decimal Amount => _amount.Value;
    public decimal Tip => _tip.Value;
    public string Method => Convert.ToString(_method.SelectedItem) ?? "Cash";

    public PaymentDialog(decimal totalDue)
    {
        _totalDue = totalDue;
        Text = "Process Payment";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 320);
        BackColor = Theme.Background;
        BuildUi();
    }

    private void BuildUi()
    {
        Panel card = Theme.CardPanel(); card.Dock = DockStyle.Fill; card.Padding = new Padding(16);
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = "Total Due", ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        layout.Controls.Add(new Label { Text = LocaleService.Money(_totalDue), Font = Theme.HeadingFont, ForeColor = Theme.Ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 1, 0);

        layout.Controls.Add(new Label { Text = "Method", ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        foreach (string m in LocaleService.PaymentMethods) _method.Items.Add(m);
        if (_method.Items.Count > 0) _method.SelectedIndex = 0;
        layout.Controls.Add(_method, 1, 1);

        layout.Controls.Add(new Label { Text = "Amount", ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        _amount.Value = Math.Clamp(_totalDue, 0, 1000000);
        layout.Controls.Add(_amount, 1, 2);

        layout.Controls.Add(new Label { Text = "Tip", ForeColor = Theme.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
        layout.Controls.Add(_tip, 1, 3);

        FlowLayoutPanel actions = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        Button ok = Theme.ActionButton("Confirm Payment", "sale", true); ok.Click += (_, _) => Confirm();
        Button cancel = Theme.ActionButton("Cancel", "exit"); cancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
        actions.Controls.Add(ok); actions.Controls.Add(cancel);
        layout.Controls.Add(actions, 0, 4);
        layout.SetColumnSpan(actions, 2);

        card.Controls.Add(layout);
        Controls.Add(card);
    }

    private void Confirm()
    {
        if (_amount.Value <= 0) { MessageBox.Show("Amount must be greater than zero."); return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}
