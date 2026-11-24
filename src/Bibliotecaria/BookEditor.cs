using System.Runtime.InteropServices;

namespace Bibliotecaria;

internal sealed class BookEditor : Form
{
    private readonly Book? original;
    private readonly Func<Book, bool> persist;
    private readonly TextBox title = Field("Titolo");
    private readonly TextBox tags = Field("Etichette");
    private readonly ComboBox category = new() { AccessibleName = "Categoria", Dock = DockStyle.Top, MaxLength = 80 };
    private Contact[] contacts;
    private readonly DataGridView references = new()
    {
        Dock = DockStyle.Fill, BackgroundColor = Theme.Steel, BorderStyle = BorderStyle.FixedSingle,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.CellSelect, MultiSelect = false, AccessibleName = "Riferimenti del libro"
    };
    private readonly Label feedback = Theme.Text("", Theme.Small);
    public Book? Result { get; private set; }

    public BookEditor(Book? book, string[] categories, Func<Book, bool> persist, Func<bool>? delete = null)
    {
        original = book;
        contacts = book?.Contacts ?? [];
        this.persist = persist;
        Text = book is null ? "Nuovo libro" : "Modifica libro";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = Theme.Body;
        BackColor = Theme.Room;
        ForeColor = Theme.Accent;
        MinimumSize = new Size(645, 460);
        ClientSize = new Size(760, 520);
        title.Text = book?.Title ?? "";
        title.MaxLength = 180;
        category.Items.AddRange(categories);
        category.Text = book?.Category ?? "";
        category.BackColor = Theme.Sheet;
        category.ForeColor = Theme.Ink;
        category.Margin = new Padding(0, 0, 0, 8);
        tags.Text = book is null ? "" : string.Join(", ", book.Tags);
        tags.MaxLength = 1500;
        tags.PlaceholderText = "Es. Contabilità, Ricorrente";

        var layout = new TableLayoutPanel { ColumnCount = 1, RowCount = 12, Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 10) };
        for (int i = 0; i < 12; i++)
            layout.RowStyles.Add(i == 8 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);
        layout.Controls.Add(Theme.Text(Text, Theme.Section), 0, 0);
        layout.Controls.Add(Theme.Text("Titolo"), 0, 1);
        layout.Controls.Add(title, 0, 2);
        layout.Controls.Add(Theme.Text("Categoria (scegline una o scrivine una nuova)"), 0, 3);
        layout.Controls.Add(category, 0, 4);
        layout.Controls.Add(Theme.Text("Etichette (separate da virgola o punto e virgola)"), 0, 5);
        layout.Controls.Add(tags, 0, 6);
        layout.Controls.Add(Theme.Text("Cartelle e link · nome e note sono facoltativi"), 0, 7);
        layout.Controls.Add(references, 0, 8);
        references.DefaultCellStyle.BackColor = Theme.Sheet;
        references.DefaultCellStyle.ForeColor = Theme.Ink;
        references.DefaultCellStyle.SelectionBackColor = Color.FromArgb(86, 74, 55);
        references.DefaultCellStyle.SelectionForeColor = Color.White;
        references.GridColor = Color.FromArgb(83, 78, 67);
        references.EnableHeadersVisualStyles = false;
        references.ColumnHeadersDefaultCellStyle.BackColor = Theme.Steel;
        references.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Accent;
        references.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        references.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nome (facoltativo)", FillWeight = 30, MaxInputLength = 150, SortMode = DataGridViewColumnSortMode.NotSortable });
        references.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Percorso o link", FillWeight = 65, SortMode = DataGridViewColumnSortMode.NotSortable });
        references.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Note", FillWeight = 45, MaxInputLength = 2000, SortMode = DataGridViewColumnSortMode.NotSortable });

        var controls = Theme.Flow();
        var add = Theme.Action("+ Percorso o link");
        add.Click += (_, _) => AddRow(focus: true);
        var browse = Theme.Action("Sfoglia…");
        browse.Click += (_, _) =>
        {
            using var picker = new FolderBrowserDialog { Description = "Scegli una cartella da aggiungere al libro", UseDescriptionForTitle = true };
            if (picker.ShowDialog(this) == DialogResult.OK) AddRow(target: picker.SelectedPath);
        };
        var paste = Theme.Action("Incolla uno per riga");
        paste.Click += (_, _) => PasteReferences();
        var remove = Theme.Action("Rimuovi riga");
        remove.Click += (_, _) =>
        {
            if (references.CurrentRow is not { } row) return;
            references.CancelEdit();
            references.Rows.Remove(row);
        };
        controls.Controls.AddRange([add, browse, paste, remove]);
        layout.Controls.Add(controls, 0, 9);

