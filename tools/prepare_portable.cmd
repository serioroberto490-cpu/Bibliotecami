@echo off
setlocal
pushd "%~dp0.." || exit /b 1
rem Aggiorna solo i binari di prova. Il catalogo non va nella cartella distribuibile.
dotnet publish src/Bibliotecaria -c Debug -r win-x64 --self-contained true -o dist/portable/app
if errorlevel 1 goto failed
copy /Y "tools\Bibliotecaria-Prova.cmd" "dist\portable\Bibliotecaria-Prova.cmd" >nul
if errorlevel 1 goto failed
echo Pronta: dist\portable\Bibliotecaria-Prova.cmd
popd
exit /b 0

:failed
popd
exit /b 1
