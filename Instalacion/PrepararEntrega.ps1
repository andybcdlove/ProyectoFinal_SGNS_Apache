$ErrorActionPreference = 'Stop'
$solucion = Split-Path $PSScriptRoot -Parent
$entrega = Join-Path $solucion 'Entrega'
$paquete = Join-Path $entrega ('PapeleriaGallegos_' + (Get-Date -Format 'yyyyMMdd_HHmmss'))
$aplicacion = Join-Path $paquete 'Aplicacion'
New-Item -ItemType Directory -Path $aplicacion -Force | Out-Null

# publica la aplicación y conserva los archivos de ejemplo
& dotnet publish (Join-Path $solucion 'ProyectoFinal_SGNS_Apache/ProyectoFinal_SGNS_Apache.csproj') -c Release --no-restore --self-contained false -o $aplicacion -m:1 -p:UseSharedCompilation=false
if ($LASTEXITCODE -ne 0) { throw 'No se pudo publicar la aplicación' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Instalar.ps1') -Destination $paquete
Copy-Item -LiteralPath (Join-Path $solucion 'SGNS.Datos/Scripts') -Destination (Join-Path $paquete 'Sql') -Recurse
$respaldo = Get-ChildItem -LiteralPath (Join-Path $solucion 'Respaldos') -Filter '*.bak' | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $respaldo) { throw 'Primero genera el respaldo de la base de datos' }
Copy-Item -LiteralPath $respaldo.FullName -Destination (Join-Path $paquete 'BaseDatos.bak')
Compress-Archive -Path (Join-Path $paquete '*') -DestinationPath ($paquete + '.zip')

# respalda el código sin incluir compilaciones ni copias de la base local
$codigo = Join-Path $entrega ('CodigoFuente_' + (Get-Date -Format 'yyyyMMdd_HHmmss') + '.zip')
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archivo = [IO.Compression.ZipFile]::Open($codigo, [IO.Compression.ZipArchiveMode]::Create)
try {
    Get-ChildItem -LiteralPath $solucion -Recurse -File -Force | Where-Object {
        $relativa = $_.FullName.Substring($solucion.Length + 1)
        $relativa -notmatch '(^|[\\/])(bin|obj|\.git|\.vs|Entrega|Respaldos|TestResults|Documentacion)([\\/]|$)' -and
        $_.Extension -in '.cs','.csproj','.slnx','.json','.sql','.resx','.csv','.ps1','.props' -or $_.Name -eq '.gitignore'
    } | ForEach-Object {
        $relativa = $_.FullName.Substring($solucion.Length + 1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archivo, $_.FullName, $relativa) | Out-Null
    }
} finally { $archivo.Dispose() }
Write-Host ('Paquete ' + $paquete + '.zip')
Write-Host ('Código ' + $codigo)
