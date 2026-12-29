using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests.Infrastructure;

/// <summary>
/// Metadatos históricos de un concepto de costo legado para construir filas
/// simplificadas de CostoLote en las pruebas, sin persistir el catálogo retirado.
/// </summary>
internal sealed record ConceptoLegadoSeed(
    string Codigo,
    string Nombre,
    EtapaCosto Etapa,
    CategoriaCosto Categoria,
    BaseCalculoConcepto BaseCalculo,
    MetodoDistribucionCosto MetodoDistribucion);

internal sealed record ConsumoCompraSeed(CompraCafe Compra, decimal PesoKg);

internal sealed record IngresoLoteSeed(
    PresentacionCafe Presentacion,
    TipoCafe TipoCafe,
    int CantidadPaquetes);

internal sealed record LoteExistenciaSeed(
    int LoteCafeExistenciaId,
    int PresentacionCafeId,
    int TipoCafeId,
    int CantidadPaquetes,
    int PesoUnitarioGramos);

internal sealed class LoteSeedResult
{
    public required LoteCafeTerminado Lote { get; init; }
    public required IReadOnlyList<LoteExistenciaSeed> Existencias { get; init; }
    public required IReadOnlyList<ConsumoCompraSeed> Consumos { get; init; }
}

internal static class CostoLoteTestData
{
    private static int _numeroCompra = 10_000;

    public static DateOnly FechaProduccion { get; } = new(2026, 11, 15);

    public static Task<ConceptoLegadoSeed> SeedConceptoAsync(
        ProyectoCafeDbContext db,
        string codigo,
        BaseCalculoConcepto baseCalculo,
        bool generaEstimado = false,
        bool requierePresentacion = false,
        EtapaCosto etapa = EtapaCosto.Produccion,
        CategoriaCosto categoria = CategoriaCosto.Otro,
        bool esSistema = false,
        MetodoDistribucionCosto? metodoDistribucion = null)
    {
        _ = db;
        _ = generaEstimado;
        _ = esSistema;
        var concepto = new ConceptoLegadoSeed(
            codigo,
            codigo,
            etapa,
            categoria,
            baseCalculo,
            metodoDistribucion ??
                (requierePresentacion
                    ? MetodoDistribucionCosto.DirectoPresentacion
                    : MetodoDistribucionCosto.PorKgNeto));
        return Task.FromResult(concepto);
    }

    public static Task<ConceptoLegadoSeed> SeedMateriaPrimaAsync(
        ProyectoCafeDbContext db) =>
        SeedConceptoAsync(
            db,
            CostoLoteServiceCodigoMateriaPrima,
            BaseCalculoConcepto.Manual,
            esSistema: true,
            categoria: CategoriaCosto.MateriaPrima);

    public static Task SeedTarifaAsync(
        ProyectoCafeDbContext db,
        ConceptoLegadoSeed concepto,
        decimal valor,
        DateTime? vigenteDesde = null,
        DateTime? vigenteHasta = null,
        int? presentacionCafeId = null,
        decimal porcentajeDesperdicio = 0m)
    {
        _ = db;
        _ = concepto;
        _ = valor;
        _ = vigenteDesde;
        _ = vigenteHasta;
        _ = presentacionCafeId;
        _ = porcentajeDesperdicio;
        return Task.CompletedTask;
    }

    public static async Task<PresentacionCafe> SeedPresentacionAsync(
        ProyectoCafeDbContext db,
        string codigo,
        int pesoUnitarioGramos) =>
        await SeedPresentacionWithEstadoAsync(
            db,
            codigo,
            pesoUnitarioGramos,
            EstadoCatalogoCafe.Activo);

    public static async Task<PresentacionCafe> SeedPresentacionWithEstadoAsync(
        ProyectoCafeDbContext db,
        string codigo,
        int pesoUnitarioGramos,
        EstadoCatalogoCafe estado)
    {
        var presentacion = new PresentacionCafe
        {
            Codigo = codigo,
            Nombre = codigo,
            PesoUnitarioGramos = pesoUnitarioGramos,
            Estado = estado,
            CreadoEn = DateTime.UtcNow,
        };

        db.PresentacionesCafe.Add(presentacion);
        await db.SaveChangesAsync();
        return presentacion;
    }

    public static async Task<TipoCafe> SeedTipoCafeAsync(
        ProyectoCafeDbContext db,
        string codigo,
        EstadoCatalogoCafe estado = EstadoCatalogoCafe.Activo)
    {
        var tipo = new TipoCafe
        {
            Codigo = codigo,
            Nombre = codigo,
            Estado = estado,
            CreadoEn = DateTime.UtcNow,
        };

        db.TiposCafe.Add(tipo);
        await db.SaveChangesAsync();
        return tipo;
    }

