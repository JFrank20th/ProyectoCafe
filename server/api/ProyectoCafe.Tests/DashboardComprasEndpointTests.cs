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

public sealed class DashboardComprasEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ComprasDashboard_BaseVacia_DevuelveCerosYListasVacias()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-vacio@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/compras");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"totalComprado\"", json, StringComparison.Ordinal);

        var dto = await response.Content.ReadFromJsonAsync<ComprasDashboardDto>();
        Assert.NotNull(dto);
        Assert.Equal("30d", dto!.Periodo.Codigo);
        Assert.Equal(new DateOnly(2026, 11, 1), dto.Periodo.Desde);
        Assert.Equal(new DateOnly(2026, 11, 30), dto.Periodo.Hasta);

        Assert.Equal(0m, dto.TotalComprado.Actual);
        Assert.Equal(0m, dto.TotalComprado.Anterior);
        Assert.Null(dto.TotalComprado.VariacionPorcentaje);
        Assert.Equal(0m, dto.CantidadCompras.Actual);
        Assert.Equal(0m, dto.KgComprados.Actual);
        Assert.Equal(0m, dto.PrecioPromedioKg);
        Assert.Equal(0m, dto.KgMateriaPrimaDisponible);
        Assert.Equal(0m, dto.KgMateriaPrimaConsumidaPeriodo);
        Assert.Equal(0, dto.ComprasPendientesSecado);
        Assert.Equal(0m, dto.KgPendientesSecado);
        Assert.Equal(0m, dto.KgSecadosPeriodo);
        Assert.Empty(dto.KgRecibidosPorProceso);
        Assert.Equal(0m, dto.KgSecosRecibidos);
        Assert.Equal(0m, dto.KgSecadosCompletos);
        Assert.Equal(0m, dto.TotalKgSecos);
        Assert.Empty(dto.ComprasPorTipo);
        Assert.Empty(dto.TopCaficultores);
        Assert.Equal(0, dto.Secado.Pendientes);
        Assert.Equal(0m, dto.Secado.KgPendientes);
        Assert.Equal(0, dto.Secado.Completadas);
        Assert.Equal(0m, dto.Secado.PorcentajeCompletado);
        Assert.Empty(dto.Secado.Items);
        Assert.Empty(dto.ComprasRecientes);
        Assert.Equal(0, dto.CaficultoresConComprasPeriodo);
        Assert.Equal(30, dto.Serie.Count);
        Assert.All(dto.Serie, punto =>
        {
            Assert.Equal(0m, punto.Total);
            Assert.Equal(0m, punto.Kg);
            Assert.Equal(0, punto.Compras);
        });
    }

    [Fact]
    public async Task ComprasDashboard_IncluyeAmbosEstadosYCalculaSecadoTotalesYAgrupaciones()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-datos@test.local");

        var ana = await SeedCaficultorAsync(factory, "Ana Caficultora");
        var luis = await SeedCaficultorAsync(factory, "Luis Caficultor");
        var lavado = await SeedTipoCompraAsync(factory, "Café lavado", requiereSecado: true);
        var seco = await SeedTipoCompraAsync(factory, "Café seco", requiereSecado: false);

        await SeedCompraAsync(
            factory, 1, new DateTime(2026, 11, 10), ana, "Ana Caficultora",
            lavado, "Café lavado", 100m, 1000m, requiereSecado: true,
            EstadoInventarioCompraCafe.PendienteSecado);
        await SeedCompraAsync(
            factory, 2, new DateTime(2026, 11, 15), ana, "Ana Caficultora",
            lavado, "Café lavado", 200m, 2000m, requiereSecado: true,
            EstadoInventarioCompraCafe.Disponible);
        await SeedCompraAsync(
            factory, 3, new DateTime(2026, 11, 20), luis, "Luis Caficultor",
            seco, "Café seco", 50m, 500m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);

        var dto = await GetComprasAsync(client);

        Assert.Equal(3500m, dto.TotalComprado.Actual);
        Assert.Equal(3m, dto.CantidadCompras.Actual);
        Assert.Equal(350m, dto.KgComprados.Actual);
        Assert.Equal(10m, dto.PrecioPromedioKg);
        Assert.Equal(2, dto.CaficultoresConComprasPeriodo);

        var tipoLavado = Assert.Single(dto.ComprasPorTipo, x => x.Tipo == "Café lavado");
        Assert.Equal(2, tipoLavado.Compras);
        Assert.Equal(300m, tipoLavado.Kg);
        Assert.Equal(3000m, tipoLavado.Total);

        var tipoSeco = Assert.Single(dto.ComprasPorTipo, x => x.Tipo == "Café seco");
        Assert.Equal(1, tipoSeco.Compras);
        Assert.Equal(50m, tipoSeco.Kg);

        Assert.Equal(2, dto.TopCaficultores.Count);
        Assert.Equal("Ana Caficultora", dto.TopCaficultores[0].Nombre);
        Assert.Equal(2, dto.TopCaficultores[0].Compras);
        Assert.Equal(300m, dto.TopCaficultores[0].Kg);
        Assert.Equal(3000m, dto.TopCaficultores[0].Total);

        // Solo la compra registrada que requiere secado es pendiente. La compra
        // que no requiere secado no entra al denominador.
        Assert.Equal(1, dto.Secado.Pendientes);
        Assert.Equal(100m, dto.Secado.KgPendientes);
        Assert.Equal(1, dto.Secado.Completadas);
        Assert.Equal(50m, dto.Secado.PorcentajeCompletado);
        Assert.Equal(dto.Secado.Pendientes, dto.ComprasPendientesSecado);
        Assert.Equal(dto.Secado.KgPendientes, dto.KgPendientesSecado);
        var pendiente = Assert.Single(dto.Secado.Items);
        Assert.Equal(1, pendiente.Numero);
        Assert.Equal(EstadoInventarioCompraCafe.PendienteSecado, pendiente.Estado);

        Assert.Equal(3, dto.ComprasRecientes.Count);
        Assert.Equal(new DateOnly(2026, 11, 20), dto.ComprasRecientes[0].Fecha);
        Assert.Equal(EstadoInventarioCompraCafe.Disponible, dto.ComprasRecientes[0].Estado);
        Assert.Equal(new DateOnly(2026, 11, 15), dto.ComprasRecientes[1].Fecha);
        Assert.Equal(EstadoInventarioCompraCafe.Disponible, dto.ComprasRecientes[1].Estado);
        Assert.Equal(EstadoInventarioCompraCafe.PendienteSecado, dto.ComprasRecientes[2].Estado);

        Assert.Equal(30, dto.Serie.Count);
        Assert.Equal(1000m, dto.Serie[9].Total);
        Assert.Equal(100m, dto.Serie[9].Kg);
        Assert.Equal(1, dto.Serie[9].Compras);
        Assert.Equal(500m, dto.Serie[19].Total);
    }

    [Fact]
    public async Task ComprasDashboard_SecadoPendienteFueraDelPeriodo_SigueEnLaAlerta()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-secado@test.local");

        var caficultor = await SeedCaficultorAsync(factory, "Caficultor Histórico");
        var lavado = await SeedTipoCompraAsync(factory, "Café lavado", requiereSecado: true);

        await SeedCompraAsync(
            factory, 10, new DateTime(2026, 9, 1), caficultor, "Caficultor Histórico",
            lavado, "Café lavado", 75m, 750m, requiereSecado: true,
            EstadoInventarioCompraCafe.PendienteSecado);

        var dto = await GetComprasAsync(client);

        Assert.Equal(0m, dto.TotalComprado.Actual);
        Assert.Equal(0m, dto.CantidadCompras.Actual);
        Assert.Equal(1, dto.Secado.Pendientes);
        Assert.Equal(75m, dto.Secado.KgPendientes);
        Assert.Equal("Caficultor Histórico", Assert.Single(dto.Secado.Items).Caficultor);
    }

    [Fact]
    public async Task ComprasDashboard_UsaPesoPendienteRealYNoElEstado()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-pendiente-real@test.local");

        var caficultor = await SeedCaficultorAsync(factory, "Caficultor Parcial");
        var lavado = await SeedTipoCompraAsync(factory, "Café lavado", requiereSecado: true);

        // 100 kg comprados, 40 kg ya entraron a una etapa: quedan 60 pendientes
        // aunque el secado no esté completo.
        await SeedCompraAsync(
            factory, 30, new DateTime(2026, 11, 12), caficultor, "Caficultor Parcial",
            lavado, "Café lavado", 100m, 1000m, requiereSecado: true,
            EstadoInventarioCompraCafe.EnSecado, pesoFinalSecado: 40m);

        var dto = await GetComprasAsync(client);

        Assert.Equal(1, dto.Secado.Pendientes);
        Assert.Equal(60m, dto.Secado.KgPendientes);
        Assert.Equal(0, dto.Secado.Completadas);
        var itemParcial = Assert.Single(dto.Secado.Items);
        Assert.Equal(60m, itemParcial.Kg);
        Assert.Equal(EstadoInventarioCompraCafe.EnSecado, itemParcial.Estado);
        Assert.Equal(1, dto.ComprasPendientesSecado);
        Assert.Equal(60m, dto.KgPendientesSecado);
    }

    [Fact]
    public async Task ComprasDashboard_CalculaVariacionContraPeriodoAnterior()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-variacion@test.local");

        var caficultor = await SeedCaficultorAsync(factory, "Caficultor Comparativo");
        var tipo = await SeedTipoCompraAsync(factory, "Café comparativo", requiereSecado: false);

        await SeedCompraAsync(
            factory, 20, new DateTime(2026, 10, 15), caficultor, "Caficultor Comparativo",
            tipo, "Café comparativo", 50m, 500m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);
        await SeedCompraAsync(
            factory, 21, new DateTime(2026, 11, 15), caficultor, "Caficultor Comparativo",
            tipo, "Café comparativo", 100m, 1000m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);

        var dto = await GetComprasAsync(client);

        Assert.Equal(1000m, dto.TotalComprado.Actual);
        Assert.Equal(500m, dto.TotalComprado.Anterior);
        Assert.Equal(100m, dto.TotalComprado.VariacionPorcentaje);
        Assert.Equal(1m, dto.CantidadCompras.Actual);
        Assert.Equal(1m, dto.CantidadCompras.Anterior);
        Assert.Equal(0m, dto.CantidadCompras.VariacionPorcentaje);
        Assert.Equal(100m, dto.KgComprados.Actual);
        Assert.Equal(50m, dto.KgComprados.Anterior);
        Assert.Equal(100m, dto.KgComprados.VariacionPorcentaje);
    }

    [Fact]
    public async Task ComprasDashboard_KpisMateriaPrimaCuadranConElLedger()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(
            factory,
            "dashboard-compras-materia-prima@test.local");

        var caficultor = await SeedCaficultorAsync(factory, "Caficultor Ledger");
        var tipo = await SeedTipoCompraAsync(factory, "Café seco ledger", requiereSecado: false);
        var compraId = await SeedCompraAsync(
            factory, 40, new DateTime(2026, 11, 5), caficultor, "Caficultor Ledger",
            tipo, "Café seco ledger", 100m, 1000m, requiereSecado: false,
            estado: null);

        // Saldo actual: 40 kg disponibles de la compra.
        await SeedInventarioMateriaPrimaAsync(factory, compraId, disponible: 40m, consumido: 60m);

        // Ledger del período: 50 consumidos - 10 revertidos = 40 kg netos.
        await SeedMovimientoMateriaPrimaAsync(
            factory, compraId, TipoMovimientoInventarioCompraCafe.EntradaCompra,
            100m, new DateTime(2026, 11, 5));
        await SeedMovimientoMateriaPrimaAsync(
            factory, compraId, TipoMovimientoInventarioCompraCafe.ConsumoLote,
            50m, new DateTime(2026, 11, 10));
        await SeedMovimientoMateriaPrimaAsync(
            factory, compraId, TipoMovimientoInventarioCompraCafe.ReversaConsumo,
            10m, new DateTime(2026, 11, 12));
        await SeedMovimientoMateriaPrimaAsync(
            factory, compraId, TipoMovimientoInventarioCompraCafe.EntradaSecado,
            20m, new DateTime(2026, 11, 15));

        // Consumo reemplazado por una edición: no suma al KPI del período.
        await SeedMovimientoMateriaPrimaAsync(
            factory, compraId, TipoMovimientoInventarioCompraCafe.ConsumoLote,
            70m, new DateTime(2026, 11, 11), consumoVigente: false);

        // Movimiento fuera del período: no debe afectar los consumos del KPI.
        await SeedMovimientoMateriaPrimaAsync(
            factory, compraId, TipoMovimientoInventarioCompraCafe.ConsumoLote,
            500m, new DateTime(2026, 9, 1));

        var dto = await GetComprasAsync(client);

        Assert.Equal(40m, dto.KgMateriaPrimaDisponible);
        Assert.Equal(40m, dto.KgMateriaPrimaConsumidaPeriodo);
        Assert.Equal(20m, dto.KgSecadosPeriodo);
        // La compra no requiere secado: no suma al pendiente real.
        Assert.Equal(0, dto.ComprasPendientesSecado);
        Assert.Equal(0m, dto.KgPendientesSecado);
    }

    [Fact]
    public async Task ComprasDashboard_KgRecibidosPorProcesoYTotalSecos_RespetanPeriodoYSinDuplicar()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-procesos@test.local");

        var caficultor = await SeedCaficultorAsync(factory, "Caficultor Procesos");
        var lavado = await SeedTipoCompraAsync(factory, "Lavado", requiereSecado: true);
        var oreado = await SeedTipoCompraAsync(factory, "Oreado", requiereSecado: true);
        var seco = await SeedTipoCompraAsync(factory, "Seco", requiereSecado: false);

        // Lavado pendiente: suma a recibidos, no a secos.
        await SeedCompraAsync(
            factory, 100, new DateTime(2026, 11, 5), caficultor, "Caficultor Procesos",
            lavado, "Lavado", 100m, 1000m, requiereSecado: true,
            EstadoInventarioCompraCafe.PendienteSecado);
        // Lavado con secado completo: suma a recibidos y sus kg finales a secos.
        await SeedCompraAsync(
            factory, 101, new DateTime(2026, 11, 8), caficultor, "Caficultor Procesos",
            lavado, "Lavado", 200m, 2000m, requiereSecado: true,
            EstadoInventarioCompraCafe.Disponible, pesoFinalSecado: 160m, completoSecado: true);
        // Lavado con secado parcial: no suma a secos completos.
        await SeedCompraAsync(
            factory, 102, new DateTime(2026, 11, 9), caficultor, "Caficultor Procesos",
            lavado, "Lavado", 70m, 700m, requiereSecado: true,
            EstadoInventarioCompraCafe.EnSecado, pesoFinalSecado: 60m, completoSecado: false);
        await SeedCompraAsync(
            factory, 103, new DateTime(2026, 11, 10), caficultor, "Caficultor Procesos",
            oreado, "Oreado", 50m, 500m, requiereSecado: true,
            EstadoInventarioCompraCafe.PendienteSecado);
        // Seco recibido: suma a recibidos y al total seco.
        await SeedCompraAsync(
            factory, 104, new DateTime(2026, 11, 12), caficultor, "Caficultor Procesos",
            seco, "Seco", 30m, 300m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);
        // Fuera del período: no debe afectar ningún indicador.
        await SeedCompraAsync(
            factory, 105, new DateTime(2026, 10, 20), caficultor, "Caficultor Procesos",
            seco, "Seco", 500m, 5000m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);
        await SeedCompraAsync(
            factory, 106, new DateTime(2026, 10, 21), caficultor, "Caficultor Procesos",
            lavado, "Lavado", 80m, 800m, requiereSecado: true,
            EstadoInventarioCompraCafe.Disponible, pesoFinalSecado: 65m, completoSecado: true);

        var dto = await GetComprasAsync(client);

        var porProceso = dto.KgRecibidosPorProceso.ToDictionary(x => x.Proceso, x => x.Kg);
        Assert.Equal(370m, porProceso["Lavado"]);
        Assert.Equal(50m, porProceso["Oreado"]);
        Assert.Equal(30m, porProceso["Seco"]);
        Assert.Equal(3, dto.KgRecibidosPorProceso.Count);

        Assert.Equal(30m, dto.KgSecosRecibidos);
        Assert.Equal(160m, dto.KgSecadosCompletos);
        Assert.Equal(190m, dto.TotalKgSecos);

        var noviembre = await GetComprasAsync(
            client,
            "?periodo=personalizado&desde=2026-11-08&hasta=2026-11-12");
        var parcial = noviembre.KgRecibidosPorProceso.ToDictionary(x => x.Proceso, x => x.Kg);
        Assert.Equal(270m, parcial["Lavado"]);
        Assert.Equal(50m, parcial["Oreado"]);
        Assert.Equal(30m, parcial["Seco"]);
        Assert.Equal(190m, noviembre.TotalKgSecos);
    }

    [Fact]
    public async Task ComprasDashboard_SinSesion_DevuelveUnauthorized()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/dashboard/compras");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ComprasDashboard_SinPermisoDeCompras_DevuelveForbidden()
    {
        await using var factory = CreateFactory();
        await factory.SeedUserWithPermissionsAsync(
            "dashboard-compras-sin-permiso@test.local",
            (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "dashboard-compras-sin-permiso@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/compras");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ComprasDashboard_RangoPersonalizadoYTodoElHistorial_FiltranComprasYSerie()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-filtro@test.local");

        var caficultor = await SeedCaficultorAsync(factory, "Caficultor Filtro");
        var tipo = await SeedTipoCompraAsync(factory, "Café filtro", requiereSecado: false);

        await SeedCompraAsync(
            factory, 60, new DateTime(2025, 5, 10), caficultor, "Caficultor Filtro",
            tipo, "Café filtro", 10m, 100m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);
        await SeedCompraAsync(
            factory, 61, new DateTime(2026, 11, 10), caficultor, "Caficultor Filtro",
            tipo, "Café filtro", 20m, 200m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);
        await SeedCompraAsync(
            factory, 62, new DateTime(2026, 11, 20), caficultor, "Caficultor Filtro",
            tipo, "Café filtro", 30m, 300m, requiereSecado: false,
            EstadoInventarioCompraCafe.Disponible);

        var personalizado = await client.GetFromJsonAsync<ComprasDashboardDto>(
            "/api/v1/dashboard/compras?periodo=personalizado&desde=2026-11-01&hasta=2026-11-15");
        Assert.NotNull(personalizado);
        Assert.Equal("personalizado", personalizado!.Periodo.Codigo);
        Assert.Equal(200m, personalizado.TotalComprado.Actual);
        Assert.Equal(1, personalizado.CantidadCompras.Actual);
        Assert.Equal(15, personalizado.Serie.Count);

        var todo = await client.GetFromJsonAsync<ComprasDashboardDto>(
            "/api/v1/dashboard/compras?periodo=todo");
        Assert.NotNull(todo);
        Assert.Equal("todo", todo!.Periodo.Codigo);
        Assert.Equal(600m, todo.TotalComprado.Actual);
        Assert.Equal(3, todo.CantidadCompras.Actual);
        Assert.Equal(3, todo.Serie.Count);
        Assert.Equal(new DateOnly(2025, 5, 10), todo.Serie[0].Fecha);
        Assert.Equal(new DateOnly(2026, 11, 10), todo.Serie[1].Fecha);
        Assert.Null(todo.TotalComprado.VariacionPorcentaje);
    }

    [Fact]
    public async Task ComprasDashboard_PeriodoInvalido_DevuelveValidationProblem()
    {
        await using var factory = CreateFactory();
        using var client = await CreateClientAsync(factory, "dashboard-compras-periodo@test.local");

        var response = await client.GetAsync("/api/v1/dashboard/compras?periodo=trimestre");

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

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(
            email,
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver));
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<ComprasDashboardDto> GetComprasAsync(
        HttpClient client,
        string query = "")
    {
        var dto = await client.GetFromJsonAsync<ComprasDashboardDto>(
            $"/api/v1/dashboard/compras{query}");
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<int> SeedCaficultorAsync(
        ProyectoCafeApiFactory factory,
        string nombre)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = Guid.NewGuid().ToString("N"),
            Nombre = nombre,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        db.Caficultores.Add(caficultor);
        await db.SaveChangesAsync();
        return caficultor.CaficultorId;
    }

    private static async Task<int> SeedTipoCompraAsync(
        ProyectoCafeApiFactory factory,
        string nombre,
        bool requiereSecado)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var tipo = new TipoCompraCafe
        {
            Codigo = $"T{Guid.NewGuid():N}"[..20],
            Nombre = nombre,
            RequiereSecado = requiereSecado,
            PorcentajePrecioCarga = 100m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        db.TiposCompraCafe.Add(tipo);
        await db.SaveChangesAsync();
        return tipo.TipoCompraCafeId;
    }

    private static async Task<int> SeedCompraAsync(
        ProyectoCafeApiFactory factory,
        int numero,
        DateTime fecha,
        int caficultorId,
        string caficultorNombre,
        int tipoCompraCafeId,
        string tipoNombre,
        decimal pesoKg,
        decimal total,
        bool requiereSecado,
        EstadoInventarioCompraCafe? estado,
        decimal? pesoFinalSecado = null,
        bool? completoSecado = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var compra = new CompraCafe
        {
            NumeroCompra = numero,
            FechaCompra = fecha.Date.ToDateOnly(),
            CaficultorId = caficultorId,
            TipoCompraCafeId = tipoCompraCafeId,
            PesoInicialKg = pesoKg,
            CaficultorNombreAplicado = caficultorNombre,
            CaficultorIdentificacionAplicada = $"ID-{numero}",
            TipoCompraCodigoAplicado = $"T-{numero}",
            TipoCompraNombreAplicado = tipoNombre,
            RequiereSecadoAplicado = requiereSecado,
            PrecioCargaAplicado = total / pesoKg,
            PesoCargaKgAplicado = pesoKg,
            PorcentajePrecioCargaAplicado = 100m,
            ValorBase = total,
            ValorIncentivos = 0m,
            TotalPagar = total,
            CreadoEn = Now.UtcDateTime,
        };

        var pesoFinal = pesoFinalSecado ??
            (requiereSecado && estado == EstadoInventarioCompraCafe.Disponible
                ? pesoKg
                : (decimal?)null);

        if (pesoFinal.HasValue)
        {
            var reduccion = Math.Max(0m, pesoKg - pesoFinal.Value);
            compra.Secados.Add(new SecadoCompraCafe
            {
                FechaRecoleccion = fecha.Date.AddDays(-10).ToDateOnly(),
                FechaPesajeFinal = fecha.Date.AddDays(-1).ToDateOnly(),
                PesoFinalKg = pesoFinal.Value,
                Completo = completoSecado ??
                           (!pesoFinalSecado.HasValue &&
                            estado == EstadoInventarioCompraCafe.Disponible),
                ReduccionKg = Math.Round(reduccion, 3, MidpointRounding.AwayFromZero),
                ReduccionPorcentaje = pesoKg > 0m
                    ? Math.Round(
                        reduccion / pesoKg * 100m,
                        4,
                        MidpointRounding.AwayFromZero)
                    : 0m,
                CreadoEn = Now.UtcDateTime,
            });
        }

        db.ComprasCafe.Add(compra);
        await db.SaveChangesAsync();

        if (estado.HasValue)
        {
            var pesoDisponible = estado.Value switch
            {
                EstadoInventarioCompraCafe.Agotada => 0m,
                EstadoInventarioCompraCafe.ParcialmenteUtilizada => pesoKg / 2m,
                EstadoInventarioCompraCafe.PendienteSecado or
                    EstadoInventarioCompraCafe.EnSecado =>
                    compra.Secados.Sum(x => x.PesoFinalKg),
                _ => requiereSecado
                    ? compra.Secados.Sum(x => x.PesoFinalKg)
                    : pesoKg,
            };
            var pesoConsumido = estado.Value switch
            {
                EstadoInventarioCompraCafe.ParcialmenteUtilizada => pesoKg / 2m,
                EstadoInventarioCompraCafe.Agotada => pesoKg,
                _ => 0m,
            };
            db.InventariosCompraCafe.Add(new InventarioCompraCafe
            {
                CompraCafeId = compra.CompraCafeId,
                PesoDisponibleKg = pesoDisponible,
                PesoConsumidoKg = pesoConsumido,
                CreadoEn = Now.UtcDateTime,
            });
            await db.SaveChangesAsync();
        }

        return compra.CompraCafeId;
    }

    private static async Task SeedInventarioMateriaPrimaAsync(
        ProyectoCafeApiFactory factory,
        int compraCafeId,
        decimal disponible,
        decimal consumido)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        db.InventariosCompraCafe.Add(new InventarioCompraCafe
        {
            CompraCafeId = compraCafeId,
            PesoDisponibleKg = disponible,
            PesoConsumidoKg = consumido,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedMovimientoMateriaPrimaAsync(
        ProyectoCafeApiFactory factory,
        int compraCafeId,
        TipoMovimientoInventarioCompraCafe tipo,
        decimal pesoKg,
        DateTime fechaMovimiento,
        bool consumoVigente = true)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
        {
            CompraCafeId = compraCafeId,
            TipoMovimiento = tipo,
            PesoKg = pesoKg,
            FechaMovimiento = fechaMovimiento,
            ConsumoVigente = consumoVigente,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
