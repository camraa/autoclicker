# Auto Clic

Cliqueur automatique pour Windows 10 / 11 : boutons à position fixe, détection de boutons à l'écran
(image et texte), macro de touches, alertes et télécommande sur téléphone. Interface façon macOS.

**Télécharger** : **[AutoClic.exe](https://github.com/camraa/autoclicker/releases/latest/download/AutoClic.exe)** (avec ta config) · **[AutoClic-client.exe](https://github.com/camraa/autoclicker/releases/latest/download/AutoClic-client.exe)** (sans config, à donner). Un seul fichier, rien à installer.

![Menu](docs/menu.png)

- Mode d'emploi : [LISEZ-MOI.txt](LISEZ-MOI.txt)
- Audit et améliorations possibles : [AUDIT.md](AUDIT.md)
- Code 2.6.0 (C#, .NET Framework 4.8) : `src/` ; ancienne version PowerShell : `v1/`

## Compiler

Rien à installer : Windows 10 / 11 suffit (.NET Framework 4.8 et la lecture de texte sont déjà dans Windows).

    Double-clic sur COMPILER.bat                                  -> dist\AutoClic.exe (config perso intégrée)
    powershell -ExecutionPolicy Bypass -File build.ps1            -> pareil, en ligne de commande
    powershell -ExecutionPolicy Bypass -File build.ps1 -Client    -> + dist\AutoClic-client.exe (sans config)
    powershell -ExecutionPolicy Bypass -File build.ps1 -Tests     -> + tests

Un seul fichier : l'exe n'a besoin de rien à côté de lui (réglages, images et journal dans `%LOCALAPPDATA%\AutoClic`).
Au premier lancement, `build.ps1` télécharge le compilateur C# officiel de Microsoft (paquet NuGet
`Microsoft.Net.Compilers.Toolset`, version figée, empreinte SHA-256 vérifiée) dans `build\`, une seule fois.
Les réglages d'une ancienne version portable (`dist\AutoClic\boutons.json`) y sont copiés automatiquement.