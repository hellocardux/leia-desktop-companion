param([string]$Destination = (Join-Path $PSScriptRoot 'dist\Leia'))

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Serve Microsoft .NET Framework 4.8 o 4.8.1 con il compilatore x64.'
}
$release = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full').Release
if ($release -lt 528040) { throw 'Serve .NET Framework 4.8 o superiore.' }
$null = New-Item -ItemType Directory -Force -Path $Destination
$Destination = (Resolve-Path -LiteralPath $Destination).Path
$source = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' |
    Sort-Object Name | ForEach-Object FullName)
$compilerArgs = @(
    '/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/warn:4', '/utf8output',
    '/r:System.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll',
    ('/out:' + (Join-Path $Destination 'Leia.exe')),
    ('/win32manifest:' + (Join-Path $PSScriptRoot 'src\Leia.manifest')),
    ('/win32icon:' + (Join-Path $PSScriptRoot 'Assets\leia.ico'))
)
& $compiler @compilerArgs @source
if ($LASTEXITCODE -ne 0) { throw "Compilazione non riuscita ($LASTEXITCODE)." }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'src\Leia.exe.config') -Destination $Destination -Force
$assetTarget = Join-Path $Destination 'Assets'
$null = New-Item -ItemType Directory -Force -Path $assetTarget
Get-ChildItem -File -LiteralPath (Join-Path $PSScriptRoot 'Assets') | Copy-Item -Destination $assetTarget -Force
foreach ($file in 'README.md','LICENSE','LICENSES.md','setup.ps1','Installa Leia.cmd') {
    $item = Join-Path $PSScriptRoot $file
    if (Test-Path -LiteralPath $item) { Copy-Item -LiteralPath $item -Destination $Destination -Force }
}
foreach ($file in 'Tecnica.md','Report-test.md') {
    $item = Join-Path $PSScriptRoot ('docs\' + $file)
    if (Test-Path -LiteralPath $item) {
        $docsTarget = Join-Path $Destination 'docs'
        $null = New-Item -ItemType Directory -Force -Path $docsTarget
        Copy-Item -LiteralPath $item -Destination $docsTarget -Force
    }
}
Write-Output (Join-Path $Destination 'Leia.exe')
