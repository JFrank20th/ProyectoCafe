using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class ComprasCafeModelTests
{
    private static ProyectoCafeDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"compras-cafe-tests-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static ProyectoCafeDbContext CreateRelationalContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeModelTests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    [Fact]
    public void CalcularValorBase_Seco100PorCiento()
    {
        var valorBase = CompraCafeReglas.CalcularValorBase(
            250m,
            1_000_000m,
            100m);

        Assert.Equal(2_000_000m, valorBase);
    }

    [Fact]
    public void CalcularValorBase_Lavado50PorCiento()
    {
        var valorBase = CompraCafeReglas.CalcularValorBase(
            250m,
            1_000_000m,
            50m);

        Assert.Equal(1_000_000m, valorBase);
    }

    [Fact]
    public void CalcularMontoIncentivo_FijoPorKg_UsaElPesoDeLaCompra()
    {
        var monto = CompraCafeReglas.CalcularMontoIncentivo(
            ModalidadIncentivoCompraCafe.ValorFijoPorKg,
            500m,
            250m,
            2_000_000m);

        Assert.Equal(125_000m, monto);
    }

    [Fact]
    public void CalcularMontoIncentivo_Porcentaje_UsaElValorBase()
    {
        var monto = CompraCafeReglas.CalcularMontoIncentivo(
            ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
            10m,
            250m,
            2_000_000m);

        Assert.Equal(200_000m, monto);
    }

    [Fact]
    public void CalcularMontoIncentivo_Porcentaje_NoUsaCascada()
    {
        const decimal valorBase = 2_000_000m;

        var porcentaje = CompraCafeReglas.CalcularMontoIncentivo(
            ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
            10m,
            250m,
            valorBase);

        Assert.Equal(200_000m, porcentaje);
        Assert.Equal(2_200_000m, valorBase + porcentaje);
    }

    [Fact]
    public void CalcularReduccion_250A200Kg_Devuelve50KgY20PorCiento()
    {
        var reduccion = CompraCafeReglas.CalcularReduccion(250m, 200m);

        Assert.Equal(50m, reduccion.ReduccionKg);
        Assert.Equal(20m, reduccion.ReduccionPorcentaje);
    }

    [Fact]
    public void Redondeos_UsanAwayFromZeroEnDosTresYCuatroDecimales()
    {
        Assert.Equal(1.01m, CompraCafeReglas.RedondearMoneda(1.005m));
        Assert.Equal(1.235m, CompraCafeReglas.RedondearPeso(1.2345m));
        Assert.Equal(20.1235m, CompraCafeReglas.RedondearPorcentaje(20.12345m));
        Assert.Equal(
            1.01m,
            CompraCafeReglas.CalcularValorBase(
                CompraCafeReglas.PesoCargaKg,
                1.005m,
                100m));
    }

    [Fact]
    public void CalcularValorBase_RedondeaElTotalA2Decimales()
    {
        var valorBase = CompraCafeReglas.CalcularValorBase(
            0.625m,
            1m,
            100m);

        Assert.Equal(0.01m, valorBase);
    }

    [Fact]
    public void Model_MapsComprasCafeTablesToComprasSchema()
    {
        using var db = CreateContext();
        var model = db.Model;

        AssertTable(model, typeof(Caficultor), "Caficultores");
        AssertTable(model, typeof(TipoCompraCafe), "TiposCompraCafe");
        AssertTable(model, typeof(CompraCafe), "ComprasCafe");
        AssertTable(model, typeof(VariedadCafe), "VariedadesCafe");
        AssertTable(model, typeof(CompraCafeIncentivo), "ComprasCafeIncentivos");
        AssertTable(model, typeof(SecadoCompraCafe), "SecadosCompraCafe");
        AssertTable(model, typeof(InventarioCompraCafe), "InventarioCompraCafe");
        AssertTable(
            model,
            typeof(MovimientoInventarioCompraCafe),
            "MovimientosInventarioCompraCafe");
        AssertTable(model, typeof(CompraCafeEvento), "EventosCompraCafe");
    }

    [Fact]
    public void Model_DeclaresUniqueIndexes()
    {
        using var db = CreateContext();
        var model = db.Model;

        AssertUniqueIndex(
            model,
            typeof(Caficultor),
            "UQ_Compras_Caficultores_NumeroIdentificacion",
            nameof(Caficultor.NumeroIdentificacion));
        AssertUniqueIndex(
            model,
            typeof(TipoCompraCafe),
            "UQ_Compras_TiposCompraCafe_Codigo",
            nameof(TipoCompraCafe.Codigo));
        AssertUniqueIndex(
            model,
            typeof(TipoCompraCafe),
            "UQ_Compras_TiposCompraCafe_Nombre",
            nameof(TipoCompraCafe.Nombre));
        AssertUniqueIndex(
            model,
            typeof(VariedadCafe),
            "UQ_Compras_VariedadesCafe_Codigo",
            nameof(VariedadCafe.Codigo));
        AssertUniqueIndex(
            model,
            typeof(VariedadCafe),
            "UQ_Compras_VariedadesCafe_Nombre",
            nameof(VariedadCafe.Nombre));
        AssertUniqueIndex(
            model,
            typeof(CompraCafe),
            "UQ_Compras_ComprasCafe_NumeroCompra",
            nameof(CompraCafe.NumeroCompra));
        AssertUniqueIndex(
            model,
            typeof(InventarioCompraCafe),
            "UQ_Compras_InventarioCompraCafe_CompraCafeId",
            nameof(InventarioCompraCafe.CompraCafeId));
        AssertUniqueIndex(
            model,
            typeof(MovimientoInventarioCompraCafe),
            "UQ_Compras_MovimientosInventarioCompraCafe_Secado",
            nameof(MovimientoInventarioCompraCafe.SecadoCompraCafeId));
        AssertUniqueIndex(
            model,
            typeof(MovimientoInventarioCompraCafe),
            "UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote",
            nameof(MovimientoInventarioCompraCafe.LoteCafeId),
            nameof(MovimientoInventarioCompraCafe.CompraCafeId));
        AssertUniqueIndex(
            model,
            typeof(CompraCafeIncentivo),
            "UQ_Compras_ComprasCafeIncentivos_CompraCafeId",
            nameof(CompraCafeIncentivo.CompraCafeId));
        AssertUniqueIndex(
            model,
            typeof(SecadoCompraCafe),
            "UQ_Compras_SecadosCompraCafe_CompraCafeId",
            nameof(SecadoCompraCafe.CompraCafeId));
    }

    [Fact]
    public void Model_DeclaresDecimalPrecisionAndRowVersion()
    {
        using var db = CreateRelationalContext();
        var model = db.Model;

        var compra = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafe)));
        var tipo = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(TipoCompraCafe)));
        var secado = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(SecadoCompraCafe)));
        var incentivoAplicado = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafeIncentivo)));
        var inventario = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(InventarioCompraCafe)));
        var movimientoInventario = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(MovimientoInventarioCompraCafe)));

        Assert.Equal("decimal(18,3)", compra.FindProperty(nameof(CompraCafe.PesoInicialKg))!.GetColumnType());
        Assert.Equal("decimal(18,2)", compra.FindProperty(nameof(CompraCafe.TotalPagar))!.GetColumnType());
        Assert.Equal("decimal(9,4)", tipo.FindProperty(nameof(TipoCompraCafe.PorcentajePrecioCarga))!.GetColumnType());
        Assert.Equal("decimal(9,4)", compra.FindProperty(nameof(CompraCafe.PorcentajePrecioCargaAplicado))!.GetColumnType());
        Assert.False(tipo.FindProperty(nameof(TipoCompraCafe.PorcentajePrecioCarga))!.IsNullable);
        Assert.False(compra.FindProperty(nameof(CompraCafe.PorcentajePrecioCargaAplicado))!.IsNullable);
        Assert.Equal("decimal(18,3)", secado.FindProperty(nameof(SecadoCompraCafe.PesoFinalKg))!.GetColumnType());
        Assert.Equal("decimal(9,4)", secado.FindProperty(nameof(SecadoCompraCafe.ReduccionPorcentaje))!.GetColumnType());
        Assert.Equal("bit", secado.FindProperty(nameof(SecadoCompraCafe.Completo))!.GetColumnType());
        Assert.False(secado.FindProperty(nameof(SecadoCompraCafe.Completo))!.IsNullable);
        Assert.Null(secado.FindProperty("PesoEntradaKg"));
        Assert.Equal("decimal(18,4)", incentivoAplicado.FindProperty(nameof(CompraCafeIncentivo.ValorAplicado))!.GetColumnType());
        Assert.Equal("decimal(18,3)", inventario.FindProperty(nameof(InventarioCompraCafe.PesoDisponibleKg))!.GetColumnType());
        Assert.Equal("decimal(18,3)", movimientoInventario.FindProperty(nameof(MovimientoInventarioCompraCafe.PesoKg))!.GetColumnType());

        var compraRowVersion = compra.FindProperty(nameof(CompraCafe.RowVersion))!;
        var secadoRowVersion = secado.FindProperty(nameof(SecadoCompraCafe.RowVersion))!;
        var inventarioRowVersion = inventario.FindProperty(nameof(InventarioCompraCafe.RowVersion))!;

        Assert.Equal(ValueGenerated.OnAddOrUpdate, compraRowVersion.ValueGenerated);
        Assert.Equal("rowversion", compraRowVersion.GetColumnType());
        Assert.Equal(ValueGenerated.OnAddOrUpdate, secadoRowVersion.ValueGenerated);
        Assert.Equal("rowversion", secadoRowVersion.GetColumnType());
        Assert.Equal(ValueGenerated.OnAddOrUpdate, inventarioRowVersion.ValueGenerated);
        Assert.Equal("rowversion", inventarioRowVersion.GetColumnType());
    }

    [Fact]
    public void Model_CompraConservaPrecioYParametrosSinCatalogoDePrecios()
    {
        using var db = CreateContext();
        var model = db.Model;

        var compra = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafe)));

        Assert.Null(compra.FindProperty("PrecioCompraCafeId"));
        Assert.Null(model.FindEntityType("ProyectoCafe.Domain.Entities.PrecioCompraCafe"));
        Assert.NotNull(compra.FindProperty(nameof(CompraCafe.PrecioCargaAplicado)));
        Assert.NotNull(compra.FindProperty(nameof(CompraCafe.PesoCargaKgAplicado)));
        Assert.NotNull(compra.FindProperty(nameof(CompraCafe.PorcentajePrecioCargaAplicado)));
    }

    [Fact]
    public void Model_DeclaresCheckConstraints()
    {
        using var db = CreateContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var compra = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafe)));
        var tipo = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(TipoCompraCafe)));
        var incentivoAplicado = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafeIncentivo)));
        var secado = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(SecadoCompraCafe)));
        var inventario = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(InventarioCompraCafe)));
        var movimiento = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(MovimientoInventarioCompraCafe)));

        Assert.Contains(compra.GetCheckConstraints(), x => x.Name == "CK_Compras_ComprasCafe_PesoInicialKg");
        Assert.Contains(compra.GetCheckConstraints(), x => x.Name == "CK_Compras_ComprasCafe_TotalPagarFormula");
        Assert.Contains(compra.GetCheckConstraints(), x => x.Name == "CK_Compras_ComprasCafe_PorcentajePrecioCargaAplicado");
        Assert.Contains(tipo.GetCheckConstraints(), x => x.Name == "CK_Compras_TiposCompraCafe_PorcentajePrecioCarga");
        Assert.Contains(incentivoAplicado.GetCheckConstraints(), x => x.Name == "CK_Compras_ComprasCafeIncentivos_ValorAplicado");
        Assert.Contains(secado.GetCheckConstraints(), x => x.Name == "CK_Compras_SecadosCompraCafe_PesoFinalKg");
        Assert.DoesNotContain(secado.GetCheckConstraints(), x => x.Name == "CK_Compras_SecadosCompraCafe_PesoEntradaKg");
        Assert.DoesNotContain(secado.GetCheckConstraints(), x => x.Name == "CK_Compras_SecadosCompraCafe_PesoFinalNoMayorEntrada");
        Assert.Contains(secado.GetCheckConstraints(), x => x.Name == "CK_Compras_SecadosCompraCafe_ReduccionPorcentaje");
        Assert.Contains(inventario.GetCheckConstraints(), x => x.Name == "CK_Compras_InventarioCompraCafe_PesoDisponibleKg");
        Assert.Contains(inventario.GetCheckConstraints(), x => x.Name == "CK_Compras_InventarioCompraCafe_PesoConsumidoKg");
        Assert.Contains(movimiento.GetCheckConstraints(), x => x.Name == "CK_Compras_MovimientosInventarioCompraCafe_PesoKg");
        Assert.Contains(movimiento.GetCheckConstraints(), x => x.Name == "CK_Compras_MovimientosInventarioCompraCafe_EntradaSecado");
        Assert.Contains(movimiento.GetCheckConstraints(), x => x.Name == "CK_Compras_MovimientosInventarioCompraCafe_ConsumoLote");
    }

    [Fact]
    public void Model_UsesRestrictForCatalogsAndCascadeForCompraChildren()
    {
        using var db = CreateContext();
        var model = db.Model;

        var compra = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafe)));
        var incentivoAplicado = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafeIncentivo)));
        var secado = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(SecadoCompraCafe)));
        var evento = Assert.IsAssignableFrom<IEntityType>(model.FindEntityType(typeof(CompraCafeEvento)));

        Assert.All(compra.GetForeignKeys(), x => Assert.Equal(DeleteBehavior.Restrict, x.DeleteBehavior));

        var incentivoForeignKey = Assert.Single(incentivoAplicado.GetForeignKeys());
        Assert.Equal(typeof(CompraCafe), incentivoForeignKey.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Cascade, incentivoForeignKey.DeleteBehavior);
        Assert.Equal(
            DeleteBehavior.Cascade,
            secado.GetForeignKeys().Single(x => x.Properties.Any(p => p.Name == nameof(SecadoCompraCafe.CompraCafeId))).DeleteBehavior);
        Assert.Equal(
            DeleteBehavior.Cascade,
            evento.GetForeignKeys().Single(x => x.Properties.Any(p => p.Name == nameof(CompraCafeEvento.CompraCafeId))).DeleteBehavior);
    }

    [Fact]
    public async Task Model_PersistsCompraWithIncentivoSecadoYEvento()
    {
        await using var db = CreateContext();

        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = "1234567890",
            Nombre = "María Caficultora",
            Vereda = "La Esperanza",
            Finca = "El Mirador",
        };
        var tipo = new TipoCompraCafe
        {
            Codigo = "LAVADO",
            Nombre = "Café lavado",
            RequiereSecado = true,
            PorcentajePrecioCarga = 100m,
        };

        var valorBase = CompraCafeReglas.CalcularValorBase(
            250m,
            1_000_000m,
            tipo.PorcentajePrecioCarga);
        var montoFijo = CompraCafeReglas.CalcularMontoIncentivo(
            ModalidadIncentivoCompraCafe.ValorFijoPorKg,
            500m,
            250m,
            valorBase);

        var compra = new CompraCafe
        {
            NumeroCompra = 1,
            FechaCompra = new DateTime(2026, 11, 30),
            Caficultor = caficultor,
            TipoCompraCafe = tipo,
            PesoInicialKg = 250m,
            CaficultorNombreAplicado = caficultor.Nombre,
            CaficultorIdentificacionAplicada = caficultor.NumeroIdentificacion,
            TipoCompraCodigoAplicado = tipo.Codigo,
            TipoCompraNombreAplicado = tipo.Nombre,
            RequiereSecadoAplicado = tipo.RequiereSecado,
            PrecioCargaAplicado = 1_000_000m,
            PesoCargaKgAplicado = CompraCafeReglas.PesoCargaKg,
            PorcentajePrecioCargaAplicado = tipo.PorcentajePrecioCarga,
            ValorBase = valorBase,
            ValorIncentivos = montoFijo,
            TotalPagar = valorBase + montoFijo,
            Estado = EstadoCompraCafe.SecadoCompletado,
        };

        compra.Incentivos.Add(new CompraCafeIncentivo
        {
            ModalidadAplicada = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
            ValorAplicado = 500m,
            MontoCalculado = montoFijo,
        });
        compra.Secados.Add(new SecadoCompraCafe
        {
            FechaRecoleccion = new DateTime(2026, 11, 20),
            FechaPesajeFinal = new DateTime(2026, 11, 30),
            PesoFinalKg = 200m,
            Completo = true,
            ReduccionKg = 50m,
            ReduccionPorcentaje = 20m,
        });
        compra.Eventos.Add(new CompraCafeEvento
        {
            TipoEvento = TipoEventoCompraCafe.Registro,
            FechaEvento = new DateTime(2026, 11, 30, 8, 0, 0),
            Descripcion = "Compra registrada",
        });
        compra.Eventos.Add(new CompraCafeEvento
        {
            TipoEvento = TipoEventoCompraCafe.SecadoRegistrado,
            FechaEvento = new DateTime(2026, 11, 30, 9, 0, 0),
            Descripcion = "Secado registrado",
        });

        db.ComprasCafe.Add(compra);
        await db.SaveChangesAsync();

        var saved = await db.ComprasCafe
            .Include(x => x.Incentivos)
            .Include(x => x.Secados)
            .Include(x => x.Eventos)
            .SingleAsync();

        Assert.Equal(2_000_000m, saved.ValorBase);
        Assert.Equal(125_000m, saved.ValorIncentivos);
        Assert.Equal(2_125_000m, saved.TotalPagar);
        Assert.Single(saved.Incentivos);
        var secado = Assert.Single(saved.Secados);
        Assert.True(secado.Completo);
        Assert.Equal(50m, secado.ReduccionKg);
        Assert.Equal(20m, secado.ReduccionPorcentaje);
        Assert.Equal(2, saved.Eventos.Count);
        Assert.Equal(EstadoCompraCafe.SecadoCompletado, saved.Estado);
    }

    [Fact]
    public async Task Model_RegistrarCompraYSecado_NoCreaInventarioDeCafeTerminado()
    {
        await using var db = CreateContext();

        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = "900000001",
            Nombre = "Caficultor de caracterización",
        };
        var tipo = new TipoCompraCafe
        {
            Codigo = "LAVADO",
            Nombre = "Café lavado",
            RequiereSecado = true,
            PorcentajePrecioCarga = 50m,
        };

        var compra = new CompraCafe
        {
            NumeroCompra = 1,
            FechaCompra = new DateTime(2026, 11, 30),
            Caficultor = caficultor,
            TipoCompraCafe = tipo,
            PesoInicialKg = 250m,
            CaficultorNombreAplicado = caficultor.Nombre,
            CaficultorIdentificacionAplicada = caficultor.NumeroIdentificacion,
            TipoCompraCodigoAplicado = tipo.Codigo,
            TipoCompraNombreAplicado = tipo.Nombre,
            RequiereSecadoAplicado = tipo.RequiereSecado,
            PrecioCargaAplicado = 1_000_000m,
            PesoCargaKgAplicado = CompraCafeReglas.PesoCargaKg,
            PorcentajePrecioCargaAplicado = tipo.PorcentajePrecioCarga,
            ValorBase = 1_000_000m,
            ValorIncentivos = 0m,
            TotalPagar = 1_000_000m,
            Estado = EstadoCompraCafe.Registrada,
        };

        db.ComprasCafe.Add(compra);
        await db.SaveChangesAsync();

        // Contrato vigente: una compra de materia prima no crea lotes,
        // existencias ni movimientos de café terminado.
        Assert.Equal(0, await db.LotesCafeTerminado.CountAsync());
        Assert.Equal(0, await db.LotesCafeExistencias.CountAsync());
        Assert.Equal(0, await db.MovimientosLoteCafe.CountAsync());

        compra.Secados.Add(new SecadoCompraCafe
        {
            FechaRecoleccion = new DateTime(2026, 11, 20),
            FechaPesajeFinal = new DateTime(2026, 11, 30),
            PesoFinalKg = 200m,
            Completo = true,
            ReduccionKg = 50m,
            ReduccionPorcentaje = 20m,
        });
        compra.Estado = EstadoCompraCafe.SecadoCompletado;
        await db.SaveChangesAsync();

        // El secado tampoco genera inventario de café terminado ni altera
        // la liquidación congelada de la compra.
        Assert.Equal(0, await db.LotesCafeTerminado.CountAsync());
        Assert.Equal(0, await db.LotesCafeExistencias.CountAsync());
        Assert.Equal(0, await db.MovimientosLoteCafe.CountAsync());
        Assert.Equal(1_000_000m, compra.TotalPagar);
        Assert.Equal(200m, compra.Secados.Single().PesoFinalKg);
    }

    private static void AssertTable(IModel model, Type entityType, string tableName)
    {
        var entity = model.FindEntityType(entityType);

        Assert.NotNull(entity);
        Assert.Equal("Compras", entity.GetSchema());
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
