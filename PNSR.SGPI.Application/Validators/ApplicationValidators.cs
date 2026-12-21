using System.Text.RegularExpressions;
using FluentValidation;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Domain.ValueObjects;

namespace PNSR.SGPI.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(180);
        RuleFor(x => x.Clave).NotEmpty();
    }
}

public sealed class SolicitarRecuperacionClaveRequestValidator : AbstractValidator<SolicitarRecuperacionClaveRequest>
{
    public SolicitarRecuperacionClaveRequestValidator()
    {
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(180);
        RuleFor(x => x.CaptchaId).NotEmpty().MaximumLength(64);
        RuleFor(x => x.CaptchaCodigo).NotEmpty().Length(5);
    }
}

public sealed class RestablecerClaveRequestValidator : AbstractValidator<RestablecerClaveRequest>
{
    public RestablecerClaveRequestValidator()
    {
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(180);
        RuleFor(x => x.Codigo).NotEmpty().Length(6).Matches(@"^\d{6}$").WithMessage("El código debe tener 6 dígitos numéricos.");
        RuleFor(x => x.NuevaClave).NotEmpty().MinimumLength(10).MaximumLength(128);
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(500);
    }
}

public sealed class SeguimientoSemanalRequestValidator : AbstractValidator<SeguimientoSemanalRequest>
{
    public SeguimientoSemanalRequestValidator()
    {
        RuleFor(x => x.Det).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Fis).InclusiveBetween(0m, 100m).When(x => x.Fis.HasValue);
    }
}

public sealed class PlanAccionUpsertDtoValidator : AbstractValidator<PlanAccionUpsertDto>
{
    private static readonly string[] ValidEstados = ["Pendiente", "En curso", "Atendida"];

    public PlanAccionUpsertDtoValidator()
    {
        RuleFor(x => x.T)
            .NotEmpty().WithMessage("La actividad de la acción es obligatoria.")
            .MinimumLength(3).WithMessage("La actividad de la acción debe tener al menos 3 caracteres.")
            .MaximumLength(1000);
        RuleFor(x => x.R)
            .NotEmpty().WithMessage("El responsable de la acción es obligatorio.")
            .MinimumLength(2).WithMessage("El responsable de la acción debe tener al menos 2 caracteres.")
            .MaximumLength(150);
        RuleFor(x => x.Av).InclusiveBetween((short)0, (short)100);
        RuleFor(x => x.Est).Must(e => ValidEstados.Contains(e)).WithMessage("Estado de acción no válido.");
    }
}

public sealed class RiesgoUpsertRequestValidator : AbstractValidator<RiesgoUpsertRequest>
{
    private static readonly string[] ValidP = ["Muy Alta", "Alta", "Moderada", "Baja", "Muy Baja"];
    private static readonly string[] ValidI = ["Muy Bajo", "Bajo", "Moderado", "Alto", "Muy Alto"];

    public RiesgoUpsertRequestValidator()
    {
        RuleFor(x => x.Cui).NotEmpty().Must(c => Cui.TryCreate(c, out _)).WithMessage("El CUI debe tener 7 dígitos numéricos.");
        RuleFor(x => x.Cats).NotEmpty().WithMessage("Debe seleccionar al menos una categoría de riesgo.");
        RuleFor(x => x.Causa).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Evento).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Consec).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Resp).MaximumLength(150).When(x => x.Resp is not null);
        RuleFor(x => x.P).Must(p => ValidP.Contains(p)).WithMessage("Probabilidad OECE no válida.");
        RuleFor(x => x.I).Must(i => ValidI.Contains(i)).WithMessage("Impacto OECE no válida.");
        RuleForEach(x => x.Acc!).SetValidator(new PlanAccionUpsertDtoValidator()).When(x => x.Acc is not null);
    }
}

public sealed class RechazarRiesgoRequestValidator : AbstractValidator<RechazarRiesgoRequest>
{
    public RechazarRiesgoRequestValidator()
    {
        RuleFor(x => x.Motivo).NotEmpty().MinimumLength(3).MaximumLength(400);
    }
}

