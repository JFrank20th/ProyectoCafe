using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests;

public sealed class ParametroCosteoServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Parametros_SonFilaUnicaYValidanRangos()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db);

        var defaults = await service.GetParametrosAsync(CancellationToken.None);
        Assert.Equal(1, defaults.ParametroCosteoId);
        Assert.Equal(30m, defaults.MargenObjetivoPorcentaje);
        Assert.Equal(7, defaults.DiasAlertaCostoPendiente);

        var margenInvalido = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest { MargenObjetivoPorcentaje = 101m },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, margenInvalido.Status);

        var diasInvalido = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest { DiasAlertaCostoPendiente = 0 },
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, diasInvalido.Status);

        var update = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest
            {
                MargenObjetivoPorcentaje = 35.5m,
                DiasAlertaCostoPendiente = 15,
                FechaInicioCosteo = new DateTime(2026, 12, 1),
            },
            CancellationToken.None,
            usuarioId: 9);

        Assert.Equal(OperationStatus.Success, update.Status);
        Assert.Equal(1, await db.ParametrosCosteo.CountAsync());

        var stored = await db.ParametrosCosteo.SingleAsync();
        Assert.Equal(35.5m, stored.MargenObjetivoPorcentaje);
        Assert.Equal(15, stored.DiasAlertaCostoPendiente);
        Assert.Equal(new DateTime(2026, 12, 1), stored.FechaInicioCosteo);
        Assert.Equal(9, stored.ActualizadoPorUsuarioId);

        var second = await service.UpdateParametrosAsync(
            new UpsertParametroCosteoRequest { MargenObjetivoPorcentaje = 40m },
            CancellationToken.None);
        Assert.Equal(OperationStatus.Success, second.Status);
        Assert.Equal(1, await db.ParametrosCosteo.CountAsync());
        Assert.Equal(40m, (await db.ParametrosCosteo.SingleAsync()).MargenObjetivoPorcentaje);
    }

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"parametro-costeo-service-tests-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static ParametroCosteoService CreateService(ProyectoCafeDbContext db) =>
        new(
            new CatalogoCostoRepository(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
