using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class EdicionConsumoLoteModelTests
{
    private static ProyectoCafeDbContext CreateRelationalContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeModelTests;" +
                "Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    [Fact]
    public void Model_MapsEdicionConsumoLoteEntitiesToComprasSchema()
    {
        using var db = CreateRelationalContext();
        var model = db.Model;

        var cabecera = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(EdicionConsumoLote)));
        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(EdicionConsumoLoteDetalle)));

        Assert.Equal("Compras", cabecera.GetSchema());
        Assert.Equal("EdicionesConsumoLote", cabecera.GetTableName());
        Assert.Equal("Compras", detalle.GetSchema());
        Assert.Equal("EdicionesConsumoLoteDetalle", detalle.GetTableName());

        Assert.NotNull(cabecera.FindProperty(nameof(EdicionConsumoLote.LoteCafeId)));
        Assert.NotNull(cabecera.FindProperty(nameof(EdicionConsumoLote.UsuarioId)));
        Assert.NotNull(cabecera.FindProperty(nameof(EdicionConsumoLote.FechaEdicion)));
        Assert.NotNull(cabecera.FindProperty(nameof(EdicionConsumoLote.Observacion)));
        Assert.NotNull(cabecera.FindProperty(nameof(EdicionConsumoLote.CreadoEn)));

        var observacion = cabecera.FindProperty(nameof(EdicionConsumoLote.Observacion))!;
        Assert.Equal(250, observacion.GetMaxLength());
        Assert.True(observacion.IsNullable);
        Assert.Equal("datetime2(7)", cabecera.FindProperty(nameof(EdicionConsumoLote.FechaEdicion))!.GetColumnType());

        var detalleCabecera = detalle.FindProperty(nameof(EdicionConsumoLoteDetalle.EdicionConsumoLoteId))!;
        var compra = detalle.FindProperty(nameof(EdicionConsumoLoteDetalle.CompraCafeId))!;
        Assert.False(detalleCabecera.IsNullable);
        Assert.False(compra.IsNullable);
        Assert.Equal(
            "decimal(18,3)",
            detalle.FindProperty(nameof(EdicionConsumoLoteDetalle.PesoAnteriorKg))!.GetColumnType());
        Assert.Equal(
            "decimal(18,3)",
            detalle.FindProperty(nameof(EdicionConsumoLoteDetalle.PesoNuevoKg))!.GetColumnType());

        var movimiento = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(MovimientoInventarioCompraCafe)));
        var consumoVigente = movimiento.FindProperty(nameof(MovimientoInventarioCompraCafe.ConsumoVigente))!;
        Assert.Equal("bit", consumoVigente.GetColumnType());
        Assert.False(consumoVigente.IsNullable);
        Assert.Equal(true, consumoVigente.GetDefaultValue());
        var edicion = movimiento.FindProperty(nameof(MovimientoInventarioCompraCafe.EdicionConsumoLoteId))!;
        Assert.True(edicion.IsNullable);
    }

    [Fact]
    public void Model_ConsumoLoteUniqueIndexFiltersByTipoMovimientoAndConsumoVigente()
    {
        using var db = CreateRelationalContext();
        var model = db.Model;

        var movimiento = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(MovimientoInventarioCompraCafe)));
        var index = Assert.Single(
            movimiento.GetIndexes(),
            x => x.GetDatabaseName() == "UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote");

        Assert.True(index.IsUnique);
        Assert.Equal(
            new[] { nameof(MovimientoInventarioCompraCafe.LoteCafeId), nameof(MovimientoInventarioCompraCafe.CompraCafeId) },
            index.Properties.Select(x => x.Name).ToArray());
        Assert.Equal("[TipoMovimiento] = 3 AND [ConsumoVigente] = 1", index.GetFilter());
    }

    [Fact]
    public void Model_DeclaresEdicionConsumoLoteCheckConstraints()
    {
        using var db = CreateRelationalContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(EdicionConsumoLoteDetalle)));

        Assert.Contains(detalle.GetCheckConstraints(), x =>
            x.Name == "CK_Compras_EdicionesConsumoLoteDetalle_PesoAnteriorKg");
        Assert.Contains(detalle.GetCheckConstraints(), x =>
            x.Name == "CK_Compras_EdicionesConsumoLoteDetalle_PesoNuevoKg");
        Assert.Contains(detalle.GetCheckConstraints(), x =>
            x.Sql == "[PesoAnteriorKg] >= 0");
        Assert.Contains(detalle.GetCheckConstraints(), x =>
            x.Sql == "[PesoNuevoKg] >= 0");
    }

    [Fact]
    public void Model_EdicionConsumoLoteForeignKeysUseRestrict()
    {
        using var db = CreateRelationalContext();
        var model = db.Model;

        var cabecera = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(EdicionConsumoLote)));
        var detalle = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(EdicionConsumoLoteDetalle)));
        var movimiento = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(MovimientoInventarioCompraCafe)));

        Assert.All(cabecera.GetForeignKeys(), fk =>
        {
            Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
            Assert.Equal(
                fk.Properties.Any(p => p.Name == nameof(EdicionConsumoLote.LoteCafeId))
                    ? typeof(LoteCafeTerminado)
                    : typeof(Usuario),
                fk.PrincipalEntityType.ClrType);
        });
        Assert.Equal(2, cabecera.GetForeignKeys().Count());

        Assert.Equal(2, detalle.GetForeignKeys().Count());
        Assert.All(detalle.GetForeignKeys(), fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        Assert.Contains(detalle.GetForeignKeys(), fk =>
            fk.PrincipalEntityType.ClrType == typeof(EdicionConsumoLote));
        Assert.Contains(detalle.GetForeignKeys(), fk =>
            fk.PrincipalEntityType.ClrType == typeof(CompraCafe));

        var movimientoEdicion = Assert.Single(
            movimiento.GetForeignKeys(),
            fk => fk.Properties.Any(p => p.Name == nameof(MovimientoInventarioCompraCafe.EdicionConsumoLoteId)));
        Assert.Equal(typeof(EdicionConsumoLote), movimientoEdicion.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, movimientoEdicion.DeleteBehavior);
        Assert.False(movimientoEdicion.IsRequired);

        Assert.Contains(cabecera.GetIndexes(), x =>
            x.GetDatabaseName() == "IX_Compras_EdicionesConsumoLote_LoteFecha");
        Assert.Contains(cabecera.GetIndexes(), x =>
            x.GetDatabaseName() == "IX_Compras_EdicionesConsumoLote_UsuarioId");
        Assert.Contains(detalle.GetIndexes(), x =>
            x.GetDatabaseName() == "IX_Compras_EdicionesConsumoLoteDetalle_EdicionConsumoLoteId");
        Assert.Contains(detalle.GetIndexes(), x =>
            x.GetDatabaseName() == "IX_Compras_EdicionesConsumoLoteDetalle_CompraCafeId");
        Assert.Contains(movimiento.GetIndexes(), x =>
            x.GetDatabaseName() == "IX_Compras_MovimientosInventarioCompraCafe_EdicionConsumoLoteId");
    }
}
