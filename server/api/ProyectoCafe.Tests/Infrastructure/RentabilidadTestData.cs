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

internal sealed record LineaVentaDescuentoSeed(
    int PresentacionCafeId,
    int TipoCafeId,
    int CantidadPaquetes,
    decimal PrecioUnitario,
    decimal DescuentoMonto,
    decimal? CostoUnitarioProduccion);

internal static class RentabilidadTestData
{
    public static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly FechaInicioCosteo = new(2026, 1, 1);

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
            fechaProduccion is { } fecha
                ? DateOnly.FromDateTime(fecha)
                : CostoLoteTestData.FechaProduccion,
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

        // Gastos adicionales manuales con concepto libre. Todos son costo del
        // lote y se distribuyen por kg producido, sin catálogo ni tarifas.
        foreach (var (concepto, monto) in new[]
                 {
                     ("Trilla", 16_000m),
                     ("Tostión", 101_976m),
                     ("Transporte", 50_000m),
                     ("Selección", 40_000m),
                     ("Bolsas", 142_700m),
                     ("Etiquetas", 31_730m),
                 })
        {
            await SeedGastoAdicionalAsync(
                db,
                lote.Lote.LoteCafeId,
                concepto,
                monto);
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
        decimal? costoUnitarioMateriaPrima = null,
        bool esObsequio = false,
        string? motivoObsequio = null,
        decimal? precioReferenciaUnitario = null)
    {
        var now = DateTime.UtcNow;
        var numeroVenta = Interlocked.Increment(ref _numeroVenta);
        var fecha = fechaVenta ?? ProyectoCafe.Application.Common.BusinessTime
            .ToUtcStartOfBusinessDay(CostoLoteTestData.FechaProduccion.AddDays(1));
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

        var subtotal = esObsequio
            ? 0m
            : CosteoReglas.RedondearMoneda(cantidadPaquetes * precioUnitario);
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
                    PrecioUnitario = esObsequio ? 0m : precioUnitario,
                    Subtotal = subtotal,
                    EsObsequio = esObsequio,
                    MotivoObsequio = esObsequio
                        ? motivoObsequio ?? "Cortesía"
                        : null,
                    PrecioReferenciaUnitario = esObsequio
                        ? precioReferenciaUnitario ?? precioUnitario
                        : null,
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
                VigenteDesde = FechaInicioCosteo.ToDateOnly(),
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

    public static async Task<Venta> CrearVentaConLineasAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        IReadOnlyList<LineaVentaDescuentoSeed> lineas,
        DateTime? fechaVenta = null,
        ModalidadComision? modalidad = null,
        decimal valorComision = 0m)
    {
        var now = DateTime.UtcNow;
        var numeroVenta = Interlocked.Increment(ref _numeroVenta);
        var fecha = fechaVenta ?? ProyectoCafe.Application.Common.BusinessTime
            .ToUtcStartOfBusinessDay(CostoLoteTestData.FechaProduccion.AddDays(1));

        var detalles = new List<VentaDetalle>(lineas.Count);
        var totalNeto = 0m;
        var costoTotalVenta = 0m;
        var todasConCosto = lineas.Count > 0;
        var totalUnidades = 0;

        foreach (var linea in lineas)
        {
            var precio = new PrecioVenta
            {
                Nombre = $"Precio rentabilidad multi {numeroVenta}-{detalles.Count}",
                PresentacionCafeId = linea.PresentacionCafeId,
                Precio = linea.PrecioUnitario,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.PreciosVenta.Add(precio);
            await db.SaveChangesAsync();

            var subtotal = CosteoReglas.RedondearMoneda(
                linea.CantidadPaquetes * linea.PrecioUnitario);
            var descuento = CosteoReglas.RedondearMoneda(linea.DescuentoMonto);
            var subtotalNeto = CosteoReglas.RedondearMoneda(subtotal - descuento);
            var costoUnitarioSnapshot = linea.CostoUnitarioProduccion.HasValue
                ? CosteoReglas.RedondearMoneda(linea.CostoUnitarioProduccion.Value)
                : (decimal?)null;
            var costoTotal = costoUnitarioSnapshot.HasValue
                ? CosteoReglas.RedondearMoneda(
                    costoUnitarioSnapshot.Value * linea.CantidadPaquetes)
                : (decimal?)null;

            totalNeto += subtotalNeto;
            totalUnidades += linea.CantidadPaquetes;
            if (costoTotal.HasValue)
            {
                costoTotalVenta += costoTotal.Value;
            }
            else
            {
                todasConCosto = false;
            }

            detalles.Add(new VentaDetalle
            {
                PresentacionCafeId = linea.PresentacionCafeId,
                TipoCafeId = linea.TipoCafeId,
                PrecioVentaId = precio.PrecioVentaId,
                LoteCafeId = loteCafeId,
                CantidadPaquetes = linea.CantidadPaquetes,
                PrecioUnitario = linea.PrecioUnitario,
                Subtotal = subtotal,
                DescuentoMonto = descuento,
                EsObsequio = false,
                CostoUnitarioMateriaPrimaAplicado = null,
                CostoUnitarioProduccionAplicado = costoUnitarioSnapshot,
                CostoMateriaPrimaTotalAplicado = null,
                CostoProduccionTotalAplicado = costoTotal,
                TipoCosteoAplicado = costoTotal.HasValue
                    ? TipoCosteoAplicado.Real
                    : TipoCosteoAplicado.SinCosto,
                CreadoEn = now,
            });
        }

        var venta = new Venta
        {
            NumeroVenta = numeroVenta,
            FechaVenta = fecha,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = CosteoReglas.RedondearMoneda(totalNeto),
            CreadoEn = now,
            Detalles = detalles,
        };

        if (modalidad.HasValue)
        {
            var sufijo = Guid.NewGuid().ToString("N")[..8];
            var regla = new ReglaComision
            {
                Nombre = $"Regla multi {sufijo}",
                Modalidad = modalidad.Value,
                Valor = valorComision,
                VigenteDesde = FechaInicioCosteo.ToDateOnly(),
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            var vendedor = new Vendedor
            {
                Nombre = $"Vendedor multi {sufijo}",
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
                venta.Total,
                totalUnidades,
                todasConCosto ? costoTotalVenta : null);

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

        foreach (var linea in lineas)
        {
            await DescontarExistenciaAsync(
                db,
                loteCafeId,
                linea.PresentacionCafeId,
                linea.TipoCafeId,
                linea.CantidadPaquetes,
                fecha,
                numeroVenta,
                now);
        }

        return venta;
    }

    public static async Task<AjusteCostoVenta> AgregarAjusteCostoVentaAsync(
        ProyectoCafeDbContext db,
        int ventaId,
        decimal monto,
        decimal costoUnitarioNuevo,
        string? observacion = null)
    {
        var detalle = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(d => d.VentaId == ventaId);
        var costoLoteId = await db.CostosLote.AsNoTracking()
            .Where(c => c.LoteCafeId == detalle.LoteCafeId)
            .OrderBy(c => c.CostoLoteId)
            .Select(c => c.CostoLoteId)
            .FirstAsync();
        var now = DateTime.UtcNow;
        var ajuste = new AjusteCostoVenta
        {
            CostoLoteId = costoLoteId,
            VentaId = detalle.VentaId,
            VentaDetalleId = detalle.VentaDetalleId,
            CantidadPaquetes = detalle.CantidadPaquetes,
            CostoUnitarioAnterior = 0m,
            CostoUnitarioNuevo = CosteoReglas.RedondearCostoUnitario(costoUnitarioNuevo),
            Monto = CosteoReglas.RedondearMoneda(monto),
            FechaAjuste = now,
            Observacion = observacion ?? "Ajuste de costo de prueba",
            CreadoEn = now,
        };
        db.AjustesCostoVenta.Add(ajuste);
        await db.SaveChangesAsync();
        return ajuste;
    }

    public static async Task<Venta> CrearVentaMixtaAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPagada,
        decimal precioUnitario,
        int cantidadObsequio,
        decimal precioReferenciaObsequio,
        decimal costoUnitarioProduccion,
        string motivoObsequio = "Cortesía",
        DateTime? fechaVenta = null)
    {
        var now = DateTime.UtcNow;
        var numeroVenta = Interlocked.Increment(ref _numeroVenta);
        var fecha = fechaVenta ?? ProyectoCafe.Application.Common.BusinessTime
            .ToUtcStartOfBusinessDay(CostoLoteTestData.FechaProduccion.AddDays(1));
        var precio = new PrecioVenta
        {
            Nombre = $"Precio rentabilidad mixta {numeroVenta}",
            PresentacionCafeId = presentacionCafeId,
            Precio = precioUnitario,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();

        var costoUnitarioSnapshot = CosteoReglas.RedondearMoneda(costoUnitarioProduccion);
        var subtotalPagado = CosteoReglas.RedondearMoneda(
            cantidadPagada * precioUnitario);
        var costoTotal = CosteoReglas.RedondearMoneda(
            costoUnitarioSnapshot * (cantidadPagada + cantidadObsequio));

        var venta = new Venta
        {
            NumeroVenta = numeroVenta,
            FechaVenta = fecha,
            Estado = EstadoVenta.Registrada,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = subtotalPagado,
            CreadoEn = now,
            Detalles =
            [
                new VentaDetalle
                {
                    PresentacionCafeId = presentacionCafeId,
                    TipoCafeId = tipoCafeId,
                    PrecioVentaId = precio.PrecioVentaId,
                    LoteCafeId = loteCafeId,
                    CantidadPaquetes = cantidadPagada,
                    PrecioUnitario = precioUnitario,
                    Subtotal = subtotalPagado,
                    CostoUnitarioProduccionAplicado = costoUnitarioSnapshot,
                    CostoProduccionTotalAplicado = CosteoReglas.RedondearMoneda(
                        costoUnitarioSnapshot * cantidadPagada),
                    TipoCosteoAplicado = TipoCosteoAplicado.Real,
                    CreadoEn = now,
                },
                new VentaDetalle
                {
                    PresentacionCafeId = presentacionCafeId,
                    TipoCafeId = tipoCafeId,
                    PrecioVentaId = precio.PrecioVentaId,
                    LoteCafeId = loteCafeId,
                    CantidadPaquetes = cantidadObsequio,
                    PrecioUnitario = 0m,
                    Subtotal = 0m,
                    EsObsequio = true,
                    MotivoObsequio = motivoObsequio,
                    PrecioReferenciaUnitario = precioReferenciaObsequio,
                    CostoUnitarioProduccionAplicado = costoUnitarioSnapshot,
                    CostoProduccionTotalAplicado = CosteoReglas.RedondearMoneda(
                        costoUnitarioSnapshot * cantidadObsequio),
                    TipoCosteoAplicado = TipoCosteoAplicado.Real,
                    CreadoEn = now,
                },
            ],
        };

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        // El costo del lote incluye todas las unidades entregadas, incluidas las de obsequio.
        _ = costoTotal;
        await DescontarExistenciaAsync(
            db,
            loteCafeId,
            presentacionCafeId,
            tipoCafeId,
            cantidadPagada + cantidadObsequio,
            fecha,
            numeroVenta,
            now);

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
            CreateCalculadora(db));

    public static CostoLoteCalculadora CreateCalculadora(ProyectoCafeDbContext db) =>
        new(new CostoLoteRepository(db), new CatalogoCostoRepository(db));

    private static async Task SeedGastoAdicionalAsync(
        ProyectoCafeDbContext db,
        int loteCafeId,
        string concepto,
        decimal monto)
    {
        db.CostosLote.Add(new CostoLote
        {
            LoteCafeId = loteCafeId,
            ClaseCostoLote = ClaseCostoLote.GastoAdicional,
            OrigenCosto = OrigenCosto.Manual,
            TipoCosteo = TipoCosteo.Real,
            ConceptoCostoId = null,
            PresentacionCafeId = null,
            TipoCafeId = null,
            Concepto = concepto,
            ConceptoCodigoAplicado = string.Empty,
            ConceptoNombreAplicado = concepto,
            EtapaAplicada = EtapaCosto.Produccion,
            CategoriaAplicada = CategoriaCosto.Otro,
            BaseCantidad = null,
            TarifaAplicada = null,
            PorcentajeDesperdicioAplicado = 0m,
            Monto = monto,
            FechaCosto = CostoLoteTestData.FechaProduccion.ToDateOnly(),
            EstadoCosto = EstadoCosto.Activo,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
    }

    private static CostoLoteService CreateCostoLoteService(ProyectoCafeDbContext db) =>
        new(
            new CostoLoteRepository(db),
            new CatalogoCostoRepository(db),
            CreateCalculadora(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private static int _numeroVenta = 50_000;

    internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
