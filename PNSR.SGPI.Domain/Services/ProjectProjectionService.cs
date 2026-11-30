using System.Globalization;

namespace PNSR.SGPI.Domain.Services;

public sealed record ProjectProjectionResult(
    decimal DevengadoProyectadoFinAnio,
    decimal DevengadoProyectadoPct,
    decimal? FisicoProyectadoFinAnio,
    DateOnly? FechaTerminoProyectada,
    bool? LlegaAMeta,
    decimal? RitmoSemanalNecesario);

public sealed record IaLecturaResult(
    string Resumen,
    IReadOnlyList<string> AccionesSugeridas);

/// <summary>
/// Reglas puras de proyección física/financiera al 31/12, CPI/SPI y lectura ejecutiva.
/// Alineado 100% a project-projection.rules.ts del frontend Angular.
/// </summary>
public sealed class ProjectProjectionService
{
    public int DiffDays(DateOnly dateA, DateOnly dateB) => dateA.DayNumber - dateB.DayNumber;

    public bool IsSeguimientoAlDia(DateOnly? ultimaFechaSeguimiento, DateOnly fechaCorte, int diasVentana = 7)
        => ultimaFechaSeguimiento.HasValue && DiffDays(fechaCorte, ultimaFechaSeguimiento.Value) <= diasVentana;

    public bool IsAtrasado(decimal? fisicoReal, decimal? fisicoProg, decimal umbralAtrasoPp = 10.0m)
        => fisicoReal.HasValue && fisicoProg.HasValue && (fisicoProg.Value - fisicoReal.Value) > umbralAtrasoPp;

    public decimal? ComputeCpi(decimal? fisicoReal, decimal? financieroPct)
        => fisicoReal.HasValue && financieroPct.HasValue && financieroPct.Value > 0m
            ? Math.Round(fisicoReal.Value / financieroPct.Value, 2, MidpointRounding.AwayFromZero)
            : null;

    public decimal? ComputeSpi(decimal? fisicoReal, decimal? fisicoProg)
        => fisicoReal.HasValue && fisicoProg.HasValue && fisicoProg.Value > 0m
            ? Math.Round(fisicoReal.Value / fisicoProg.Value, 2, MidpointRounding.AwayFromZero)
            : null;

    public ProjectProjectionResult ComputeProyeccion(
        decimal pim,
        decimal devengado,
        decimal devengadoMensual,
        decimal? fisicoReal,
        decimal? ritmoSemanal,
        DateOnly fechaCorte,
        int anioFiscal = 2026,
        decimal umbralLlegaFisicoPct = 99.5m)
    {
        var finAnio = new DateOnly(anioFiscal, 12, 31);
        var diasRestantes = DiffDays(finAnio, fechaCorte);
        var semanas = diasRestantes / 7.0m;
        var meses = diasRestantes / 30.4m;

        var devFin = Math.Min(pim, devengado + devengadoMensual * meses);
        var devPct = pim > 0m ? (devFin / pim) * 100m : 0m;

        decimal? fisFin = null;
        DateOnly? fechaEstimada = null;
        bool? llega = null;
        decimal? ritNec = null;

        if (fisicoReal.HasValue && ritmoSemanal.HasValue)
        {
            fisFin = Math.Min(100m, fisicoReal.Value + ritmoSemanal.Value * semanas);
            if (ritmoSemanal.Value > 0m)
            {
                var diasNecesarios = (int)Math.Ceiling((double)(((100m - fisicoReal.Value) / ritmoSemanal.Value) * 7m));
                fechaEstimada = fechaCorte.AddDays(diasNecesarios);
            }
            llega = fisFin.Value >= umbralLlegaFisicoPct;
            ritNec = semanas > 0m ? (100m - fisicoReal.Value) / semanas : 0m;
        }

        return new ProjectProjectionResult(
            Math.Round(devFin, 2, MidpointRounding.AwayFromZero),
            Math.Round(devPct, 2, MidpointRounding.AwayFromZero),
            fisFin.HasValue ? Math.Round(fisFin.Value, 2, MidpointRounding.AwayFromZero) : null,
            fechaEstimada,
            llega,
            ritNec.HasValue ? Math.Round(ritNec.Value, 2, MidpointRounding.AwayFromZero) : null);
    }

