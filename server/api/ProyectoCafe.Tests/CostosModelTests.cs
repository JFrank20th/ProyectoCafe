using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CostosModelTests
{
    private static ProyectoCafeDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"costos-model-tests-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static ProyectoCafeDbContext CreateRelationalContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeCostosModelTests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    [Fact]
    public void Reglas_RedondeanConAwayFromZeroEnLaPrecisionEsperada()
    {
        Assert.Equal(1.01m, CosteoReglas.RedondearMoneda(1.005m));
        Assert.Equal(1.235m, CosteoReglas.RedondearKg(1.2345m));
        Assert.Equal(10.1235m, CosteoReglas.RedondearPorcentaje(10.12345m));
        Assert.Equal(10.1235m, CosteoReglas.RedondearTarifa(10.12345m));
        Assert.Equal(1.234568m, CosteoReglas.RedondearCostoUnitario(1.2345675m));
        Assert.Equal(-1.01m, CosteoReglas.RedondearMoneda(-1.005m));
    }

    [Fact]
    public void Model_MapsCostosTablesToCostosSchema()
    {
        using var db = CreateContext();
        var model = db.Model;

        AssertTable(model, typeof(CostoLote), "CostosLote");
        AssertTable(model, typeof(ParametroCosteo), "ParametrosCosteo");
        AssertTable(model, typeof(CostoLoteMateriaPrimaDetalle), "CostosLoteMateriaPrimaDetalle");
        AssertTable(model, typeof(AjusteCostoVenta), "AjustesCostoVenta");
    }

    [Fact]
    public void Model_RetiroCatalogoCostosLegado()
    {
        using var db = CreateContext();
        var model = db.Model;

        Assert.DoesNotContain(
            model.GetEntityTypes(),
            e => e.GetTableName() is "ConceptosCosto" or "TarifasConcepto");
        Assert.Null(model.FindEntityType("ProyectoCafe.Domain.Entities.ConceptoCosto"));
        Assert.Null(model.FindEntityType("ProyectoCafe.Domain.Entities.TarifaConcepto"));
        Assert.DoesNotContain(
            db.Model.GetEntityTypes()
                .SelectMany(e => e.GetNavigations()),
            n => n.Name is "ConceptoCosto" or "Tarifas");
    }

    [Fact]
    public void Model_DeclaresCheckConstraints()
    {
        using var db = CreateContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var parametros = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ParametroCosteo)));
        var costos = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(CostoLote)));
        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(CostoLoteMateriaPrimaDetalle)));
        var ajusteVenta = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(AjusteCostoVenta)));

        Assert.Contains(
            costos.GetCheckConstraints(),
            x => x.Name == "CK_Costos_CostosLote_ClaseCostoLote");
        Assert.Contains(
            detalle.GetCheckConstraints(),
            x => x.Name == "CK_Costos_CostosLoteMateriaPrimaDetalle_PesoConsumidoKg");
        Assert.Contains(
            ajusteVenta.GetCheckConstraints(),
            x => x.Name == "CK_Costos_AjustesCostoVenta_Monto");
        Assert.Contains(
            ajusteVenta.GetCheckConstraints(),
            x => x.Name == "CK_Costos_AjustesCostoVenta_CantidadPaquetes");
        Assert.Contains(
            ajusteVenta.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(CostoLote));
        Assert.Contains(
            ajusteVenta.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(Venta));
        Assert.Contains(
            ajusteVenta.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(VentaDetalle));
        AssertIndex(
            model,
            typeof(AjusteCostoVenta),
            "IX_Costos_AjustesCostoVenta_CostoLoteDetalle",
            nameof(AjusteCostoVenta.CostoLoteId),
            nameof(AjusteCostoVenta.VentaDetalleId));
        Assert.DoesNotContain(
            ajusteVenta.GetIndexes(),
            x => x.GetDatabaseName() == "UQ_Costos_AjustesCostoVenta_CostoLoteDetalle");

        Assert.Contains(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_FilaUnica");
        Assert.Contains(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_MargenObjetivo");
        Assert.Contains(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_DiasAlerta");
        Assert.DoesNotContain(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_UmbralVariacion");
    }

    [Fact]
    public void Model_DeclaresForeignKeysAPresentacionesYUsuarios()
    {
        using var db = CreateContext();
        var model = db.Model;

        var parametros = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ParametroCosteo)));
        var costos = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(CostoLote)));

        Assert.Contains(
            parametros.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(Usuario));
        Assert.DoesNotContain(
            costos.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType.Name == "ConceptoCosto");

        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(CostoLoteMateriaPrimaDetalle)));
        Assert.Contains(
            detalle.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(CostoLote));
        Assert.Contains(
            detalle.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(CompraCafe));
        Assert.Contains(
            detalle.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(MovimientoInventarioCompraCafe));
    }

    [Fact]
    public void Model_DeclaresDecimalPrecisionRowVersionYFilaUnica()
    {
        using var db = CreateRelationalContext();
        var model = db.Model;

        var parametros = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ParametroCosteo)));
        var costos = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(CostoLote)));

        Assert.Equal(
            "decimal(9,4)",
            parametros.FindProperty(nameof(ParametroCosteo.MargenObjetivoPorcentaje))!.GetColumnType());
        Assert.Null(parametros.FindProperty("UmbralVariacionPorcentaje"));
        Assert.Equal(
            "date",
            parametros.FindProperty(nameof(ParametroCosteo.FechaInicioCosteo))!.GetColumnType());
        Assert.Equal(
            "decimal(18,2)",
            costos.FindProperty(nameof(CostoLote.Monto))!.GetColumnType());

        foreach (var entity in new[] { costos, parametros })
        {
            var rowVersion = entity.FindProperty(nameof(CostoLote.RowVersion))!;
            Assert.Equal(ValueGenerated.OnAddOrUpdate, rowVersion.ValueGenerated);
            Assert.Equal("rowversion", rowVersion.GetColumnType());
        }

        Assert.Equal(
            ValueGenerated.Never,
            parametros.FindProperty(nameof(ParametroCosteo.ParametroCosteoId))!.ValueGenerated);
    }

    [Fact]
    public async Task Model_PersistsParametrosCosteo()
    {
        await using var db = CreateContext();

        db.ParametrosCosteo.Add(new ParametroCosteo
        {
            ParametroCosteoId = ParametroCosteo.FilaUnicaId,
            MargenObjetivoPorcentaje = 30m,
            DiasAlertaCostoPendiente = 7,
            FechaInicioCosteo = new DateOnly(2026, 12, 1),
            CreadoEn = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var saved = await db.ParametrosCosteo.SingleAsync();
        Assert.Equal(30m, saved.MargenObjetivoPorcentaje);
        Assert.Equal(7, saved.DiasAlertaCostoPendiente);
        Assert.Equal(new DateOnly(2026, 12, 1), saved.FechaInicioCosteo);
    }

    [Fact]
    public void Model_MapsMateriaPrimaDetalleYLegacyNullable()
    {
        using var db = CreateRelationalContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        AssertTable(
            model,
            typeof(CostoLoteMateriaPrimaDetalle),
            "CostosLoteMateriaPrimaDetalle");

        var costo = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(CostoLote)));
        Assert.True(costo.FindProperty(nameof(CostoLote.ConceptoCostoId))!.IsNullable);
        Assert.Null(costo.FindNavigation("ConceptoCosto"));
        Assert.DoesNotContain(
            costo.GetIndexes(),
            x => x.GetDatabaseName() == "IX_Costos_CostosLote_ConceptoCostoId");
        Assert.True(costo.FindProperty(nameof(CostoLote.EtapaAplicada))!.IsNullable);
        Assert.True(costo.FindProperty(nameof(CostoLote.CategoriaAplicada))!.IsNullable);
        Assert.True(costo.FindProperty(nameof(CostoLote.ConceptoCodigoAplicado))!.IsNullable);
        Assert.True(costo.FindProperty(nameof(CostoLote.ConceptoNombreAplicado))!.IsNullable);
        Assert.True(costo.FindProperty(nameof(CostoLote.Concepto))!.IsNullable);
        Assert.False(costo.FindProperty(nameof(CostoLote.ClaseCostoLote))!.IsNullable);
        Assert.Contains(
            costo.GetCheckConstraints(),
            x => x.Name == "CK_Costos_CostosLote_ClaseCostoLote");
        AssertUniqueIndex(
            model,
            typeof(CostoLote),
            "UQ_Costos_CostosLote_MateriaPrimaActiva",
            nameof(CostoLote.LoteCafeId));

        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(CostoLoteMateriaPrimaDetalle)));
        Assert.Equal(
            "decimal(18,3)",
            detalle.FindProperty(nameof(CostoLoteMateriaPrimaDetalle.PesoConsumidoKg))!
                .GetColumnType());
        Assert.Equal(
            "decimal(18,4)",
            detalle.FindProperty(nameof(CostoLoteMateriaPrimaDetalle.CostoKg))!
                .GetColumnType());
        Assert.Equal(
            "decimal(18,2)",
            detalle.FindProperty(nameof(CostoLoteMateriaPrimaDetalle.Monto))!
                .GetColumnType());
        Assert.Equal(
            "date",
            detalle.FindProperty(nameof(CostoLoteMateriaPrimaDetalle.FechaCompra))!
                .GetColumnType());

        AssertUniqueIndex(
            model,
            typeof(CostoLoteMateriaPrimaDetalle),
            "UQ_Costos_CostosLoteMateriaPrimaDetalle_Movimiento",
            nameof(CostoLoteMateriaPrimaDetalle.MovimientoInventarioCompraCafeId));

        Assert.Contains(
            detalle.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(CostoLote));
        Assert.Contains(
            detalle.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(CompraCafe));
        Assert.Contains(
            detalle.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(MovimientoInventarioCompraCafe));
    }

    [Fact]
    public async Task Model_PersisteCostoSinCatalogoYDetalleMateriaPrima()
    {
        await using var db = CreateContext();

        var lote = new LoteCafeTerminado
        {
            CodigoLote = "LOTE-SIN-CATALOGO",
            FechaProduccion = new DateOnly(2026, 12, 1),
            CreadoEn = DateTime.UtcNow,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        var gasto = new CostoLote
        {
            LoteCafeId = lote.LoteCafeId,
            ClaseCostoLote = ClaseCostoLote.GastoAdicional,
            Concepto = "Flete adicional",
            Monto = 125.50m,
            TipoCosteo = TipoCosteo.Real,
            OrigenCosto = OrigenCosto.Manual,
            FechaCosto = new DateOnly(2026, 12, 2),
            CreadoEn = DateTime.UtcNow,
        };
        db.CostosLote.Add(gasto);
        await db.SaveChangesAsync();

        var savedGasto = await db.CostosLote
            .AsNoTracking()
            .SingleAsync(x => x.CostoLoteId == gasto.CostoLoteId);
        Assert.Equal(ClaseCostoLote.GastoAdicional, savedGasto.ClaseCostoLote);
        Assert.Equal("Flete adicional", savedGasto.Concepto);
        Assert.Null(savedGasto.ConceptoCostoId);
        Assert.Null(savedGasto.EtapaAplicada);
        Assert.Null(savedGasto.CategoriaAplicada);
        Assert.Null(savedGasto.ConceptoCodigoAplicado);
        Assert.Null(savedGasto.ConceptoNombreAplicado);

        var compra = await CostoLoteTestData.SeedCompraAsync(
            db,
            totalPagar: 100_000m,
            pesoInicialKg: 100m,
            pesoFinalKg: 80m,
            secadoCompleto: true);
        var loteSeed = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-DETALLE-MP",
            fechaProduccion: new DateTime(2026, 12, 1),
            consumos: [new ConsumoCompraSeed(compra, 10m)],
            ingresos: Array.Empty<IngresoLoteSeed>());
        var movimiento = await db.MovimientosInventarioCompraCafe
            .AsNoTracking()
            .SingleAsync(x =>
                x.LoteCafeId == loteSeed.Lote.LoteCafeId &&
                x.CompraCafeId == compra.CompraCafeId);

        var materiaPrima = new CostoLote
        {
            LoteCafeId = loteSeed.Lote.LoteCafeId,
            ClaseCostoLote = ClaseCostoLote.MateriaPrima,
            Concepto = "Materia prima",
            Monto = 12_500m,
            TipoCosteo = TipoCosteo.Real,
            OrigenCosto = OrigenCosto.MateriaPrimaAutomatica,
            MovimientoInventarioCompraCafeId =
                movimiento.MovimientoInventarioCompraCafeId,
            FechaCosto = new DateOnly(2026, 12, 1),
            CreadoEn = DateTime.UtcNow,
            DetallesMateriaPrima =
            [
                new CostoLoteMateriaPrimaDetalle
                {
                    MovimientoInventarioCompraCafeId =
                        movimiento.MovimientoInventarioCompraCafeId,
                    CompraCafeId = compra.CompraCafeId,
                    PesoConsumidoKg = 10m,
                    CostoKg = 1_250m,
                    Monto = 12_500m,
                    NumeroCompra = compra.NumeroCompra,
                    FechaCompra = compra.FechaCompra.ToDateOnly(),
                    PesoInicialKg = 100m,
                    PesoFinalKg = 80m,
                    TotalPagar = 100_000m,
                    SecadoCompleto = true,
                },
            ],
        };
        db.CostosLote.Add(materiaPrima);
        await db.SaveChangesAsync();

        var savedDetalle = await db.CostosLoteMateriaPrimaDetalle
            .AsNoTracking()
            .Include(x => x.CostoLote)
            .SingleAsync();
        Assert.Equal(materiaPrima.CostoLoteId, savedDetalle.CostoLoteId);
        Assert.Equal(movimiento.MovimientoInventarioCompraCafeId,
            savedDetalle.MovimientoInventarioCompraCafeId);
        Assert.Equal(compra.CompraCafeId, savedDetalle.CompraCafeId);
        Assert.Equal(10m, savedDetalle.PesoConsumidoKg);
        Assert.Equal(1_250m, savedDetalle.CostoKg);
        Assert.Equal(12_500m, savedDetalle.Monto);
        Assert.Equal(compra.NumeroCompra, savedDetalle.NumeroCompra);
        Assert.Equal(compra.FechaCompra, savedDetalle.FechaCompra);
        Assert.Equal(100m, savedDetalle.PesoInicialKg);
        Assert.Equal(80m, savedDetalle.PesoFinalKg);
        Assert.Equal(100_000m, savedDetalle.TotalPagar);
        Assert.True(savedDetalle.SecadoCompleto);
    }

    private static void AssertTable(IModel model, Type entityType, string tableName)
    {
        var entity = model.FindEntityType(entityType);

        Assert.NotNull(entity);
        Assert.Equal("Costos", entity.GetSchema());
        Assert.Equal(tableName, entity.GetTableName());
    }

    private static void AssertIndex(
        IModel model,
        Type entityType,
        string databaseName,
        params string[] propertyNames)
    {
        var entity = model.FindEntityType(entityType);

        Assert.NotNull(entity);

        var index = Assert.Single(entity.GetIndexes(), x => x.GetDatabaseName() == databaseName);

        Assert.False(index.IsUnique);
        Assert.Equal(propertyNames, index.Properties.Select(x => x.Name).ToArray());
    }

    private static void AssertUniqueIndex(
        IModel model,
        Type entityType,
        string databaseName,
        params string[] propertyNames)
    {
        var entity = model.FindEntityType(entityType);

        Assert.NotNull(entity);

        var index = Assert.Single(entity.GetIndexes(), x => x.GetDatabaseName() == databaseName);

        Assert.True(index.IsUnique);
        Assert.Equal(propertyNames, index.Properties.Select(x => x.Name).ToArray());
    }
}
