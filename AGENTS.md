# Bibliotecaria

- App desktop Windows, WinForms/.NET 8, catalogo personale esclusivamente locale. Non usare dati aziendali nei sorgenti, nei test, nei log di verifica o nei pacchetti.
- La versione dei sorgenti è in `Directory.Build.props`; mantieni allineati README, UI, metadati del setup, changelog e note. Il piè di pagina mostra nome, versione e firma `RS ecosystem`. Non confondere la versione dei sorgenti con l'ultimo pacchetto realmente compilato.
- Per il rilascio Windows usa `dist/releases/vX.Y.Z/Bibliotecaria-Setup-X.Y.Z.exe`, il relativo `.exe.sha256`, l'eventuale report di verifica e `release.json`. `dist/` è esclusa da Git. Conserva le release precedenti, non sovrascrivere contenuti incompatibili e non inventare firme, verifiche o provenienza; `source_commit` resta `null` se non verificato.
- `tools/prepare_release.py` archivia un setup già prodotto e ne genera checksum e manifest senza compilare o pubblicare. Procedura: [docs/RELEASES.md](docs/RELEASES.md).
- Nessuna build, staging Git, commit, tag, push o pubblicazione senza richiesta esplicita. Un push non autorizza una GitHub Release. Non modificare progetti usati come riferimento.
