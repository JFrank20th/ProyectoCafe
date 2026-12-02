using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class RentabilidadAlertasTests
{
    [Fact]
    public async Task ConceptoSinTarifa_GeneraAlertaMediaConRuta()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, RentabilidadTestData.FechaInicioCosteo);
        var concepto = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_SIN_TARIFA",
            BaseCalculoConcepto.PorKgProducido,
            generaEstimado: true);

        var alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);

        var alerta = Assert.Single(
            alertas,
            a => a.Tipo == TipoAlertaCosto.ConceptoSinTarifa);
        Assert.Equal(SeveridadAlertaCosto.Media, alerta.Severidad);
        Assert.Equal("ConceptoCosto", alerta.Entidad);
        Assert.Equal(concepto.ConceptoCostoId, alerta.EntidadId);
        Assert.Contains("tarifa", alerta.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("costos/conceptos", alerta.RutaAccion);
    }

    [Fact]
    public async Task LoteSinCostosNoMateriaPrima_SoloAlertaDespuesDeNDias()
    {
        await using var db = CreateDbContext();
        var (loteViejo, _, _) = await RentabilidadTestData.SeedLoteConMateriaPrimaAsync(
            db,
            "LOTE-ALERTA-VIEJO",
            new DateTime(2026, 11, 10));
        var (loteReciente, _, _) = await RentabilidadTestData.SeedLoteConMateriaPrimaAsync(
            db,
            "LOTE-ALERTA-RECIENTE",
            new DateTime(2026, 11, 28));

        var alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);

        var alerta = Assert.Single(
            alertas,
            a => a.Tipo == TipoAlertaCosto.LoteSinCostos);
        Assert.Equal(SeveridadAlertaCosto.Alta, alerta.Severidad);
        Assert.Equal(loteViejo.LoteCafeId, alerta.EntidadId);
        Assert.DoesNotContain(
            alertas,
            a => a.Tipo == TipoAlertaCosto.LoteSinCostos &&
                 a.EntidadId == loteReciente.LoteCafeId);
        Assert.Contains("21", alerta.Mensaje);
    }

    [Fact]
    public async Task VariacionEstimadoReal_AlertaSobreUmbralYSeveridad()
    {
        await using var db = CreateDbContext();
        var parametros = await CostoLoteTestData.SeedParametrosAsync(
            db,
            RentabilidadTestData.FechaInicioCosteo);
        parametros.UmbralVariacionPorcentaje = 10m;
        await db.SaveChangesAsync();

        var (lote, _, _) = await RentabilidadTestData.SeedLoteConMateriaPrimaAsync(
            db,
            "LOTE-ALERTA-VARIACION");
        var concepto = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_VARIACION",
            BaseCalculoConcepto.Manual,
            categoria: CategoriaCosto.Maquila);

        db.CostosLote.AddRange(
            CrearCosto(lote.LoteCafeId, concepto, TipoCosteo.Estimado, 100m),
            CrearCosto(lote.LoteCafeId, concepto, TipoCosteo.Real, 115m));
        await db.SaveChangesAsync();

        var alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);

        var alerta = Assert.Single(
            alertas,
            a => a.Tipo == TipoAlertaCosto.VariacionEstimadoReal);
        Assert.Equal(SeveridadAlertaCosto.Media, alerta.Severidad);
        Assert.Equal(lote.LoteCafeId, alerta.EntidadId);
        Assert.Contains("15", alerta.Mensaje);
        Assert.Contains($"lotes/{lote.LoteCafeId}", alerta.RutaAccion);
    }

    [Fact]
    public async Task MargenNetoBajoObjetivo_GeneraAlertaAlta()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var parametros = await db.ParametrosCosteo.SingleAsync();
        parametros.MargenObjetivoPorcentaje = 50m;
        await db.SaveChangesAsync();

        var costo250 = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db,
            seed.Lote.LoteCafeId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db,
            seed.Lote.LoteCafeId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            10,
            4_000m,
            costo250);

        var alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);

        var alerta = Assert.Single(
            alertas,
            a => a.Tipo == TipoAlertaCosto.MargenBajoObjetivo);
        Assert.Equal(SeveridadAlertaCosto.Alta, alerta.Severidad);
        Assert.Equal(seed.Lote.LoteCafeId, alerta.EntidadId);
        Assert.Contains("margen neto", alerta.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LineaDeVentaSinCosto_AlertaEnLoteCosteable()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        await RentabilidadTestData.CrearVentaAsync(
            db,
            seed.Lote.LoteCafeId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            5,
            9_000m,
            null);

        var alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);

        var alerta = Assert.Single(
            alertas,
            a => a.Tipo == TipoAlertaCosto.VentaSinCosto);
        Assert.Equal(SeveridadAlertaCosto.Alta, alerta.Severidad);
        Assert.Equal(seed.Lote.LoteCafeId, alerta.EntidadId);
        Assert.Contains("sin costo", alerta.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ComisionPendiente_AlertaDespuesDeNDiasYRespetaFechaInicio()
    {
        await using var db = CreateDbContext();
        var seed = await RentabilidadTestData.SeedEjemploAsync(db);
        var costo = await RentabilidadTestData.ObtenerCostoUnitarioAsync(
            db,
            seed.Lote.LoteCafeId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId);

        await RentabilidadTestData.CrearVentaAsync(
            db,
            seed.Lote.LoteCafeId,
            seed.Presentacion250.PresentacionCafeId,
            seed.TipoCafe.TipoCafeId,
            2,
            9_000m,
            costo,
            fechaVenta: new DateTime(2026, 11, 15),
            modalidad: ModalidadComision.PorcentajeVenta,
            valorComision: 5m);

        var alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);

        var alerta = Assert.Single(
            alertas,
            a => a.Tipo == TipoAlertaCosto.ComisionPendiente);
        Assert.Equal(SeveridadAlertaCosto.Media, alerta.Severidad);
        Assert.Contains("pendiente de pago", alerta.Mensaje, StringComparison.OrdinalIgnoreCase);

        var comision = await db.ComisionesVenta.SingleAsync();
        comision.EstadoComision = EstadoComision.Pagada;
        await db.SaveChangesAsync();

        alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);
        Assert.DoesNotContain(
            alertas,
            a => a.Tipo == TipoAlertaCosto.ComisionPendiente);
    }

    [Fact]
    public async Task Alertas_ExcluyenLotesYComisionesAnterioresAFechaInicioCosteo()
    {
        await using var db = CreateDbContext();
        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 12, 1));
        var compra = await CostoLoteTestData.SeedCompraAsync(db, 1_000_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "HIS-250", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "HIS-GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-HISTORICO-ALERTAS",
            new DateTime(2026, 11, 1),
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 20)]);

        await RentabilidadTestData.CrearVentaAsync(
            db,
            lote.Lote.LoteCafeId,
            presentacion.PresentacionCafeId,
            tipo.TipoCafeId,
            2,
            9_000m,
            null,
            fechaVenta: new DateTime(2026, 11, 2),
            modalidad: ModalidadComision.PorcentajeVenta,
            valorComision: 5m);

        var alertas = await RentabilidadTestData.CreateService(db).GetAlertasAsync(default);

        Assert.DoesNotContain(alertas, a => a.Tipo == TipoAlertaCosto.LoteSinCostos);
        Assert.DoesNotContain(alertas, a => a.Tipo == TipoAlertaCosto.VentaSinCosto);
        Assert.DoesNotContain(alertas, a => a.Tipo == TipoAlertaCosto.ComisionPendiente);
        Assert.DoesNotContain(alertas, a => a.Tipo == TipoAlertaCosto.MargenBajoObjetivo);
    }

    private static CostoLote CrearCosto(
        int loteCafeId,
        ConceptoCosto concepto,
        TipoCosteo tipoCosteo,
        decimal monto) =>
        new()
        {
            LoteCafeId = loteCafeId,
            ConceptoCostoId = concepto.ConceptoCostoId,
            EtapaAplicada = concepto.Etapa,
            CategoriaAplicada = concepto.Categoria,
            ConceptoCodigoAplicado = concepto.Codigo,
            ConceptoNombreAplicado = concepto.Nombre,
            TipoCosteo = tipoCosteo,
            OrigenCosto = OrigenCosto.Manual,
            Monto = monto,
            FechaCosto = CostoLoteTestData.FechaProduccion,
            EstadoCosto = EstadoCosto.Activo,
            CreadoEn = DateTime.UtcNow,
        };

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"rentabilidad-alertas-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }
}