public sealed class ObservarRiesgoRequestValidator : AbstractValidator<ObservarRiesgoRequest>
{
    public ObservarRiesgoRequestValidator()
    {
        RuleFor(x => x.Observacion).NotEmpty().MinimumLength(3).MaximumLength(400);
    }
}

public sealed class CompromisoUpsertRequestValidator : AbstractValidator<CompromisoUpsertRequest>
{
    private static readonly string[] ValidEstados = ["Pendiente", "En curso", "Cumplido"];
    private static readonly string[] ValidTipos = ["Compromiso", "Contingencia"];

    public CompromisoUpsertRequestValidator()
    {
        RuleFor(x => x.Cui).NotEmpty().Must(c => Cui.TryCreate(c, out _)).WithMessage("El CUI debe tener 7 dígitos numéricos.");
        RuleFor(x => x.Prob).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Dec).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Resp).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.Est).Must(e => ValidEstados.Contains(e)).WithMessage("Estado de compromiso no válido.");
        RuleFor(x => x.Tipo)
            .Must(t => string.IsNullOrWhiteSpace(t) || ValidTipos.Contains(t))
            .WithMessage("El tipo de compromiso debe ser Compromiso o Contingencia.");
    }
}

public sealed class PriorizadoUpsertRequestValidator : AbstractValidator<PriorizadoUpsertRequest>
{
    private static readonly string[] ValidModos = ["nuevo", "edit", "out"];

    public PriorizadoUpsertRequestValidator()
    {
        RuleFor(x => x.Modo).Must(m => ValidModos.Contains(m)).WithMessage("Modo debe ser nuevo, edit u out.");
        RuleFor(x => x.Cui).NotEmpty().Must(c => Cui.TryCreate(c, out _)).WithMessage("El CUI debe tener 7 dígitos numéricos.");
        RuleFor(x => x.Meta).NotEmpty().MaximumLength(120).When(x => x.Modo is "nuevo" or "edit");
        RuleFor(x => x.Fm).NotNull().When(x => x.Modo is "nuevo" or "edit");
        RuleFor(x => x.Sust).NotEmpty().MaximumLength(400).When(x => x.Modo is "nuevo" or "edit");
        RuleFor(x => x.Mot).NotEmpty().MaximumLength(400).When(x => x.Modo == "out");
    }
}

public sealed class ReprogramarHitoRequestValidator : AbstractValidator<ReprogramarHitoRequest>
{
    public ReprogramarHitoRequestValidator()
    {
        RuleFor(x => x.Motivo).NotEmpty().MinimumLength(5).MaximumLength(400);
        RuleFor(x => x.DocumentoSustento).MaximumLength(150).When(x => x.DocumentoSustento is not null);
    }
}

public sealed class ConciliarContrasteRequestValidator : AbstractValidator<ConciliarContrasteRequest>
{
    public ConciliarContrasteRequestValidator()
    {
        RuleFor(x => x.Decision).NotEmpty().Must(d => d.Equals("ACEPTADA", StringComparison.OrdinalIgnoreCase) || d.Equals("CORREGIDA", StringComparison.OrdinalIgnoreCase));
        RuleFor(x => x.Comentario).NotEmpty().MinimumLength(5);
    }
}

public sealed partial class UpdateCalendarioCortesRequestValidator : AbstractValidator<UpdateCalendarioCortesRequest>
{
    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex HoraRegex();

    public UpdateCalendarioCortesRequestValidator()
    {
        RuleFor(x => x.SemA).InclusiveBetween((byte)1, (byte)7);
        RuleFor(x => x.SemV).InclusiveBetween((byte)1, (byte)7);
        RuleFor(x => x.MenN).InclusiveBetween((byte)1, (byte)15);
        RuleFor(x => x.SemAH).Matches(HoraRegex()).WithMessage("Formato de hora inválido (HH:mm).");
        RuleFor(x => x.SemVH).Matches(HoraRegex()).WithMessage("Formato de hora inválido (HH:mm).");
        RuleFor(x => x.MenH).Matches(HoraRegex()).WithMessage("Formato de hora inválido (HH:mm).");
    }
}

