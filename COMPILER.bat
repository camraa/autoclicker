@echo off
rem Double-clic : compile Auto Clic -> dist\AutoClic.exe (rien a installer, voir build.ps1).
rem Options possibles : COMPILER.bat -Client   /   COMPILER.bat -Tests
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" %*
if errorlevel 1 (echo. & echo [ERREUR] La compilation a echoue : copie le message ci-dessus.) else (echo. & echo OK : dist\AutoClic.exe)
pause
