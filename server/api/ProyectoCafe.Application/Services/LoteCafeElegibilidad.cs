using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Códigos estables de los motivos por los que un lote no es elegible para
/// editar su materia prima, editar sus datos o eliminarse.
/// </summary>
public static class MotivosNoElegibilidadLoteCafe
{
    public const string EstadoInvalido = nameof(EstadoInvalido);
    public const string SinTrazabilidad = nameof(SinTrazabilidad);
    public const string VentaActiva = nameof(VentaActiva);
    public const string MovimientoBloqueante = nameof(MovimientoBloqueante);
    public const string CosteoNoDisponible = nameof(CosteoNoDisponible);
    public const string FechaAnteriorInicioCosteo = nameof(FechaAnteriorInicioCosteo);
}

/// <summary>
/// Datos necesarios para evaluar de forma centralizada la elegibilidad de un
/// lote en listado, detalle y operaciones transaccionales.
/// </summary>
public sealed record LoteCafeElegibilidadContexto(
    EstadoLoteCafe Estado,
    DateOnly FechaProduccion,
    bool TrazabilidadCompleta,
    bool TieneVentasActivas,
    bool TieneMovimientosBloqueantes,
    ParametroCosteo? ParametrosCosteo);

/// <summary>
/// Resultado compartido de las reglas de elegibilidad de un lote de café
/// tostado. Los motivos se generan siempre desde estas reglas.
/// </summary>
public sealed class LoteCafeElegibilidad
{
    public required IReadOnlyList<string> MotivosNoEditarMateriaPrima { get; init; }
    public required IReadOnlyList<string> MotivosNoEditarLote { get; init; }
    public required IReadOnlyList<string> MotivosNoEliminarLote { get; init; }

    public bool PuedeEditarMateriaPrima => MotivosNoEditarMateriaPrima.Count == 0;
    public bool PuedeEditarLote => MotivosNoEditarLote.Count == 0;
    public bool PuedeEliminarse => MotivosNoEliminarLote.Count == 0;
}

public static class LoteCafeElegibilidadEvaluador
{
    public static LoteCafeElegibilidad Evaluar(
        LoteCafeElegibilidadContexto contexto) =>
        new()
        {
            MotivosNoEditarMateriaPrima = EvaluarEditarMateriaPrima(contexto),
            MotivosNoEditarLote = EvaluarEditarLote(
                contexto.Estado,
                contexto.TieneVentasActivas),
            MotivosNoEliminarLote = EvaluarEliminarLote(
                contexto.TieneVentasActivas,
                contexto.TieneMovimientosBloqueantes),
        };

    public static IReadOnlyList<string> EvaluarEditarMateriaPrima(
        LoteCafeElegibilidadContexto contexto)
    {
        var motivos = new List<string>();

        if (contexto.Estado is not (EstadoLoteCafe.Activo or EstadoLoteCafe.Agotado))
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.EstadoInvalido);
        }

        if (!contexto.TrazabilidadCompleta)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.SinTrazabilidad);
        }

        if (contexto.TieneVentasActivas)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.VentaActiva);
        }

        if (contexto.TieneMovimientosBloqueantes)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.MovimientoBloqueante);
        }

        if (contexto.ParametrosCosteo is null)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.CosteoNoDisponible);
        }
        else if (contexto.FechaProduccion <
                 contexto.ParametrosCosteo.FechaInicioCosteo)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.FechaAnteriorInicioCosteo);
        }

        return motivos;
    }

    public static IReadOnlyList<string> EvaluarEditarLote(
        EstadoLoteCafe estado,
        bool tieneVentasActivas)
    {
        var motivos = new List<string>();

        if (estado != EstadoLoteCafe.Activo)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.EstadoInvalido);
        }

        if (tieneVentasActivas)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.VentaActiva);
        }

        return motivos;
    }

    public static IReadOnlyList<string> EvaluarEliminarLote(
        bool tieneVentasActivas,
        bool tieneMovimientosBloqueantes)
    {
        var motivos = new List<string>();

        if (tieneVentasActivas)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.VentaActiva);
        }

        if (tieneMovimientosBloqueantes)
        {
            motivos.Add(MotivosNoElegibilidadLoteCafe.MovimientoBloqueante);
        }

        return motivos;
    }
}
