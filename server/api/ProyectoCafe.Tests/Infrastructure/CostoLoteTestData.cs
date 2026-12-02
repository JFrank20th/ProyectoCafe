using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests.Infrastructure;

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

    public static DateTime FechaProduccion { get; } = new(2026, 11, 15);

    public static async Task<ConceptoCosto> SeedConceptoAsync(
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
        var concepto = new ConceptoCosto
        {
            Codigo = codigo,
            Nombre = codigo,
            Etapa = etapa,
            Categoria = categoria,
            BaseCalculo = baseCalculo,
            MetodoDistribucion = metodoDistribucion ??
                (requierePresentacion
                    ? MetodoDistribucionCosto.DirectoPresentacion
                    : MetodoDistribucionCosto.PorKgNeto),
            RequierePresentacion = requierePresentacion,
            GeneraEstimadoAutomatico = generaEstimado,
            EsSistema = esSistema,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };

        db.ConceptosCosto.Add(concepto);
        await db.SaveChangesAsync();
        return concepto;
    }

    public static async Task<ConceptoCosto> SeedMateriaPrimaAsync(
        ProyectoCafeDbContext db) =>
        await SeedConceptoAsync(
            db,
            CostoLoteServiceCodigoMateriaPrima,
            BaseCalculoConcepto.Manual,
            esSistema: true,
            categoria: CategoriaCosto.MateriaPrima);

    public static async Task<TarifaConcepto> SeedTarifaAsync(
        ProyectoCafeDbContext db,
        ConceptoCosto concepto,
        decimal valor,
        DateTime? vigenteDesde = null,
        DateTime? vigenteHasta = null,
        int? presentacionCafeId = null,
        decimal porcentajeDesperdicio = 0m)
    {
        var tarifa = new TarifaConcepto
        {
            ConceptoCostoId = concepto.ConceptoCostoId,
            ConceptoCosto = concepto,
            PresentacionCafeId = presentacionCafeId,
            Valor = valor,
            PorcentajeDesperdicio = porcentajeDesperdicio,
            VigenteDesde = vigenteDesde ?? new DateTime(2026, 1, 1),
            VigenteHasta = vigenteHasta,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };

        db.TarifasConcepto.Add(tarifa);
        await db.SaveChangesAsync();
        return tarifa;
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
            FechaCompra = FechaProduccion.AddDays(-20),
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
            Estado = EstadoCompraCafe.Registrada,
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
                FechaRecoleccion = FechaProduccion.AddDays(-22),
                PesoFinalKg = final,
                FechaPesajeFinal = FechaProduccion.AddDays(-21),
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

    public static async Task<LoteSeedResult> SeedLoteAsync(
        ProyectoCafeDbContext db,
        string codigoLote,
        DateTime? fechaProduccion,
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
            FechaProduccion = fecha,
            FechaVencimiento = fecha.AddMonths(3),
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
                FechaMovimiento = fecha,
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
                FechaMovimiento = fecha,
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
        int? numeroVenta = null)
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
            FechaVenta = lote.Lote.FechaProduccion.AddDays(1),
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = CosteoReglas.RedondearMoneda(cantidadPaquetes * precioUnitario),
            CreadoEn = now,
            Detalles =
            [
                new VentaDetalle
                {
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

    public static async Task<ParametroCosteo> SeedParametrosAsync(
        ProyectoCafeDbContext db,
        DateTime fechaInicioCosteo)
    {
        var parametros = new ParametroCosteo
        {
            ParametroCosteoId = ParametroCosteo.FilaUnicaId,
            FechaInicioCosteo = fechaInicioCosteo,
            CreadoEn = DateTime.UtcNow,
        };

        db.ParametrosCosteo.Add(parametros);
        await db.SaveChangesAsync();
        return parametros;
    }

    private const string CostoLoteServiceCodigoMateriaPrima = "MATERIA_PRIMA";
}