    public static async Task<CompraCafe> SeedCompraAsync(
        ProyectoCafeDbContext db,
        decimal totalPagar,
        decimal pesoInicialKg,
        decimal? pesoFinalKg = null,
        bool secadoCompleto = false)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var now = DateTime.UtcNow;

        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = $"C-{suffix}",
            Nombre = $"Caficultor {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var variedad = new VariedadCafe
        {
            Codigo = $"VAR-{suffix}",
            Nombre = $"Variedad {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var tipoCompra = new TipoCompraCafe
        {
            Codigo = $"PRO-{suffix}",
            Nombre = $"Proceso {suffix}",
            RequiereSecado = pesoFinalKg.HasValue,
            PorcentajePrecioCarga = 100m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        db.Caficultores.Add(caficultor);
        db.VariedadesCafe.Add(variedad);
        db.TiposCompraCafe.Add(tipoCompra);
        await db.SaveChangesAsync();

        var compra = new CompraCafe
        {
            NumeroCompra = Interlocked.Increment(ref _numeroCompra),
            FechaCompra = FechaProduccion.AddDays(-20).ToDateOnly(),
            CaficultorId = caficultor.CaficultorId,
            TipoCompraCafeId = tipoCompra.TipoCompraCafeId,
            VariedadCafeId = variedad.VariedadCafeId,
            PesoInicialKg = pesoInicialKg,
            CaficultorNombreAplicado = caficultor.Nombre,
            CaficultorIdentificacionAplicada = caficultor.NumeroIdentificacion,
            TipoCompraCodigoAplicado = tipoCompra.Codigo,
            TipoCompraNombreAplicado = tipoCompra.Nombre,
            VariedadCodigoAplicado = variedad.Codigo,
            VariedadNombreAplicado = variedad.Nombre,
            RequiereSecadoAplicado = pesoFinalKg.HasValue,
            PrecioCargaAplicado = 1000m,
            PesoCargaKgAplicado = 100m,
            PorcentajePrecioCargaAplicado = 100m,
            ValorBase = totalPagar,
            ValorIncentivos = 0m,
            TotalPagar = totalPagar,
            CreadoEn = now,
            Inventario = new InventarioCompraCafe
            {
                PesoDisponibleKg = pesoInicialKg,
                PesoConsumidoKg = 0m,
                CreadoEn = now,
            },
        };

        if (pesoFinalKg is { } final)
        {
            var reduccion = pesoInicialKg - final;
            compra.Secados.Add(new SecadoCompraCafe
            {
                FechaRecoleccion = FechaProduccion.AddDays(-22).ToDateOnly(),
                PesoFinalKg = final,
                FechaPesajeFinal = FechaProduccion.AddDays(-21).ToDateOnly(),
                ReduccionKg = reduccion,
                ReduccionPorcentaje = pesoInicialKg > 0m
                    ? Math.Round(
                        reduccion / pesoInicialKg * 100m,
                        4,
                        MidpointRounding.AwayFromZero)
                    : 0m,
                Completo = secadoCompleto,
                CreadoEn = now,
            });
        }

        db.ComprasCafe.Add(compra);
        await db.SaveChangesAsync();
        return compra;
    }

    public static Task<LoteSeedResult> SeedLoteAsync(
        ProyectoCafeDbContext db,
        string codigoLote,
        DateOnly? fechaProduccion,
        IReadOnlyList<ConsumoCompraSeed>? consumos,
        IReadOnlyList<IngresoLoteSeed> ingresos) =>
        SeedLoteCoreAsync(db, codigoLote, fechaProduccion, consumos, ingresos);

    public static Task<LoteSeedResult> SeedLoteAsync(
        ProyectoCafeDbContext db,
        string codigoLote,
        DateTime? fechaProduccion,
        IReadOnlyList<ConsumoCompraSeed>? consumos,
        IReadOnlyList<IngresoLoteSeed> ingresos) =>
        SeedLoteCoreAsync(
            db,
            codigoLote,
            fechaProduccion is { } fecha ? DateOnly.FromDateTime(fecha) : null,
            consumos,
            ingresos);

    private static async Task<LoteSeedResult> SeedLoteCoreAsync(
        ProyectoCafeDbContext db,
        string codigoLote,
        DateOnly? fechaProduccion,
        IReadOnlyList<ConsumoCompraSeed>? consumos,
        IReadOnlyList<IngresoLoteSeed> ingresos)
    {
        var now = DateTime.UtcNow;
        var fecha = fechaProduccion ?? FechaProduccion;
        var consumosList = consumos ?? Array.Empty<ConsumoCompraSeed>();
        var pesoMateriaPrima = CosteoReglas.RedondearKg(
            consumosList.Sum(x => x.PesoKg));
        var pesoProducido = CosteoReglas.RedondearKg(
            ingresos.Sum(x =>
                (decimal)x.CantidadPaquetes * x.Presentacion.PesoUnitarioGramos / 1000m));

        var lote = new LoteCafeTerminado
        {
            CodigoLote = codigoLote,
            FechaProduccion = fecha.ToDateOnly(),
            FechaVencimiento = fecha.AddMonths(3).ToDateOnly(),
            Estado = EstadoLoteCafe.Activo,
            EsMezcla = consumosList.Count > 1,
            PesoMateriaPrimaKg = consumosList.Count > 0 ? pesoMateriaPrima : null,
            PesoProducidoKg = pesoProducido,
            Observacion = "Lote de prueba de costos.",
            CreadoEn = now,
        };

        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        foreach (var consumo in consumosList)
        {
            db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = consumo.Compra.CompraCafeId,
                LoteCafeId = lote.LoteCafeId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
                PesoKg = consumo.PesoKg,
                FechaMovimiento = BusinessTime.ToUtcStartOfBusinessDay(fecha),
                Referencia = $"LOTE-{codigoLote}",
                CreadoEn = now,
            });
        }

