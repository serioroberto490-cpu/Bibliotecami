namespace Bibliotecaria;

internal sealed class ContactEditor : Form
{
    public Contact[] Contacts { get; private set; }

    public ContactEditor(Contact[] contacts)
    {
        Contacts = contacts;
        Text = "Contatti del libro";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        ShowInTaskbar = false;
        BackColor = Theme.Room;
        Font = Theme.Body;
        ClientSize = new Size(645, 340);
        MinimumSize = new Size(520, 290);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(14) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);
        layout.Controls.Add(Theme.Text("Contatti", Theme.Section), 0, 0);
        layout.Controls.Add(Theme.Text("Inserisci un contatto per riga. Solo il nome è obbligatorio.", Theme.Small, Theme.Muted), 0, 1);
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, BackgroundColor = Theme.Steel, RowHeadersVisible = false,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.CellSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            EnableHeadersVisualStyles = false, AccessibleName = "Contatti del libro"
        };
        grid.DefaultCellStyle.BackColor = Theme.Sheet;
        grid.DefaultCellStyle.ForeColor = Theme.Ink;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(86, 74, 55);
        grid.DefaultCellStyle.SelectionForeColor = Theme.Ink;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Steel;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Accent;
        foreach (var name in new[] { "Nome", "Ruolo o azienda", "Telefono", "Email" })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, MaxInputLength = 250, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var contact in contacts) grid.Rows.Add(contact.Name, contact.Role, contact.Phone, contact.Email);
        layout.Controls.Add(grid, 0, 2);
        var feedback = Theme.Text("", Theme.Small);
        layout.Controls.Add(feedback, 0, 3);
        var actions = Theme.Flow();
        layout.Controls.Add(actions, 0, 4);
        var add = Theme.Action("+ Contatto");
        add.Click += (_, _) =>
        {
            var row = grid.Rows.Add();
            grid.CurrentCell = grid.Rows[row].Cells[0];
            grid.Focus();
            grid.BeginEdit(true);
        };
        var remove = Theme.Action("Rimuovi riga");
        remove.Click += (_, _) =>
        {
            if (grid.CurrentRow is not { } row) return;
            grid.CancelEdit();
            grid.Rows.Remove(row);
        };
        var keep = Theme.Action("Conferma contatti", true);
        keep.Click += (_, _) =>
        {
            if (!grid.EndEdit()) return;
            var result = new List<Contact>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                var values = row.Cells.Cast<DataGridViewCell>().Select(c => (c.Value as string ?? "").Trim()).ToArray();
                if (values.All(string.IsNullOrEmpty)) continue;
                if (values[0].Length == 0)
                {
                    feedback.Text = "Inserisci il nome del contatto.";
                    grid.CurrentCell = row.Cells[0];
                    grid.Focus();
                    return;
                }
                result.Add(new(values[0], values[1], values[2], values[3]));
            }
            Contacts = result.ToArray();
            DialogResult = DialogResult.OK;
        };
        var cancel = Theme.Action("Annulla");
        cancel.DialogResult = DialogResult.Cancel;
        CancelButton = cancel;
        actions.Controls.AddRange([add, remove, keep, cancel]);
        var sign = Theme.Text($"Bibliotecaria {Program.Version}  ·  RS ecosystem", Theme.Small, Theme.Muted);
        sign.Anchor = AnchorStyles.None;
        layout.Controls.Add(sign, 0, 5);
        Shown += (_, _) =>
        {
            if (grid.Rows.Count == 0) add.PerformClick();
            else grid.Focus();
        };
    }
}
