# PNSR.SGPI — Backend API

**Sistema de Seguimiento y Control de Proyectos de Inversión**
Programa Nacional de Saneamiento Rural (PNSR)
Ministerio de Vivienda, Construcción y Saneamiento (MVCS)

---

## Descripción

API REST desarrollada en **.NET 10** (ASP.NET Core) con arquitectura limpia (Clean Architecture) para la gestión, seguimiento y control de proyectos de inversión pública en el sector saneamiento rural.

## Arquitectura

```
PNSR.SGPI.Api              → Capa de Presentación (Controllers, Middleware, Swagger)
PNSR.SGPI.Application       → Capa de Aplicación (Interfaces, DTOs, Casos de Uso)
PNSR.SGPI.Domain             → Capa de Dominio (Entidades, Value Objects, Enums)
PNSR.SGPI.Infrastructure     → Capa de Infraestructura (EF Core, JWT, HTTP Clients)
```

## Stack Tecnológico

| Componente | Tecnología |
|------------|-----------|
| Framework | .NET 10 / ASP.NET Core |
| ORM | Entity Framework Core 10 |
| Base de Datos | SQL Server 2022 |
| Autenticación | JWT Bearer |
| Documentación API | Swagger (Swashbuckle 11) |
| APIs Externas | SEACE, SSI-MEF, SSP-MVCS |

## Requisitos Previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server 2022 (local o remoto)
- Git 2.40+

## Inicio Rápido

```bash
# 1. Clonar el repositorio
git clone <URL_DEL_REPOSITORIO>
cd back-pnsr

# 2. Restaurar dependencias NuGet
dotnet restore

# 3. Configurar User Secrets (solo desarrollo)
dotnet user-secrets init --project PNSR.SGPI.Api
dotnet user-secrets set "JwtSettings:SecretKey" "<CLAVE_SECRETA>" --project PNSR.SGPI.Api

# 4. Aplicar migraciones de base de datos
dotnet ef database update --project PNSR.SGPI.Infrastructure --startup-project PNSR.SGPI.Api

# 5. Ejecutar la aplicación
dotnet run --project PNSR.SGPI.Api
```

La API estará disponible en `https://localhost:5001` y Swagger en `https://localhost:5001/swagger`.

## Estrategia de Ramas

| Rama | Propósito |
|------|----------|
| `main` | Código en producción (protegida) |
| `develop` | Integración de desarrollo |
| `feature/<nombre>` | Nuevas funcionalidades |
| `bugfix/<nombre>` | Corrección de errores |
| `hotfix/<nombre>` | Correcciones urgentes en producción |
| `release/<version>` | Preparación de versiones para QA |

## Convención de Commits

Se utiliza el estándar **Conventional Commits**:

```
<tipo>(<alcance>): <descripción corta>

[cuerpo opcional]

[pie opcional: refs, breaking changes]
```

| Tipo | Uso |
|------|-----|
| `feat` | Nueva funcionalidad |
| `fix` | Corrección de error |
| `docs` | Documentación |
| `refactor` | Refactorización sin cambio funcional |
| `test` | Pruebas |
| `ci` | Integración continua / despliegue |
| `chore` | Tareas de mantenimiento |

**Ejemplo:** `feat(auth): implementar endpoint de login con JWT`

## Referencia Normativa

- RD-005-2022-VIVIENDA-OGEI — Metodología de Gestión de Proyectos para el Ciclo de Vida de Software v1.0

## Equipo

Oficina de Tecnologías de la Información (OTI) — PNSR/MVCS
📧 soporte.sgpi@pnsr.gob.pe
