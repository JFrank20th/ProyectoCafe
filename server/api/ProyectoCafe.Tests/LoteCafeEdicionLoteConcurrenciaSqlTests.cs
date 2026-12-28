using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Concurrencia real sobre SQL Server para la edición de código y fecha de un lote:
/// carreras contra ventas, otras ediciones, eliminación y código único.
/// </summary>
[Collection("SqlIntegration")]
public sealed class LoteCafeEdicionLoteConcurrenciaSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public LoteCafeEdicionLoteConcurrenciaSqlTests(
        ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EdicionYVentaConcurrentes_ConservanLoteVentaYVencimientoCoherentes()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var codigoOriginal = $"LOTE-CONC-EDIT-VENTA-{Suffix()}";
        var codigoNuevo = $"{codigoOriginal}-NUEVO";
        var loteId = await CreateLoteAsync(
            codigoOriginal,
            compra,
            catalogos,
            [(compra.CompraCafeId, 30m)]);
        var precioVentaId = await SeedPrecioVentaAsync(catalogos.PresentacionCafeId);
        var fechaNueva = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2);

        using var editScope = _factory.Services.CreateScope();
        using var saleScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var ventaService = saleScope.ServiceProvider.GetRequiredService<VentaService>();

        var (editResult, saleResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarLoteAsync(
                loteId,
                new ActualizarLoteCafeRequest
                {
                    CodigoLote = codigoNuevo,
                    FechaProduccion = fechaNueva.ToDateOnly(),
                },
                CancellationToken.None),
            () => ventaService.CreateVentaAsync(
                new CreateVentaRequest
                {
                    Detalles =
                    [
                        new CreateVentaDetalleRequest
                        {
                            LoteCafeId = loteId,
                            PresentacionCafeId = catalogos.PresentacionCafeId,
                            TipoCafeId = catalogos.TipoCafeId,
                            PrecioVentaId = precioVentaId,
                            CantidadPaquetes = 1,
                        },
                    ],
                },
                usuarioId,
                CancellationToken.None));

        Assert.True(saleResult.IsSuccess, ResultMessage(saleResult));
        if (!editResult.IsSuccess)
        {
            Assert.Equal(OperationStatus.ValidationFailed, editResult.Status);
            Assert.Contains("Lote", editResult.Errors.Keys);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await db.LotesCafeTerminado.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        if (editResult.IsSuccess)
        {
            Assert.Equal(codigoNuevo, lote.CodigoLote);
            Assert.Equal(fechaNueva, lote.FechaProduccion);
            Assert.Equal(fechaNueva.AddMonths(3), lote.FechaVencimiento);
        }
        else
        {
            Assert.Equal(codigoOriginal, lote.CodigoLote);
            Assert.Equal(lote.FechaProduccion.AddMonths(3), lote.FechaVencimiento);
        }

        var ventaDetalle = await db.VentaDetalles.AsNoTracking()
            .SingleAsync(x => x.VentaId == saleResult.Value);
        Assert.Equal(loteId, ventaDetalle.LoteCafeId);
    }

    [Fact]
    public async Task EdicionYEdicionConcurrentes_DejanCodigoYFechaConsistentes()
    {
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var loteId = await CreateLoteAsync(
            $"LOTE-CONC-EDIT-EDIT-{Suffix()}",
            compra,
            catalogos,
            [(compra.CompraCafeId, 25m)]);
        var codigo1 = $"LOTE-CONC-A-{Suffix()}";
        var codigo2 = $"LOTE-CONC-B-{Suffix()}";
        var fecha1 = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-3);
        var fecha2 = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-4);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<LoteCafeService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (edit1, edit2) = await RunConcurrentlyAsync(
            () => service1.ActualizarLoteAsync(
                loteId,
                new ActualizarLoteCafeRequest
                {
                    CodigoLote = codigo1,
                    FechaProduccion = fecha1.ToDateOnly(),
                },
                CancellationToken.None),
            () => service2.ActualizarLoteAsync(
                loteId,
                new ActualizarLoteCafeRequest
                {
                    CodigoLote = codigo2,
                    FechaProduccion = fecha2.ToDateOnly(),
                },
                CancellationToken.None));

        Assert.True(edit1.IsSuccess, ResultMessage(edit1));
        Assert.True(edit2.IsSuccess, ResultMessage(edit2));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await db.LotesCafeTerminado.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Contains(lote.CodigoLote, new[] { codigo1, codigo2 });
        Assert.Contains(lote.FechaProduccion, new[] { fecha1, fecha2 });
        Assert.Equal(lote.FechaProduccion.AddMonths(3), lote.FechaVencimiento);
    }

    [Fact]
    public async Task EdicionYEliminacionConcurrentes_DejanEstadoFinalCoherente()
    {
        var usuarioId = await SeedUsuarioAsync();
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var codigoOriginal = $"LOTE-CONC-EDIT-DEL-{Suffix()}";
        var codigoNuevo = $"{codigoOriginal}-NUEVO";
        var loteId = await CreateLoteAsync(
            codigoOriginal,
            compra,
            catalogos,
            [(compra.CompraCafeId, 20m)]);

        using var editScope = _factory.Services.CreateScope();
        using var deleteScope = _factory.Services.CreateScope();
        var loteService = editScope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var deleteService = deleteScope.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (editResult, deleteResult) = await RunConcurrentlyAsync(
            () => loteService.ActualizarLoteAsync(
                loteId,
                new ActualizarLoteCafeRequest
                {
                    CodigoLote = codigoNuevo,
                    FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-2).ToDateOnly(),
                },
                CancellationToken.None),
            () => deleteService.DeleteLoteAsync(
                loteId,
                usuarioId,
                CancellationToken.None));

        Assert.True(deleteResult.IsSuccess, ResultMessage(deleteResult));
        if (!editResult.IsSuccess)
        {
            Assert.Equal(OperationStatus.NotFound, editResult.Status);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = await db.LotesCafeTerminado.AsNoTracking()
            .SingleAsync(x => x.LoteCafeId == loteId);
        Assert.Equal(EstadoLoteCafe.Eliminado, lote.Estado);
        Assert.Equal(
            editResult.IsSuccess ? codigoNuevo : codigoOriginal,
            lote.CodigoLote);
    }

    [Fact]
    public async Task EdicionDeDosLotesAlMismoCodigo_SoloUnoConfirmaSinError500()
    {
        var catalogos = await SeedCatalogosAsync();
        var compra = await _factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var lote1Id = await CreateLoteAsync(
            $"LOTE-CONC-UNICO-A-{Suffix()}",
            compra,
            catalogos,
            [(compra.CompraCafeId, 10m)]);
        var lote2Id = await CreateLoteAsync(
            $"LOTE-CONC-UNICO-B-{Suffix()}",
            compra,
            catalogos,
            [(compra.CompraCafeId, 10m)]);
        var codigoCompartido = $"LOTE-CONC-COMPARTIDO-{Suffix()}";
        var fecha = ProyectoCafe.Application.Common.BusinessTime
            .ToBusinessDate(DateTime.UtcNow).AddDays(-2);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var service1 = scope1.ServiceProvider.GetRequiredService<LoteCafeService>();
        var service2 = scope2.ServiceProvider.GetRequiredService<LoteCafeService>();

        var (edit1, edit2) = await RunConcurrentlyAsync(
            () => service1.ActualizarLoteAsync(
                lote1Id,
                new ActualizarLoteCafeRequest
                {
                    CodigoLote = codigoCompartido,
                    FechaProduccion = fecha.ToDateOnly(),
                },
                CancellationToken.None),
            () => service2.ActualizarLoteAsync(
                lote2Id,
                new ActualizarLoteCafeRequest
                {
                    CodigoLote = codigoCompartido,
                    FechaProduccion = fecha.ToDateOnly(),
                },
                CancellationToken.None));

        Assert.True(edit1.IsSuccess ^ edit2.IsSuccess);
        var perdedor = edit1.IsSuccess ? edit2 : edit1;
        Assert.Contains(
            perdedor.Status,
            new[] { OperationStatus.ValidationFailed, OperationStatus.Conflict });

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(
            1,
            await db.LotesCafeTerminado.CountAsync(x => x.CodigoLote == codigoCompartido));
    }

    private async Task<int> SeedUsuarioAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Suffix().ToLowerInvariant();
        var usuario = new Usuario
        {
            Email = $"lote-edit-conc-{suffix}@test.local",
            EmailNormalizado = $"lote-edit-conc-{suffix}@test.local",
            Nombre = $"Usuario edición lote {suffix}",
            PasswordHash = "test",
            Estado = UsuarioEstado.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return usuario.UsuarioId;
    }

    private async Task<(int PresentacionCafeId, int TipoCafeId)> SeedCatalogosAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var suffix = Suffix();
        var presentacion = new PresentacionCafe
        {
            Codigo = $"P-LOTE-{suffix}",
            Nombre = $"Presentación lote {suffix}",
            PesoUnitarioGramos = 250,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        var tipoCafe = new TipoCafe
        {
            Codigo = $"T-LOTE-{suffix}",
            Nombre = $"Tipo lote {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.PresentacionesCafe.Add(presentacion);
        db.TiposCafe.Add(tipoCafe);
        await db.SaveChangesAsync();
        return (presentacion.PresentacionCafeId, tipoCafe.TipoCafeId);
    }

    private async Task<int> SeedPrecioVentaAsync(int presentacionCafeId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var precio = new PrecioVenta
        {
            Nombre = $"Tarifa lote {Suffix()}",
            PresentacionCafeId = presentacionCafeId,
            Precio = 25_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = DateTime.UtcNow,
        };
        db.PreciosVenta.Add(precio);
        await db.SaveChangesAsync();
        return precio.PrecioVentaId;
    }

    private async Task<int> CreateLoteAsync(
        string codigoLote,
        (int CompraCafeId, int VariedadCafeId, int TipoTuesteCafeId, int TipoCompraCafeId) compra,
        (int PresentacionCafeId, int TipoCafeId) catalogos,
        IReadOnlyList<(int CompraCafeId, decimal PesoKg)> consumos)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<LoteCafeService>();
        var result = await service.CreateLoteAsync(
            new CreateLoteCafeRequest
            {
                CodigoLote = codigoLote,
                FechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                Observacion = "Lote de prueba de concurrencia de edición.",
                TipoTuesteCafeId = compra.TipoTuesteCafeId,
                Consumos = consumos
                    .Select(x => new ConsumoLoteCafeRequest
                    {
                        CompraCafeId = x.CompraCafeId,
                        PesoKg = x.PesoKg,
                    })
                    .ToList(),
                Ingresos =
                [
                    new IngresoLoteCafeRequest
                    {
                        PresentacionCafeId = catalogos.PresentacionCafeId,
                        TipoCafeId = catalogos.TipoCafeId,
                        CantidadPaquetes = 10,
                    },
                ],
            },
            CancellationToken.None);
        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.SelectMany(x => x.Value)));
        return result.Value;
    }

    private static async Task<(T1, T2)> RunConcurrentlyAsync<T1, T2>(
        Func<Task<T1>> operation1,
        Func<Task<T2>> operation2)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task1 = Task.Run(async () =>
        {
            await start.Task;
            return await operation1();
        });
        var task2 = Task.Run(async () =>
        {
            await start.Task;
            return await operation2();
        });

        start.SetResult();
        var all = Task.WhenAll(task1, task2);
        var completed = await Task.WhenAny(all, Task.Delay(TimeSpan.FromSeconds(30)));
        Assert.True(
            ReferenceEquals(completed, all),
            "Las operaciones concurrentes superaron el tiempo límite; posible interbloqueo.");
        await all;
        return (await task1, await task2);
    }

    private static string ResultMessage(OperationResult result) =>
        $"{result.Status}: {string.Join("; ", result.Errors.SelectMany(x => x.Value))}";

    private static string ResultMessage<T>(OperationResult<T> result) =>
        $"{result.Status}: {string.Join("; ", result.Errors.SelectMany(x => x.Value))}";

    private static string Suffix() =>
        Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
}
