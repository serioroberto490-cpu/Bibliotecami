using Bibliotecaria;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
    Console.WriteLine($"OK: {message}");
}

var local = new Reference(ReferenceKind.Folder, "Modelli", @"C:\Cartella di prova", "Nota sintetica");
var maps = new Reference(ReferenceKind.Maps, "Zona", "https://maps.app.goo.gl/example");
var web = new Reference(ReferenceKind.Web, "Monitoraggio", "https://example.invalid/pannello", "Nota link");
var demoContact = new Contact("Contatto demo", "Assistenza", "+39 000 000 0000", "demo@example.invalid");
var cafe = new Book(Guid.NewGuid(), "Caffè", ["Modelli", "Ricorrente"], [local, maps, web], Category: "Attività", Contacts: [demoContact]);
var archive = new Book(Guid.NewGuid(), "Archivio caffè", ["Modelli"], [local], 42);
Book[] books = [cafe, archive];
Check(Catalog.Search(books, "")[0].Id == archive.Id, "Più consultati sullo scaffale");
Check(Catalog.Search(books, "caffe")[0].Id == cafe.Id, "Pertinenza prima delle consultazioni; accenti ignorati");
Check(Catalog.Search(books, "modelli caffè", "ATTIVITA").Single().Id == cafe.Id, "Ricerca e filtro categoria combinati");
Check(Catalog.Search(books, "attivita ricorrente caffe").Single().Id == cafe.Id, "Ricerca per categoria, etichetta e titolo nella stessa query");
Check(Catalog.Search(books, "", "").Single().Id == archive.Id, "Libri senza categoria ancora consultabili");
Check(Catalog.CategoryNames([.. books, archive with { Category = "ATTIVITA" }]).SequenceEqual(["Attività"]), "Categorie visibili senza doppioni");
Check(Catalog.Search(books, "assente").Length == 0, "Nessun risultato spurio");
Check(Catalog.ParseTags(" Modelli; ricorrente, modelli; ").SequenceEqual(["Modelli", "ricorrente"]), "Etichette senza doppioni");
Check(Catalog.IsValid(ReferenceKind.Folder, @"\\esempio\archivio\test"), "Condivisione UNC");
Check(Catalog.IsValid(ReferenceKind.Folder, @"\\srv.dominio.test\archivio"), "UNC con dominio");
Check(Catalog.IsValid(ReferenceKind.Folder, @"C:\"), "Radice disco");
Check(!Catalog.IsValid(ReferenceKind.Folder, @"\\?\C:\test") &&
    !Catalog.IsValid(ReferenceKind.Folder, @"..\test") && !Catalog.IsValid(ReferenceKind.Folder, @"C:\test|x"), "Percorsi non validi rifiutati");
Check(Catalog.IsValid(ReferenceKind.Maps, "https://www.google.it/maps/place/Test") &&
    Catalog.IsValid(maps.Kind, maps.Target), "Google Maps e link abbreviati");
Check(!Catalog.IsValid(ReferenceKind.Maps, "https://www.google.it.example.com/maps/place/Test") &&
    !Catalog.IsValid(ReferenceKind.Maps, "https://www.google.com/search?q=maps") &&
    !Catalog.IsValid(ReferenceKind.Maps, "http://maps.app.goo.gl/example"), "Rifiuto link non Maps o non HTTPS");
Check(Catalog.InferReferenceKind(local.Target) == ReferenceKind.Folder &&
    Catalog.InferReferenceKind(maps.Target) == ReferenceKind.Maps &&
    Catalog.InferReferenceKind(web.Target) == ReferenceKind.Web &&
    Catalog.InferReferenceKind("http://example.invalid") == ReferenceKind.Web, "Riconoscimento di cartelle, Maps e link web");
Check(Catalog.InferReferenceKind("https://utente@example.invalid") is null &&
    Catalog.InferReferenceKind("file:///C:/Esempi") is null &&
    Catalog.InferReferenceKind("javascript:alert(1)") is null, "Accessi incorporati e schemi non HTTP(S) rifiutati");

var temp = Directory.CreateTempSubdirectory("Bibliotecaria-tests-");
try
{
    var path = Path.Combine(temp.FullName, "catalogo.json");
    var store = new Catalog(path);
    Check(store.Load().Books.Length == 0, "Catalogo assente inizializzato vuoto");
    store.Save(new CatalogData(books));
    var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    store.Save(new CatalogData([Catalog.Consult(cafe, now), archive], false));
    var loaded = store.Load();
    Check(!loaded.CloseToTray && loaded.Books[0].Visits == 1 && loaded.Books[0].LastVisit == now &&
        loaded.Books[0].References.SequenceEqual(cafe.References) && loaded.Books[0].Category == "Attività",
        "Salvataggio e rilettura di categoria, riferimenti e preferenze");
    Check(loaded.Books[0].Contacts?.SequenceEqual([demoContact]) == true && loaded.Books[1].Contacts is null,
        "Contatti persistiti e cataloghi senza contatti compatibili");
    Check(loaded.Books[0].References[0].Notes == "Nota sintetica" && loaded.Books[0].References[1].Notes is null,
        "Note dei riferimenti facoltative e persistenti");
    var paths = new CatalogLocations(temp.FullName);
    Check(paths.Load().Local == path, "Percorso predefinito senza impostazioni");
    var relocated = Path.Combine(temp.FullName, "nuovo.json");
    var shared = Path.Combine(temp.FullName, "condiviso.json");
    Catalog.SaveJson(relocated, loaded, replace: false);
    Catalog.SaveJson(shared, loaded, replace: false);
    paths.Save(new(relocated, shared));
    Check(paths.Load() == new CatalogPaths(relocated, shared), "Percorsi locale e condiviso persistono separatamente");
    var sharedBefore = File.ReadAllText(shared);
    Check(new Catalog(shared).Load(allowMissing: false).Books.Any(b => b.Id == cafe.Id) &&
        File.ReadAllText(shared) == sharedBefore, "Lettura di un catalogo condiviso senza modificarlo");
    try
    {
        Catalog.SaveJson(shared, new CatalogData([]), replace: false);
        throw new InvalidOperationException("La creazione non doveva sostituire un file esistente.");
    }
    catch (IOException) { Check(File.ReadAllText(shared) == sharedBefore, "La creazione non sovrascrive file esistenti"); }
    try
    {
        paths.Save(new(shared, shared));
        throw new InvalidOperationException("Uno stesso file non può servire a entrambi i cataloghi.");
    }
    catch (InvalidDataException) { Check(paths.Load().Local == relocated, "Percorsi in conflitto rifiutati senza perdere le impostazioni"); }
    try
    {
        _ = new Catalog(Path.Combine(temp.FullName, "assente.json")).Load(allowMissing: false);
        throw new InvalidOperationException("Un catalogo condiviso mancante non doveva essere aperto.");
    }
    catch (FileNotFoundException) { Console.WriteLine("OK: file esplicitamente selezionato ma mancante non appare come catalogo vuoto"); }
    File.WriteAllText(path, "{dati errati");
    try
    {
        store.Load();
        throw new InvalidOperationException("Il catalogo errato non doveva essere aperto.");
    }
    catch (System.Text.Json.JsonException)
    {
        Check(File.ReadAllText(path) == "{dati errati", "Un catalogo non valido non viene sovrascritto");
    }
}
finally { temp.Delete(recursive: true); }
