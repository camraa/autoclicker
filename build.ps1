# Compile Auto Clic en UN SEUL fichier : dist\AutoClic.exe (avec la config perso intégrée).
#
#   powershell -ExecutionPolicy Bypass -File build.ps1            -> dist\AutoClic.exe
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Client    -> + dist\AutoClic-client.exe (sans config perso)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Tests     -> + lance les tests
#
# Rien à installer : Windows 10 / 11 suffit (.NET Framework 4.8 et la lecture de texte sont déjà dans Windows).
# Seul le compilateur C# officiel de Microsoft (paquet NuGet Microsoft.Net.Compilers.Toolset, version figée,
# empreinte SHA-256 vérifiée) est téléchargé, une seule fois, dans build\.
# L'exe n'a besoin de rien à côté de lui : réglages, images et journal vont dans %LOCALAPPDATA%\AutoClic.
param([switch]$Client, [switch]$Tests)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$src = Join-Path $root 'src'
$build = Join-Path $root 'build'
$dist = Join-Path $root 'dist'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$winmd = Join-Path $env:WINDIR 'System32\WinMetadata'

[xml]$proj = Get-Content (Join-Path $src 'AutoClic.csproj')
$version = ($proj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version

# ---------- Compilateur C# (une seule fois) ----------
$roslynVer = '4.14.0'
$roslynSha = '941A9CF3EA618D88D01A3DD6B1A45A06BCF07716A9F81CE4031CAA3EDD24A845'
$tools = Join-Path $build "compilateur-$roslynVer"
$csc = Join-Path $tools 'tasks\net472\csc.exe'
if (-not (Test-Path $csc)) {
    Write-Host "Téléchargement du compilateur C# de Microsoft (une seule fois, 22 Mo)..."
    New-Item -ItemType Directory -Force $build | Out-Null
    $pkg = Join-Path $build 'compilateur.zip'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $ProgressPreference = 'SilentlyContinue'
    Invoke-WebRequest -UseBasicParsing -OutFile $pkg `
        "https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/$roslynVer/microsoft.net.compilers.toolset.$roslynVer.nupkg"
    if ((Get-FileHash $pkg -Algorithm SHA256).Hash -ne $roslynSha) {
        Remove-Item $pkg -Force
        throw 'Le compilateur téléchargé n''a pas la bonne empreinte : refusé.'
    }
    if (Test-Path $tools) { Remove-Item $tools -Recurse -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($pkg, $tools)
    Remove-Item $pkg -Force
}

if (-not (Test-Path (Join-Path $winmd 'Windows.Media.winmd'))) { throw "Introuvable : $winmd (Windows 10 ou 11 requis)" }
if (-not (Test-Path (Join-Path $src 'app.ico'))) { & (Join-Path $root 'tools\make-icon.ps1') }
New-Item -ItemType Directory -Force $build, $dist | Out-Null

# ---------- Fichiers générés ----------
# Mode d'emploi intégré à l'exe (sans la partie développeur)
$readme = [IO.File]::ReadAllText((Join-Path $root 'LISEZ-MOI.txt'), [Text.Encoding]::UTF8)
$dev = $readme.IndexOf('POUR LE DÉVELOPPEUR')
if ($dev -gt 0) { $readme = $readme.Substring(0, $dev).TrimEnd() + "`r`n" }
$appReadme = Join-Path $build 'LISEZ-MOI-app.txt'
[IO.File]::WriteAllText($appReadme, $readme, (New-Object Text.UTF8Encoding($true)))

# Version, nom et description de l'exe (Propriétés > Détails)
$info = Join-Path $build 'AssemblyInfo.cs'
$desc = ($proj.Project.PropertyGroup | Where-Object { $_.Description } | Select-Object -First 1).Description
[IO.File]::WriteAllText($info, @"
[assembly: System.Reflection.AssemblyTitle("Auto Clic")]
[assembly: System.Reflection.AssemblyProduct("Auto Clic")]
[assembly: System.Reflection.AssemblyDescription("$desc")]
[assembly: System.Reflection.AssemblyVersion("$version.0")]
[assembly: System.Reflection.AssemblyFileVersion("$version.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("$version")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("AutoClic.Tests")]
"@, (New-Object Text.UTF8Encoding($true)))

# ---------- Références : uniquement ce qui est déjà dans Windows ----------
$refs = @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Runtime.Serialization.dll',
          'System.Xml.dll', 'System.Net.Http.dll', 'System.Runtime.WindowsRuntime.dll', 'System.Runtime.dll', 'System.Threading.Tasks.dll',
          'System.Runtime.InteropServices.WindowsRuntime.dll') |
        ForEach-Object { Join-Path $fw $_ } | Where-Object { Test-Path $_ } | ForEach-Object { "/reference:$_" }
$refs += Get-ChildItem $winmd -Filter '*.winmd' | ForEach-Object { "/reference:" + $_.FullName }
$common = @('/nologo', '/noconfig', '/optimize+', '/deterministic', '/langversion:latest', '/nullable:disable',
            '/platform:anycpu', '/utf8output', '/codepage:65001', '/define:TRACE;NETFRAMEWORK;NET48', '/nowarn:1701,1702')

function Build-Exe([string]$out, [bool]$withPresets) {
    $res = @("/resource:$(Join-Path $src 'app.ico'),AutoClic.app.ico", "/resource:$appReadme,AutoClic.LISEZ-MOI.txt")
    if ($withPresets) {
        foreach ($p in Get-ChildItem (Join-Path $src 'presets') -Filter '*.json') { $res += "/resource:$($p.FullName),AutoClic.presets.$($p.BaseName).json" }
    }
    $files = @(Get-ChildItem $src -Filter '*.cs' | ForEach-Object FullName) + $info
    & $csc @common /target:winexe "/out:$out" "/win32icon:$(Join-Path $src 'app.ico')" "/win32manifest:$(Join-Path $src 'app.manifest')" @refs @res @files
    if ($LASTEXITCODE -ne 0) { throw "La compilation de $out a échoué" }
}

# ---------- Anciennes sorties (dist\AutoClic\, dist\client\, zip) ----------
$old = Join-Path $dist 'AutoClic'
if (Test-Path (Join-Path $old 'boutons.json')) {
    # Réglages de l'ancienne version portable : copiés là où le nouvel exe les cherche (rien n'est supprimé)
    $data = Join-Path $env:LOCALAPPDATA 'AutoClic'
    if (-not (Test-Path (Join-Path $data 'boutons.json'))) {
        New-Item -ItemType Directory -Force $data | Out-Null
        Copy-Item (Join-Path $old 'boutons.json') $data
        if (Test-Path (Join-Path $old 'images')) { Copy-Item (Join-Path $old 'images') $data -Recurse -Force }
        Write-Host "Réglages copiés de $old vers $data"
    }
}
foreach ($f in (Join-Path $old 'AutoClic.exe'), (Join-Path $old 'LISEZ-MOI.txt'), (Join-Path $dist 'client')) {
    if (Test-Path $f) { Remove-Item $f -Recurse -Force }
}
Get-ChildItem $dist -Filter 'AutoClic-*-client.zip' -ErrorAction SilentlyContinue | Remove-Item -Force
if ((Test-Path $old) -and -not (Get-ChildItem $old -Force)) { Remove-Item $old -Force }

# ---------- Compilation ----------
Write-Host "Compilation d'Auto Clic $version..."
$exe = Join-Path $dist 'AutoClic.exe'
Build-Exe $exe $true
Write-Host ("OK : {0} ({1} Ko)" -f $exe, [Math]::Round((Get-Item $exe).Length / 1KB))
if ($Client) {
    $exeClient = Join-Path $dist 'AutoClic-client.exe'
    Build-Exe $exeClient $false
    Write-Host ("OK : {0} ({1} Ko, sans config perso)" -f $exeClient, [Math]::Round((Get-Item $exeClient).Length / 1KB))
}

# ---------- Tests ----------
if ($Tests) {
    $t = Join-Path $build 'tests'
    New-Item -ItemType Directory -Force $t | Out-Null
    Copy-Item $exe $t -Force
    $testExe = Join-Path $t 'AutoClic.Tests.exe'
    & $csc @common /target:exe "/out:$testExe" "/reference:$(Join-Path $t 'AutoClic.exe')" @refs (Join-Path $root 'tests\AutoClic.Tests\Program.cs')
    if ($LASTEXITCODE -ne 0) { throw 'La compilation des tests a échoué' }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw "$LASTEXITCODE test(s) en échec" }
}
