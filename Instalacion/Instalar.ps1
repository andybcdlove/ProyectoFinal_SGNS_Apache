param([string]$Destino = (Join-Path $PSScriptRoot 'PapeleriaGallegos'))

$ErrorActionPreference = 'Stop'

# comprueba los requisitos antes de copiar la aplicación
$versiones = & dotnet --list-runtimes
if ($LASTEXITCODE -ne 0 -or -not ($versiones -match 'Microsoft.WindowsDesktop.App 10\.')) {
    throw 'Se necesita .NET Desktop Runtime 10 para Windows'
}
$localDb = Get-Command SqlLocalDB.exe -ErrorAction SilentlyContinue
if (-not $localDb) { throw 'Se necesita SQL Server Express LocalDB' }

# conserva los datos existentes y evita instalar encima de otra copia
$Destino = [IO.Path]::GetFullPath($Destino)
if (Test-Path -LiteralPath $Destino) { throw 'La carpeta de destino ya existe, elige una carpeta nueva' }
$origen = Join-Path $PSScriptRoot 'Aplicacion'
if (-not (Test-Path -LiteralPath (Join-Path $origen 'ProyectoFinal_SGNS_Apache.exe'))) {
    throw 'No se encontró la aplicación junto al instalador'
}
New-Item -ItemType Directory -Path $Destino | Out-Null
Copy-Item -Path (Join-Path $origen '*') -Destination $Destino -Recurse

# crea la base y carga el catálogo dentro de la carpeta instalada
$ejecutable = Join-Path $Destino 'ProyectoFinal_SGNS_Apache.exe'
$proceso = Start-Process -FilePath $ejecutable -ArgumentList '--preparar-base' -WorkingDirectory $Destino -WindowStyle Hidden -Wait -PassThru
if ($proceso.ExitCode -ne 0) { throw 'No se pudo preparar la base local, revisa SQL Server LocalDB y los permisos de la carpeta' }
Write-Host 'Instalación terminada'
Write-Host $ejecutable
