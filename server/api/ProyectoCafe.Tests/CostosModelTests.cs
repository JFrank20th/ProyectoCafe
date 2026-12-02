using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;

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

        AssertTable(model, typeof(ConceptoCosto), "ConceptosCosto");
        AssertTable(model, typeof(TarifaConcepto), "TarifasConcepto");
        AssertTable(model, typeof(ParametroCosteo), "ParametrosCosteo");
    }

    [Fact]
    public void Model_DeclaresIndexesForConceptosYTarifas()
    {
        using var db = CreateContext();
        var model = db.Model;

        AssertUniqueIndex(
            model,
            typeof(ConceptoCosto),
            "UQ_Costos_ConceptosCosto_Codigo",
            nameof(ConceptoCosto.Codigo));

        var tarifas = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(TarifaConcepto)));

        var uniqueVigencia = Assert.Single(
            tarifas.GetIndexes(),
            x => x.GetDatabaseName() ==
                 "UQ_Costos_TarifasConcepto_ConceptoPresentacionVigenteDesde");

        Assert.True(uniqueVigencia.IsUnique);
        Assert.Equal("[Estado] = 1", uniqueVigencia.GetFilter());
        Assert.Equal(
            new[]
            {
                nameof(TarifaConcepto.ConceptoCostoId),
                nameof(TarifaConcepto.PresentacionCafeId),
                nameof(TarifaConcepto.VigenteDesde),
            },
            uniqueVigencia.Properties.Select(x => x.Name).ToArray());
    }

    [Fact]
    public void Model_DeclaresCheckConstraints()
    {
        using var db = CreateContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var conceptos = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ConceptoCosto)));
        var tarifas = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(TarifaConcepto)));
        var parametros = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ParametroCosteo)));

        Assert.Contains(
            conceptos.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ConceptosCosto_Etapa");
        Assert.Contains(
            conceptos.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ConceptosCosto_Categoria");
        Assert.Contains(
            conceptos.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ConceptosCosto_BaseCalculo");
        Assert.Contains(
            conceptos.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ConceptosCosto_MetodoDistribucion");
        Assert.Contains(
            conceptos.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ConceptosCosto_Estado");
        Assert.Contains(
            conceptos.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ConceptosCosto_Orden");

        Assert.Contains(
            tarifas.GetCheckConstraints(),
            x => x.Name == "CK_Costos_TarifasConcepto_Valor");
        Assert.Contains(
            tarifas.GetCheckConstraints(),
            x => x.Name == "CK_Costos_TarifasConcepto_PorcentajeDesperdicio");
        Assert.Contains(
            tarifas.GetCheckConstraints(),
            x => x.Name == "CK_Costos_TarifasConcepto_Vigencia");
        Assert.Contains(
            tarifas.GetCheckConstraints(),
            x => x.Name == "CK_Costos_TarifasConcepto_Estado");

        Assert.Contains(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_FilaUnica");
        Assert.Contains(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_MargenObjetivo");
        Assert.Contains(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_DiasAlerta");
        Assert.Contains(
            parametros.GetCheckConstraints(),
            x => x.Name == "CK_Costos_ParametrosCosteo_UmbralVariacion");
    }

    [Fact]
    public void Model_DeclaresForeignKeysAPresentacionesYUsuarios()
    {
        using var db = CreateContext();
        var model = db.Model;

        var conceptos = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ConceptoCosto)));
        var tarifas = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(TarifaConcepto)));
        var parametros = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ParametroCosteo)));

        Assert.Contains(
            conceptos.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(Usuario));

        Assert.Contains(
            tarifas.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(ConceptoCosto));
        Assert.Contains(
            tarifas.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(PresentacionCafe));
        Assert.Contains(
            tarifas.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(Usuario));

        Assert.Contains(
            parametros.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(Usuario));
    }

    [Fact]
    public void Model_DeclaresDecimalPrecisionRowVersionYFilaUnica()
    {
        using var db = CreateRelationalContext();
        var model = db.Model;

        var conceptos = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ConceptoCosto)));
        var tarifas = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(TarifaConcepto)));
        var parametros = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(ParametroCosteo)));

        Assert.Equal(
            "decimal(18,4)",
            tarifas.FindProperty(nameof(TarifaConcepto.Valor))!.GetColumnType());
        Assert.Equal(
            "decimal(9,4)",
            tarifas.FindProperty(nameof(TarifaConcepto.PorcentajeDesperdicio))!.GetColumnType());
        Assert.Equal(
            "date",
            tarifas.FindProperty(nameof(TarifaConcepto.VigenteDesde))!.GetColumnType());
        Assert.Equal(
            "date",
            tarifas.FindProperty(nameof(TarifaConcepto.VigenteHasta))!.GetColumnType());

        Assert.Equal(
            "decimal(9,4)",
            parametros.FindProperty(nameof(ParametroCosteo.MargenObjetivoPorcentaje))!.GetColumnType());
        Assert.Equal(
            "decimal(9,4)",
            parametros.FindProperty(nameof(ParametroCosteo.UmbralVariacionPorcentaje))!.GetColumnType());
        Assert.Equal(
            "date",
            parametros.FindProperty(nameof(ParametroCosteo.FechaInicioCosteo))!.GetColumnType());

        foreach (var entity in new[] { conceptos, tarifas, parametros })
        {
            var rowVersion = entity.FindProperty(nameof(ConceptoCosto.RowVersion))!;
            Assert.Equal(ValueGenerated.OnAddOrUpdate, rowVersion.ValueGenerated);
            Assert.Equal("rowversion", rowVersion.GetColumnType());
        }

        Assert.Equal(
            ValueGenerated.Never,
            parametros.FindProperty(nameof(ParametroCosteo.ParametroCosteoId))!.ValueGenerated);
    }

    [Fact]
    public async Task Model_PersistsConceptoTarifaYParametros()
    {
        await using var db = CreateContext();

        var concepto = new ConceptoCosto
        {
            Codigo = "EMPAQUE",
            Nombre = "Bolsa / empaque",
            Etapa = EtapaCosto.Produccion,
            Categoria = CategoriaCosto.Empaque,
            BaseCalculo = BaseCalculoConcepto.PorUnidadEmpacada,
            MetodoDistribucion = MetodoDistribucionCosto.DirectoPresentacion,
            RequierePresentacion = true,
            GeneraEstimadoAutomatico = true,
            CreadoEn = DateTime.UtcNow,
        };
        var presentacion = new PresentacionCafe
        {
            Codigo = "250G",
            Nombre = "250 g",
            PesoUnitarioGramos = 250,
            CreadoEn = DateTime.UtcNow,
        };

        concepto.Tarifas.Add(new TarifaConcepto
        {
            PresentacionCafe = presentacion,
            Valor = 850.5m,
            PorcentajeDesperdicio = 1.5m,
            VigenteDesde = new DateTime(2026, 12, 1),
            CreadoEn = DateTime.UtcNow,
        });

        db.ConceptosCosto.Add(concepto);
        db.ParametrosCosteo.Add(new ParametroCosteo
        {
            ParametroCosteoId = ParametroCosteo.FilaUnicaId,
            MargenObjetivoPorcentaje = 30m,
            DiasAlertaCostoPendiente = 7,
            UmbralVariacionPorcentaje = 10m,
            FechaInicioCosteo = new DateTime(2026, 12, 1),
            CreadoEn = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var saved = await db.ConceptosCosto
            .Include(x => x.Tarifas)
            .SingleAsync();

        Assert.Equal("EMPAQUE", saved.Codigo);
        var tarifa = Assert.Single(saved.Tarifas);
        Assert.Equal(850.5m, tarifa.Valor);
        Assert.Equal(1.5m, tarifa.PorcentajeDesperdicio);
        Assert.Equal(presentacion.PresentacionCafeId, tarifa.PresentacionCafeId);
        Assert.Equal(1, await db.ParametrosCosteo.CountAsync());
    }

    private static void AssertTable(IModel model, Type entityType, string tableName)
    {
        var entity = model.FindEntityType(entityType);

        Assert.NotNull(entity);
        Assert.Equal("Costos", entity.GetSchema());
        Assert.Equal(tableName, entity.GetTableName());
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
