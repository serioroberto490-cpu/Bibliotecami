# Sviluppo e verifiche

Prerequisiti: Windows e SDK .NET 8. L'app non usa pacchetti NuGet esterni. Per la preparazione dell'archivio di rilascio serve Python 3.11 o successivo; per compilare il setup serve Inno Setup 6.

Da PowerShell, quando la compilazione è autorizzata:

```powershell
dotnet run --project tests/Bibliotecaria.Tests
dotnet run --project src/Bibliotecaria
```

I test C# usano dati sintetici e controllano ricerca, filtri, ordinamento, riferimenti ammessi e salvataggio. I test dello script Python si lanciano con `python -B -m unittest discover -s tests -p "test_*.py"`.

Per il collaudo interattivo, imposta `$env:BIBLIOTECARIA_TEST_FOLDER` su una cartella temporanea dedicata prima di avviare la build Debug. Il catalogo e l'istanza di prova sono separati da quelli normali. Riusa la stessa cartella per provare la persistenza; a fine prova rimuovi la variabile con `Remove-Item Env:BIBLIOTECARIA_TEST_FOLDER`. La build Release ignora la variabile.

Verifica interattiva Windows: creare un libro con più etichette, due cartelle e un link Maps; filtrarlo, modificarlo, copiarne un percorso, aprire una cartella locale e provare una condivisione non raggiungibile. Aprire più volte un libro e riavviare per confermare l'ordine. Verificare `X`, clic sull'icona, `Esci`, apertura di una seconda istanza, uso da tastiera e leggibilità con il ridimensionamento dello schermo.
