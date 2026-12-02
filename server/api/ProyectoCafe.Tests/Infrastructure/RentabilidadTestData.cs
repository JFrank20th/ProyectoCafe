using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests.Infrastructure;

internal sealed record RentabilidadEjemploSeed(
    LoteCafeTerminado Lote,
    PresentacionCafe Presentacion250,
    PresentacionCafe Presentacion454,
    PresentacionCafe Presentacion2500,
    TipoCafe TipoCafe);

internal static class RentabilidadTestData
{
    public static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    public static readonly DateTime FechaInicioCosteo = new(2026, 1, 1);

    public static async Task<(LoteCafeTerminado Lote, PresentacionCafe Presentacion, TipoCafe Tipo)>
        SeedLoteConMateriaPrimaAsync(
            ProyectoCafeDbContext db,
            string codigoLote,
            DateTime? fechaProduccion = null,
            int cantidadPaquetes = 20)
    {
        if (!await db.ParametrosCosteo.AnyAsync())
        {
            await CostoLoteTestData.SeedParametrosAsync(db, FechaInicioCosteo);
        }

        if (!await db.ConceptosCosto.AnyAsync(c => c.Codigo == "MATERIA_PRIMA"))
        {
            await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        }

        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(
            db,
            $"P-{Guid.NewGuid():N}"[..8],
            250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(
            db,
            $"T-{Guid.NewGuid():N}"[..8]);
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            codigoLote,
            fechaProduccion ?? CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, cantidadPaquetes)]);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        return (lote.Lote, presentacion, tipo);
    }

    public static async Task<RentabilidadEjemploSeed> SeedEjemploAsync(
        ProyectoCafeDbContext db)
    {
        if (!await db.ParametrosCosteo.AnyAsync())
        {
            await CostoLoteTestData.SeedParametrosAsync(db, FechaInicioCosteo);
        }

        if (!await db.ConceptosCosto.AnyAsync(c => c.Codigo == "MATERIA_PRIMA"))
        {
            await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        }

        var trilla = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_TRILLA",
            BaseCalculoConcepto.PorKgMateriaPrima,
            generaEstimado: true,
            categoria: CategoriaCosto.Maquila);
        var tostion = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_TOSTION",
            BaseCalculoConcepto.PorKgProducido,
            generaEstimado: true,
            categoria: CategoriaCosto.Maquila);
        var transporte = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "TRANSPORTE",
            BaseCalculoConcepto.FijoPorLote,
            generaEstimado: true,
            categoria: CategoriaCosto.Transporte);
        var seleccion = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "SELECCION",
            BaseCalculoConcepto.PorKgMateriaPrima,
            generaEstimado: true,
            categoria: CategoriaCosto.Seleccion);
        var empaque = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "EMPAQUE",
            BaseCalculoConcepto.PorUnidadEmpacada,
            requierePresentacion: true,
            categoria: CategoriaCosto.Empaque);

        await CostoLoteTestData.SeedTarifaAsync(db, trilla, 200m);
        await CostoLoteTestData.SeedTarifaAsync(db, tostion, 1_500m);
        await CostoLoteTestData.SeedTarifaAsync(db, transporte, 50_000m);
        await CostoLoteTestData.SeedTarifaAsync(db, seleccion, 500m);

        var compraA = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 2_000_000m,
            pesoInicialKg: 500m,
            pesoFinalKg: 400m,
            secadoCompleto: true);
        var compraB = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 1_800_000m,
            pesoInicialKg: 300m,
            pesoFinalKg: 250m,
            secadoCompleto: true);

        var presentacion250 = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var presentacion454 = await CostoLoteTestData.SeedPresentacionAsync(db, "454G", 454);
        var presentacion2500 = await CostoLoteTestData.SeedPresentacionAsync(db, "2500G", 2500);
        var tipoGrano = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");

        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-RENTABILIDAD",
            CostoLoteTestData.FechaProduccion,
            [
                new ConsumoCompraSeed(compraA, 60m),
                new ConsumoCompraSeed(compraB, 20m),
            ],
            [
                new IngresoLoteSeed(presentacion250, tipoGrano, 123),
                new IngresoLoteSeed(presentacion454, tipoGrano, 71),
                new IngresoLoteSeed(presentacion2500, tipoGrano, 2),
            ]);

        var costos = CreateCostoLoteService(db);
        await costos.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        foreach (var (presentacion, monto) in new[]
                 {
                     (presentacion250, 92_250m),
                     (presentacion454, 76_680m),
                     (presentacion2500, 5_500m),
                 })
        {
            var resultado = await costos.RegistrarCostoAsync(
                lote.Lote.LoteCafeId,
                new RegistrarCostoLoteRequest
                {
                    ConceptoCostoId = empaque.ConceptoCostoId,
                    PresentacionCafeId = presentacion.PresentacionCafeId,
                    TipoCafeId = tipoGrano.TipoCafeId,
                    TipoCosteo = TipoCosteo.Real,
                    Monto = monto,
                    FechaCosto = CostoLoteTestData.FechaProduccion,
                },
                null,
                default);

            Assert.True(
                resultado.IsSuccess,
                string.Join("; ", resultado.Errors.SelectMany(e => e.Value)));
        }

        return new RentabilidadEjemploSeed(
            lote.Lote,
            presentacion250,
            presentacion454,
            presentacion2500,
            tipoGrano);
    }

    public static async Task SeedVentasEjemploAsync(
        ProyectoCafeDbContext db,
        RentabilidadEjemploSeed seed)
    {
        var loteId = seed.Lote.LoteCafeId;
        var costo250 = await ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId);
        var costo454 = await ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion454.PresentacionCafeId, seed.TipoCafe.TipoCafeId);
        var costo2500 = await ObtenerCostoUnitarioAsync(
            db, loteId, seed.Presentacion2500.PresentacionCafeId, seed.TipoCafe.TipoCafeId);

        await CrearVentaAsync(
            db, loteId, seed.Presentacion250.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            80, 9_000m, costo250,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);
        await CrearVentaAsync(
            db, loteId, seed.Presentacion454.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            40, 16_000m, costo454,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);
        await CrearVentaAsync(
            db, loteId, seed.Presentacion2500.PresentacionCafeId, seed.TipoCafe.TipoCafeId,
            1, 65_000m, costo2500,
            modalidad: ModalidadComision.PorcentajeVenta, valorComision: 5m);
    }

    public static async Task<decimal> ObtenerCostoUnitarioAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId) =>
        CosteoReglas.RedondearMoneda(
            await CreateCalculadora(db).ObtenerCostoUnitarioAsync(
                loteCafeId,
                presentacionCafeId,
                tipoCafeId,
                default) ?? 0m);

    public static async Task<Venta> CrearVentaAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes,
        decimal precioUnitario,
        decimal? costoUnitarioProduccion,
        DateTime? fechaVenta = null,
        EstadoVenta estado = EstadoVenta.Registrada,
        ModalidadComision? modalidad = null,
        decimal valorComision = 0m,
        decimal? costoUnitarioMateriaPrima = null)
    {
        var now = DateTime.UtcNow;
        var numeroVenta = Interlocked.Increment(ref _numeroVenta);
        var fecha = fechaVenta ?? CostoLoteTestData.FechaProduccion.AddDays(1);
        var precio = new PrecioVenta
        {
            Nombre = $"Precio rentabilidad {numeroVenta}",
            PresentacionCafeId = presentacionCafeId,
            Precio = precioUnitario,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        var subtotal = CosteoReglas.RedondearMoneda(cantidadPaquetes * precioUnitario);
        var costoUnitarioSnapshot = costoUnitarioProduccion.HasValue
            ? CosteoReglas.RedondearMoneda(costoUnitarioProduccion.Value)
            : (decimal?)null;
        var costoTotal = costoUnitarioSnapshot.HasValue
            ? CosteoReglas.RedondearMoneda(costoUnitarioSnapshot.Value * cantidadPaquetes)
            : (decimal?)null;
        var costoMateriaTotal = costoUnitarioMateriaPrima.HasValue
            ? CosteoReglas.RedondearMoneda(costoUnitarioMateriaPrima.Value * cantidadPaquetes)
            : (decimal?)null;

        var venta = new Venta
        {
            NumeroVenta = numeroVenta,
            FechaVenta = fecha,
            Estado = estado,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = subtotal,
            CreadoEn = now,
            Detalles =
            [
                new VentaDetalle
                {
                    PresentacionCafeId = presentacionCafeId,
                    TipoCafeId = tipoCafeId,
                    PrecioVentaId = precio.PrecioVentaId,
                    LoteCafeId = loteCafeId,
                    CantidadPaquetes = cantidadPaquetes,
                    PrecioUnitario = precioUnitario,
                    Subtotal = subtotal,
                    CostoUnitarioMateriaPrimaAplicado = costoUnitarioMateriaPrima,
                    CostoUnitarioProduccionAplicado = costoUnitarioSnapshot,
                    CostoMateriaPrimaTotalAplicado = costoMateriaTotal,
                    CostoProduccionTotalAplicado = costoTotal,
                    TipoCosteoAplicado = costoTotal.HasValue
                        ? TipoCosteoAplicado.Real
                        : TipoCosteoAplicado.SinCosto,
                    CreadoEn = now,
                },
            ],
        };

        if (modalidad.HasValue)
        {
            var sufijo = Guid.NewGuid().ToString("N")[..8];
            var regla = new ReglaComision
            {
                Nombre = $"Regla {sufijo}",
                Modalidad = modalidad.Value,
                Valor = valorComision,
                VigenteDesde = FechaInicioCosteo,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            var vendedor = new Vendedor
            {
                Nombre = $"Vendedor {sufijo}",
                ReglaComision = regla,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.ReglasComision.Add(regla);
            db.Vendedores.Add(vendedor);
            await db.SaveChangesAsync();

            var (baseCalculo, monto) = ComisionReglas.Calcular(
                modalidad.Value,
                valorComision,
                subtotal,
                cantidadPaquetes,
                costoTotal);

            venta.VendedorId = vendedor.VendedorId;
            venta.ComisionVenta = new ComisionVenta
            {
                Venta = venta,
                VendedorId = vendedor.VendedorId,
                ReglaComisionId = regla.ReglaComisionId,
                VendedorNombreAplicado = vendedor.Nombre,
                ModalidadAplicada = modalidad.Value,
                ValorAplicado = valorComision,
                BaseCalculo = baseCalculo,
                Monto = monto,
                EstadoComision = EstadoComision.Pendiente,
                FechaCalculo = fecha,
                CreadoEn = now,
            };
        }

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        if (estado == EstadoVenta.Registrada)
        {
            await DescontarExistenciaAsync(
                db,
                loteCafeId,
                presentacionCafeId,
                tipoCafeId,
                cantidadPaquetes,
                fecha,
                numeroVenta,
                now);
        }

        return venta;
    }

    public static async Task DescontarExistenciaAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes,
        DateTime fecha,
        int numeroVenta,
        DateTime? now = null)
    {
        var existencia = await db.LotesCafeExistencias.SingleAsync(e =>
            e.LoteCafeId == loteCafeId &&
            e.PresentacionCafeId == presentacionCafeId &&
            e.TipoCafeId == tipoCafeId);
        existencia.CantidadPaquetes -= cantidadPaquetes;
        existencia.ActualizadoEn = now ?? DateTime.UtcNow;

        db.MovimientosLoteCafe.Add(new MovimientoLoteCafe
        {
            LoteCafeExistenciaId = existencia.LoteCafeExistenciaId,
            TipoMovimiento = TipoMovimientoLoteCafe.Salida,
            OrigenMovimiento = OrigenMovimientoLoteCafe.Venta,
            CantidadPaquetes = cantidadPaquetes,
            PesoNetoKg = CosteoReglas.RedondearKg(
                (decimal)cantidadPaquetes * existencia.PesoUnitarioGramos / 1000m),
            FechaMovimiento = fecha,
            Referencia = $"VENTA-{numeroVenta}",
            CreadoEn = now ?? DateTime.UtcNow,
        });

        await db.SaveChangesAsync();
    }

    public static RentabilidadService CreateService(ProyectoCafeDbContext db) =>
        new(
            new RentabilidadRepository(db),
            new CostoLoteRepository(db),
            new CatalogoCostoRepository(db),
            CreateCalculadora(db),
            new FixedTimeProvider(Now));

    public static CostoLoteCalculadora CreateCalculadora(ProyectoCafeDbContext db) =>
        new(new CostoLoteRepository(db), new CatalogoCostoRepository(db));

    private static CostoLoteService CreateCostoLoteService(ProyectoCafeDbContext db) =>
        new(
            new CostoLoteRepository(db),
            new CatalogoCostoRepository(db),
            new CatalogoCafeRepository(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private static int _numeroVenta = 50_000;

    internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