        var existencias = new List<LoteExistenciaSeed>();
        foreach (var ingreso in ingresos)
        {
            var existencia = new LoteCafeExistencia
            {
                LoteCafeId = lote.LoteCafeId,
                PresentacionCafeId = ingreso.Presentacion.PresentacionCafeId,
                TipoCafeId = ingreso.TipoCafe.TipoCafeId,
                CantidadPaquetes = ingreso.CantidadPaquetes,
                PesoUnitarioGramos = ingreso.Presentacion.PesoUnitarioGramos,
                CreadoEn = now,
            };

            db.LotesCafeExistencias.Add(existencia);
            await db.SaveChangesAsync();

            db.MovimientosLoteCafe.Add(new MovimientoLoteCafe
            {
                LoteCafeExistenciaId = existencia.LoteCafeExistenciaId,
                TipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
                OrigenMovimiento = OrigenMovimientoLoteCafe.ProduccionInicial,
                CantidadPaquetes = ingreso.CantidadPaquetes,
                PesoNetoKg = CosteoReglas.RedondearKg(
                    (decimal)ingreso.CantidadPaquetes *
                    ingreso.Presentacion.PesoUnitarioGramos / 1000m),
                FechaMovimiento = BusinessTime.ToUtcStartOfBusinessDay(fecha),
                CreadoEn = now,
            });

            existencias.Add(new LoteExistenciaSeed(
                existencia.LoteCafeExistenciaId,
                existencia.PresentacionCafeId,
                existencia.TipoCafeId,
                existencia.CantidadPaquetes,
                existencia.PesoUnitarioGramos));
        }

        await db.SaveChangesAsync();

