using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Dashboard;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class DashboardInventarioEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateOnly Hoy = new(2026, 11, 30);

    [Fact]
    public async Task InventarioDashboard_BaseVacia_DevuelveCerosYListasVacias()
    {
        await using var factory = CreateFactory();
        using var client = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-vacio@test.local");

        var dto = await GetInventarioAsync(client);

        Assert.Equal("30d", dto.Periodo.Codigo);
        Assert.Equal(new DateOnly(2026, 11, 1), dto.Periodo.Desde);
        Assert.Equal(Hoy.ToDateTime(TimeOnly.MinValue), dto.Periodo.Hasta.ToDateTime(TimeOnly.MinValue));
        Assert.Equal(0, dto.TotalPaquetes);
        Assert.Equal(0m, dto.TotalPesoNetoKg);
        Assert.Equal(0, dto.LotesActivos);
        Assert.Equal(0, dto.LotesAgotados);
        Assert.Equal(0, dto.LotesBloqueados);
        Assert.Equal(0, dto.LotesBloqueadosConStock);
        Assert.Empty(dto.ExistenciasPorPresentacion);
        Assert.Empty(dto.ExistenciasPorTipoCafe);
        Assert.Empty(dto.LotesPorVencer);
        Assert.Empty(dto.LotesVencidos);
        Assert.Equal(0, dto.LotesProducidosPeriodo);
        Assert.Empty(dto.LotesRecientes);
        Assert.Equal(30, dto.SerieLotesProducidos.Count);
        Assert.All(dto.SerieLotesProducidos, punto => Assert.Equal(0, punto.Lotes));
    }

    [Fact]
    public async Task InventarioDashboard_ExcluyeLotesEliminadosYCalculaPaquetesKgPorPresentacionYTipo()
    {
        await using var factory = CreateFactory();
        using var client = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-stock@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var activo = await SeedLoteAsync(
            factory,
            "LOTE-ACTIVO",
            new DateTime(2026, 11, 1),
            new DateTime(2027, 2, 1));
        await SeedExistenciaAsync(
            factory, activo, catalogs.Presentacion250Id, catalogs.TipoGranoId, 10, 250);
        await SeedExistenciaAsync(
            factory, activo, catalogs.Presentacion454Id, catalogs.TipoMolidoId, 4, 454);

        var eliminado = await SeedLoteAsync(
            factory,
            "LOTE-ELIMINADO",
            new DateTime(2026, 11, 2),
            new DateTime(2027, 2, 2),
            EstadoLoteCafe.Eliminado);
        await SeedExistenciaAsync(
            factory, eliminado, catalogs.Presentacion250Id, catalogs.TipoGranoId, 100, 250);

        var dto = await GetInventarioAsync(client);

        Assert.Equal(14, dto.TotalPaquetes);
        Assert.Equal(4.316m, dto.TotalPesoNetoKg);

        var presentacion250 = Assert.Single(
            dto.ExistenciasPorPresentacion,
            x => x.Presentacion == "250 g");
        Assert.Equal(10, presentacion250.Paquetes);
        Assert.Equal(2.5m, presentacion250.Kg);

        var presentacion454 = Assert.Single(
            dto.ExistenciasPorPresentacion,
            x => x.Presentacion == "454 g");
        Assert.Equal(4, presentacion454.Paquetes);
        Assert.Equal(1.816m, presentacion454.Kg);

        var grano = Assert.Single(dto.ExistenciasPorTipoCafe, x => x.TipoCafe == "Grano");
        Assert.Equal(10, grano.Paquetes);
        Assert.Equal(2.5m, grano.Kg);

        var molido = Assert.Single(dto.ExistenciasPorTipoCafe, x => x.TipoCafe == "Molido");
        Assert.Equal(4, molido.Paquetes);
        Assert.Equal(1.816m, molido.Kg);
    }

    [Fact]
    public async Task InventarioDashboard_Vencimientos_RespetaHoyLimite30DiasYStockMayorCero()
    {
        await using var factory = CreateFactory();
        using var client = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-vencimientos@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var hoy = await SeedLoteAsync(
            factory,
            "VENCE-HOY",
            new DateTime(2026, 11, 1),
            Hoy.ToDateTime(TimeOnly.MinValue));
        await SeedExistenciaAsync(
            factory, hoy, catalogs.Presentacion250Id, catalogs.TipoGranoId, 1, 250);

        var en30 = await SeedLoteAsync(
            factory,
            "VENCE-30",
            new DateTime(2026, 11, 1),
            Hoy.AddDays(30).ToDateTime(TimeOnly.MinValue));
        await SeedExistenciaAsync(
            factory, en30, catalogs.Presentacion250Id, catalogs.TipoGranoId, 1, 250);

        var en31 = await SeedLoteAsync(
            factory,
            "VENCE-31",
            new DateTime(2026, 11, 1),
            Hoy.AddDays(31).ToDateTime(TimeOnly.MinValue));
        await SeedExistenciaAsync(
            factory, en31, catalogs.Presentacion250Id, catalogs.TipoGranoId, 1, 250);

        var ayer = await SeedLoteAsync(
            factory,
            "VENCIO-AYER",
            new DateTime(2026, 11, 1),
            Hoy.AddDays(-1).ToDateTime(TimeOnly.MinValue));
        await SeedExistenciaAsync(
            factory, ayer, catalogs.Presentacion250Id, catalogs.TipoGranoId, 1, 250);

        var vencidoSinStock = await SeedLoteAsync(
            factory,
            "VENCIO-SIN-STOCK",
            new DateTime(2026, 10, 1),
            Hoy.AddDays(-10).ToDateTime(TimeOnly.MinValue),
            EstadoLoteCafe.Agotado);

        var dto = await GetInventarioAsync(client);

        var vencido = Assert.Single(dto.LotesVencidos);
        Assert.Equal("VENCIO-AYER", vencido.Codigo);
        Assert.Equal(-1, vencido.Dias);
        Assert.DoesNotContain(dto.LotesVencidos, x => x.Codigo == "VENCIO-SIN-STOCK");

        Assert.Equal(2, dto.LotesPorVencer.Count);
        var porVencerHoy = Assert.Single(dto.LotesPorVencer, x => x.Codigo == "VENCE-HOY");
        Assert.Equal(0, porVencerHoy.Dias);
        var porVencer30 = Assert.Single(dto.LotesPorVencer, x => x.Codigo == "VENCE-30");
        Assert.Equal(30, porVencer30.Dias);
        Assert.DoesNotContain(dto.LotesPorVencer, x => x.Codigo == "VENCE-31");

        Assert.Equal(1, dto.LotesAgotados);
        _ = vencidoSinStock;
    }

    [Fact]
    public async Task InventarioDashboard_CuentaEstadosYBloqueadosConStock()
    {
        await using var factory = CreateFactory();
        using var client = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-estados@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var activo = await SeedLoteAsync(
            factory, "ACTIVO", new DateTime(2026, 11, 1), null, EstadoLoteCafe.Activo);
        await SeedExistenciaAsync(
            factory, activo, catalogs.Presentacion250Id, catalogs.TipoGranoId, 1, 250);

        await SeedLoteAsync(
            factory, "AGOTADO", new DateTime(2026, 11, 1), null, EstadoLoteCafe.Agotado);

        var bloqueado = await SeedLoteAsync(
            factory, "BLOQUEADO", new DateTime(2026, 11, 1), null, EstadoLoteCafe.Bloqueado);
        await SeedExistenciaAsync(
            factory, bloqueado, catalogs.Presentacion250Id, catalogs.TipoGranoId, 1, 250);

        await SeedLoteAsync(
            factory, "BLOQUEADO-SIN-STOCK", new DateTime(2026, 11, 1), null,
            EstadoLoteCafe.Bloqueado);

        var eliminado = await SeedLoteAsync(
            factory, "ELIMINADO", new DateTime(2026, 11, 1), null, EstadoLoteCafe.Eliminado);
        await SeedExistenciaAsync(
            factory, eliminado, catalogs.Presentacion250Id, catalogs.TipoGranoId, 5, 250);

        var dto = await GetInventarioAsync(client);

        Assert.Equal(2, dto.TotalPaquetes);
        Assert.Equal(1, dto.LotesActivos);
        Assert.Equal(1, dto.LotesAgotados);
        Assert.Equal(2, dto.LotesBloqueados);
        Assert.Equal(1, dto.LotesBloqueadosConStock);
    }

    [Fact]
    public async Task InventarioDashboard_LotesProducidos_UsaFechaProduccionNoCreadoEn()
    {
        await using var factory = CreateFactory();
        using var client = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-produccion@test.local");

        await SeedLoteAsync(
            factory,
            "PRODUCIDO-ANTES",
            new DateTime(2026, 10, 15),
            null,
            EstadoLoteCafe.Activo,
            creadoEn: new DateTime(2026, 11, 15));

        await SeedLoteAsync(
            factory,
            "PRODUCIDO-PERIODO",
            new DateTime(2026, 11, 20),
            null,
            EstadoLoteCafe.Activo,
            creadoEn: new DateTime(2026, 10, 15));

        await SeedLoteAsync(
            factory,
            "PRODUCIDO-RECIENTE",
            new DateTime(2026, 11, 25),
            null,
            EstadoLoteCafe.Activo,
            creadoEn: new DateTime(2026, 10, 20));

        var dto = await GetInventarioAsync(client);

        Assert.Equal(2, dto.LotesProducidosPeriodo);
        Assert.Equal(30, dto.SerieLotesProducidos.Count);
        Assert.Equal(0, dto.SerieLotesProducidos[0].Lotes);
        Assert.Equal(1, dto.SerieLotesProducidos[19].Lotes);
        Assert.Equal(1, dto.SerieLotesProducidos[24].Lotes);

        Assert.Equal(3, dto.LotesRecientes.Count);
        Assert.Equal("PRODUCIDO-RECIENTE", dto.LotesRecientes[0].Codigo);
        Assert.Equal("PRODUCIDO-PERIODO", dto.LotesRecientes[1].Codigo);
        Assert.Equal("PRODUCIDO-ANTES", dto.LotesRecientes[2].Codigo);
    }

    [Fact]
    public async Task InventarioDashboard_ExigeAmbosPermisosDeLotesYExistencias()
    {
        await using var factory = CreateFactory();
        await factory.SeedUserWithPermissionsAsync(
            "dashboard-inventario-solo-lotes@test.local",
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver));
        using var soloLotes = await factory.CreateAuthenticatedClientAsync(
            "dashboard-inventario-solo-lotes@test.local");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await soloLotes.GetAsync("/api/v1/dashboard/inventario")).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "dashboard-inventario-solo-existencias@test.local",
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver));
        using var soloExistencias = await factory.CreateAuthenticatedClientAsync(
            "dashboard-inventario-solo-existencias@test.local");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await soloExistencias.GetAsync("/api/v1/dashboard/inventario")).StatusCode);

        using var completo = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-completo@test.local");
        Assert.Equal(
            HttpStatusCode.OK,
            (await completo.GetAsync("/api/v1/dashboard/inventario")).StatusCode);

        using var anonimo = factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonimo.GetAsync("/api/v1/dashboard/inventario")).StatusCode);
    }

    [Fact]
    public async Task InventarioDashboard_RangoPersonalizadoYTodoElHistorial_FiltranProduccion()
    {
        await using var factory = CreateFactory();
        using var client = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-filtro@test.local");

        await SeedLoteAsync(factory, "LOTE-2025", new DateTime(2025, 5, 10), null);
        await SeedLoteAsync(factory, "LOTE-NOV-10", new DateTime(2026, 11, 10), null);
        await SeedLoteAsync(factory, "LOTE-NOV-20", new DateTime(2026, 11, 20), null);

        var personalizado = await client.GetFromJsonAsync<InventarioDashboardDto>(
            "/api/v1/dashboard/inventario?periodo=personalizado&desde=2026-11-01&hasta=2026-11-15");
        Assert.NotNull(personalizado);
        Assert.Equal("personalizado", personalizado!.Periodo.Codigo);
        Assert.Equal(1, personalizado.LotesProducidosPeriodo);
        Assert.Equal(15, personalizado.SerieLotesProducidos.Count);

        var todo = await client.GetFromJsonAsync<InventarioDashboardDto>(
            "/api/v1/dashboard/inventario?periodo=todo");
        Assert.NotNull(todo);
        Assert.Equal("todo", todo!.Periodo.Codigo);
        Assert.Equal(3, todo.LotesProducidosPeriodo);
        Assert.Equal(3, todo.SerieLotesProducidos.Count);
        Assert.Equal(new DateOnly(2025, 5, 10), todo.SerieLotesProducidos[0].Fecha);
        Assert.Equal(new DateOnly(2026, 11, 10), todo.SerieLotesProducidos[1].Fecha);
    }

    [Fact]
    public async Task InventarioDashboard_PeriodoInvalido_DevuelveValidationProblem()
    {
        await using var factory = CreateFactory();
        using var client = await CreateInventarioClientAsync(
            factory,
            "dashboard-inventario-periodo@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/inventario?periodo=anual");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey("periodo"));
    }

    [Fact]
    public async Task MovimientosDashboard_AgrupaPorTipoYDevuelveListaRecienteDelPeriodo()
    {
        await using var factory = CreateFactory();
        using var client = await CreateMovimientosClientAsync(
            factory,
            "dashboard-movimientos-datos@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await SeedLoteAsync(
            factory,
            "LOTE-MOVIMIENTOS",
            new DateTime(2026, 11, 1),
            null);
        var existenciaId = await SeedExistenciaEntityAsync(
            factory, loteId, catalogs.Presentacion250Id, catalogs.TipoGranoId, 20, 250);

        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.Ingreso,
            10, 2.5m, new DateTime(2026, 11, 5), "ING-1");
        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.Salida,
            2, 0.5m, new DateTime(2026, 11, 6), "SAL-1");
        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.AjustePositivo,
            1, 0.25m, new DateTime(2026, 11, 7), "AJU-POS");
        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.AjusteNegativo,
            1, 0.25m, new DateTime(2026, 11, 8), "AJU-NEG");
        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.Ingreso,
            99, 99m, new DateTime(2026, 10, 15), "FUERA-PERIODO");

        var dto = await GetMovimientosAsync(client);

        Assert.Equal(2.5m, dto.IngresosKg);
        Assert.Equal(0.5m, dto.SalidasKg);
        Assert.Equal(0.25m, dto.AjustesPositivosKg);
        Assert.Equal(0.25m, dto.AjustesNegativosKg);

        Assert.Equal(4, dto.MovimientosPorTipo.Count);
        Assert.All(dto.MovimientosPorTipo, row => Assert.Equal(1, row.Cantidad));
        Assert.Equal(2.5m, Assert.Single(
            dto.MovimientosPorTipo,
            x => x.Tipo == TipoMovimientoLoteCafe.Ingreso).Kg);

        Assert.Equal(4, dto.MovimientosRecientes.Count);
        Assert.Equal("AJU-NEG", dto.MovimientosRecientes[0].Referencia);
        Assert.Equal(TipoMovimientoLoteCafe.AjusteNegativo, dto.MovimientosRecientes[0].TipoMovimiento);
        Assert.Equal("LOTE-MOVIMIENTOS", dto.MovimientosRecientes[0].Lote);
        Assert.Equal("250 g", dto.MovimientosRecientes[0].Presentacion);
        Assert.Equal("Grano", dto.MovimientosRecientes[0].TipoCafe);
        Assert.DoesNotContain(
            dto.MovimientosRecientes,
            x => x.Referencia == "FUERA-PERIODO");
    }

    [Fact]
    public async Task MovimientosDashboard_ListaRecienteSeLimitaAOcho()
    {
        await using var factory = CreateFactory();
        using var client = await CreateMovimientosClientAsync(
            factory,
            "dashboard-movimientos-limite@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await SeedLoteAsync(
            factory,
            "LOTE-LIMITE",
            new DateTime(2026, 11, 1),
            null);
        var existenciaId = await SeedExistenciaEntityAsync(
            factory, loteId, catalogs.Presentacion250Id, catalogs.TipoGranoId, 20, 250);

        for (var dia = 1; dia <= 9; dia++)
        {
            await SeedMovimientoAsync(
                factory, existenciaId, TipoMovimientoLoteCafe.Ingreso,
                1, 0.25m, new DateTime(2026, 11, dia), $"M-{dia}");
        }

        var dto = await GetMovimientosAsync(client);

        Assert.Equal(8, dto.MovimientosRecientes.Count);
        Assert.Equal("M-9", dto.MovimientosRecientes[0].Referencia);
        Assert.Equal("M-2", dto.MovimientosRecientes[^1].Referencia);
    }

    [Fact]
    public async Task MovimientosDashboard_ExigePermisosDeMovimientosYLotes()
    {
        await using var factory = CreateFactory();
        await factory.SeedUserWithPermissionsAsync(
            "dashboard-movimientos-solo-mov@test.local",
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver));
        using var soloMovimientos = await factory.CreateAuthenticatedClientAsync(
            "dashboard-movimientos-solo-mov@test.local");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await soloMovimientos.GetAsync("/api/v1/dashboard/inventario/movimientos")).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "dashboard-movimientos-solo-lotes@test.local",
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver));
        using var soloLotes = await factory.CreateAuthenticatedClientAsync(
            "dashboard-movimientos-solo-lotes@test.local");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await soloLotes.GetAsync("/api/v1/dashboard/inventario/movimientos")).StatusCode);

        using var completo = await CreateMovimientosClientAsync(
            factory,
            "dashboard-movimientos-completo@test.local");
        Assert.Equal(
            HttpStatusCode.OK,
            (await completo.GetAsync("/api/v1/dashboard/inventario/movimientos")).StatusCode);

        using var anonimo = factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonimo.GetAsync("/api/v1/dashboard/inventario/movimientos")).StatusCode);
    }

    [Fact]
    public async Task MovimientosDashboard_RangoPersonalizadoYTodoElHistorial_FiltranLista()
    {
        await using var factory = CreateFactory();
        using var client = await CreateMovimientosClientAsync(
            factory,
            "dashboard-movimientos-filtro@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var loteId = await SeedLoteAsync(factory, "LOTE-MOV-FILTRO", new DateTime(2026, 11, 1), null);
        var existenciaId = await SeedExistenciaEntityAsync(
            factory, loteId, catalogs.Presentacion250Id, catalogs.TipoGranoId, 20, 250);

        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.Ingreso,
            1, 1m, new DateTime(2025, 5, 10), "HISTORICO");
        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.Ingreso,
            2, 2m, new DateTime(2026, 11, 10), "RANGO");
        await SeedMovimientoAsync(
            factory, existenciaId, TipoMovimientoLoteCafe.Salida,
            3, 3m, new DateTime(2026, 11, 20), "FUERA");

        var personalizado = await client.GetFromJsonAsync<MovimientosDashboardDto>(
            "/api/v1/dashboard/inventario/movimientos?periodo=personalizado&desde=2026-11-01&hasta=2026-11-15");
        Assert.NotNull(personalizado);
        Assert.Equal("personalizado", personalizado!.Periodo.Codigo);
        Assert.Equal(2m, personalizado.IngresosKg);
        Assert.Equal("RANGO", Assert.Single(personalizado.MovimientosRecientes).Referencia);

        var todo = await client.GetFromJsonAsync<MovimientosDashboardDto>(
            "/api/v1/dashboard/inventario/movimientos?periodo=todo");
        Assert.NotNull(todo);
        Assert.Equal("todo", todo!.Periodo.Codigo);
        Assert.Equal(3m, todo.IngresosKg);
        Assert.Equal(3m, todo.SalidasKg);
        Assert.Equal(3, todo.MovimientosRecientes.Count);
        Assert.Contains(todo.MovimientosRecientes, row => row.Referencia == "HISTORICO");
    }

    [Fact]
    public async Task MovimientosDashboard_PeriodoInvalido_DevuelveValidationProblem()
    {
        await using var factory = CreateFactory();
        using var client = await CreateMovimientosClientAsync(
            factory,
            "dashboard-movimientos-periodo@test.local");

        var response = await client.GetAsync(
            "/api/v1/dashboard/inventario/movimientos?periodo=siempre");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey("periodo"));
    }

    private static ProyectoCafeApiFactory CreateFactory() =>
        new(configureServices: services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        });

    private static async Task<HttpClient> CreateInventarioClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(
            email,
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioExistencias, Permissions.Actions.Ver));
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<HttpClient> CreateMovimientosClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(
            email,
            (Permissions.Modulos.InventarioMovimientos, Permissions.Actions.Ver),
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver));
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<InventarioDashboardDto> GetInventarioAsync(HttpClient client)
    {
        var dto = await client.GetFromJsonAsync<InventarioDashboardDto>(
            "/api/v1/dashboard/inventario");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<MovimientosDashboardDto> GetMovimientosAsync(HttpClient client)
    {
        var dto = await client.GetFromJsonAsync<MovimientosDashboardDto>(
            "/api/v1/dashboard/inventario/movimientos");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<int> SeedLoteAsync(
        ProyectoCafeApiFactory factory,
        string codigo,
        DateTime fechaProduccion,
        DateTime? fechaVencimiento,
        EstadoLoteCafe estado = EstadoLoteCafe.Activo,
        DateTime? creadoEn = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var lote = new LoteCafeTerminado
        {
            CodigoLote = codigo,
            FechaProduccion = fechaProduccion.Date.ToDateOnly(),
            FechaVencimiento = fechaVencimiento?.Date.ToDateOnly(),
            Estado = estado,
            CreadoEn = creadoEn ?? Now.UtcDateTime,
        };

        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();
        return lote.LoteCafeId;
    }

    private static async Task SeedExistenciaAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes,
        int pesoUnitarioGramos)
    {
        _ = await SeedExistenciaEntityAsync(
            factory,
            loteCafeId,
            presentacionCafeId,
            tipoCafeId,
            cantidadPaquetes,
            pesoUnitarioGramos);
    }

    private static async Task<int> SeedExistenciaEntityAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes,
        int pesoUnitarioGramos)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var existencia = new LoteCafeExistencia
        {
            LoteCafeId = loteCafeId,
            PresentacionCafeId = presentacionCafeId,
            TipoCafeId = tipoCafeId,
            CantidadPaquetes = cantidadPaquetes,
            PesoUnitarioGramos = pesoUnitarioGramos,
            CreadoEn = Now.UtcDateTime,
        };

        db.LotesCafeExistencias.Add(existencia);
        await db.SaveChangesAsync();
        return existencia.LoteCafeExistenciaId;
    }

    private static async Task SeedMovimientoAsync(
        ProyectoCafeApiFactory factory,
        int loteCafeExistenciaId,
        TipoMovimientoLoteCafe tipoMovimiento,
        int cantidadPaquetes,
        decimal pesoNetoKg,
        DateTime fechaMovimiento,
        string? referencia)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        db.MovimientosLoteCafe.Add(new MovimientoLoteCafe
        {
            LoteCafeExistenciaId = loteCafeExistenciaId,
            TipoMovimiento = tipoMovimiento,
            CantidadPaquetes = cantidadPaquetes,
            PesoNetoKg = pesoNetoKg,
            FechaMovimiento = fechaMovimiento.Date,
            Referencia = referencia,
            Observacion = tipoMovimiento is
                TipoMovimientoLoteCafe.AjustePositivo or
                TipoMovimientoLoteCafe.AjusteNegativo
                ? "Ajuste de prueba"
                : null,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
