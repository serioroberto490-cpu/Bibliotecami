namespace Bibliotecaria;

internal sealed class CatalogSettings : Form
{
    public CatalogSettings(CatalogLocations locations, CatalogPaths paths, Func<CatalogPaths, bool> apply, Action? export)
    {
        Text = "Impostazioni";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        ShowInTaskbar = false;
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        BackColor = Theme.Room;
        Font = Theme.Body;
        ClientSize = new Size(510, 405);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true, Padding = new Padding(16)
        };
        Controls.Add(layout);
        var sign = Theme.Text($"Bibliotecaria {Program.Version}  ·  RS ecosystem", Theme.Small, Theme.Muted);
        sign.AutoSize = false;
        sign.Height = 30;
        sign.TextAlign = ContentAlignment.MiddleCenter;
        sign.Dock = DockStyle.Bottom;
        Controls.Add(sign);
        layout.Controls.Add(Theme.Text("Cataloghi", Theme.Section));
        var local = AddPath("Dove salvi i tuoi libri", paths.Local);
        var buttons = Theme.Flow();
        layout.Controls.Add(buttons);
        var browseLocal = Theme.Action("Scegli file…");
        browseLocal.Click += (_, _) =>
        {
            using var picker = new SaveFileDialog
            {
                Title = "Scegli il file in cui salvare i libri", Filter = "Catalogo JSON (*.json)|*.json",
                DefaultExt = "json", FileName = Path.GetFileName(local.Text), OverwritePrompt = false
            };
            if (picker.ShowDialog(this) == DialogResult.OK) local.Text = picker.FileName;
        };
        var reset = Theme.Action("Percorso predefinito");
        reset.Click += (_, _) => local.Text = locations.DefaultLocal;
        buttons.Controls.AddRange([browseLocal, reset]);

        var shared = AddPath("Catalogo condiviso da leggere (facoltativo)", paths.Shared ?? "");
        var sharedButtons = Theme.Flow();
        layout.Controls.Add(sharedButtons);
        var browseShared = Theme.Action("Scegli file condiviso…");
        browseShared.Click += (_, _) =>
        {
            using var picker = new OpenFileDialog
            {
                Title = "Scegli il catalogo nella cartella sincronizzata",
                Filter = "Catalogo JSON (*.json)|*.json"
            };
            if (picker.ShowDialog(this) == DialogResult.OK) shared.Text = picker.FileName;
        };
        var remove = Theme.Action("Scollega");
        remove.Click += (_, _) => shared.Clear();
        sharedButtons.Controls.AddRange([browseShared, remove]);
        var hint = Theme.Text("Il file condiviso si consulta in sola lettura, anche se si trova in una cartella Drive sincronizzata.",
            Theme.Small, Theme.Muted);
        hint.MaximumSize = new Size(455, 0);
        layout.Controls.Add(hint);
        if (export is not null)
        {
            var publish = Theme.Action("Esporta una copia dei miei libri");
            publish.Click += (_, _) => export();
            layout.Controls.Add(publish);
        }
        var actions = Theme.Flow();
        layout.Controls.Add(actions);
        var save = Theme.Action("Applica", true);
        save.Click += (_, _) =>
        {
            if (apply(new(local.Text, shared.Text))) DialogResult = DialogResult.OK;
        };
        var cancel = Theme.Action("Annulla");
        cancel.DialogResult = DialogResult.Cancel;
        CancelButton = cancel;
        actions.Controls.AddRange([save, cancel]);

        TextBox AddPath(string label, string path)
        {
            layout.Controls.Add(Theme.Text(label, Theme.BookTitle));
            var box = new TextBox
            {
                Text = path, AccessibleName = label, Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 6), BackColor = Theme.Sheet, ForeColor = Theme.Ink
            };
            layout.Controls.Add(box);
            return box;
        }
    }
}
