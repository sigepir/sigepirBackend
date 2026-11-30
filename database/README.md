# Base de Datos `BD_SSCPI` (SQL Server 2019 / 2022+ · Estándar MVCS)

Scripts ordenados e idempotentes para crear una base de datos `BD_SSCPI` desde cero en Docker o SQL Server local:

1. `00-crear-bd-sscpi.sql` — Crea `[BD_SSCPI]` con `Modern_Spanish_CI_AS` y `READ_COMMITTED_SNAPSHOT ON`.
2. `01-modelo-datos.sql` — Crea los 5 esquemas MVCS (`Sec`, `Cfg`, `Ext`, `App`, `Aud`), las **76 tablas**, **127 FKs** y la vista `[App].[vw_ProyectoConsolidado]`.
3. `02-semillas-iniciales.sql` — Carga las 22 tablas maestras normalizadas, 10 unidades orgánicas, 5 roles, 31 permisos, 9 menús dinámicos, 8 usuarios con contraseña PBKDF2-SHA256 (**`Pnsr#2026Ok!`**), escalas/umbrales OECE, 31 parámetros globales, 5 fuentes externas y plantillas de Ayuda Memoria (`AME`, `AMR`).
4. `03-semillas-operativas-demo.sql` — Carga operativa inicial (Ubigeos, lotes, 4 proyectos en `CacheSspProyectos` / `CacheMefPresupuestos` / `ProyectoGestiones`, Curva S, hitos, priorizaciones, riesgos OECE, planes de acción y compromisos).

## Ejecución rápida con `sqlcmd` (Docker)

Reemplaza `<CONTAINER>` y `<SA_PASSWORD>` por el nombre de tu contenedor y contraseña `sa`:

```powershell
docker cp database <CONTAINER>:/tmp/sscpi_db
docker exec -i <CONTAINER> /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<SA_PASSWORD>" -C -i /tmp/sscpi_db/00-crear-bd-sscpi.sql
docker exec -i <CONTAINER> /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<SA_PASSWORD>" -C -i /tmp/sscpi_db/01-modelo-datos.sql
docker exec -i <CONTAINER> /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<SA_PASSWORD>" -C -i /tmp/sscpi_db/02-semillas-iniciales.sql
docker exec -i <CONTAINER> /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<SA_PASSWORD>" -C -i /tmp/sscpi_db/03-semillas-operativas-demo.sql
```

## Credenciales iniciales sembradas (clave para todos: `Pnsr#2026Ok!`)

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
