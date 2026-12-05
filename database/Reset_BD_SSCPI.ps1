<#
.SYNOPSIS
    Elimina la base de datos BD_SSCPI y ejecuta todos los scripts SQL desde cero (00..06, y opcionalmente 07 demo).
.EXAMPLE
    .\Reset_BD_SSCPI.ps1
    .\Reset_BD_SSCPI.ps1 -IncludeDemoSeeds
    .\Reset_BD_SSCPI.ps1 -Server "localhost,1433" -User "sa" -Password "TuPasswordFuerte123!"
#>
param(
    [string]$Server = "localhost,1433",
    [string]$User = "sa",
    [string]$Password = "TuPasswordFuerte123!",
    [switch]$IncludeDemoSeeds
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "1/2 Eliminando BD_SSCPI en $Server (si existe)..." -ForegroundColor Yellow
$dropSql = @"
IF DB_ID(N'BD_SSCPI') IS NOT NULL
BEGIN
    ALTER DATABASE [BD_SSCPI] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [BD_SSCPI];
END;
"@

sqlcmd -S $Server -d master -U $User -P $Password -C -I -b -Q $dropSql
if ($LASTEXITCODE -ne 0) { throw "Error al eliminar BD_SSCPI." }

$scripts = @(
    "00_CreateDatabase.sql",
    "01_CreateSchemas.sql",
    "02_CreateTables_Sec_Cfg.sql",
    "03_CreateTables_Ext_App_Aud.sql",
    "04_ForeignKeys_Indexes.sql",
    "05_Security_u_sscpi.sql",
    "06_Seeds_Iniciales.sql"
)

if ($IncludeDemoSeeds) {
    $scripts += "07_Seeds_Operativas_Demo.sql"
}

Write-Host "2/2 Ejecutando scripts en orden ($($scripts.Count) archivos)..." -ForegroundColor Cyan
foreach ($file in $scripts) {
    $fullPath = Join-Path $scriptDir $file
    Write-Host "  -> Ejecutando $file ..." -ForegroundColor Gray
    sqlcmd -S $Server -U $User -P $Password -C -I -b -i $fullPath
    if ($LASTEXITCODE -ne 0) {
        throw "Falló la ejecución de $file (exit code $LASTEXITCODE)."
    }
}

Write-Host "BD_SSCPI recreada correctamente desde cero (incluye TipoCompromiso, Priorizaciones desacopladas y Ext.CacheSspMonitoreoRaw)." -ForegroundColor Green