    public IaLecturaResult BuildIaLectura(
        ProjectProjectionResult proyeccion,
        decimal? ritmoSemanal,
        int anioFiscal,
        decimal alertaEjecucionPct,
        IReadOnlyList<string> hitosVencidosDescripciones,
        IReadOnlyList<(string Codigo, string Evento, string NivelEfectivo, int AccionesCount)> riesgosActivosOrdenados)
    {
        var textos = new List<string>();

        if (proyeccion.FisicoProyectadoFinAnio.HasValue)
        {
            if (proyeccion.LlegaAMeta == true)
            {
                textos.Add($"Al ritmo actual ({ritmoSemanal?.ToString("0.#", CultureInfo.InvariantCulture)} % por semana) la obra llegaría al 100 % el {FormatShort(proyeccion.FechaTerminoProyectada)}, dentro del año.");
            }
            else if (ritmoSemanal is > 0m)
            {
                textos.Add($"Al ritmo actual ({ritmoSemanal.Value.ToString("0.#", CultureInfo.InvariantCulture)} % por semana) la obra cerraría el año en {proyeccion.FisicoProyectadoFinAnio.Value:0} % y terminaría recién el {FormatShort(proyeccion.FechaTerminoProyectada)}. Para culminar en {anioFiscal} necesita {(proyeccion.RitmoSemanalNecesario ?? 0m).ToString("0.0", CultureInfo.InvariantCulture)} % por semana.");
            }
            else
            {
                textos.Add($"La obra no avanza (0 % en las últimas semanas); sin reinicio no culminará en {anioFiscal}.");
            }
        }

        var sufijoDev = proyeccion.DevengadoProyectadoPct < alertaEjecucionPct
            ? ", con riesgo de dejar saldo sin ejecutar."
            : ".";
        textos.Add($"El devengado proyectado al 31/12 es {proyeccion.DevengadoProyectadoPct:0} % del PIM{sufijoDev}");

        if (hitosVencidosDescripciones.Count > 0)
        {
            textos.Add($"Tiene {hitosVencidosDescripciones.Count} hito(s) vencido(s): {string.Join("; ", hitosVencidosDescripciones)}.");
        }

        if (riesgosActivosOrdenados.Count > 0)
        {
            var top = riesgosActivosOrdenados[0];
            textos.Add($"El riesgo principal es que podría ocurrir {top.Evento} ({top.NivelEfectivo.ToLowerInvariant()}).");
        }

        var acciones = new List<string>();
        if (proyeccion.FisicoProyectadoFinAnio.HasValue && proyeccion.LlegaAMeta == false)
        {
            acciones.Add(ritmoSemanal is > 0m
                ? "Acordar con el ejecutor un plan de aceleración (más frentes de trabajo) y revisarlo cada semana."
                : "Priorizar las acciones para reiniciar la obra y reprogramar la meta física.");
        }
        if (proyeccion.DevengadoProyectadoPct < alertaEjecucionPct)
        {
            acciones.Add("Evaluar con UPP una modificación presupuestal para no perder el saldo.");
        }
        foreach (var r in riesgosActivosOrdenados.Where(x => x.AccionesCount == 0))
        {
            acciones.Add($"Definir plan de acción para {r.Codigo}.");
        }
        foreach (var h in hitosVencidosDescripciones.Take(2))
        {
            acciones.Add($"Regularizar el hito vencido «{h}».");
        }

        return new IaLecturaResult(string.Join(" ", textos), acciones.Take(4).ToList());
    }

    public static string FormatShort(DateOnly? date) => date.HasValue ? date.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "—";
}
