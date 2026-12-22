# Diccionario de Datos Oficial — `BD_SIGEPIR`

**Sistema:** SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos (PNSR / MVCS)  
**Normativa:** RD N.° 001-2023-VIVIENDA/OGEI (`LI-OTI.001` y `LI-OTI.002`)  
**Motor:** Microsoft SQL Server 2022 (`BD_SIGEPIR`, usuario de aplicación `u_sigepir`)  
**Total de tablas:** 85 tablas normalizadas + 1 vista canónica (`App.vw_ProyectoConsolidado`)

## Índice de Tablas y Clasificación de Seguridad

| # | Esquema | Tabla Estandarizada | Prefijo | Descripción | Clasificación |
|---:|---|---|---|---|---|
| 1 | `Sec` | `[Sec].[MAE_UnidadesOrganicas]` | `MAE_` | Unidades organicas y subunidades del PNSR. | **Pública** |
| 2 | `Sec` | `[Sec].[MAE_Usuarios]` | `MAE_` | Cuentas de usuarios institucionales y perfil operativo. | **Confidencial** |
| 3 | `Sec` | `[Sec].[GEN_PoliticasContrasena]` | `GEN_` | Politicas de complejidad, vigencia y bloqueo de contrasenas. | **Reservada** |
| 4 | `Sec` | `[Sec].[MAE_Roles]` | `MAE_` | Catalogo maestro de roles funcionales del sistema. | **Pública** |
| 5 | `Sec` | `[Sec].[MAE_Permisos]` | `MAE_` | Catalogo maestro de permisos atomicos por modulo. | **Reservada** |
| 6 | `Sec` | `[Sec].[REL_RolPermisos]` | `REL_` | Matriz de asignacion entre roles y permisos. | **Reservada** |
| 7 | `Sec` | `[Sec].[REL_UsuarioRoles]` | `REL_` | Asignacion de roles activos por usuario. | **Confidencial** |
| 8 | `Sec` | `[Sec].[REL_UsuarioUnidades]` | `REL_` | Alcance de unidades organicas asignadas por usuario. | **Confidencial** |
| 9 | `Sec` | `[Sec].[MAE_Menus]` | `MAE_` | Estructura jerarquica de navegacion y rutas del sistema. | **Pública** |
| 10 | `Sec` | `[Sec].[TRS_Sesiones]` | `TRS_` | Sesiones JWT activas y tokens de refresco por usuario. | **Reservada** |
| 11 | `Cfg` | `[Cfg].[MAE_TiposUnidad]` | `MAE_` | Tipos de unidad organica del PNSR. | **Pública** |
| 12 | `Cfg` | `[Cfg].[MAE_Ubigeos]` | `MAE_` | Catalogo oficial INEI de departamentos, provincias y distritos. | **Pública** |
| 13 | `Cfg` | `[Cfg].[MAE_EtapasProyecto]` | `MAE_` | Etapas del ciclo de inversion del proyecto. | **Pública** |
| 14 | `Cfg` | `[Cfg].[MAE_ModalidadesEjecucion]` | `MAE_` | Modalidades de ejecucion de inversiones. | **Pública** |
| 15 | `Cfg` | `[Cfg].[MAE_EstadosProyecto]` | `MAE_` | Estados oficiales de obra y proyecto (SSP). | **Pública** |
| 16 | `Cfg` | `[Cfg].[MAE_MetasPriorizadas]` | `MAE_` | Metas institucionales y compromisos ante el VMCS. | **Pública** |
| 17 | `Cfg` | `[Cfg].[MAE_CategoriasRiesgo]` | `MAE_` | Categorias de clasificacion de riesgos de proyectos. | **Pública** |
| 18 | `Cfg` | `[Cfg].[MAE_EscalasProbabilidad]` | `MAE_` | Escala 1 a 5 de probabilidad de ocurrencia de riesgos. | **Pública** |
| 19 | `Cfg` | `[Cfg].[MAE_EscalasImpacto]` | `MAE_` | Escala 1 a 5 de impacto de riesgos. | **Pública** |
| 20 | `Cfg` | `[Cfg].[MAE_NivelesRiesgo]` | `MAE_` | Niveles de severidad de riesgo (Baja, Moderada, Alta, Critico). | **Pública** |
| 21 | `Cfg` | `[Cfg].[MAE_EstadosRiesgo]` | `MAE_` | Estados del ciclo de vida de un riesgo. | **Pública** |
| 22 | `Cfg` | `[Cfg].[MAE_EstrategiasRiesgo]` | `MAE_` | Estrategias de respuesta frente a riesgos. | **Pública** |
| 23 | `Cfg` | `[Cfg].[MAE_ComponentesObra]` | `MAE_` | Componentes tecnicos de obra de saneamiento rural. | **Pública** |
| 24 | `Cfg` | `[Cfg].[MAE_OrigenesRiesgo]` | `MAE_` | Origen de identificacion del riesgo (UT, UPP, sistema). | **Pública** |
| 25 | `Cfg` | `[Cfg].[MAE_TiposAlerta]` | `MAE_` | Catalogo oficial de alertas A01 a A21. | **Pública** |
| 26 | `Cfg` | `[Cfg].[MAE_TiposEvidencia]` | `MAE_` | Tipos de documentos de evidencia adjuntables. | **Pública** |
| 27 | `Cfg` | `[Cfg].[MAE_FormatosReporte]` | `MAE_` | Formatos de exportacion permitidos (PDF, XLSX, DOCX, CSV). | **Pública** |
| 28 | `Cfg` | `[Cfg].[MAE_TiposExportacion]` | `MAE_` | Tipos de reportes exportables con trazabilidad PNSR. | **Pública** |
| 29 | `Cfg` | `[Cfg].[MAE_MecanismosFuente]` | `MAE_` | Mecanismos tecnicos de ingesta de fuentes externas. | **Pública** |
| 30 | `Cfg` | `[Cfg].[MAE_EstadosLote]` | `MAE_` | Estados de ejecucion de lotes de sincronizacion. | **Pública** |
| 31 | `Cfg` | `[Cfg].[MAE_EstadosConciliacion]` | `MAE_` | Estados de conciliacion de contrastes entre fuentes. | **Pública** |
| 32 | `Cfg` | `[Cfg].[MAE_AccionesPriorizacion]` | `MAE_` | Tipos de accion sobre la priorizacion VMCS. | **Pública** |
| 33 | `Cfg` | `[Cfg].[GEN_Parametros]` | `GEN_` | Parametros globales configurables por la UPP y TI. | **Confidencial** |
| 34 | `Cfg` | `[Cfg].[GEN_UmbralesRiesgo]` | `GEN_` | Cortes numericos vigentes para nivel de riesgo. | **Confidencial** |
| 35 | `Cfg` | `[Cfg].[GEN_ReglasAlerta]` | `GEN_` | Reglas y umbrales activos de evaluacion de alertas. | **Confidencial** |
| 36 | `Cfg` | `[Cfg].[GEN_PlantillasDocumento]` | `GEN_` | Plantillas de generacion de ayuda memoria y reportes. | **Confidencial** |
| 37 | `Cfg` | `[Cfg].[HST_Parametros]` | `HST_` | Historial auditable de cambios de parametros UPP. | **Confidencial** |
| 38 | `Cfg` | `[Cfg].[GEN_AnticipacionesAlerta]` | `GEN_` | Dias de anticipacion de alertas por unidad organica. | **Confidencial** |
| 39 | `Cfg` | `[Cfg].[GEN_CalendarioCortes]` | `GEN_` | Calendario semanal de cortes de seguimiento. | **Pública** |
| 40 | `Ext` | `[Ext].[MAE_Fuentes]` | `MAE_` | Catalogo maestro de fuentes oficiales de datos (SSP, SIAF, SSI, VMCS, OECE, SIGA). | **Pública** |
| 41 | `Ext` | `[Ext].[GEN_SecretoReferencias]` | `GEN_` | Referencias logicas de secretos externos (sin almacenar claves en claro). | **Reservada** |
| 42 | `Ext` | `[Ext].[GEN_MapeoCampos]` | `GEN_` | Mapeo declarativo de campos origen a columnas destino. | **Confidencial** |
| 43 | `Ext` | `[Ext].[GEN_TrabajosSincronizacion]` | `GEN_` | Programacion de trabajos automaticos de sincronizacion. | **Confidencial** |
| 44 | `Ext` | `[Ext].[TRS_LotesCarga]` | `TRS_` | Registro de ejecuciones y resultados de lotes de sincronizacion. | **Confidencial** |
| 45 | `Ext` | `[Ext].[LOG_ErroresCarga]` | `LOG_` | Detalle de errores ocurridos durante cargas externas. | **Confidencial** |
| 46 | `Ext` | `[Ext].[TMP_SspProyectos]` | `TMP_` | Temporal sincronizado de cartera de proyectos desde API SSP-MVCS. | **Pública** |
| 47 | `Ext` | `[Ext].[TMP_MefPresupuestos]` | `TMP_` | Temporal sincronizado de ejecucion presupuestal SIAF/SSI por CUI y mes. | **Pública** |
| 48 | `Ext` | `[Ext].[TMP_CurvaSOficiales]` | `TMP_` | Temporal sincronizado de puntos de Curva S fisica y financiera. | **Pública** |
| 49 | `Ext` | `[Ext].[TMP_Cargas]` | `TMP_` | Area temporal de recepcion cruda de cargas externas. | **Confidencial** |
| 50 | `Ext` | `[Ext].[TMP_SspMonitoreo]` | `TMP_` | Snapshot temporal comprimido GZip de la API de monitoreo SSP. | **Confidencial** |
| 51 | `App` | `[App].[TRS_Archivos]` | `TRS_` | Metadatos e integridad SHA-256 de archivos en Google Drive. | **Confidencial** |
| 52 | `App` | `[App].[TRS_ProyectoGestiones]` | `TRS_` | Gestion operativa PNSR por CUI, responsables y validadores. | **Confidencial** |
| 53 | `App` | `[App].[TRS_ProyeccionesFinancieras]` | `TRS_` | Proyecciones financieras anuales/mensuales por proyecto. | **Confidencial** |
| 54 | `App` | `[App].[TRS_Hitos]` | `TRS_` | Hitos programados, validacion v27 y fechas reales por proyecto. | **Confidencial** |
| 55 | `App` | `[App].[HST_Hitos]` | `HST_` | Historial auditable de reprogramaciones de hitos. | **Confidencial** |
| 56 | `App` | `[App].[TRS_SeguimientosSemanales]` | `TRS_` | Registros semanales de avance fisico, detalle y validacion. | **Confidencial** |
| 57 | `App` | `[App].[REL_SeguimientoHitos]` | `REL_` | Hitos marcados como cumplidos dentro de cada seguimiento semanal. | **Confidencial** |
| 58 | `App` | `[App].[TRS_RevisionesRiesgo]` | `TRS_` | Confirmacion semanal de revision de riesgos por proyecto. | **Confidencial** |
| 59 | `App` | `[App].[TRS_Priorizaciones]` | `TRS_` | Compromisos ante el VMCS y contingencias activas por proyecto. | **Confidencial** |
| 60 | `App` | `[App].[HST_Priorizaciones]` | `HST_` | Historial de cambios de compromisos VMCS con motivo. | **Confidencial** |
| 61 | `App` | `[App].[TRS_ContrastesFuente]` | `TRS_` | Contrastes de calidad de datos entre fuentes oficiales. | **Confidencial** |
| 62 | `App` | `[App].[TRS_Riesgos]` | `TRS_` | Matriz de riesgos identificados, evaluacion 5x5 y tratamiento. | **Confidencial** |
| 63 | `App` | `[App].[REL_RiesgoCategorias]` | `REL_` | Asignacion multiple de categorias por riesgo. | **Confidencial** |
| 64 | `App` | `[App].[HST_Riesgos]` | `HST_` | Historial de cambios de estado y evaluacion de riesgos. | **Confidencial** |
| 65 | `App` | `[App].[TRS_PlanAcciones]` | `TRS_` | Acciones de mitigacion o contingencia de cada riesgo. | **Confidencial** |
| 66 | `App` | `[App].[REL_PlanAccionEvidencias]` | `REL_` | Evidencias documentales vinculadas a acciones de plan. | **Confidencial** |
| 67 | `App` | `[App].[GEN_RiesgoSugerencias]` | `GEN_` | Catalogo de riesgos sugeridos segun etapa y zona. | **Pública** |
| 68 | `App` | `[App].[TRS_Compromisos]` | `TRS_` | Acuerdos y compromisos operativos por proyecto. | **Confidencial** |
| 69 | `App` | `[App].[HST_Compromisos]` | `HST_` | Historial de seguimiento y cambios de compromisos. | **Confidencial** |
| 70 | `App` | `[App].[REL_CompromisoEvidencias]` | `REL_` | Evidencias documentales vinculadas a compromisos. | **Confidencial** |
| 71 | `App` | `[App].[TRS_Alertas]` | `TRS_` | Alertas activas A01 a A21 evaluadas por el motor del servidor. | **Confidencial** |
| 72 | `App` | `[App].[TRS_Notificaciones]` | `TRS_` | Notificaciones en bandeja y despachos por correo institucional. | **Confidencial** |
| 73 | `App` | `[App].[REL_NotificacionLecturas]` | `REL_` | Registro de lectura de notificaciones por usuario. | **Confidencial** |
| 74 | `App` | `[App].[TRS_GeneracionesAyudaMemoria]` | `TRS_` | Registro de ayudas memoria generadas por proyecto. | **Confidencial** |
| 75 | `App` | `[App].[TRS_Exportaciones]` | `TRS_` | Bitacora de exportaciones PDF/Excel con codigo PNSR y SHA-256. | **Confidencial** |
| 76 | `App` | `[App].[TRS_CortesCerrados]` | `TRS_` | Cortes semanales cerrados inmutables. | **Confidencial** |
| 77 | `App` | `[App].[TRS_ProyeccionesMensuales]` | `TRS_` | Proyecciones mensuales de avance financiero por proyecto. | **Confidencial** |
| 78 | `App` | `[App].[TRS_ProyeccionMensualSemanas]` | `TRS_` | Desagregacion semanal de cada proyeccion mensual. | **Confidencial** |
| 79 | `App` | `[App].[TRS_CartasFianza]` | `TRS_` | Control de vigencia y renovacion de cartas fianza. | **Confidencial** |
| 80 | `App` | `[App].[TRS_Valorizaciones]` | `TRS_` | Seguimiento de valorizaciones de obra por proyecto. | **Confidencial** |
| 81 | `App` | `[App].[TRS_DestrabeFichas]` | `TRS_` | Fichas de obras paralizadas, causales, hitos y destrabe VMCS. | **Confidencial** |
| 82 | `App` | `[App].[TRS_DestrabeCargas]` | `TRS_` | Historial de cargas de la Matriz Excel VMCS. | **Confidencial** |
| 83 | `Aud` | `[Aud].[AUD_Eventos]` | `AUD_` | Bitacora inmutable append-only de auditoria funcional y tecnica. | **Reservada** |
| 84 | `Aud` | `[Aud].[AUD_Sesiones]` | `AUD_` | Auditoria de inicios, cierres y renovaciones de sesion. | **Reservada** |
| 85 | `Aud` | `[Aud].[AUD_AccesosDenegados]` | `AUD_` | Registro de intentos de acceso denegados (401/403). | **Reservada** |

