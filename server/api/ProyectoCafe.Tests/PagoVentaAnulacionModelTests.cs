using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class PagoVentaAnulacionModelTests
{
    private const string SqlServerConnection =
        "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeModelTests;" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    private static ProyectoCafeDbContext CreateRelationalContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(SqlServerConnection)
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    [Fact]
    public void Model_ConfiguraAnulacionDePagoVenta()
    {
        using var db = CreateRelationalContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var pago = Assert.IsAssignableFrom<IEntityType>(
            model.FindEntityType(typeof(PagoVenta)));

        var anuladoEn = pago.FindProperty(nameof(PagoVenta.AnuladoEn))!;
        Assert.Equal("datetime2(7)", anuladoEn.GetColumnType());
        Assert.True(anuladoEn.IsNullable);

        var motivo = pago.FindProperty(nameof(PagoVenta.MotivoAnulacion))!;
        Assert.Equal(250, motivo.GetMaxLength());
        Assert.True(motivo.IsNullable);

        var anuladoPor = pago.FindProperty(nameof(PagoVenta.AnuladoPorUsuarioId))!;
        Assert.Equal("int", anuladoPor.GetColumnType());
        Assert.True(anuladoPor.IsNullable);

        var usuarioFk = Assert.Single(
            pago.GetForeignKeys(),
            fk => fk.Properties.Any(p => p.Name == nameof(PagoVenta.AnuladoPorUsuarioId)));
        Assert.Equal(typeof(Usuario), usuarioFk.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, usuarioFk.DeleteBehavior);

        var ventaFk = Assert.Single(
            pago.GetForeignKeys(),
            fk => fk.Properties.Any(p => p.Name == nameof(PagoVenta.VentaId)));
        Assert.Equal(typeof(Venta), ventaFk.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, ventaFk.DeleteBehavior);

        Assert.Contains(pago.GetCheckConstraints(), x =>
            x.Name == "CK_Ventas_PagosVenta_Monto" &&
            x.Sql == "[Monto] > 0");
        Assert.Contains(pago.GetIndexes(), x =>
            x.GetDatabaseName() == "IX_Ventas_PagosVenta_VentaId" &&
            x.Properties.Any(p => p.Name == nameof(PagoVenta.VentaId)));
        Assert.Null(pago.FindProperty("RowVersion"));
        Assert.Empty(pago.GetDeclaredQueryFilters());
    }
}
