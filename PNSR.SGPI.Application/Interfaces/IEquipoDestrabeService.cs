using PNSR.SGPI.Application.DTOs;

namespace PNSR.SGPI.Application.Interfaces;

public interface IEquipoDestrabeService
{
    Task<IReadOnlyList<EquipoUsuarioDto>> GetEquipoUsuariosAsync(CancellationToken ct = default);
    Task AssignProyectoAsync(string cui, AsignacionProyectoRequest request, CancellationToken ct = default);
    Task<int> AssignProyectosLoteAsync(AsignacionLoteRequest request, CancellationToken ct = default);
    Task<EquipoUsuarioDto> CambiarPerfilUsuarioAsync(long usuarioId, CambiarPerfilEquipoRequest request, CancellationToken ct = default);
    Task<SeguimientoBandejaItemDto> ValidarSeguimientoAsync(string cui, ValidarSeguimientoRequest request, CancellationToken ct = default);
    Task<DestrabeEstadoResponse> GetDestrabeEstadoAsync(CancellationToken ct = default);
    Task<DestrabeFichaDto> UpsertDestrabeAsync(string cui, DestrabeUpsertRequest request, CancellationToken ct = default);
    Task DeleteDestrabeAsync(string cui, string motivo, CancellationToken ct = default);
    Task<DestrabeCargaLogDto> AplicarDestrabeLoteAsync(DestrabeCargaLoteRequest request, CancellationToken ct = default);
}
