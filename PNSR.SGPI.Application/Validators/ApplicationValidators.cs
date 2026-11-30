using FluentValidation;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Domain.ValueObjects;

namespace PNSR.SGPI.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Correo).NotEmpty().EmailAddress();
        RuleFor(x => x.Clave).NotEmpty();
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
        RuleFor(x => x.P).Must(p => ValidP.Contains(p)).WithMessage("Probabilidad OECE no válida.");
        RuleFor(x => x.I).Must(i => ValidI.Contains(i)).WithMessage("Impacto OECE no válido.");
    }
}

public sealed class CompromisoUpsertRequestValidator : AbstractValidator<CompromisoUpsertRequest>
{
    private static readonly string[] ValidEstados = ["Pendiente", "En curso", "Cumplido"];

    public CompromisoUpsertRequestValidator()
    {
        RuleFor(x => x.Cui).NotEmpty().Must(c => Cui.TryCreate(c, out _)).WithMessage("El CUI debe tener 7 dígitos numéricos.");
        RuleFor(x => x.Prob).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Dec).NotEmpty().MinimumLength(3);
        RuleFor(x => x.Resp).NotEmpty().MinimumLength(2);
        RuleFor(x => x.Est).Must(e => ValidEstados.Contains(e)).WithMessage("Estado de compromiso no válido.");
    }
}

public sealed class PriorizadoUpsertRequestValidator : AbstractValidator<PriorizadoUpsertRequest>
{
    private static readonly string[] ValidModos = ["nuevo", "edit", "out"];

    public PriorizadoUpsertRequestValidator()
    {
        RuleFor(x => x.Modo).Must(m => ValidModos.Contains(m)).WithMessage("Modo debe ser nuevo, edit u out.");
        RuleFor(x => x.Cui).NotEmpty().Must(c => Cui.TryCreate(c, out _)).WithMessage("El CUI debe tener 7 dígitos numéricos.");
        RuleFor(x => x.Tipo).NotEmpty().When(x => x.Modo is "nuevo" or "edit");
        RuleFor(x => x.Meta).NotEmpty().When(x => x.Modo is "nuevo" or "edit");
        RuleFor(x => x.Fm).NotNull().When(x => x.Modo is "nuevo" or "edit");
        RuleFor(x => x.Sust).NotEmpty().When(x => x.Modo is "nuevo" or "edit");
        RuleFor(x => x.Mot).NotEmpty().When(x => x.Modo == "out");
    }
}

public sealed class ReprogramarHitoRequestValidator : AbstractValidator<ReprogramarHitoRequest>
{
    public ReprogramarHitoRequestValidator()
    {
        RuleFor(x => x.Motivo).NotEmpty().MinimumLength(5);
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