---

## Detalle de Columnas por Tabla

### `[Sec].[MAE_UnidadesOrganicas]`
**Descripción:** Unidades organicas y subunidades del PNSR. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `UnidadOrganicaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Nombre` | `NVARCHAR(150)` | NO |  |  |
| `Sigla` | `NVARCHAR(30)` | NO |  |  |
| `TipoUnidadId` | `BIGINT` | NO | FK/Ref |  |
| `UnidadOrganicaIdPadre` | `BIGINT` | SÍ | FK/Ref |  |
| `EsUnidadConsulta` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[MAE_Usuarios]`
**Descripción:** Cuentas de usuarios institucionales y perfil operativo. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `UsuarioId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `CodigoExterno` | `VARCHAR(100)` | SÍ |  |  |
| `Correo` | `NVARCHAR(180)` | NO |  |  |
| `NombreCompleto` | `NVARCHAR(180)` | NO |  |  |
| `Cargo` | `NVARCHAR(150)` | NO |  |  |
| `UnidadOrganicaId` | `BIGINT` | NO | FK/Ref |  |
| `Subunidad` | `NVARCHAR(180)` | SÍ |  |  |
| `EsValidador` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `EsCoordinador` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `OcultoSelector` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `PreferenciaNav` | `VARCHAR(15)` | NO |  | Default: `'fijo'` |
| `HashContrasena` | `VARCHAR(255)` | SÍ |  |  |
| `FechaUltimoAcceso` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[GEN_PoliticasContrasena]`
**Descripción:** Politicas de complejidad, vigencia y bloqueo de contrasenas. | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `PoliticaContrasenaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(150)` | NO |  |  |
| `LongitudMinima` | `INT` | NO |  | Default: `10` |
| `RequiereMayuscula` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `RequiereNumero` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `RequiereSimbolo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `CaducidadDias` | `INT` | NO |  | Default: `90` |
| `MaxIntentosFallidos` | `INT` | NO |  | Default: `5` |
| `BloqueoMinutos` | `INT` | NO |  | Default: `15` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[MAE_Roles]`
**Descripción:** Catalogo maestro de roles funcionales del sistema. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `RolId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `CodigoFront` | `VARCHAR(10)` | NO |  |  |
| `Nombre` | `NVARCHAR(100)` | NO |  |  |
| `Descripcion` | `NVARCHAR(300)` | SÍ |  |  |
| `AlcanceDefecto` | `VARCHAR(20)` | NO |  |  |
| `PoliticaContrasenaId` | `BIGINT` | NO | FK/Ref |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[MAE_Permisos]`
**Descripción:** Catalogo maestro de permisos atomicos por modulo. | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `PermisoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(80)` | NO |  |  |
| `Modulo` | `VARCHAR(50)` | NO |  |  |
| `Descripcion` | `NVARCHAR(250)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[REL_RolPermisos]`
**Descripción:** Matriz de asignacion entre roles y permisos. | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `RolPermisoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `RolId` | `BIGINT` | NO | FK/Ref |  |
| `PermisoId` | `BIGINT` | NO | FK/Ref |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[REL_UsuarioRoles]`
**Descripción:** Asignacion de roles activos por usuario. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `UsuarioRolId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `RolId` | `BIGINT` | NO | FK/Ref |  |
| `FechaInicioVigencia` | `DATE` | NO |  | Default: `CAST(SYSDATETIMEOFFSET(` |
| `FechaFinVigencia` | `DATE` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[REL_UsuarioUnidades]`
**Descripción:** Alcance de unidades organicas asignadas por usuario. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `UsuarioUnidadId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UnidadOrganicaId` | `BIGINT` | NO | FK/Ref |  |
| `Alcance` | `VARCHAR(20)` | NO |  |  |
| `PuedeValidar` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `FechaFinVigencia` | `DATE` | SÍ |  |  |
| `EsSoloLectura` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[MAE_Menus]`
**Descripción:** Estructura jerarquica de navegacion y rutas del sistema. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `MenuId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(50)` | NO |  |  |
| `Seccion` | `NVARCHAR(40)` | NO |  |  |
| `Etiqueta` | `NVARCHAR(100)` | NO |  |  |
| `Ruta` | `VARCHAR(150)` | NO |  |  |
| `Icono` | `VARCHAR(50)` | NO |  |  |
| `ClaseIcono` | `VARCHAR(80)` | SÍ |  |  |
| `TipoBadge` | `VARCHAR(20)` | SÍ |  |  |
| `MenuIdPadre` | `BIGINT` | SÍ | FK/Ref |  |
| `PermisoId` | `BIGINT` | SÍ | FK/Ref |  |
| `OrdenVisual` | `INT` | NO |  | Default: `10` |
| `VisibleDefecto` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Sec].[TRS_Sesiones]`
**Descripción:** Sesiones JWT activas y tokens de refresco por usuario. | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `SesionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `TokenHash` | `CHAR(64)` | NO |  |  |
| `IpOrigen` | `VARCHAR(45)` | SÍ |  |  |
| `AgenteNavegador` | `NVARCHAR(400)` | SÍ |  |  |
| `FechaEmision` | `DATETIMEOFFSET(0)` | NO |  | Default: `SYSDATETIMEOFFSET(` |
| `FechaExpiracion` | `DATETIMEOFFSET(0)` | NO |  |  |
| `FechaRevocacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `MotivoRevocacion` | `NVARCHAR(100)` | SÍ |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Cfg].[MAE_TiposUnidad]`
**Descripción:** Tipos de unidad organica del PNSR. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `TipoUnidadId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_Ubigeos]`
**Descripción:** Catalogo oficial INEI de departamentos, provincias y distritos. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `UbigeoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `CodigoUbigeo` | `CHAR(6)` | NO |  |  |
| `Departamento` | `NVARCHAR(80)` | NO |  |  |
| `Provincia` | `NVARCHAR(80)` | NO |  |  |
| `Distrito` | `NVARCHAR(100)` | NO |  |  |
| `ZonaGeografica` | `NVARCHAR(20)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EtapasProyecto]`
**Descripción:** Etapas del ciclo de inversion del proyecto. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EtapaProyectoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  | Default: `10` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_ModalidadesEjecucion]`
**Descripción:** Modalidades de ejecucion de inversiones. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ModalidadEjecucionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  | Default: `10` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EstadosProyecto]`
**Descripción:** Estados oficiales de obra y proyecto (SSP). | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EstadoProyectoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  | Default: `10` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_MetasPriorizadas]`
**Descripción:** Metas institucionales y compromisos ante el VMCS. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `MetaPriorizadaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(180)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  | Default: `10` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_CategoriasRiesgo]`
**Descripción:** Categorias de clasificacion de riesgos de proyectos. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CategoriaRiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(50)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  | Default: `10` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EscalasProbabilidad]`
**Descripción:** Escala 1 a 5 de probabilidad de ocurrencia de riesgos. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EscalaProbabilidadId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Etiqueta` | `NVARCHAR(40)` | NO |  |  |
| `ValorNumerico` | `DECIMAL(5,3)` | NO |  |  |
| `ValorOeceBase` | `DECIMAL(5,3)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EscalasImpacto]`
**Descripción:** Escala 1 a 5 de impacto de riesgos. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EscalaImpactoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Etiqueta` | `NVARCHAR(40)` | NO |  |  |
| `ValorNumerico` | `DECIMAL(5,3)` | NO |  |  |
| `ValorOeceBase` | `DECIMAL(5,3)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_NivelesRiesgo]`
**Descripción:** Niveles de severidad de riesgo (Baja, Moderada, Alta, Critico). | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `NivelRiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(40)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EstadosRiesgo]`
**Descripción:** Estados del ciclo de vida de un riesgo. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EstadoRiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(50)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EstrategiasRiesgo]`
**Descripción:** Estrategias de respuesta frente a riesgos. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EstrategiaRiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(50)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_ComponentesObra]`
**Descripción:** Componentes tecnicos de obra de saneamiento rural. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ComponenteObraId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(100)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_OrigenesRiesgo]`
**Descripción:** Origen de identificacion del riesgo (UT, UPP, sistema). | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `OrigenRiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(100)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_TiposAlerta]`
**Descripción:** Catalogo oficial de alertas A01 a A21. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `TipoAlertaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(10)` | NO |  |  |
| `Titulo` | `NVARCHAR(150)` | NO |  |  |
| `Descripcion` | `NVARCHAR(400)` | NO |  |  |
| `SeveridadDefecto` | `NVARCHAR(20)` | NO |  |  |
| `ImplementadaFront` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_TiposEvidencia]`
**Descripción:** Tipos de documentos de evidencia adjuntables. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `TipoEvidenciaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_FormatosReporte]`
**Descripción:** Formatos de exportacion permitidos (PDF, XLSX, DOCX, CSV). | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `FormatoReporteId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(80)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_TiposExportacion]`
**Descripción:** Tipos de reportes exportables con trazabilidad PNSR. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `TipoExportacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(10)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `OrdenVisual` | `INT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_MecanismosFuente]`
**Descripción:** Mecanismos tecnicos de ingesta de fuentes externas. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `MecanismoFuenteId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(40)` | NO |  |  |
| `Descripcion` | `NVARCHAR(120)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EstadosLote]`
**Descripción:** Estados de ejecucion de lotes de sincronizacion. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EstadoLoteId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(80)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_EstadosConciliacion]`
**Descripción:** Estados de conciliacion de contrastes entre fuentes. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EstadoConciliacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(80)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[MAE_AccionesPriorizacion]`
**Descripción:** Tipos de accion sobre la priorizacion VMCS. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `AccionPriorizacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Descripcion` | `NVARCHAR(80)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[GEN_Parametros]`
**Descripción:** Parametros globales configurables por la UPP y TI. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ParametroId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Clave` | `VARCHAR(100)` | NO |  |  |
| `Valor` | `NVARCHAR(MAX)` | NO |  |  |
| `TipoValor` | `VARCHAR(20)` | NO |  |  |
| `Ambito` | `VARCHAR(30)` | NO |  | Default: `'GLOBAL'` |
| `Descripcion` | `NVARCHAR(400)` | NO |  |  |
| `FechaInicioVigencia` | `DATE` | NO |  | Default: `CAST(SYSDATETIMEOFFSET(` |
| `FechaFinVigencia` | `DATE` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[GEN_UmbralesRiesgo]`
**Descripción:** Cortes numericos vigentes para nivel de riesgo. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `UmbralRiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `CorteBajaMax` | `DECIMAL(5,3)` | NO |  |  |
| `CorteAltaMin` | `DECIMAL(5,3)` | NO |  |  |
| `FechaInicioVigencia` | `DATE` | NO |  | Default: `CAST(SYSDATETIMEOFFSET(` |
| `FechaFinVigencia` | `DATE` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[GEN_ReglasAlerta]`
**Descripción:** Reglas y umbrales activos de evaluacion de alertas. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ReglaAlertaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `TipoAlertaId` | `BIGINT` | NO | FK/Ref |  |
| `Severidad` | `NVARCHAR(20)` | NO |  |  |
| `Habilitada` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `ParametrosJson` | `NVARCHAR(MAX)` | NO |  | Default: `N'{}'` |
| `PlantillaTexto` | `NVARCHAR(400)` | NO |  |  |
| `PlantillaSituacion` | `NVARCHAR(250)` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[GEN_PlantillasDocumento]`
**Descripción:** Plantillas de generacion de ayuda memoria y reportes. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `PlantillaDocumentoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Nombre` | `NVARCHAR(150)` | NO |  |  |
| `VersionDocumento` | `INT` | NO |  | Default: `1` |
| `EstructuraJson` | `NVARCHAR(MAX)` | NO |  |  |
| `EsVigente` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[HST_Parametros]`
**Descripción:** Historial auditable de cambios de parametros UPP. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ParametroHistorialId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ParametroId` | `BIGINT` | NO | FK/Ref |  |
| `ValorAnterior` | `NVARCHAR(MAX)` | SÍ |  |  |
| `ValorNuevo` | `NVARCHAR(MAX)` | NO |  |  |
| `Motivo` | `NVARCHAR(300)` | SÍ |  |  |
| `UsuarioId` | `BIGINT` | SÍ | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Cfg].[GEN_AnticipacionesAlerta]`
**Descripción:** Dias de anticipacion de alertas por unidad organica. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `AnticipacionAlertaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `UnidadOrganicaId` | `BIGINT` | SÍ | FK/Ref |  |
| `ProyectoGestionId` | `BIGINT` | SÍ | FK/Ref |  |
| `DiasHito` | `SMALLINT` | NO |  |  |
| `DiasAccion` | `SMALLINT` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Cfg].[GEN_CalendarioCortes]`
**Descripción:** Calendario semanal de cortes de seguimiento. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CalendarioCorteId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `DiaAperturaSemanal` | `TINYINT` | NO |  |  |
| `HoraAperturaSemanal` | `CHAR(5)` | NO |  |  |
| `DiaCierreSemanal` | `TINYINT` | NO |  |  |
| `HoraCierreSemanal` | `CHAR(5)` | NO |  |  |
| `DiasAntesCierreMes` | `TINYINT` | NO |  |  |
| `HoraCierreMensual` | `CHAR(5)` | NO |  |  |
| `FeriadosJson` | `NVARCHAR(MAX)` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Ext].[MAE_Fuentes]`
**Descripción:** Catalogo maestro de fuentes oficiales de datos (SSP, SIAF, SSI, VMCS, OECE, SIGA). | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `FuenteId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | NO |  |  |
| `Nombre` | `NVARCHAR(150)` | NO |  |  |
| `EntidadEmisora` | `NVARCHAR(150)` | NO |  |  |
| `MecanismoFuenteId` | `BIGINT` | NO | FK/Ref |  |
| `UrlReferencia` | `VARCHAR(400)` | SÍ |  |  |
| `PrioridadGeneral` | `SMALLINT` | NO |  | Default: `10` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Ext].[GEN_SecretoReferencias]`
**Descripción:** Referencias logicas de secretos externos (sin almacenar claves en claro). | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `SecretoReferenciaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `ClaveLogica` | `VARCHAR(100)` | NO |  |  |
| `ProveedorVault` | `VARCHAR(60)` | NO |  |  |
| `RutaSecreto` | `VARCHAR(250)` | NO |  |  |
| `FechaRotacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Ext].[GEN_MapeoCampos]`
**Descripción:** Mapeo declarativo de campos origen a columnas destino. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `MapeoCampoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `CampoOrigen` | `VARCHAR(120)` | NO |  |  |
| `TablaDestino` | `VARCHAR(100)` | NO |  |  |
| `ColumnaDestino` | `VARCHAR(100)` | NO |  |  |
| `Transformacion` | `NVARCHAR(200)` | SÍ |  |  |
| `EsObligatorio` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Ext].[GEN_TrabajosSincronizacion]`
**Descripción:** Programacion de trabajos automaticos de sincronizacion. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `TrabajoSincronizacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `Codigo` | `VARCHAR(60)` | NO |  |  |
| `Nombre` | `NVARCHAR(150)` | NO |  |  |
| `ExpresionCron` | `VARCHAR(60)` | NO |  |  |
| `ReintentosMax` | `SMALLINT` | NO |  | Default: `3` |
| `TimeoutSegundos` | `INT` | NO |  | Default: `120` |
| `Habilitado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[Ext].[TRS_LotesCarga]`
**Descripción:** Registro de ejecuciones y resultados de lotes de sincronizacion. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `LoteCargaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `TrabajoSincronizacionId` | `BIGINT` | SÍ | FK/Ref |  |
| `TipoEjecucion` | `VARCHAR(20)` | NO |  |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `FechaInicio` | `DATETIMEOFFSET(0)` | NO |  | Default: `SYSDATETIMEOFFSET(` |
| `FechaFin` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `EstadoLoteId` | `BIGINT` | NO | FK/Ref |  |
| `RegistrosLeidos` | `INT` | NO |  | Default: `0` |
| `RegistrosAplicados` | `INT` | NO |  | Default: `0` |
| `RegistrosError` | `INT` | NO |  | Default: `0` |
| `HashArchivo` | `CHAR(64)` | SÍ |  |  |
| `UsuarioId` | `BIGINT` | SÍ | FK/Ref |  |
| `Detalle` | `NVARCHAR(MAX)` | SÍ |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Ext].[LOG_ErroresCarga]`
**Descripción:** Detalle de errores ocurridos durante cargas externas. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ErrorCargaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `LoteCargaId` | `BIGINT` | NO | FK/Ref |  |
| `ClaveRegistro` | `VARCHAR(80)` | SÍ |  |  |
| `CodigoError` | `VARCHAR(50)` | NO |  |  |
| `Mensaje` | `NVARCHAR(MAX)` | NO |  |  |
| `CargaUtilJson` | `NVARCHAR(MAX)` | SÍ |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Ext].[TMP_SspProyectos]`
**Descripción:** Temporal sincronizado de cartera de proyectos desde API SSP-MVCS. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `Cui` | `VARCHAR(15)` | NO | PK |  |
| `NombreOficial` | `NVARCHAR(600)` | NO |  |  |
| `UnidadSspCodigo` | `VARCHAR(30)` | NO |  |  |
| `EtapaProyectoId` | `BIGINT` | NO | FK/Ref |  |
| `ModalidadEjecucionId` | `BIGINT` | NO | FK/Ref |  |
| `EstadoProyectoId` | `BIGINT` | NO | FK/Ref |  |
| `UbigeoId` | `BIGINT` | SÍ | FK/Ref |  |
| `Beneficiarios` | `INT` | SÍ |  |  |
| `Conexiones` | `INT` | SÍ |  |  |
| `CostoInversion` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `DeficitEstimado` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `AvanceFisicoReal` | `DECIMAL(5,2)` | SÍ |  |  |
| `AvanceFisicoProg` | `DECIMAL(5,2)` | SÍ |  |  |
| `RitmoSemanal` | `DECIMAL(6,3)` | SÍ |  |  |
| `FechaTerminoVigente` | `DATE` | SÍ |  |  |
| `ContratoJson` | `NVARCHAR(MAX)` | SÍ |  |  |
| `Latitud` | `DECIMAL(9,6)` | SÍ |  |  |
| `Longitud` | `DECIMAL(9,6)` | SÍ |  |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `LoteCargaId` | `BIGINT` | NO | FK/Ref |  |
| `HashRegistro` | `CHAR(64)` | NO |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Ext].[TMP_MefPresupuestos]`
**Descripción:** Temporal sincronizado de ejecucion presupuestal SIAF/SSI por CUI y mes. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CacheMefPresupuestoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Cui` | `VARCHAR(15)` | NO | FK/Ref |  |
| `Anio` | `SMALLINT` | NO |  |  |
| `Mes` | `SMALLINT` | NO |  | Default: `0` |
| `Pia` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `Pim` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `Certificado` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `Comprometido` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `Devengado` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `Girado` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `EstadoSsi` | `NVARCHAR(40)` | SÍ |  |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `LoteCargaId` | `BIGINT` | NO | FK/Ref |  |
| `HashRegistro` | `CHAR(64)` | NO |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Ext].[TMP_CurvaSOficiales]`
**Descripción:** Temporal sincronizado de puntos de Curva S fisica y financiera. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CacheCurvaSOficialId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Cui` | `VARCHAR(15)` | NO | FK/Ref |  |
| `FechaPunto` | `DATE` | NO |  |  |
| `ProgramadoPct` | `DECIMAL(5,2)` | NO |  |  |
| `FisicoPct` | `DECIMAL(5,2)` | NO |  |  |
| `FinancieroPct` | `DECIMAL(5,2)` | NO |  |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `LoteCargaId` | `BIGINT` | NO | FK/Ref |  |
| `HashRegistro` | `CHAR(64)` | NO |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Ext].[TMP_Cargas]`
**Descripción:** Area temporal de recepcion cruda de cargas externas. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `StagingCargaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `LoteCargaId` | `BIGINT` | NO | FK/Ref |  |
| `FuenteId` | `BIGINT` | NO | FK/Ref |  |
| `Cui` | `VARCHAR(15)` | SÍ | FK/Ref |  |
| `ClaveExterna` | `VARCHAR(80)` | SÍ |  |  |
| `PayloadJson` | `NVARCHAR(MAX)` | NO |  |  |
| `HashRegistro` | `CHAR(64)` | NO |  |  |
| `Procesado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Ext].[TMP_SspMonitoreo]`
**Descripción:** Snapshot temporal comprimido GZip de la API de monitoreo SSP. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `TipoSeccion` | `TINYINT` | NO | PK |  |
| `PayloadGzip` | `VARBINARY(MAX)` | NO |  |  |
| `TotalRegistros` | `INT` | NO |  |  |
| `HashSha256` | `CHAR(64)` | NO |  |  |
| `FechaActualizacionUtc` | `DATETIMEOFFSET(0)` | NO |  | Default: `SYSDATETIMEOFFSET(` |
| `UsuarioCreacion` | `NVARCHAR(100)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `NVARCHAR(100)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_Archivos]`
**Descripción:** Metadatos e integridad SHA-256 de archivos en Google Drive. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ArchivoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Proveedor` | `VARCHAR(30)` | NO |  | Default: `'GOOGLE_DRIVE'` |
| `DriveFileId` | `VARCHAR(200)` | NO | FK/Ref |  |
| `DriveRuta` | `NVARCHAR(500)` | SÍ |  |  |
| `NombreOriginal` | `NVARCHAR(255)` | NO |  |  |
| `TipoMime` | `VARCHAR(120)` | NO |  |  |
| `TamanoBytes` | `BIGINT` | NO |  |  |
| `HashSha256` | `CHAR(64)` | NO |  |  |
| `EntidadTipo` | `VARCHAR(50)` | NO |  |  |
| `EntidadId` | `BIGINT` | NO | FK/Ref |  |
| `TipoEvidenciaId` | `BIGINT` | NO | FK/Ref |  |
| `EstadoEscaneo` | `VARCHAR(20)` | NO |  | Default: `'PENDIENTE'` |
| `EstadoVerificacion` | `VARCHAR(20)` | NO |  | Default: `'OK'` |
| `FechaVerificacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_ProyectoGestiones]`
**Descripción:** Gestion operativa PNSR por CUI, responsables y validadores. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ProyectoGestionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Cui` | `VARCHAR(15)` | NO | FK/Ref |  |
| `NombreCorto` | `NVARCHAR(150)` | SÍ |  |  |
| `UnidadOrganicaId` | `BIGINT` | NO | FK/Ref |  |
| `TipoCartera` | `VARCHAR(30)` | NO |  | Default: `'DIRECTA'` |
| `CulminaAnioVigente` | `NVARCHAR(10)` | NO |  | Default: `N'Duda'` |
| `EsMultianualSiguiente` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioIdResponsable` | `BIGINT` | SÍ |  |  |
| `UsuarioIdValidador` | `BIGINT` | SÍ |  |  |
| `SubunidadCodigo` | `NVARCHAR(10)` | SÍ |  |  |
| `FuenteIdPrimaria` | `BIGINT` | NO |  |  |
| `EsSaldoObra` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `EsCarteraPriorizadaMvcs` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_ProyeccionesFinancieras]`
**Descripción:** Proyecciones financieras anuales/mensuales por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ProyeccionFinancieraId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `Anio` | `SMALLINT` | NO |  |  |
| `Mes` | `SMALLINT` | NO |  |  |
| `DevengadoProyectado` | `DECIMAL(18,2)` | NO |  |  |
| `Sustento` | `NVARCHAR(300)` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_Hitos]`
**Descripción:** Hitos programados, validacion v27 y fechas reales por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `HitoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `CodigoHito` | `VARCHAR(40)` | NO |  |  |
| `TipoHito` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Descripcion` | `NVARCHAR(300)` | NO |  |  |
| `FechaProgramada` | `DATE` | NO |  |  |
| `FechaReal` | `DATE` | SÍ |  |  |
| `EstadoHito` | `NVARCHAR(20)` | NO |  | Default: `N'Pendiente'` |
| `EstadoValidacion` | `VARCHAR(20)` | NO |  | Default: `'VALIDADO'` |
| `UsuarioRegistroId` | `BIGINT` | SÍ | FK/Ref |  |
| `FechaRegistro` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `UsuarioValidacionId` | `BIGINT` | SÍ | FK/Ref |  |
| `FechaValidacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `MotivoRetiro` | `NVARCHAR(300)` | SÍ |  |  |
| `OrigenExterno` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `FuenteId` | `BIGINT` | SÍ | FK/Ref |  |
| `FechaCorte` | `DATE` | SÍ |  |  |
| `LoteCargaId` | `BIGINT` | SÍ | FK/Ref |  |
| `HashRegistro` | `CHAR(64)` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[HST_Hitos]`
**Descripción:** Historial auditable de reprogramaciones de hitos. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `HitoReprogramacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `HitoId` | `BIGINT` | NO | FK/Ref |  |
| `FechaAnterior` | `DATE` | NO |  |  |
| `FechaNueva` | `DATE` | NO |  |  |
| `Motivo` | `NVARCHAR(400)` | NO |  |  |
| `DocumentoSustento` | `NVARCHAR(150)` | SÍ |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_SeguimientosSemanales]`
**Descripción:** Registros semanales de avance fisico, detalle y validacion. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `SeguimientoSemanalId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `AvanceFisico` | `DECIMAL(5,2)` | SÍ |  |  |
| `DetalleSituacional` | `NVARCHAR(MAX)` | NO |  |  |
| `RevisoRiesgos` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `ArchivoId` | `BIGINT` | SÍ | FK/Ref |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `EstadoValidacion` | `NVARCHAR(20)` | SÍ |  |  |
| `UsuarioIdValidador` | `BIGINT` | SÍ |  |  |
| `FechaValidacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `ObservacionValidacion` | `NVARCHAR(1000)` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[REL_SeguimientoHitos]`
**Descripción:** Hitos marcados como cumplidos dentro de cada seguimiento semanal. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `SeguimientoHitoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `SeguimientoSemanalId` | `BIGINT` | NO | FK/Ref |  |
| `HitoId` | `BIGINT` | NO | FK/Ref |  |
| `MarcadoCumplido` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_RevisionesRiesgo]`
**Descripción:** Confirmacion semanal de revision de riesgos por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `RevisionRiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `FechaRevision` | `DATE` | NO |  |  |
| `SinCambios` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_Priorizaciones]`
**Descripción:** Compromisos ante el VMCS y contingencias activas por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `PriorizacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `TipoPriorizacion` | `NVARCHAR(20)` | NO |  | Default: `N'Priorizado'` |
| `MetaPriorizadaId` | `BIGINT` | NO | FK/Ref |  |
| `FechaMeta` | `DATE` | NO |  |  |
| `Sustento` | `NVARCHAR(400)` | NO |  |  |
| `ArchivoId` | `BIGINT` | SÍ | FK/Ref |  |
| `FechaInicioVigencia` | `DATE` | NO |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[HST_Priorizaciones]`
**Descripción:** Historial de cambios de compromisos VMCS con motivo. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `PriorizacionHistorialId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `FechaEvento` | `DATE` | NO |  |  |
| `AccionPriorizacionId` | `BIGINT` | NO | FK/Ref |  |
| `ValorAnterior` | `NVARCHAR(200)` | SÍ |  |  |
| `ValorNuevo` | `NVARCHAR(200)` | SÍ |  |  |
| `Motivo` | `NVARCHAR(MAX)` | NO |  |  |
| `ArchivoId` | `BIGINT` | SÍ | FK/Ref |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_ContrastesFuente]`
**Descripción:** Contrastes de calidad de datos entre fuentes oficiales. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ContrasteFuenteId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `MetricaCodigo` | `VARCHAR(40)` | NO |  | Default: `'AVANCE_FISICO'` |
| `FechaCorte` | `DATE` | NO |  |  |
| `FuenteIdPrimaria` | `BIGINT` | NO |  |  |
| `ValorPrimario` | `DECIMAL(12,4)` | NO |  |  |
| `FuenteIdSecundaria` | `BIGINT` | NO |  |  |
| `ValorSecundario` | `DECIMAL(12,4)` | NO |  |  |
| `UmbralAplicado` | `DECIMAL(12,4)` | NO |  |  |
| `EstadoConciliacionId` | `BIGINT` | NO | FK/Ref |  |
| `ComentarioConciliacion` | `NVARCHAR(MAX)` | SÍ |  |  |
| `UsuarioIdConciliador` | `BIGINT` | SÍ |  |  |
| `FechaConciliacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_Riesgos]`
**Descripción:** Matriz de riesgos identificados, evaluacion 5x5 y tratamiento. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `RiesgoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(20)` | NO |  |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `HitoId` | `BIGINT` | SÍ | FK/Ref |  |
| `ComponenteObraId` | `BIGINT` | NO | FK/Ref |  |
| `OrigenRiesgoId` | `BIGINT` | NO | FK/Ref |  |
| `Mitigable` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Causa` | `NVARCHAR(MAX)` | NO |  |  |
| `Evento` | `NVARCHAR(MAX)` | NO |  |  |
| `Consecuencia` | `NVARCHAR(MAX)` | NO |  |  |
| `EscalaProbabilidadId` | `BIGINT` | NO | FK/Ref |  |
| `EscalaImpactoId` | `BIGINT` | NO | FK/Ref |  |
| `PuntajeCalculado` | `DECIMAL(5,3)` | NO |  |  |
| `UmbralRiesgoId` | `BIGINT` | NO | FK/Ref |  |
| `NivelRiesgoId` | `BIGINT` | NO | FK/Ref |  |
| `EstadoRiesgoId` | `BIGINT` | NO | FK/Ref |  |
| `EstrategiaRiesgoId` | `BIGINT` | SÍ | FK/Ref |  |
| `ResponsableTexto` | `NVARCHAR(150)` | SÍ |  |  |
| `FechaLimite` | `DATE` | SÍ |  |  |
| `EstadoValidacion` | `NVARCHAR(20)` | SÍ |  |  |
| `UsuarioIdValidador` | `BIGINT` | SÍ |  |  |
| `FechaValidacion` | `DATE` | SÍ |  |  |
| `ObservacionValidacion` | `NVARCHAR(MAX)` | SÍ |  |  |
| `UsuarioIdRechazo` | `BIGINT` | SÍ |  |  |
| `FechaRechazo` | `DATE` | SÍ |  |  |
| `MotivoRechazo` | `NVARCHAR(MAX)` | SÍ |  |  |
| `FechaRegistro` | `DATE` | NO |  |  |
| `UsuarioIdRegistrador` | `BIGINT` | NO |  |  |
| `UsuarioIdActualizador` | `BIGINT` | SÍ |  |  |
| `FechaActualizacion` | `DATE` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[REL_RiesgoCategorias]`
**Descripción:** Asignacion multiple de categorias por riesgo. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `RiesgoId` | `BIGINT` | NO | PK |  |
| `CategoriaRiesgoId` | `BIGINT` | NO | PK |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[HST_Riesgos]`
**Descripción:** Historial de cambios de estado y evaluacion de riesgos. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `RiesgoHistorialId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `RiesgoId` | `BIGINT` | NO | FK/Ref |  |
| `FechaEvento` | `DATE` | NO |  |  |
| `EscalaProbabilidadId` | `BIGINT` | NO | FK/Ref |  |
| `EscalaImpactoId` | `BIGINT` | NO | FK/Ref |  |
| `Puntaje` | `DECIMAL(5,3)` | NO |  |  |
| `UmbralRiesgoId` | `BIGINT` | SÍ | FK/Ref |  |
| `Nota` | `NVARCHAR(400)` | NO |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_PlanAcciones]`
**Descripción:** Acciones de mitigacion o contingencia de cada riesgo. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `PlanAccionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `RiesgoId` | `BIGINT` | NO | FK/Ref |  |
| `OrdenVisual` | `SMALLINT` | NO |  | Default: `1` |
| `Descripcion` | `NVARCHAR(MAX)` | NO |  |  |
| `ResponsableTexto` | `NVARCHAR(150)` | NO |  |  |
| `FechaCompromiso` | `DATE` | SÍ |  |  |
| `AvancePct` | `SMALLINT` | NO |  | Default: `0` |
| `EstadoAccion` | `NVARCHAR(20)` | NO |  | Default: `N'Pendiente'` |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[REL_PlanAccionEvidencias]`
**Descripción:** Evidencias documentales vinculadas a acciones de plan. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `PlanAccionEvidenciaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `PlanAccionId` | `BIGINT` | NO | FK/Ref |  |
| `ArchivoId` | `BIGINT` | NO | FK/Ref |  |
| `Comentario` | `NVARCHAR(300)` | SÍ |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[GEN_RiesgoSugerencias]`
**Descripción:** Catalogo de riesgos sugeridos segun etapa y zona. | **Clasificación:** Pública

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `RiesgoSugerenciaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(30)` | SÍ |  |  |
| `EtapasJson` | `NVARCHAR(MAX)` | NO |  | Default: `N'[]'` |
| `ZonasJson` | `NVARCHAR(MAX)` | NO |  | Default: `N'[]'` |
| `CategoriasJson` | `NVARCHAR(MAX)` | NO |  | Default: `N'[]'` |
| `Causa` | `NVARCHAR(MAX)` | NO |  |  |
| `Evento` | `NVARCHAR(MAX)` | NO |  |  |
| `Consecuencia` | `NVARCHAR(MAX)` | NO |  |  |
| `EscalaProbabilidadId` | `BIGINT` | NO | FK/Ref |  |
| `EscalaImpactoId` | `BIGINT` | NO | FK/Ref |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_Compromisos]`
**Descripción:** Acuerdos y compromisos operativos por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CompromisoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `Codigo` | `VARCHAR(20)` | NO |  |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `TipoCompromiso` | `NVARCHAR(20)` | NO |  | Default: `N'Compromiso'` |
| `Problema` | `NVARCHAR(MAX)` | NO |  |  |
| `Decision` | `NVARCHAR(MAX)` | NO |  |  |
| `ResponsableTexto` | `NVARCHAR(150)` | NO |  |  |
| `FechaCompromiso` | `DATE` | NO |  |  |
| `EstadoCompromiso` | `NVARCHAR(20)` | NO |  | Default: `N'Pendiente'` |
| `FechaRegistro` | `DATE` | NO |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[HST_Compromisos]`
**Descripción:** Historial de seguimiento y cambios de compromisos. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CompromisoHistorialId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `CompromisoId` | `BIGINT` | NO | FK/Ref |  |
| `EstadoAnterior` | `NVARCHAR(20)` | SÍ |  |  |
| `EstadoNuevo` | `NVARCHAR(20)` | NO |  |  |
| `Comentario` | `NVARCHAR(400)` | SÍ |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[REL_CompromisoEvidencias]`
**Descripción:** Evidencias documentales vinculadas a compromisos. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CompromisoEvidenciaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `CompromisoId` | `BIGINT` | NO | FK/Ref |  |
| `ArchivoId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_Alertas]`
**Descripción:** Alertas activas A01 a A21 evaluadas por el motor del servidor. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `AlertaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `TipoAlertaId` | `BIGINT` | NO | FK/Ref |  |
| `Severidad` | `NVARCHAR(20)` | NO |  |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `RiesgoId` | `BIGINT` | SÍ | FK/Ref |  |
| `PlanAccionId` | `BIGINT` | SÍ | FK/Ref |  |
| `HitoId` | `BIGINT` | SÍ | FK/Ref |  |
| `ContrasteFuenteId` | `BIGINT` | SÍ | FK/Ref |  |
| `Texto` | `NVARCHAR(500)` | NO |  |  |
| `Situacion` | `NVARCHAR(200)` | NO |  |  |
| `FechaReferencia` | `DATE` | SÍ |  |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `ClaveDeduplicacion` | `VARCHAR(120)` | NO |  |  |
| `Vigente` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `FechaResolucion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_Notificaciones]`
**Descripción:** Notificaciones en bandeja y despachos por correo institucional. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `NotificacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `AlertaId` | `BIGINT` | SÍ | FK/Ref |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `Canal` | `VARCHAR(20)` | NO |  | Default: `'IN_APP'` |
| `Titulo` | `NVARCHAR(200)` | NO |  |  |
| `Cuerpo` | `NVARCHAR(500)` | NO |  |  |
| `FechaEnvio` | `DATETIMEOFFSET(0)` | NO |  | Default: `SYSDATETIMEOFFSET(` |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[REL_NotificacionLecturas]`
**Descripción:** Registro de lectura de notificaciones por usuario. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `NotificacionId` | `BIGINT` | NO | PK |  |
| `UsuarioId` | `BIGINT` | NO | PK |  |
| `FechaLectura` | `DATETIMEOFFSET(0)` | NO |  | Default: `SYSDATETIMEOFFSET(` |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_GeneracionesAyudaMemoria]`
**Descripción:** Registro de ayudas memoria generadas por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `GeneracionAyudaMemoriaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `PlantillaDocumentoId` | `BIGINT` | NO | FK/Ref |  |
| `TipoExportacionId` | `BIGINT` | NO | FK/Ref |  |
| `FormatoReporteId` | `BIGINT` | NO | FK/Ref |  |
| `CodigoVerificacion` | `VARCHAR(40)` | NO |  |  |
| `HashSha256` | `CHAR(64)` | NO |  |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_Exportaciones]`
**Descripción:** Bitacora de exportaciones PDF/Excel con codigo PNSR y SHA-256. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ExportacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `CodigoVerificacion` | `VARCHAR(40)` | NO |  |  |
| `TipoExportacionId` | `BIGINT` | NO | FK/Ref |  |
| `Etiqueta` | `NVARCHAR(250)` | NO |  |  |
| `FormatoReporteId` | `BIGINT` | NO | FK/Ref |  |
| `FiltrosJson` | `NVARCHAR(MAX)` | NO |  | Default: `N'{}'` |
| `FilasExportadas` | `INT` | SÍ |  |  |
| `HashSha256` | `CHAR(64)` | NO |  |  |
| `FechaCorte` | `DATE` | NO |  |  |
| `UnidadOrganicaId` | `BIGINT` | SÍ | FK/Ref |  |
| `UsuarioId` | `BIGINT` | NO | FK/Ref |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_CortesCerrados]`
**Descripción:** Cortes semanales cerrados inmutables. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CorteCerradoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `TipoCorte` | `VARCHAR(10)` | NO |  |  |
| `PeriodoClave` | `VARCHAR(10)` | NO |  |  |
| `FechaApertura` | `DATETIMEOFFSET(0)` | NO |  |  |
| `FechaCierre` | `DATETIMEOFFSET(0)` | NO |  |  |
| `CerradoAutomatico` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_ProyeccionesMensuales]`
**Descripción:** Proyecciones mensuales de avance financiero por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ProyeccionMensualId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `AnioMes` | `CHAR(7)` | NO |  |  |
| `AvanceFisicoEsperado` | `DECIMAL(5,2)` | SÍ |  |  |
| `DevengadoProyectado` | `DECIMAL(18,2)` | NO |  | Default: `0` |
| `FechaRegistro` | `DATE` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_ProyeccionMensualSemanas]`
**Descripción:** Desagregacion semanal de cada proyeccion mensual. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ProyeccionSemanaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyeccionMensualId` | `BIGINT` | NO | FK/Ref |  |
| `FechaCorteSemanal` | `DATE` | NO |  |  |
| `AvanceFisicoEsperado` | `DECIMAL(5,2)` | SÍ |  |  |
| `HitoActividadClave` | `NVARCHAR(300)` | NO |  |  |
| `OrdenSemana` | `TINYINT` | NO |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[App].[TRS_CartasFianza]`
**Descripción:** Control de vigencia y renovacion de cartas fianza. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `CartaFianzaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `TipoCartaFianza` | `NVARCHAR(60)` | NO |  |  |
| `OrigenGarantia` | `NVARCHAR(40)` | NO |  |  |
| `EmpresaEmisora` | `NVARCHAR(200)` | NO |  |  |
| `Monto` | `DECIMAL(18,2)` | NO |  |  |
| `FechaVencimiento` | `DATE` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_Valorizaciones]`
**Descripción:** Seguimiento de valorizaciones de obra por proyecto. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `ValorizacionId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `NumeroValorizacion` | `INT` | NO |  |  |
| `PeriodoEtiqueta` | `NVARCHAR(30)` | NO |  |  |
| `Monto` | `DECIMAL(18,2)` | NO |  |  |
| `EstadoValorizacion` | `VARCHAR(20)` | NO |  |  |
| `FechaPago` | `DATE` | SÍ |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `VersionRegistro` | `INT` | NO |  | Default: `1` |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |

### `[App].[TRS_DestrabeFichas]`
**Descripción:** Fichas de obras paralizadas, causales, hitos y destrabe VMCS. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `DestrabeFichaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ProyectoGestionId` | `BIGINT` | NO | FK/Ref |  |
| `Cui` | `NVARCHAR(20)` | NO | FK/Ref |  |
| `EstadoObra` | `NVARCHAR(30)` | NO |  | Default: `N'Paralizada'` |
| `SubEstado` | `NVARCHAR(120)` | SÍ |  |  |
| `Motivo` | `NVARCHAR(500)` | SÍ |  |  |
| `HitoActual` | `NVARCHAR(120)` | SÍ |  |  |
| `FechaParalizacion` | `NVARCHAR(30)` | SÍ |  |  |
| `FechaEstimadaDestrabe` | `NVARCHAR(30)` | SÍ |  |  |
| `EstadoSituacional` | `NVARCHAR(1000)` | SÍ |  |  |
| `AccionesDestrabe` | `NVARCHAR(1000)` | SÍ |  |  |
| `AccionesReactivacion` | `NVARCHAR(1000)` | SÍ |  |  |
| `Responsable` | `NVARCHAR(200)` | SÍ |  |  |
| `PresupuestoNecesario2027` | `DECIMAL(18,2)` | SÍ |  |  |
| `Apm2027` | `DECIMAL(18,2)` | SÍ |  |  |
| `ProcesoSeleccionJson` | `NVARCHAR(MAX)` | SÍ |  |  |
| `MotivoInclusionRetiro` | `NVARCHAR(500)` | SÍ |  |  |
| `FechaActualizacion` | `DATE` | NO |  |  |
| `Activo` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `Eliminado` | `CHAR(1)` | NO |  | Booleano MVCS ('S'/'N') |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioEliminacion` | `BIGINT` | SÍ |  |  |
| `FechaEliminacion` | `DATETIMEOFFSET(0)` | SÍ |  |  |
| `Version` | `INT` | NO |  | Default: `1` |

