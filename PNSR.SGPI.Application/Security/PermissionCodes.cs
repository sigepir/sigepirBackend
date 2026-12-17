namespace PNSR.SGPI.Application.Security;

/// <summary>
/// Los 31 códigos de permisos atómicos definidos en [Sec].[Permisos] (04-semillas-iniciales.sql).
/// </summary>
public static class PermissionCodes
{
    public const string DashboardVer = "dashboard.ver";
    public const string ProyectosVer = "proyectos.ver";
    public const string ProyectosAsignarResponsable = "proyectos.asignar_responsable";
    public const string SeguimientoVer = "seguimiento.ver";
    public const string SeguimientoRegistrar = "seguimiento.registrar";
    public const string ContrasteConciliar = "contraste.conciliar";
    public const string PriorizadosVer = "priorizados.ver";
    public const string PriorizadosGestionar = "priorizados.gestionar";
    public const string RiesgosVer = "riesgos.ver";
    public const string RiesgosCrearEditar = "riesgos.crear_editar";
    public const string RiesgosNotificarUpp = "riesgos.notificar_upp";
    public const string RiesgosAceptarRechazar = "riesgos.aceptar_rechazar";
    public const string RiesgosValidar = "riesgos.validar";
    public const string RiesgosRevisarSemanal = "riesgos.revisar_semanal";
    public const string AlertasVer = "alertas.ver";
    public const string CompromisosVer = "compromisos.ver";
    public const string CompromisosCrear = "compromisos.crear";
    public const string CompromisosEditar = "compromisos.editar";
    public const string ReportesVer = "reportes.ver";
    public const string ReportesExportarOficial = "reportes.exportar_oficial";
    public const string ReportesExportarBorradorWord = "reportes.exportar_borrador_word";
    public const string ReportesExportarMira = "reportes.exportar_mira";
    public const string ReportesVerificar = "reportes.verificar";
    public const string ParametrosVer = "parametros.ver";
    public const string ParametrosEditar = "parametros.editar";
    public const string ArchivosSubir = "archivos.subir";
    public const string ArchivosDescargar = "archivos.descargar";
    public const string SincronizacionVer = "sincronizacion.ver";
    public const string SincronizacionEjecutar = "sincronizacion.ejecutar";
    public const string AuditoriaVer = "auditoria.ver";
    public const string AdminUsuariosRoles = "admin.usuarios_roles";
    public const string AdminUsuariosVer = "admin.usuarios.ver";
    public const string AdminUsuariosGestionar = "admin.usuarios.gestionar";
    public const string AdminAuditoriaVer = "admin.auditoria.ver";
    public const string CortesConfigurar = "cortes.configurar";
    public const string ProyeccionMensualRegistrar = "proyeccion.mensual.registrar";
    public const string CartasFianzaEditar = "cartas_fianza.editar";

    // Permisos atómicos v25 (Validación semanal, Equipo/Asignación y Destrabe)
    public const string SeguimientoValidar = "seguimiento.validar";
    public const string EquipoVer = "equipo.ver";
    public const string EquipoAsignar = "equipo.asignar";
    public const string EquipoCambiarPerfil = "equipo.cambiar_perfil";
    public const string DestrabeVer = "destrabe.ver";
    public const string DestrabeGestionar = "destrabe.gestionar";

    public static readonly IReadOnlyList<string> All =
    [
        DashboardVer, ProyectosVer, ProyectosAsignarResponsable,
        SeguimientoVer, SeguimientoRegistrar, ContrasteConciliar,
        PriorizadosVer, PriorizadosGestionar,
        RiesgosVer, RiesgosCrearEditar, RiesgosNotificarUpp, RiesgosAceptarRechazar, RiesgosValidar, RiesgosRevisarSemanal,
        AlertasVer,
        CompromisosVer, CompromisosCrear, CompromisosEditar,
        ReportesVer, ReportesExportarOficial, ReportesExportarBorradorWord, ReportesExportarMira, ReportesVerificar,
        ParametrosVer, ParametrosEditar,
        ArchivosSubir, ArchivosDescargar,
        SincronizacionVer, SincronizacionEjecutar,
        AuditoriaVer, AdminUsuariosRoles,
        AdminUsuariosVer, AdminUsuariosGestionar, AdminAuditoriaVer,
        CortesConfigurar, ProyeccionMensualRegistrar, CartasFianzaEditar,
        SeguimientoValidar, EquipoVer, EquipoAsignar, EquipoCambiarPerfil, DestrabeVer, DestrabeGestionar
    ];
}
