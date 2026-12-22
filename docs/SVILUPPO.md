# Sviluppo e verifiche

Prerequisiti: Windows x64 e [SDK .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0). L'app non usa pacchetti NuGet esterni. Per i test Python e la preparazione dell'archivio serve [Python 3.11 o successivo](https://www.python.org/downloads/windows/); solo per compilare il setup serve [Inno Setup 6](https://jrsoftware.org/isdl.php) con `ISCC.exe` nel `PATH`. Per sviluppo e test non servono account, cataloghi reali o certificati. Eventuali certificati di firma vanno custoditi fuori dal repository.

Da PowerShell, nella radice del clone, quando la compilazione è autorizzata:

```powershell
dotnet build src/Bibliotecaria
dotnet run --project tests/Bibliotecaria.Tests
$env:BIBLIOTECARIA_TEST_FOLDER = Join-Path $env:LOCALAPPDATA 'Bibliotecaria-Prova'
dotnet run --project src/Bibliotecaria
Remove-Item Env:BIBLIOTECARIA_TEST_FOLDER
```

I test C# usano dati sintetici e controllano ricerca, filtri, ordinamento, riferimenti ammessi e salvataggio. I test dello script Python si lanciano con `python -B -m unittest discover -s tests -p "test_*.py"`.

Per il collaudo interattivo, imposta `$env:BIBLIOTECARIA_TEST_FOLDER` su una cartella temporanea dedicata prima di avviare la build Debug. Il catalogo e l'istanza di prova sono separati da quelli normali. Riusa la stessa cartella per provare la persistenza; a fine prova rimuovi la variabile con `Remove-Item Env:BIBLIOTECARIA_TEST_FOLDER`. La build Release ignora la variabile.

Verifica interattiva Windows: creare un libro con più etichette, due cartelle e un link Maps; filtrarlo, modificarlo, copiarne un percorso, aprire una cartella locale e provare una condivisione non raggiungibile. Aprire più volte un libro e riavviare per confermare l'ordine. Verificare `X`, clic sull'icona, `Esci`, apertura di una seconda istanza, uso da tastiera e leggibilità con il ridimensionamento dello schermo.

## Portatile di prova

Con compilazione locale autorizzata, chiudi l'eventuale copia di prova con **Esci** e aggiorna sempre la stessa cartella dopo le modifiche:

```powershell
.\tools\prepare_portable.cmd
.\dist\portable\Bibliotecaria-Prova.cmd
```

Il primo comando prepara una build Debug x64 autonoma in `dist/portable/app/` e copia il launcher. Il secondo la avvia con un catalogo di prova separato in `%LOCALAPPDATA%\Bibliotecaria-Prova`. Usa il launcher: l'eseguibile avviato direttamente utilizza il profilo ordinario. La cartella `dist/portable/` è rigenerabile, non contiene i dati di prova e non è un archivio di release. Per il setup usa [RELEASES.md](RELEASES.md).