public sealed class UpdateParametrosRequestValidator : AbstractValidator<UpdateParametrosRequest>
{
    public UpdateParametrosRequestValidator()
    {
        RuleFor(x => x.Motivo).MaximumLength(300).When(x => x.Motivo is not null);
        RuleFor(x => x.CorteBajaMax).GreaterThan(0m).LessThanOrEqualTo(1m).When(x => x.CorteBajaMax.HasValue);
        RuleFor(x => x.CorteAltaMin).GreaterThan(0m).LessThanOrEqualTo(1m).When(x => x.CorteAltaMin.HasValue);
        RuleFor(x => x).Must(x => !x.CorteBajaMax.HasValue || !x.CorteAltaMin.HasValue || x.CorteBajaMax.Value < x.CorteAltaMin.Value)
            .WithMessage("El umbral de riesgo bajo debe ser menor al umbral alto.");
        RuleForEach(x => x.Anticipaciones!).ChildRules(a =>
        {
            a.RuleFor(i => i.DiasHito).InclusiveBetween((short)1, (short)180);
            a.RuleFor(i => i.DiasAccion).InclusiveBetween((short)1, (short)180);
        }).When(x => x.Anticipaciones is not null);
        RuleForEach(x => x.NuevasCategoriasRiesgo!).NotEmpty().MaximumLength(120)
            .When(x => x.NuevasCategoriasRiesgo is not null);
    }
}

public sealed partial class ProyeccionMensualRequestValidator : AbstractValidator<ProyeccionMensualRequest>
{
    [GeneratedRegex(@"^[12]\d{3}-(0[1-9]|1[0-2])$")]
    private static partial Regex AnioMesRegex();

    public ProyeccionMensualRequestValidator()
    {
        RuleFor(x => x.Ym).NotEmpty().Matches(AnioMesRegex()).WithMessage("Periodo debe tener formato YYYY-MM.");
        RuleFor(x => x.Fis).InclusiveBetween(0m, 100m).When(x => x.Fis.HasValue);
        RuleFor(x => x.Dev).GreaterThanOrEqualTo(0m);
        RuleForEach(x => x.Semanas).ChildRules(s =>
        {
            s.RuleFor(w => w.Hito).NotEmpty().MaximumLength(300);
            s.RuleFor(w => w.Fis).InclusiveBetween(0m, 100m).When(w => w.Fis.HasValue);
        });
    }
}

public sealed class UsuarioAdminUpsertRequestValidator : AbstractValidator<UsuarioAdminUpsertRequest>
{
    private static readonly string[] ValidAlcances = ["PROPIO", "UNIDAD", "TODO"];

    public UsuarioAdminUpsertRequestValidator()
    {
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(180).When(x => !x.Id.HasValue);
        RuleFor(x => x.NombreCompleto).NotEmpty().MinimumLength(2).MaximumLength(180);
        RuleFor(x => x.Cargo).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.UnidadCodigo).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Subunidad).MaximumLength(180).When(x => x.Subunidad is not null);
        RuleFor(x => x.Roles).NotEmpty().WithMessage("Debe asignar al menos un rol.");
        RuleForEach(x => x.AlcanceUnidades!).ChildRules(au =>
        {
            au.RuleFor(a => a.Alcance).Must(a => ValidAlcances.Contains(a.ToUpperInvariant())).WithMessage("Alcance debe ser PROPIO, UNIDAD o TODO.");
        }).When(x => x.AlcanceUnidades is not null);
    }
}

public sealed class RolAdminUpsertRequestValidator : AbstractValidator<RolAdminUpsertRequest>
{
    private static readonly string[] ValidAlcances = ["PROPIO", "UNIDAD", "TODO", "GLOBAL"];

    public RolAdminUpsertRequestValidator()
    {
        RuleFor(x => x.Codigo).NotEmpty().MaximumLength(40);
        RuleFor(x => x.CodigoFront).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Descripcion).MaximumLength(300).When(x => x.Descripcion is not null);
        RuleFor(x => x.AlcanceDefecto).Must(a => ValidAlcances.Contains(a.Trim().ToUpperInvariant())).WithMessage("AlcanceDefecto debe ser PROPIO, UNIDAD o TODO.");
    }
}
