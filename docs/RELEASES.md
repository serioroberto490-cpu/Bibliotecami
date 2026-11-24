# Rilascio Windows

1. Allinea `Directory.Build.props`, README, UI (che legge la versione dell'assembly), changelog e `docs/releases/vX.Y.Z.md`.
2. **Solo su richiesta esplicita**, verifica i sorgenti e compila il setup. Da PowerShell, con Inno Setup 6 nel `PATH`, per la versione corrente:

   ```powershell
   dotnet publish src/Bibliotecaria -c Release -r win-x64 --self-contained true -o build/publish
   $version = ([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.Version
   ISCC.exe "/DAppVersion=$version" installer/Bibliotecaria.iss
   python -B tools/prepare_release.py $version "build/setup/Bibliotecaria-Setup-$version.exe"
   ```

3. Prova installazione senza amministratore, avvio dal menu Start, collegamento desktop facoltativo, aggiornamento con catalogo esistente e disinstallazione da Impostazioni. Esci dall'app prima di aggiornare o disinstallare. Il setup per utente non rimuove il catalogo locale. Controlla versione, firma effettiva (se non firmato, dichiararlo) e SHA-256. Non chiedere di disabilitare le protezioni di Windows.
4. Conserva `Bibliotecaria-Setup-X.Y.Z.exe`, `.exe.sha256`, `release.json` ed eventuale report reale in `dist/releases/vX.Y.Z/`. Lo script non firma né attesta test o commit; lascia `source_commit: null`. Se trova contenuti incompatibili, si ferma. Non sovrascrivere un rilascio storico.
5. Pubblica separatamente e solo su richiesta: GitHub Release con note e allegati verificati. Un push non autorizza tag, release o upload. Il catalogo reale non entra nei pacchetti.
