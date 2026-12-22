# Bibliotecaria 0.2.1

Bibliotecaria è uno schedario personale per **Windows x64**. Se lavori con cartelle sparse tra PC e rete, puoi riunire percorsi, contatti e link in un libro e ritrovarli dal pannello sul lato destro dello schermo. L'app non copia né indicizza i documenti.

[Release su GitHub](https://github.com/serioroberto490-cpu/Bibliotecami/releases) · [Primo avvio](#installazione-e-primo-avvio) · [Guida rapida](docs/GUIDA.md) · [Changelog](docs/CHANGELOG.md)

## Installazione e primo avvio

1. Se disponibile tra gli allegati della release, scarica `Bibliotecaria-Setup-0.2.1.exe`. Per un repository privato serve l'accesso. Il setup locale 0.2.1 non è firmato; consulta le [note della versione](docs/releases/v0.2.1.md).
2. Se aggiorni l'app, scegli **Esci** dal menu dell'icona vicino all'orologio. Esegui il setup per il tuo utente, senza disinstallare la versione precedente. Il runtime .NET è incluso.
3. Apri **Bibliotecaria** da Start. Con **Nuovo libro** (`Ctrl+N`) crea ad esempio “Manuali”, scegli la categoria “Officina”, inserisci l'etichetta “Istruzioni” e usa **Sfoglia…** per aggiungere una cartella. Premi **Salva libro**.

## Usare lo scaffale

- **Cerca** con `Ctrl+F` per titolo, categoria o etichetta, anche senza accenti. Il menu delle categorie restringe i risultati. Sullo scaffale salgono i libri più consultati; nelle ricerche conta prima la pertinenza.
- **Apri un libro** dal dorso. In **Riferimenti** e **Link** puoi copiare o aprire cartelle, pagine web e Google Maps. Espandi il nome per leggere indirizzo e note. In **Contatti** trovi telefono ed email.
- **Torna alla ricerca** dall'icona a schedario vicino all'orologio. Per impostazione iniziale la `X` nasconde la finestra; puoi cambiare questa preferenza dal menu dell'icona.

## Dati e privacy

Il catalogo locale funziona offline e senza account. Contiene anche note, recapiti, contatori e preferenza di chiusura. I documenti restano dove sono. Per aprire cartelle di rete o pagine web servono la connessione e i relativi permessi.

In **Impostazioni** puoi cambiare il file locale, esportare una copia o leggere un catalogo condiviso da una cartella sincronizzata. L'esportazione non si aggiorna automaticamente. I file non sono cifrati: condividili solo con chi è autorizzato.

Per un backup, esci dall'app e copia il catalogo attivo (di default `%LOCALAPPDATA%\Bibliotecaria\catalogo.json`) in una posizione sicura. Per ripristinarlo, conserva prima il file attuale, poi seleziona la copia da **Impostazioni → Dove salvi i tuoi libri**. I percorsi sono salvati separatamente in `%LOCALAPPDATA%\Bibliotecaria\impostazioni.json`.

## Sviluppo

Con Windows e SDK .NET 8, dalla radice del clone:

```powershell
dotnet build src/Bibliotecaria
dotnet run --project tests/Bibliotecaria.Tests
dotnet run --project src/Bibliotecaria
```

`src/Bibliotecaria/` contiene l'app, `tests/` le verifiche, `installer/` il setup e `tools/` gli script. Per prove con dati isolati, portatile e prerequisiti aggiuntivi consulta [Sviluppo](docs/SVILUPPO.md). Per compilare e archiviare un installer segui la [procedura di rilascio](docs/RELEASES.md).

## Crediti

**RS ecosystem**
