using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Bibliotecaria;

internal sealed class LibraryForm : Form
{
    private readonly CatalogLocations locations;
    private CatalogPaths paths;
    private bool localAvailable;
    private CatalogData? localData;
    private CatalogData data;
    private readonly EventWaitHandle reveal;
    private readonly System.Windows.Forms.Timer activationTimer = new() { Interval = 250 };
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip trayMenu = new();
    private readonly ToolStripMenuItem closeToTray = new("Chiudi nella barra di sistema");
    private readonly Icon cabinetIcon = Theme.CabinetIcon();
    private readonly Bitmap personGlyph = Theme.PersonGlyph();
    private readonly TextBox search = new() { PlaceholderText = "Cerca titolo, categoria o etichetta…", Dock = DockStyle.Top };
    private readonly ComboBox categories = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, AccessibleName = "Filtra per categoria" };
    private readonly Button create = Theme.Action("+  Nuovo libro");
    private readonly Button switchCatalog = Theme.Action("Apri condiviso");
    private readonly Label source = Theme.Text("", Theme.Small, Theme.Muted);
    private readonly IndustrialShelf shelf = new();
    private readonly TableLayoutPanel shelfView = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
    private readonly Panel leaf = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Room, Visible = false };
    private readonly Label tally = Theme.Text("", Theme.Small, Theme.Muted);
    private readonly Label status = Theme.Text("", Theme.Small, Theme.Muted);
    private Guid? activeBook;
    private Form? activeEditor;
    private bool refreshing;
    private bool shared;
    private bool exiting;
    private sealed record CategoryOption(string Label, string? Filter) { public override string ToString() => Label; }

    public LibraryForm(CatalogLocations locations, CatalogPaths paths, CatalogData data, EventWaitHandle reveal, bool localAvailable = true)
    {
        this.locations = locations;
        this.paths = paths;
        this.localAvailable = localAvailable;
        this.data = data;
        this.reveal = reveal;
        Text = "Bibliotecaria";
        Icon = cabinetIcon;
        Font = Theme.Body;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Theme.Room;
        ForeColor = Theme.Accent;
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(300, 400);
        Size = new Size(400, 680);
        KeyPreview = true;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12, 12, 12, 8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        var header = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Margin = Padding.Empty };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.Controls.Add(source, 0, 0);
        var settings = Theme.Action("Impostazioni");
        settings.Anchor = AnchorStyles.Right;
        settings.Click += (_, _) => OpenSettings();
        header.Controls.Add(settings, 1, 0);
        header.Controls.Add(Theme.Text("Bibliotecaria", Theme.Heading), 0, 1);
        create.Anchor = AnchorStyles.Right;
        create.Click += (_, _) => Edit(null);
        header.Controls.Add(create, 1, 1);
        search.AccessibleName = "Cerca per titolo, categoria o etichetta";
        search.Margin = new Padding(0, 4, 0, 7);
        search.BackColor = Theme.Sheet;
        search.ForeColor = Theme.Ink;
        search.TextChanged += (_, _) => { ShowShelf(); RefreshShelf(); };
        header.Controls.Add(search, 0, 2);
        header.SetColumnSpan(search, 2);
        categories.BackColor = Theme.Sheet;
        categories.ForeColor = Theme.Ink;
        categories.Margin = new Padding(0, 0, 7, 7);
        categories.SelectedIndexChanged += (_, _) =>
        {
            if (refreshing) return;
            ShowShelf();
            RefreshShelf();
        };
        header.Controls.Add(categories, 0, 3);
        switchCatalog.Anchor = AnchorStyles.Right;
        switchCatalog.Click += (_, _) => SwitchCatalog();
        header.Controls.Add(switchCatalog, 1, 3);
        root.Controls.Add(header, 0, 0);

        var body = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        shelfView.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shelfView.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shelfView.Controls.Add(tally, 0, 0);
        shelfView.Controls.Add(shelf, 0, 1);
        shelf.BookOpened += OpenBook;
        body.Controls.Add(shelfView);
        body.Controls.Add(leaf);
        root.Controls.Add(body, 0, 1);

        var footer = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 1, Margin = new Padding(0, 7, 0, 0) };
        status.Dock = DockStyle.Fill;
        status.TextAlign = ContentAlignment.MiddleCenter;
        status.MinimumSize = new Size(0, 18);
        status.Margin = Padding.Empty;
        footer.ClientSizeChanged += (_, _) => status.MaximumSize = new Size(Math.Max(1, footer.ClientSize.Width), 0);
        footer.Controls.Add(status);
        var sign = Theme.Text($"Bibliotecaria {Program.Version}  ·  RS ecosystem", Theme.Small, Theme.Muted);
        sign.Anchor = AnchorStyles.None;
        sign.Margin = new Padding(0, 3, 0, 0);
        footer.Controls.Add(sign);
        root.Controls.Add(footer, 0, 2);

        trayMenu.Items.Add("Apri Bibliotecaria", null, (_, _) => Reveal());
        trayMenu.Items.Add(closeToTray);
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Esci", null, (_, _) => { exiting = true; Close(); });
        closeToTray.Checked = data.CloseToTray;
        closeToTray.Click += (_, _) =>
        {
            if (shared || !localAvailable) return;
            if (Save(data with { CloseToTray = !data.CloseToTray })) closeToTray.Checked = data.CloseToTray;
        };
        tray = new NotifyIcon { Icon = cabinetIcon, Text = "Bibliotecaria", ContextMenuStrip = trayMenu, Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Reveal(); };
        activationTimer.Tick += (_, _) => { if (reveal.WaitOne(0)) Reveal(); };
        activationTimer.Start();
        Shown += (_, _) => search.Focus();
        RefreshCatalogView();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int width = Math.Min(LogicalToDeviceUnits(400), area.Width);
        Bounds = new Rectangle(area.Right - width, area.Top, width, area.Height);
    }

    private void Reveal()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        if (activeEditor is { Visible: true } editor)
        {
            editor.Activate();
            return;
        }
        Activate();
        search.Focus();
        search.SelectAll();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel && !exiting && (shared ? localData!.CloseToTray : data.CloseToTray) && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { search.Focus(); search.SelectAll(); return true; }
        if (keyData == (Keys.Control | Keys.N)) { Edit(null); return true; }
        if (keyData == Keys.Escape && leaf.Visible) { ReturnToShelf(); return true; }
        if (keyData == Keys.Enter && search.Focused && shelf.FirstBook is { } book)
        {
            OpenBook(book);
            return true;
        }
        if (keyData == Keys.Down && search.Focused && shelf.FirstBook is not null)
        {
            ShowShelf();
            shelf.FocusBook(null);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private bool Save(CatalogData next)
    {
        if (shared || !localAvailable) return false;
        try { new Catalog(paths.Local).Save(next); data = next; return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Modifica non salvata.\n\n{error.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void RefreshCatalogView()
    {
        source.Text = shared ? "CONDIVISO · SOLA LETTURA" : localAvailable ? "CATALOGO LOCALE" : "CATALOGO NON DISPONIBILE";
        create.Enabled = !shared && localAvailable;
        closeToTray.Enabled = create.Enabled;
        closeToTray.Checked = (localData ?? data).CloseToTray;
        switchCatalog.Text = shared ? "Torna al locale" : "Apri condiviso";
        switchCatalog.Visible = shared || paths.Shared is not null;
        activeBook = null;
        search.Clear();
        ShowShelf();
        RefreshCategories();
        categories.SelectedIndex = 0;
        RefreshShelf();
    }

    private void SwitchCatalog()
    {
        try
        {
            if (shared)
            {
                data = localData!;
                localData = null;
                shared = false;
            }
            else
            {
                if (paths.Shared is null) return;
                var incoming = new Catalog(paths.Shared).Load(allowMissing: false);
                localData = data;
                data = incoming;
                shared = true;
            }
            status.Text = "";
            RefreshCatalogView();
        }
        catch (Exception error) when (IsCatalogError(error))
        {
            MessageBox.Show(this, $"Catalogo condiviso non disponibile. Il catalogo locale resta aperto.\n\n{error.Message}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenSettings()
    {
        using var dialog = new CatalogSettings(locations, paths, ApplySettings, localAvailable ? ExportCatalog : null);
        activeEditor = dialog;
        try { dialog.ShowDialog(this); }
        finally { activeEditor = null; }
    }

    private bool ApplySettings(CatalogPaths next)
    {
        var owner = activeEditor ?? this;
        try
        {
            next = locations.Normalize(next);
            if (next.Shared is not null && !CatalogLocations.SamePath(next.Shared, paths.Shared))
                _ = new Catalog(next.Shared).Load(allowMissing: false);

            var nextData = localData ?? data;
            if (!localAvailable || !CatalogLocations.SamePath(next.Local, paths.Local))
            {
                try
                {
                    nextData = new Catalog(next.Local).Load(allowMissing: false);
                    if (MessageBox.Show(owner, "Usare il catalogo già esistente? I due cataloghi non verranno uniti e nessun libro sarà spostato.",
                        Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                        return false;
                }
                catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
                {
                    var message = localAvailable ? "Creare il nuovo file con una copia dei tuoi libri? Il file precedente resterà dov'è."
                        : "Creare un catalogo vuoto in questo percorso? Il catalogo non disponibile non verrà modificato.";
                    if (MessageBox.Show(owner, message, Text, MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return false;
                    Catalog.SaveJson(next.Local, nextData, replace: false);
                }
            }
            locations.Save(next);
            paths = next;
            data = nextData;
            shared = false;
            localAvailable = true;
            localData = null;
            status.Text = "Impostazioni salvate.";
            RefreshCatalogView();
            return true;
        }
        catch (Exception error) when (IsCatalogError(error))
        {
            MessageBox.Show(owner, $"Percorsi non applicati.\n\n{error.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private void ExportCatalog()
    {
        var owner = activeEditor ?? this;
        using var picker = new SaveFileDialog
        {
            Title = "Esporta una copia da condividere", Filter = "Catalogo JSON (*.json)|*.json",
            FileName = "catalogo-condiviso.json", DefaultExt = "json", OverwritePrompt = false
        };
        if (picker.ShowDialog(owner) != DialogResult.OK) return;
        try
        {
            var destination = locations.ExportPath(picker.FileName, paths.Local);
            // Only replace an existing file if it is also a valid catalog, never an unrelated JSON.
            var exists = File.Exists(destination);
            if (exists)
            {
                _ = new Catalog(destination).Load(allowMissing: false);
                if (MessageBox.Show(owner, "Sostituire la copia di catalogo già esistente?", Text, MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            }
            Catalog.SaveJson(destination, localData ?? data, replace: exists);
            MessageBox.Show(owner, "Copia esportata. Prima di condividerla, controlla chi può vedere titoli, contatti, percorsi e link.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error) when (IsCatalogError(error))
        {
            MessageBox.Show(owner, $"Copia non esportata.\n\n{error.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static bool IsCatalogError(Exception error) =>
        error is IOException or InvalidDataException or ArgumentException or UnauthorizedAccessException or System.Text.Json.JsonException;

    private void RefreshCategories()
    {
        var current = (categories.SelectedItem as CategoryOption)?.Filter;
        refreshing = true;
        categories.BeginUpdate();
        try
        {
            categories.Items.Clear();
            categories.Items.Add(new CategoryOption("Tutte le categorie", null));
            foreach (var name in Catalog.CategoryNames(data.Books))
                categories.Items.Add(new CategoryOption(name, name));
            if (data.Books.Any(b => string.IsNullOrWhiteSpace(b.Category)))
                categories.Items.Add(new CategoryOption("Senza categoria", ""));
            categories.SelectedItem = categories.Items.Cast<CategoryOption>().FirstOrDefault(c =>
                string.Equals(c.Filter, current, StringComparison.CurrentCultureIgnoreCase)) ?? categories.Items[0];
        }
        finally { categories.EndUpdate(); refreshing = false; }
    }

    private void RefreshShelf()
    {
        var results = Catalog.Search(data.Books, search.Text, (categories.SelectedItem as CategoryOption)?.Filter);
        shelf.SetBooks(results);
        tally.Text = results.Length == 0 ? "SCAFFALE  ·  Nessun libro" :
            $"SCAFFALE  ·  {results.Length} {(results.Length == 1 ? "libro" : "libri")}";
    }

    private void ShowShelf()
    {
        leaf.Hide();
        shelfView.Show();
    }

    private void ReturnToShelf()
    {
        ShowShelf();
        RefreshShelf();
        if (shelf.FirstBook is null) search.Focus();
        else shelf.FocusBook(activeBook);
    }

    private void OpenBook(Book book)
    {
        status.Text = "";
        if (!shared)
            Save(data with { Books = data.Books.Select(b => b.Id == book.Id ? Catalog.Consult(b, DateTimeOffset.UtcNow) : b).ToArray() });
        activeBook = book.Id;
        ShowLeaf();
    }

    private void ShowLeaf()
    {
        var book = data.Books.FirstOrDefault(b => b.Id == activeBook);
        if (book is null) { ReturnToShelf(); return; }
        leaf.SuspendLayout();
        Clear(leaf);
        leaf.AutoScrollPosition = Point.Empty;
        var page = Stack(new Padding(5, 4, 5, 5), Theme.Room);
        leaf.Controls.Add(page);
        var toolbar = Theme.Flow();
        page.Controls.Add(toolbar);
        var back = Theme.Action("←  Scaffale");
        back.Click += (_, _) => ReturnToShelf();
        toolbar.Controls.Add(back);
        if (!shared)
        {
            var edit = Theme.Action("Modifica", true);
            edit.Click += (_, _) => Edit(book);
            toolbar.Controls.Add(edit);
        }
        var identity = Card(new Padding(8, 6, 8, 4));
        page.Controls.Add(identity);
        Line(identity, string.IsNullOrWhiteSpace(book.Category) ? "Senza categoria" : book.Category, Theme.Small, Theme.Accent);
        Line(identity, book.Title, Theme.Section, Theme.Ink);
        Line(identity, string.Join("  ·  ", book.Tags), Theme.Small, Theme.Muted);

        var contacts = book.Contacts ?? [];
        var folders = book.References.Where(r => r.Kind == ReferenceKind.Folder).ToArray();
        var links = book.References.Where(r => r.Kind != ReferenceKind.Folder).OrderBy(r => r.Kind).ToArray();
        var folderTone = Color.FromArgb(48, 40, 32);
        var peopleTone = Color.FromArgb(37, 46, 39);
        var linkTone = Color.FromArgb(37, 43, 53);
        var folderList = Group("RIFERIMENTI", folders.Length, folderTone, Color.FromArgb(236, 201, 153));
        if (folders.Length == 0) Line(folderList, "Nessuna cartella.", Theme.Small, Theme.Muted);
        foreach (var reference in folders) AddReference(folderList, reference, folderTone);

        var people = Group("CONTATTI", contacts.Length, peopleTone, Color.FromArgb(187, 218, 188));
        if (contacts.Length == 0) Line(people, "Nessun contatto aggiunto.", Theme.Small, Theme.Muted);
        foreach (var contact in contacts)
        {
            var card = Stack(Padding.Empty, peopleTone);
            card.Margin = new Padding(0, 0, 0, 3);
            people.Controls.Add(card);
            var toggle = ExpandButton(contact.Name, peopleTone);
            toggle.Image = personGlyph;
            toggle.TextImageRelation = TextImageRelation.ImageBeforeText;
            toggle.ImageAlign = ContentAlignment.MiddleLeft;
            card.Controls.Add(toggle);
            var details = Stack(new Padding(8, 4, 8, 4), peopleTone);
            card.Controls.Add(details);
            if (contact.Role.Length > 0) Line(details, contact.Role, Theme.Small, Theme.Muted);
            if (contact.Phone.Length > 0) AddField(details, "Telefono", contact.Phone);
            if (contact.Email.Length > 0) AddField(details, "Email", contact.Email);
            var actions = Theme.Flow();
            actions.Dock = DockStyle.Top;
            if (contact.Phone.Length > 0) actions.Controls.Add(CopyButton("Copia telefono", contact.Phone));
            if (contact.Email.Length > 0) actions.Controls.Add(CopyButton("Copia email", contact.Email));
            if (actions.Controls.Count > 0) details.Controls.Add(actions);
            else actions.Dispose();
            if (details.Controls.Count == 0) Line(details, "Nessun recapito aggiunto.", Theme.Small, Theme.Muted);
            BindDetails(toggle, details, contact.Name);
        }

        var linkList = Group("LINK", links.Length, linkTone, Color.FromArgb(190, 211, 240));
        if (links.Length == 0) Line(linkList, "Nessun link.", Theme.Small, Theme.Muted);
        foreach (var reference in links) AddReference(linkList, reference, linkTone);

        leaf.ResumeLayout(true);
        shelfView.Hide();
        leaf.Show();
        back.Focus();

        TableLayoutPanel Group(string name, int count, Color tone, Color ink)
        {
            var group = Stack(new Padding(6, 5, 6, 4), tone);
            group.Margin = new Padding(0, 0, 0, 6);
            page.Controls.Add(group);
            Line(group, $"{name}  /  {count:00}", Theme.Small, ink);
            return group;
        }

        void AddReference(TableLayoutPanel group, Reference reference, Color tone)
        {
            var folder = reference.Kind == ReferenceKind.Folder;
            var kind = reference.Kind switch { ReferenceKind.Folder => "Cartella", ReferenceKind.Maps => "Google Maps", _ => "Link web" };
            var caption = string.IsNullOrWhiteSpace(reference.Label) ? kind :
                reference.Kind == ReferenceKind.Maps ? $"{reference.Label} · Maps" : reference.Label;
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 2)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var toggle = ExpandButton(caption, tone);
            toggle.Margin = new Padding(0, 0, 4, 0);
            row.Controls.Add(toggle, 0, 0);
            var copy = CopyButton("Copia", reference.Target);
            copy.AccessibleName = folder ? "Copia percorso" : "Copia link";
            row.Controls.Add(copy, 1, 0);
            var open = CompactAction("Apri", true);
            open.AccessibleName = folder ? "Apri cartella" : reference.Kind == ReferenceKind.Maps ? "Apri Google Maps" : "Apri link nel browser";
            open.Click += async (_, _) => await OpenReference(reference, open);
            row.Controls.Add(open, 2, 0);
            group.Controls.Add(row);
            var details = Stack(new Padding(6, 0, 0, 4), tone);
            group.Controls.Add(details);
            AddField(details, folder ? "Percorso" : "Indirizzo web", reference.Target);
            if (!string.IsNullOrWhiteSpace(reference.Notes))
                Line(details, $"Note: {reference.Notes}", Theme.Small, Theme.Muted);
            BindDetails(toggle, details, caption);
        }

        TableLayoutPanel Card(Padding padding)
        {
            var card = Stack(padding, Theme.Sheet);
            card.Margin = new Padding(0, 0, 0, 5);
            return card;
        }

        void Line(TableLayoutPanel parent, string text, Font font, Color color)
        {
            var label = Theme.Text(text, font, color);
            label.Margin = new Padding(0, 0, 0, 4);
            parent.Controls.Add(label);
            void Limit() => label.MaximumSize = new Size(Math.Max(65, parent.ClientSize.Width - parent.Padding.Horizontal - 4), 0);
            parent.SizeChanged += (_, _) => Limit();
            Limit();
        }
    }

    private Button ExpandButton(string caption, Color tone)
    {
        var button = CompactAction($"▸  {caption}");
        button.AutoSize = false;
        button.AutoEllipsis = true;
        button.Dock = DockStyle.Top;
        button.Height = LogicalToDeviceUnits(28);
        button.Margin = Padding.Empty;
        button.TextAlign = ContentAlignment.MiddleLeft;
        button.BackColor = tone;
        button.AccessibleName = caption;
        return button;
    }

    private static void BindDetails(Button toggle, Control details, string caption)
    {
        details.Visible = false;
        toggle.AccessibleDescription = "Mostra i dettagli";
        toggle.Click += (_, _) =>
        {
            bool expanded = !details.Visible;
            details.Visible = expanded;
            toggle.Text = $"{(expanded ? "▾" : "▸")}  {caption}";
            toggle.AccessibleDescription = expanded ? "Nascondi i dettagli" : "Mostra i dettagli";
        };
    }

    private static TableLayoutPanel Stack(Padding padding, Color background)
    {
        var layout = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, ColumnCount = 1,
            Padding = padding, BackColor = background
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return layout;
    }

    private static void AddField(Control card, string name, string value)
    {
        card.Controls.Add(new TextBox
        {
            Text = value, AccessibleName = name, ReadOnly = true, Dock = DockStyle.Top,
            BackColor = Theme.Room, ForeColor = Theme.Ink, BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 2, 0, 2)
        });
    }

    private static Button CompactAction(string label, bool light = false)
    {
        var button = Theme.Action(label, light);
        button.Padding = new Padding(5, 0, 5, 0);
        button.Margin = new Padding(0, 0, 3, 2);
        return button;
    }

    private Button CopyButton(string label, string value)
    {
        var copy = CompactAction(label);
        copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(value); status.Text = "Copiato negli appunti."; }
            catch (ExternalException) { status.Text = "Appunti occupati. Riprova oppure seleziona e copia il testo."; }
        };
        return copy;
    }

    private async Task OpenReference(Reference reference, Button button)
    {
        button.Enabled = false;
        status.Text = "";
        try
        {
            if (!Catalog.IsValid(reference.Kind, reference.Target)) return;
            if (reference.Kind == ReferenceKind.Folder)
            {
                status.Text = "Verifica della cartella…";
                var check = Task.Run(() => Directory.Exists(reference.Target));
                if (await Task.WhenAny(check, Task.Delay(TimeSpan.FromSeconds(4))) != check || !await check)
                {
                    if (!IsDisposed && !button.IsDisposed) status.Text = "Cartella non raggiungibile. Puoi comunque copiarne il percorso.";
                    return;
                }
                if (IsDisposed || button.IsDisposed) return;
                using var explorer = Process.Start(new ProcessStartInfo(reference.Target) { UseShellExecute = true });
                status.Text = "";
            }
            else
            {
                using var browser = Process.Start(new ProcessStartInfo(reference.Target) { UseShellExecute = true });
            }
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            if (!IsDisposed && !button.IsDisposed) status.Text = "Impossibile aprire la destinazione. Puoi ancora copiarla.";
        }
        finally { if (!button.IsDisposed) button.Enabled = true; }
    }

    private void Edit(Book? book)
    {
        if (shared || !localAvailable) return;
        using var editor = new BookEditor(book, Catalog.CategoryNames(data.Books), result =>
        {
            Book[] books = book is null ? [.. data.Books, result] : data.Books.Select(b => b.Id == book.Id ? result : b).ToArray();
            return Save(data with { Books = books });
        }, book is null ? null : () => Save(data with { Books = data.Books.Where(b => b.Id != book.Id).ToArray() }));
        activeEditor = editor;
        DialogResult response;
        try { response = editor.ShowDialog(this); }
        finally { activeEditor = null; }
        if (response == DialogResult.Abort)
        {
            activeBook = null;
            RefreshCategories();
            ReturnToShelf();
            status.Text = "Libro eliminato.";
            return;
        }
        if (response != DialogResult.OK || editor.Result is not Book result) return;
        activeBook = result.Id;
        search.Clear();
        categories.SelectedIndex = 0;
        RefreshCategories();
        RefreshShelf();
        ShowLeaf();
        status.Text = "Libro salvato.";
    }

    private static void Clear(Control parent)
    {
        while (parent.Controls.Count > 0) parent.Controls[0].Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            activationTimer.Dispose();
            tray.Dispose();
            trayMenu.Dispose();
        }
        base.Dispose(disposing);
        if (disposing)
        {
            cabinetIcon.Dispose();
            personGlyph.Dispose();
        }
    }
}
