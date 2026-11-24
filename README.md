# Bibliotecaria 0.2.1

Uno schedario personale per Windows: un pannello sul lato destro dello schermo, con ripiani industriali e dorsi verticali. Ogni libro raccoglie cartelle locali o di rete, contatti e link web (anche Google Maps). Il catalogo non copia né indicizza i documenti.

- Cerca per titolo, categoria o etichetta, anche senza accenti; restringi lo scaffale con il menu delle categorie.
- I libri più consultati salgono sullo scaffale; con una ricerca ha precedenza la pertinenza.
- Copia i percorsi, apri le cartelle in Esplora file o apri un link nel browser.
- Riporta in primo piano la finestra dall'icona vicino all'orologio. Per uscire davvero, usa **Esci** nel menu dell'icona.

I dati sono salvati di default in `%LOCALAPPDATA%\Bibliotecaria\catalogo.json`. Da **Impostazioni** puoi vedere o cambiare il file locale, esportare una copia e aprire in sola lettura un catalogo in una cartella sincronizzata, ad esempio Google Drive. Non serve collegare un account all'app. I cataloghi non sono cifrati: condividili solo con chi è autorizzato a vederne titoli, contatti, percorsi e link.

Per avviare dai sorgenti, con l'SDK .NET 8 installato: `dotnet run --project src/Bibliotecaria`. Il setup Windows per utente è archiviato localmente in `dist/releases/v0.2.1/`; vedi le [note della versione](docs/releases/v0.2.1.md) e la [procedura di rilascio](docs/RELEASES.md).

[Guida rapida](docs/GUIDA.md) · [Sviluppo e verifiche](docs/SVILUPPO.md) · [Changelog](docs/CHANGELOG.md)

**RS ecosystem**
