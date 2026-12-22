# Diagrama Entidad-Relación (ER) — `BD_SIGEPIR`

**Estándar aplicado:** RD N.° 001-2023-VIVIENDA/OGEI (`LI-OTI.001` y `LI-OTI.002`)  
**Motor:** Microsoft SQL Server 2022 (`BD_SIGEPIR`)

---

## 1. Núcleo de Cartera, Integración Externa (`Ext`) y Seguimiento (`App`)

```mermaid
erDiagram
    MAE_UnidadesOrganicas ||--o{ MAE_Usuarios : "pertenece"
    MAE_UnidadesOrganicas ||--o{ TRS_ProyectoGestiones : "gestiona"
    MAE_UnidadesOrganicas ||--o{ MAE_UnidadesOrganicas : "padre"
    MAE_Usuarios ||--o{ TRS_ProyectoGestiones : "registra_o_valida"
    TMP_SspProyectos ||--|| TRS_ProyectoGestiones : "cui"
    MAE_Fuentes ||--o{ TRS_LotesCarga : "ejecuta"
    TRS_LotesCarga ||--o{ LOG_ErroresCarga : "registra"
    TRS_LotesCarga ||--o{ TMP_SspProyectos : "carga"
    TRS_LotesCarga ||--o{ TMP_MefPresupuestos : "carga"
    TRS_LotesCarga ||--o{ TMP_CurvaSOficiales : "carga"
    TRS_ProyectoGestiones ||--o{ TRS_Hitos : "define"
    TRS_Hitos ||--o{ HST_Hitos : "reprograma"
    TRS_ProyectoGestiones ||--o{ TRS_SeguimientosSemanales : "reporta"
    TRS_SeguimientosSemanales ||--o{ REL_SeguimientoHitos : "cumple"
    TRS_Hitos ||--o{ REL_SeguimientoHitos : "marcado_en"
    TRS_ProyectoGestiones ||--o{ TRS_ProyeccionesMensuales : "proyecta"
    TRS_ProyeccionesMensuales ||--o{ TRS_ProyeccionMensualSemanas : "desagrega"
    TRS_ProyectoGestiones ||--o| TRS_Priorizaciones : "compromiso_vmcs"
    TRS_Priorizaciones ||--o{ HST_Priorizaciones : "historial"
    TRS_ProyectoGestiones ||--o| TRS_DestrabeFichas : "obra_paralizada"
    TRS_ProyectoGestiones ||--o{ TRS_CartasFianza : "garantia"
    TRS_ProyectoGestiones ||--o{ TRS_Valorizaciones : "valoriza"

    TRS_ProyectoGestiones {
        bigint ProyectoGestionId PK
        varchar Cui FK
        bigint UnidadOrganicaId FK
        bigint UsuarioIdResponsable FK
        bigint UsuarioIdValidador FK
        char Activo
    }
    TMP_SspProyectos {
        varchar Cui PK
        nvarchar NombreOficial
        bigint EtapaProyectoId FK
        bigint EstadoProyectoId FK
        bigint UbigeoId FK
        decimal CostoInversion
        decimal AvanceFisicoReal
    }
    TRS_Hitos {
        bigint HitoId PK
        bigint ProyectoGestionId FK
        nvarchar Descripcion
        date FechaProgramada
        date FechaReal
        varchar EstadoValidacion
        bigint UsuarioRegistroId FK
        bigint UsuarioValidacionId FK
    }
    TRS_SeguimientosSemanales {
        bigint SeguimientoSemanalId PK
        bigint ProyectoGestionId FK
        date FechaCorte
        decimal AvanceFisicoReportado
        bigint UsuarioIdValidador FK
    }
    TRS_DestrabeFichas {
        bigint DestrabeFichaId PK
        bigint ProyectoGestionId FK
        nvarchar EstadoObra
        nvarchar HitoActual
        date FechaActualizacion
    }
```

---

## 2. Riesgos, Compromisos, Alertas, Seguridad (`Sec`) y Auditoría (`Aud`)

```mermaid
erDiagram
    TRS_ProyectoGestiones ||--o{ TRS_Riesgos : "identifica"
    TRS_Riesgos ||--o{ REL_RiesgoCategorias : "clasifica"
    MAE_CategoriasRiesgo ||--o{ REL_RiesgoCategorias : "categoria"
    TRS_Riesgos ||--o{ HST_Riesgos : "historial"
    TRS_Riesgos ||--o{ TRS_PlanAcciones : "mitiga"
    TRS_PlanAcciones ||--o{ REL_PlanAccionEvidencias : "sustenta"
    TRS_Archivos ||--o{ REL_PlanAccionEvidencias : "evidencia"
    TRS_ProyectoGestiones ||--o{ TRS_Compromisos : "acuerda"
    TRS_Compromisos ||--o{ HST_Compromisos : "historial"
    TRS_Compromisos ||--o{ REL_CompromisoEvidencias : "sustenta"
    TRS_Archivos ||--o{ REL_CompromisoEvidencias : "evidencia"
    TRS_ProyectoGestiones ||--o{ TRS_Alertas : "dispara"
    MAE_TiposAlerta ||--o{ TRS_Alertas : "tipo_a01_a21"
    MAE_TiposAlerta ||--o{ GEN_ReglasAlerta : "configura"
    TRS_Alertas ||--o{ TRS_Notificaciones : "notifica"
    TRS_Notificaciones ||--o{ REL_NotificacionLecturas : "leida_por"
    MAE_Usuarios ||--o{ REL_NotificacionLecturas : "lee"
    MAE_Usuarios ||--o{ REL_UsuarioRoles : "asigna"
    MAE_Roles ||--o{ REL_UsuarioRoles : "rol"
    MAE_Roles ||--o{ REL_RolPermisos : "otorga"
    MAE_Permisos ||--o{ REL_RolPermisos : "permiso"
    MAE_Usuarios ||--o{ TRS_Sesiones : "autentica"
    MAE_Usuarios ||--o{ AUD_Eventos : "audita"
    MAE_Usuarios ||--o{ AUD_Sesiones : "registra_sesion"
    MAE_Usuarios ||--o{ AUD_AccesosDenegados : "registra_403"

    TRS_Riesgos {
        bigint RiesgoId PK
        bigint ProyectoGestionId FK
        bigint EscalaProbabilidadId FK
        bigint EscalaImpactoId FK
        bigint NivelRiesgoId FK
        bigint EstadoRiesgoId FK
        decimal PuntajeCalculado
    }
    TRS_Alertas {
        bigint AlertaId PK
        bigint ProyectoGestionId FK
        bigint TipoAlertaId FK
        nvarchar Severidad
        char Vigente
    }
    AUD_Eventos {
        bigint EventoId PK
        uniqueidentifier CorrelacionId
        bigint UsuarioId FK
        nvarchar NombreEntidad
        nvarchar Accion
        datetimeoffset FechaCreacion
    }
```