        feedback.MinimumSize = new Size(0, 19);
        layout.Controls.Add(feedback, 0, 10);
        var bottom = Theme.Flow();
        var save = Theme.Action("Salva libro", true);
        save.Click += (_, _) => Commit();
        var cancel = Theme.Action("Annulla");
        cancel.DialogResult = DialogResult.Cancel;
        CancelButton = cancel;
        var sign = Theme.Text($"Bibliotecaria {Program.Version}  ·  RS ecosystem", Theme.Small, Theme.Muted);
        sign.Anchor = AnchorStyles.None;
        var end = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty };
        var people = Theme.Action(ContactCaption());
        people.Click += (_, _) =>
        {
            using var editor = new ContactEditor(contacts);
            if (editor.ShowDialog(this) != DialogResult.OK) return;
            contacts = editor.Contacts;
            people.Text = ContactCaption();
        };
        bottom.Controls.AddRange([save, people, cancel]);
        if (book is not null && delete is not null)
        {
            var removeBook = Theme.Action("Elimina libro");
            removeBook.ForeColor = Color.FromArgb(239, 157, 145);
            removeBook.Click += (_, _) =>
            {
                if (MessageBox.Show(this, $"Eliminare «{book.Title}» dal catalogo?\nLe cartelle originali non verranno toccate.",
                        "Elimina libro", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) == DialogResult.Yes && delete())
                    DialogResult = DialogResult.Abort;
            };
            bottom.Controls.Add(removeBook);
        }
        end.Controls.Add(bottom, 0, 0);
        end.Controls.Add(sign, 0, 1);
        layout.Controls.Add(end, 0, 11);
        if (book is not null)
            foreach (var item in book.References) AddRow(item.Label, item.Target, notes: item.Notes);
        else AddRow();
        Shown += (_, _) => title.Focus();
    }

    private string ContactCaption() => $"Contatti ({contacts.Length})…";

    private static TextBox Field(string label) => new()
    {
        AccessibleName = label, Dock = DockStyle.Top, BackColor = Theme.Sheet, ForeColor = Theme.Ink,
        Margin = new Padding(0, 0, 0, 8)
    };

    private void AddRow(string label = "", string target = "", bool focus = false, string? notes = null)
    {
        var i = references.Rows.Add(label, target, notes ?? "");
        if (focus)
        {
            references.CurrentCell = references.Rows[i].Cells[1];
            references.Focus();
            references.BeginEdit(true);
        }
    }

    private void PasteReferences()
    {
        references.EndEdit();
        string content;
        try { content = Clipboard.GetText(); }
        catch (ExternalException) { feedback.Text = "Gli appunti sono occupati. Riprova."; return; }
        var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) { feedback.Text = "Copia prima i percorsi o i link negli appunti."; return; }
        var added = 0;
        foreach (var raw in lines)
        {
            var line = Unquote(raw);
            if (Catalog.InferReferenceKind(line) is null) continue;
            AddRow(target: line);
            added++;
        }
        feedback.Text = $"{added} riferimenti aggiunti. {lines.Length - added} righe non valide ignorate.";
    }

    private static string Unquote(string value) =>
        (value.Length >= 2 && value[0] == '"' && value[^1] == '"' ? value[1..^1] : value).Trim();

    private void Commit()
    {
        if (!references.EndEdit()) return;
        var name = title.Text.Trim();
        if (name.Length == 0) { feedback.Text = "Inserisci un titolo."; title.Focus(); return; }
        var parsedTags = Catalog.ParseTags(tags.Text);
        if (parsedTags.Length == 0) { feedback.Text = "Aggiungi almeno un’etichetta."; tags.Focus(); return; }
        var items = new List<Reference>();
        foreach (DataGridViewRow row in references.Rows)
        {
            var label = (row.Cells[0].Value as string ?? "").Trim();
            var target = Unquote((row.Cells[1].Value as string ?? "").Trim());
            var notes = (row.Cells[2].Value as string ?? "").Trim();
            if (label.Length == 0 && target.Length == 0 && notes.Length == 0) continue;
            if (Catalog.InferReferenceKind(target) is not { } kind)
            {
                feedback.Text = "Usa un percorso assoluto, una condivisione UNC o un link HTTP(S) completo.";
                references.CurrentCell = row.Cells[1];
                references.Focus();
                return;
            }
            items.Add(new Reference(kind, label, target, notes.Length == 0 ? null : notes));
        }
        if (items.Count == 0) { feedback.Text = "Aggiungi almeno un percorso o un link."; return; }
        var group = category.Text.Trim();
        var result = new Book(original?.Id ?? Guid.NewGuid(), name, parsedTags, items.ToArray(),
            original?.Visits ?? 0, original?.LastVisit, group.Length == 0 ? null : group, contacts);
        if (!persist(result)) return;
        Result = result;
        DialogResult = DialogResult.OK;
    }
}
