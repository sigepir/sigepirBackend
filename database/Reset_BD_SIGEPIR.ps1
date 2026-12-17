<#
.SYNOPSIS
    Elimina la base de datos BD_SIGEPIR y ejecuta la migración completa desde cero (00..06, y opcionalmente 07 demo).
.EXAMPLE
    .\Reset_BD_SIGEPIR.ps1
    .\Reset_BD_SIGEPIR.ps1 -IncludeDemoSeeds
    .\Reset_BD_SIGEPIR.ps1 -Server "localhost,1433" -User "sa" -Password "TuPasswordFuerte123!"
#>
param(
    [string]$Server = "localhost,1433",
    [string]$User = "sa",
    [string]$Password = "TuPasswordFuerte123!",
    [switch]$IncludeDemoSeeds,
    [switch]$AllowRemoteReset
)

$ErrorActionPreference = "Stop"
if (-not $AllowRemoteReset -and $Server -notmatch "^(localhost|127\.0\.0\.1|\.)(,\d+)?$") {
    throw "BLOQUEO DE SEGURIDAD: Reset_BD_SIGEPIR.ps1 elimina la BD completa y solo se permite en localhost. Si realmente deseas ejecutarlo en '$Server', pasa -AllowRemoteReset (NUNCA usar en Producción)."
}
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "1/2 Eliminando BD_SIGEPIR en $Server (si existe)..." -ForegroundColor Yellow
$dropSql = @"
IF DB_ID(N'BD_SIGEPIR') IS NOT NULL
BEGIN
    ALTER DATABASE [BD_SIGEPIR] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [BD_SIGEPIR];
END;
"@

sqlcmd -S $Server -d master -U $User -P $Password -C -I -b -Q $dropSql
if ($LASTEXITCODE -ne 0) { throw "Error al eliminar BD_SIGEPIR." }

$scripts = @(
    "00_CreateDatabase.sql",
    "01_CreateSchemas.sql",
    "02_CreateTables_Sec_Cfg.sql",
    "03_CreateTables_Ext_App_Aud.sql",
    "04_ForeignKeys_Indexes.sql",
    "05_Security_u_sigepir.sql",
    "06_Seeds_Iniciales.sql"
)

if ($IncludeDemoSeeds) {
    $scripts += "07_Seeds_Operativas_Demo.sql"
}

Write-Host "2/2 Ejecutando migración limpia desde cero ($($scripts.Count) scripts)..." -ForegroundColor Cyan
foreach ($file in $scripts) {
    $fullPath = Join-Path $scriptDir $file
    Write-Host "  -> Ejecutando $file ..." -ForegroundColor Gray
    sqlcmd -S $Server -U $User -P $Password -C -I -b -i $fullPath
    if ($LASTEXITCODE -ne 0) {
        throw "Falló la ejecución de $file (exit code $LASTEXITCODE)."
    }
}

Write-Host "BD_SIGEPIR creada correctamente desde cero (esquema completo SIGEPIR + Destrabe + RBAC/Menús v25)." -ForegroundColor Green
