param(
    [switch]$Uninstall,
    [string]$Destination = (Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\LeiaDesktopCompanion'),
    [switch]$NoShortcut
)

$ErrorActionPreference = 'Stop'
$Destination = [IO.Path]::GetFullPath($Destination).TrimEnd('\')
$exe = Join-Path $Destination 'Leia.exe'
$mark = Join-Path $Destination '.leia-install'
$entry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LeiaDesktopCompanion'
$runPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Leia - Desktop Companion.lnk'
$runtime = @('Leia.exe','Leia.exe.config','Assets\animations.json','Assets\leia-atlas.png',
    'Assets\leia.ico','Assets\ritratto.png','Assets\party.png','Assets\butterfly.png','Assets\purr.wav','Assets\meow.wav')
$optional = @('README.md','LICENSE','LICENSES.md','docs\Report-test.md','docs\Tecnica.md','setup.ps1','Installa Leia.cmd')
$files = $runtime + $optional

if (Get-Process -Name Leia -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) {
    throw 'Chiudi Leia dal menu della system tray e riprova.'
}
foreach ($directory in $Destination,(Join-Path $Destination 'Assets'),(Join-Path $Destination 'docs')) {
    if (Test-Path -LiteralPath $directory) {
        $item = Get-Item -Force -LiteralPath $directory
        if (-not $item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw ('Percorso di installazione non valido: ' + $directory)
        }
    }
}

if ($Uninstall) {
    if (-not (Test-Path -LiteralPath $mark -PathType Leaf)) { throw 'Installazione di Leia non trovata.' }
    foreach ($relative in $files) {
        $path = Join-Path $Destination $relative
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
    }
    Remove-Item -LiteralPath $mark -Force
    foreach ($directory in (Join-Path $Destination 'Assets'),(Join-Path $Destination 'docs'),$Destination) {
        if ((Test-Path -LiteralPath $directory -PathType Container) -and
            -not (Get-ChildItem -LiteralPath $directory -Force | Select-Object -First 1)) {
            [IO.Directory]::Delete($directory)
        }
    }
    if (-not $NoShortcut) {
        $registered = Get-ItemProperty -LiteralPath $entry -ErrorAction SilentlyContinue
        if ($registered -and $registered.InstallLocation -eq $Destination) {
            if (Test-Path -LiteralPath $shortcut) { Remove-Item -LiteralPath $shortcut -Force }
            Remove-Item -LiteralPath $entry
        }
        $auto = Get-ItemProperty -LiteralPath $runPath -Name LeiaDesktopCompanion -ErrorAction SilentlyContinue
        if ($auto -and $auto.LeiaDesktopCompanion -eq ('"' + $exe + '" --startup')) {
            Remove-ItemProperty -LiteralPath $runPath -Name LeiaDesktopCompanion
        }
    }
    Write-Output 'Leia rimossa. Le preferenze personali sono ancora in AppData.'
    return
}

if ($PSScriptRoot -eq $Destination) { throw 'Estrai il pacchetto portable in una cartella diversa da quella di installazione.' }
foreach ($relative in $runtime) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $relative) -PathType Leaf)) {
        throw ('File mancante nel pacchetto portable: ' + $relative)
    }
}
if ((Test-Path -LiteralPath $Destination) -and -not (Test-Path -LiteralPath $mark) -and
    (Get-ChildItem -LiteralPath $Destination -Force | Select-Object -First 1)) {
    throw 'La destinazione contiene file di un altro progetto.'
}
foreach ($relative in $files) {
    $target = Join-Path $Destination $relative
    if (Test-Path -LiteralPath $target) {
        $item = Get-Item -Force -LiteralPath $target
        if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw ('File di destinazione non valido: ' + $target)
        }
    }
}

$null = New-Item -ItemType Directory -Force -Path (Join-Path $Destination 'Assets')
if (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'docs')) {
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $Destination 'docs')
}
Set-Content -LiteralPath $mark -Value 'Leia Desktop Companion' -Encoding ASCII
foreach ($relative in $files) {
    $source = Join-Path $PSScriptRoot $relative
    if (Test-Path -LiteralPath $source -PathType Leaf) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $Destination $relative) -Force
    }
}
if (-not $NoShortcut) {
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($shortcut)
    $link.TargetPath = $exe
    $link.WorkingDirectory = $Destination
    $link.IconLocation = "$exe,0"
    $link.Save()
    $null = New-Item -Path $entry -Force
    $uninstallCommand = 'powershell.exe -NoProfile -ExecutionPolicy Bypass -File "' +
        (Join-Path $Destination 'setup.ps1') + '" -Uninstall -Destination "' + $Destination + '"'
    $values = @{
        DisplayName='Leia - Desktop Companion'; DisplayVersion='1.0.0'; InstallLocation=$Destination;
        DisplayIcon=$exe; UninstallString=$uninstallCommand
    }
    foreach ($key in $values.Keys) {
        $null = New-ItemProperty -LiteralPath $entry -Name $key -Value $values[$key] -PropertyType String -Force
    }
    $null = New-ItemProperty -LiteralPath $entry -Name NoModify -Value 1 -PropertyType DWord -Force
    $null = New-ItemProperty -LiteralPath $entry -Name NoRepair -Value 1 -PropertyType DWord -Force
}
Write-Output "Leia installata in $Destination"