        return new LoteSeedResult
        {
            Lote = lote,
            Existencias = existencias,
            Consumos = consumosList,
        };
    }

    public static async Task<Venta> SeedVentaAsync(
        ProyectoCafeDbContext db,
        LoteSeedResult lote,
        LoteExistenciaSeed existencia,
        int cantidadPaquetes,
        decimal precioUnitario,
        int? numeroVenta = null,
        bool vincularLote = false)
    {
        var now = DateTime.UtcNow;
        var numero = numeroVenta ?? Interlocked.Increment(ref _numeroCompra);
        var precio = new PrecioVenta
        {
            Nombre = $"Precio {Guid.NewGuid():N}",
            PresentacionCafeId = existencia.PresentacionCafeId,
            Precio = precioUnitario,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };

        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        var venta = new Venta
        {
            NumeroVenta = numero,
            FechaVenta = BusinessTime.ToUtcStartOfBusinessDay(
                lote.Lote.FechaProduccion.AddDays(1)),
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = CosteoReglas.RedondearMoneda(cantidadPaquetes * precioUnitario),
            CreadoEn = now,
            Detalles =
            [
                new VentaDetalle
                {
                    LoteCafeId = vincularLote ? lote.Lote.LoteCafeId : null,
                    PresentacionCafeId = existencia.PresentacionCafeId,
                    TipoCafeId = existencia.TipoCafeId,
                    PrecioVentaId = precio.PrecioVentaId,
                    CantidadPaquetes = cantidadPaquetes,
                    PrecioUnitario = precioUnitario,
                    Subtotal = CosteoReglas.RedondearMoneda(cantidadPaquetes * precioUnitario),
                    CreadoEn = now,
                },
            ],
        };

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        db.MovimientosLoteCafe.Add(new MovimientoLoteCafe
        {
            LoteCafeExistenciaId = existencia.LoteCafeExistenciaId,
            TipoMovimiento = TipoMovimientoLoteCafe.Salida,
            OrigenMovimiento = OrigenMovimientoLoteCafe.Venta,
            CantidadPaquetes = cantidadPaquetes,
            PesoNetoKg = CosteoReglas.RedondearKg(
                (decimal)cantidadPaquetes * existencia.PesoUnitarioGramos / 1000m),
            FechaMovimiento = venta.FechaVenta,
            Referencia = $"VENTA-{numero}",
            CreadoEn = now,
        });

        await db.SaveChangesAsync();
        return venta;
    }

    /// <summary>
    /// Siembra una fila de ajuste manual histórico para probar que el ledger,
    /// la edición/eliminación lógica y la trazabilidad de ventas la conservan
    /// después de retirar el alta de ajustes manuales.
    /// </summary>
    public static Task<CostoLote> SeedAjusteHistoricoAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        int costoRelacionadoId,
        decimal monto,
        string motivo,
        DateTime? fechaCosto = null,
        int? usuarioId = null) =>
        SeedAjusteHistoricoCoreAsync(
            db,
            loteCafeId,
            costoRelacionadoId,
            monto,
            motivo,
            fechaCosto is { } fecha ? DateOnly.FromDateTime(fecha) : null,
            usuarioId);

    public static Task<CostoLote> SeedAjusteHistoricoAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        int costoRelacionadoId,
        decimal monto,
        string motivo,
        DateOnly? fechaCosto,
        int? usuarioId = null) =>
        SeedAjusteHistoricoCoreAsync(
            db,
            loteCafeId,
            costoRelacionadoId,
            monto,
            motivo,
            fechaCosto,
            usuarioId);

    public static async Task<CostoLote> SeedAjusteHistoricoCoreAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        int costoRelacionadoId,
        decimal monto,
        string motivo,
        DateOnly? fechaCosto = null,
        int? usuarioId = null)
    {
        var relacionado = await db.CostosLote
            .AsNoTracking()
            .SingleAsync(c => c.CostoLoteId == costoRelacionadoId);
        var concepto = (relacionado.Concepto
            ?? relacionado.ConceptoNombreAplicado
            ?? string.Empty).Trim();
        if (concepto.Length > 150)
        {
            concepto = concepto[..150];
        }

        var now = DateTime.UtcNow;
        var ajuste = new CostoLote
        {
            LoteCafeId = loteCafeId,
            ClaseCostoLote = ClaseCostoLote.Ajuste,
            Concepto = concepto.Length == 0 ? null : concepto,
            ConceptoCostoId = null,
            PresentacionCafeId = null,
            TipoCafeId = null,
            EtapaAplicada = EtapaCosto.Produccion,
            CategoriaAplicada = CategoriaCosto.Otro,
            ConceptoCodigoAplicado = string.Empty,
            ConceptoNombreAplicado = concepto.Length == 0 ? null : concepto,
            TipoCosteo = TipoCosteo.Ajuste,
            OrigenCosto = OrigenCosto.Ajuste,
            CostoRelacionadoId = costoRelacionadoId,
            BaseCantidad = null,
            TarifaAplicada = null,
            PorcentajeDesperdicioAplicado = 0m,
            Monto = CosteoReglas.RedondearMoneda(monto),
            FechaCosto = fechaCosto ?? relacionado.FechaCosto,
            EstadoCosto = EstadoCosto.Activo,
            Observacion = motivo,
            UsuarioId = usuarioId,
            CreadoEn = now,
        };

        db.CostosLote.Add(ajuste);
        await db.SaveChangesAsync();
        return ajuste;
    }

    public static Task<ParametroCosteo> SeedParametrosAsync(
        ProyectoCafeDbContext db,
        DateTime fechaInicioCosteo) =>
        SeedParametrosAsync(db, DateOnly.FromDateTime(fechaInicioCosteo));

    public static async Task<ParametroCosteo> SeedParametrosAsync(
        ProyectoCafeDbContext db,
        DateOnly fechaInicioCosteo)
    {
        var parametros = new ParametroCosteo
        {
            ParametroCosteoId = ParametroCosteo.FilaUnicaId,
            FechaInicioCosteo = fechaInicioCosteo.ToDateOnly(),
            CreadoEn = DateTime.UtcNow,
        };

        db.ParametrosCosteo.Add(parametros);
        await db.SaveChangesAsync();
        return parametros;
    }

    private const string CostoLoteServiceCodigoMateriaPrima = "MATERIA_PRIMA";
}
