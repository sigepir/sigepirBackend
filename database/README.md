# Base de Datos `BD_SSCPI` (SQL Server 2019 / 2022+ · Estándar MVCS)

Scripts modulares e idempotentes en orden de ejecución:

1. `00_CreateDatabase.sql` — Crea `[BD_SSCPI]` (`Modern_Spanish_CI_AS`, `READ_COMMITTED_SNAPSHOT ON`, `RECOVERY FULL`, `QUERY_STORE = ON`).
2. `01_CreateSchemas.sql` — Crea los 5 esquemas MVCS (`Sec`, `Cfg`, `Ext`, `App`, `Aud`).
3. `02_CreateTables_Sec_Cfg.sql` — Crea las 39 tablas de `[Sec]` (10) y `[Cfg]` (29).
4. `03_CreateTables_Ext_App_Aud.sql` — Crea las 44 tablas de `[Ext]` (11, incluye `CacheSspMonitoreoRaw`), `[App]` (30, incluye `Compromisos.TipoCompromiso` y `Priorizaciones` desacoplada) y `[Aud]` (3).
5. `04_ForeignKeys_Indexes.sql` — Crea las 131 FKs (`WITH CHECK`), índices no agrupados e índices únicos filtrados (`WHERE [Eliminado] = 'N'`), la vista `[App].[vw_ProyectoConsolidado]` y las propiedades extendidas (`MS_Description`).
6. `05_Security_u_sscpi.sql` — Configura `[u_sscpi]` con mínimo privilegio, `DENY DELETE` en todos los esquemas y `DENY UPDATE, DELETE` en `[Aud]` y bitácoras históricas.
7. `06_Seeds_Iniciales.sql` — Carga inicial idempotente (`MERGE`) de catálogos, unidades orgánicas, RBAC, menús, usuario bootstrap `admin.sscpi@vivienda.gob.pe` (sin contraseña hardcodeada; definir en arranque/administración), parámetros y fuentes externas.
8. `07_Seeds_Operativas_Demo.sql` — *(SOLO DESARROLLO)* Protegido por `SESSION_CONTEXT('ALLOW_DEMO') = 'S'`. Carga usuarios y cartera ficticia de prueba. No ejecutar en producción; sincronizar cartera real desde SSP (`POST /api/v1/sincronizacion/SSP/ejecutar`).

## Ejecución en Producción con `sqlcmd` (solo `00` a `06`)

```powershell
docker cp database <CONTAINER>:/tmp/sscpi_db
foreach ($s in @(
  '00_CreateDatabase.sql',
  '01_CreateSchemas.sql',
  '02_CreateTables_Sec_Cfg.sql',
  '03_CreateTables_Ext_App_Aud.sql',
  '04_ForeignKeys_Indexes.sql',
  '05_Security_u_sscpi.sql',
  '06_Seeds_Iniciales.sql'
)) {
  docker exec -i <CONTAINER> /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<SA_PASSWORD>" -C -b -i "/tmp/sscpi_db/$s"
}
```

## Credenciales iniciales sembradas (clave: `Pnsr#2026Ok!`)

| Correo | Rol | Unidad | Validador |
|---|---|---|---|
| `atorres@vivienda.gob.pe` | `REGISTRADOR` | UTP | No |
| `lquispe@vivienda.gob.pe` | `COORDINADOR_VALIDADOR` | UTP | Sí |
| `mhuaman@vivienda.gob.pe` | `REGISTRADOR` | PIASAR | No |
| `jsalas@vivienda.gob.pe` | `COORDINADOR_VALIDADOR` | PIASAR | Sí |
| `rvilchez@vivienda.gob.pe` | `COORDINADOR_VALIDADOR` | AMAZONIA_RURAL | Sí |
| `cmendoza@vivienda.gob.pe` | `ANALISTA_UPP` | UPP | No |
| `de@vivienda.gob.pe` | `DIRECCION_EJECUTIVA` | DE | No |
| `admin.sscpi@vivienda.gob.pe` | `ADMINISTRADOR` | UPP | No |
