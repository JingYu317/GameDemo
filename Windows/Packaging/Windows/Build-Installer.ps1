[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$BuildDirectory,
    [Parameter(Mandatory)][string]$MakeNsis,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$gameRoot = (Resolve-Path -LiteralPath $BuildDirectory).Path.TrimEnd('\')
$compiler = (Resolve-Path -LiteralPath $MakeNsis).Path
$work = (New-Item -ItemType Directory -Force -Path (Join-Path $project ".work/WindowsInstaller/manifest-$Version")).FullName
$release = (New-Item -ItemType Directory -Force -Path (Join-Path $project 'Build/Installers')).FullName
$installerName = "失控车间_$($Version)_Windows_x64_试玩安装.exe"
$draft = Join-Path $work $installerName
$output = Join-Path $release $installerName

$fixedFiles = @('失控车间.exe', 'UnityPlayer.dll', 'UnityCrashHandler64.exe')
$payload = foreach ($name in $fixedFiles) {
    $file = Get-Item -LiteralPath (Join-Path $gameRoot $name)
    [pscustomobject]@{ File = $file; Target = $name; Folder = '' }
}
foreach ($folder in @('失控车间_Data', 'MonoBleedingEdge')) {
    $path = Join-Path $gameRoot $folder
    if (!(Test-Path -LiteralPath $path -PathType Container)) { throw "Missing game directory $path" }
    $payload += foreach ($file in Get-ChildItem -LiteralPath $path -File -Recurse) {
        if ($file.Extension -in '.pdb', '.mdb', '.log') { continue }
        $target = $file.FullName.Substring($gameRoot.Length + 1)
        [pscustomobject]@{ File = $file; Target = $target; Folder = (Split-Path $target) }
    }
}
foreach ($name in @('LiberationSans-OFL.txt', 'NotoSansSC-LICENSE.txt', 'NotoSerifSC-OFL.txt')) {
    $file = Get-Item -LiteralPath (Join-Path $project "Assets/Demo/Licenses/$name")
    $payload += [pscustomobject]@{ File = $file; Target = "Licenses\$name"; Folder = 'Licenses' }
}

$install = foreach ($directory in $payload | Group-Object Folder) {
    if ($directory.Name) { 'SetOutPath "$INSTDIR\{0}"' -f $directory.Name }
    else { 'SetOutPath "$INSTDIR"' }
    foreach ($entry in $directory.Group) { 'File "{0}"' -f $entry.File.FullName }
}
$uninstall = foreach ($entry in $payload) { 'Delete "$INSTDIR\{0}"' -f $entry.Target }
$folders = foreach ($entry in $payload) {
    $directory = $entry.Folder
    while ($directory) {
        $directory
        $directory = Split-Path $directory
    }
}
$uninstall += $folders | Sort-Object -Unique | Sort-Object Length -Descending |
    ForEach-Object { 'RMDir "$INSTDIR\{0}"' -f $_ }

$installManifest = Join-Path $work 'install.nsh'
$uninstallManifest = Join-Path $work 'uninstall.nsh'
$utf8 = [Text.UTF8Encoding]::new($true)
[IO.File]::WriteAllLines($installManifest, [string[]]$install, $utf8)
[IO.File]::WriteAllLines($uninstallManifest, [string[]]$uninstall, $utf8)

Add-Type -AssemblyName System.Drawing
$iconPath = Join-Path $work 'NightShift.ico'
$icon = [Drawing.Icon]::ExtractAssociatedIcon((Join-Path $gameRoot '失控车间.exe'))
$stream = [IO.File]::Create($iconPath)
try { $icon.Save($stream) }
finally { $stream.Dispose(); $icon.Dispose() }

$size = [int][Math]::Ceiling((($payload.File | Measure-Object Length -Sum).Sum) / 1KB)
$compilerArguments = @(
    '/V2', '/INPUTCHARSET', 'UTF8',
    "/DGAME_VERSION=$Version", "/DOUTPUT_FILE=$draft", "/DSETUP_ICON=$iconPath",
    "/DINSTALL_MANIFEST=$installManifest", "/DUNINSTALL_MANIFEST=$uninstallManifest", "/DINSTALL_SIZE_KB=$size",
    (Join-Path $PSScriptRoot 'NightShift.nsi')
)
& $compiler @compilerArguments
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $draft)) { throw 'Installer compilation failed' }
Copy-Item -LiteralPath $draft -Destination $output
Get-Item -LiteralPath $output
