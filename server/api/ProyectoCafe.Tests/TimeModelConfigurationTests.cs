using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;

namespace ProyectoCafe.Tests;

public sealed class TimeModelConfigurationTests
{
    private static ProyectoCafeDbContext CreateRelationalContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\mssqllocaldb;Database=ProyectoCafeTimeModelTests;" +
                "Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static ProyectoCafeDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"time-model-tests-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    [Theory]
    [InlineData(typeof(CompraCafe), nameof(CompraCafe.FechaCompra))]
    [InlineData(typeof(SecadoCompraCafe), nameof(SecadoCompraCafe.FechaRecoleccion))]
    [InlineData(typeof(SecadoCompraCafe), nameof(SecadoCompraCafe.FechaPesajeFinal))]
    [InlineData(typeof(LoteCafeTerminado), nameof(LoteCafeTerminado.FechaProduccion))]
    [InlineData(typeof(LoteCafeTerminado), nameof(LoteCafeTerminado.FechaEnvasado))]
    [InlineData(typeof(LoteCafeTerminado), nameof(LoteCafeTerminado.FechaVencimiento))]
    [InlineData(typeof(PagoVenta), nameof(PagoVenta.FechaPago))]
    [InlineData(typeof(ComisionVenta), nameof(ComisionVenta.FechaPago))]
    [InlineData(typeof(ReglaComision), nameof(ReglaComision.VigenteDesde))]
    [InlineData(typeof(ReglaComision), nameof(ReglaComision.VigenteHasta))]
    [InlineData(typeof(CostoLote), nameof(CostoLote.FechaCosto))]
    [InlineData(typeof(ParametroCosteo), nameof(ParametroCosteo.FechaInicioCosteo))]
    [InlineData(typeof(CostoLoteMateriaPrimaDetalle), nameof(CostoLoteMateriaPrimaDetalle.FechaCompra))]
    public void CamposFechaNegocio_SeMapeanComoDateYDateOnly(
        Type entityType,
        string propertyName)
    {
        using var db = CreateRelationalContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var property = model.FindEntityType(entityType)!.FindProperty(propertyName)!;

        Assert.Equal("date", property.GetColumnType());
        Assert.Equal(
            typeof(DateOnly),
            Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType);
    }

    [Theory]
    [InlineData(typeof(Venta), nameof(Venta.FechaVenta))]
    [InlineData(typeof(AjusteCostoVenta), nameof(AjusteCostoVenta.FechaAjuste))]
    [InlineData(typeof(EdicionConsumoLote), nameof(EdicionConsumoLote.FechaEdicion))]
    [InlineData(typeof(ComisionVenta), nameof(ComisionVenta.FechaCalculo))]
    [InlineData(typeof(CompraCafeEvento), nameof(CompraCafeEvento.FechaEvento))]
    [InlineData(typeof(MovimientoLoteCafe), nameof(MovimientoLoteCafe.FechaMovimiento))]
    [InlineData(typeof(MovimientoInventarioCompraCafe), nameof(MovimientoInventarioCompraCafe.FechaMovimiento))]
    public void CamposInstante_SiguenComoDatetime2ConConvertidorUtc(
        Type entityType,
        string propertyName)
    {
        using var db = CreateRelationalContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var property = model.FindEntityType(entityType)!.FindProperty(propertyName)!;

        Assert.Equal("datetime2(7)", property.GetColumnType());
        Assert.IsType<UtcDateTimeConverter>(property.GetValueConverter());
    }

    [Fact]
    public void DefaultsSql_UsanSysUtcDatetimeEnTodoElModelo()
    {
        using var db = CreateRelationalContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        var defaults = model.GetEntityTypes()
            .SelectMany(entity => entity.GetProperties())
            .Where(property => property.GetDefaultValueSql() is not null)
            .Select(property => property.GetDefaultValueSql()!)
            .ToArray();

        Assert.NotEmpty(defaults);
        Assert.All(defaults, value =>
            Assert.Equal("sysutcdatetime()", value, ignoreCase: true));
        Assert.DoesNotContain(
            defaults,
            value => value.Contains("sysdatetime()", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Materializacion_EfCore_DevuelveDateTimeConKindUtc()
    {
        await using var db = CreateInMemoryContext();
        var fechaSinTipo = new DateTime(2026, 11, 30, 15, 30, 0, DateTimeKind.Unspecified);
        var actualizacionSinTipo = new DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Unspecified);

        db.Ventas.Add(new Venta
        {
            NumeroVenta = 1,
            FechaVenta = fechaSinTipo,
            CreadoEn = fechaSinTipo,
            ActualizadoEn = actualizacionSinTipo,
            Total = 0m,
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var venta = await db.Ventas.AsNoTracking().SingleAsync();

        Assert.Equal(DateTimeKind.Utc, venta.FechaVenta.Kind);
        Assert.Equal(DateTimeKind.Utc, venta.CreadoEn.Kind);
        Assert.Equal(DateTimeKind.Utc, venta.ActualizadoEn!.Value.Kind);
        Assert.Equal(fechaSinTipo, venta.FechaVenta);
        Assert.Equal(actualizacionSinTipo, venta.ActualizadoEn.Value);
    }
}