### `[App].[TRS_DestrabeCargas]`
**Descripción:** Historial de cargas de la Matriz Excel VMCS. | **Clasificación:** Confidencial

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `DestrabeCargaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `ArchivoNombre` | `NVARCHAR(260)` | NO |  |  |
| `HojaNombre` | `NVARCHAR(120)` | NO |  |  |
| `UsuarioNombre` | `NVARCHAR(200)` | NO |  |  |
| `TotalFilas` | `INT` | NO |  |  |
| `FilasAplicadas` | `INT` | NO |  |  |
| `FilasOmitidas` | `INT` | NO |  |  |
| `FechaCarga` | `DATETIMEOFFSET(0)` | NO |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Aud].[AUD_Eventos]`
**Descripción:** Bitacora inmutable append-only de auditoria funcional y tecnica. | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `EventoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `CorrelacionId` | `UNIQUEIDENTIFIER` | NO | FK/Ref |  |
| `UsuarioId` | `BIGINT` | SÍ | FK/Ref |  |
| `UsuarioCorreo` | `NVARCHAR(180)` | SÍ |  |  |
| `IpOrigen` | `VARCHAR(45)` | SÍ |  |  |
| `AgenteNavegador` | `NVARCHAR(400)` | SÍ |  |  |
| `EsquemaEntidad` | `VARCHAR(30)` | NO |  |  |
| `NombreEntidad` | `VARCHAR(80)` | NO |  |  |
| `EntidadId` | `VARCHAR(80)` | NO | FK/Ref |  |
| `Accion` | `VARCHAR(40)` | NO |  |  |
| `ValoresAntesJson` | `NVARCHAR(MAX)` | SÍ |  |  |
| `ValoresDespuesJson` | `NVARCHAR(MAX)` | SÍ |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Aud].[AUD_Sesiones]`
**Descripción:** Auditoria de inicios, cierres y renovaciones de sesion. | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `SesionAuditoriaId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `UsuarioId` | `BIGINT` | SÍ | FK/Ref |  |
| `CorreoIntento` | `NVARCHAR(180)` | NO |  |  |
| `EventoSesion` | `VARCHAR(30)` | NO |  |  |
| `IpOrigen` | `VARCHAR(45)` | SÍ |  |  |
| `AgenteNavegador` | `NVARCHAR(400)` | SÍ |  |  |
| `Detalle` | `NVARCHAR(300)` | SÍ |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

### `[Aud].[AUD_AccesosDenegados]`
**Descripción:** Registro de intentos de acceso denegados (401/403). | **Clasificación:** Reservada

| Columna | Tipo de Dato | Nulable | Clave | Restricción / Observación |
|---|---|:---:|:---:|---|
| `AccesoDenegadoId` | `BIGINT IDENTITY(1,1)` | NO | PK |  |
| `CorrelacionId` | `UNIQUEIDENTIFIER` | NO | FK/Ref |  |
| `UsuarioId` | `BIGINT` | SÍ | FK/Ref |  |
| `RutaEndpoint` | `VARCHAR(250)` | NO |  |  |
| `MetodoHttp` | `VARCHAR(10)` | NO |  |  |
| `PermisoFaltante` | `VARCHAR(80)` | SÍ |  |  |
| `IpOrigen` | `VARCHAR(45)` | SÍ |  |  |
| `UsuarioCreacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaCreacion` | `DATETIMEOFFSET(0)` | NO |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `UsuarioModificacion` | `BIGINT` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |
| `FechaModificacion` | `DATETIMEOFFSET(0)` | SÍ |  | Auditoría obligatoria LI-OTI.001 §5.12 |

