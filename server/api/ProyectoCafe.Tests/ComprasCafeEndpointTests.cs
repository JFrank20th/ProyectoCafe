using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class ComprasCafeEndpointTests
{
    private static readonly (string Modulo, string Accion)[] AllComprasPermissions =
    [
        (Permissions.Modulos.ComprasCaficultores, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasCaficultores, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasCaficultores, Permissions.Actions.Editar),
        (Permissions.Modulos.ComprasCaficultores, Permissions.Actions.Eliminar),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Editar),
        (Permissions.Modulos.ComprasTipos, Permissions.Actions.Eliminar),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Editar),
        (Permissions.Modulos.ComprasVariedades, Permissions.Actions.Eliminar),
        (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver),
        (Permissions.Modulos.ComprasCompras, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasCompras, Permissions.Actions.Editar),
        (Permissions.Modulos.ComprasCompras, Permissions.Actions.Eliminar),
        (Permissions.Modulos.ComprasInventario, Permissions.Actions.Crear),
        (Permissions.Modulos.ComprasSecado, Permissions.Actions.Crear),
    ];

    private static DateTime Today => DateTime.UtcNow.Date;

    [Fact]
    public async Task Caficultores_Crud_ReturnsPersistedValuesAndLogicalDelete()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-caficultores@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "1234567890", "María Caficultora");

        var list = await GetFromJsonAsync<CaficultorDto[]>(client, "/api/v1/compras/caficultores");
        var caficultor = Assert.Single(list);
        Assert.Equal(caficultorId, caficultor.CaficultorId);
        Assert.Equal("María Caficultora", caficultor.Nombre);
        Assert.Equal(EstadoCatalogoCafe.Activo, caficultor.Estado);

        var update = await client.PutAsJsonAsync($"/api/v1/compras/caficultores/{caficultorId}", new
        {
            tipoIdentificacion = "CC",
            numeroIdentificacion = "1234567890",
            nombre = "María Actualizada",
            telefono = "3000000000",
            vereda = "La Esperanza",
            finca = "El Mirador",
        });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var detail = await GetFromJsonAsync<CaficultorDto>(
            client,
            $"/api/v1/compras/caficultores/{caficultorId}");
        Assert.Equal("María Actualizada", detail.Nombre);
        Assert.NotNull(detail.ActualizadoEn);

        var delete = await client.DeleteAsync($"/api/v1/compras/caficultores/{caficultorId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var afterDelete = await GetFromJsonAsync<CaficultorDto[]>(
            client,
            "/api/v1/compras/caficultores");
        Assert.DoesNotContain(afterDelete, x => x.CaficultorId == caficultorId);

        var detailAfterDelete = await client.GetAsync(
            $"/api/v1/compras/caficultores/{caficultorId}");
        Assert.Equal(HttpStatusCode.NotFound, detailAfterDelete.StatusCode);
    }

    [Fact]
    public async Task Catalogos_Crud_ReturnsPersistedValuesAndLogicalDelete()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-catalogos@test.local");

        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);

        var tipos = await GetFromJsonAsync<TipoCompraCafeDto[]>(
            client,
            "/api/v1/compras/tipos-compra");
        Assert.Contains(
            tipos,
            x => x.TipoCompraCafeId == tipoId &&
                 x.RequiereSecado &&
                 x.PorcentajePrecioCarga == 100m);

        var updateTipo = await client.PutAsJsonAsync(
            $"/api/v1/compras/tipos-compra/{tipoId}",
            new
            {
                codigo = "LAVADO",
                nombre = "Café lavado actualizado",
                requiereSecado = true,
                porcentajePrecioCarga = 50m,
            });
        Assert.Equal(HttpStatusCode.NoContent, updateTipo.StatusCode);

        var tipoDetail = await GetFromJsonAsync<TipoCompraCafeDto>(
            client,
            $"/api/v1/compras/tipos-compra/{tipoId}");
        Assert.Equal("Café lavado actualizado", tipoDetail.Nombre);
        Assert.Equal(50m, tipoDetail.PorcentajePrecioCarga);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/v1/compras/tipos-compra/{tipoId}")).StatusCode);

        var tiposAfterDelete = await GetFromJsonAsync<TipoCompraCafeDto[]>(
            client,
            "/api/v1/compras/tipos-compra");
        Assert.DoesNotContain(tiposAfterDelete, x => x.TipoCompraCafeId == tipoId);
    }

    [Fact]
    public async Task Variedades_Crud_ReturnsPersistedValuesAndLogicalDelete()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-variedades@test.local");

        var create = await client.PostAsJsonAsync("/api/v1/compras/variedades", new
        {
            codigo = "castillo",
            nombre = "Castillo",
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<IdResponse>();
        Assert.NotNull(created);

        var duplicate = await client.PostAsJsonAsync("/api/v1/compras/variedades", new
        {
            codigo = "CASTILLO",
            nombre = "Otra variedad",
        });
        await AssertValidationProblemAsync(duplicate, nameof(UpsertVariedadCafeRequest.Codigo));

        var update = await client.PutAsJsonAsync(
            $"/api/v1/compras/variedades/{created!.VariedadCafeId}",
            new
            {
                codigo = "CASTILLO",
                nombre = "Castillo actualizado",
                estado = (int)EstadoCatalogoCafe.Inactivo,
            });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var detail = await GetFromJsonAsync<VariedadCafeDto>(
            client,
            $"/api/v1/compras/variedades/{created.VariedadCafeId}");
        Assert.Equal("Castillo actualizado", detail.Nombre);
        Assert.Equal(EstadoCatalogoCafe.Inactivo, detail.Estado);

        var delete = await client.DeleteAsync(
            $"/api/v1/compras/variedades/{created.VariedadCafeId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var list = await GetFromJsonAsync<VariedadCafeDto[]>(
            client,
            "/api/v1/compras/variedades");
        Assert.DoesNotContain(list, x => x.VariedadCafeId == created.VariedadCafeId);
    }

    [Fact]
    public async Task CreateCompra_ReturnsCreatedWithSnapshotsAndTotals()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-crear@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "900123456", "Pedro Pérez");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);

        var response = await PostCompraAsync(
            client,
            caficultorId,
            tipoId,
            250m,
            1_000_000m,
            new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                Valor = 500m,
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith(
            "/api/v1/compras/compras/1",
            response.Headers.Location?.OriginalString ?? string.Empty);

        var compra = await response.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(compra);
        Assert.Equal(1, compra!.NumeroCompra);
        Assert.Equal(Today, compra.FechaCompra.Date);
        Assert.Equal("Pedro Pérez", compra.CaficultorNombreAplicado);
        Assert.Equal("900123456", compra.CaficultorIdentificacionAplicada);
        Assert.Equal("LAVADO", compra.TipoCompraCodigoAplicado);
        Assert.Equal("Café lavado", compra.TipoCompraNombreAplicado);
        Assert.Equal("CASTILLO", compra.VariedadCodigoAplicado);
        Assert.NotNull(compra.VariedadCafeId);
        Assert.True(compra.RequiereSecadoAplicado);
        Assert.Equal(1_000_000m, compra.PrecioCargaAplicado);
        Assert.Equal(125m, compra.PesoCargaKgAplicado);
        Assert.Equal(2_000_000m, compra.ValorBase);
        Assert.Equal(125_000m, compra.ValorIncentivos);
        Assert.Equal(2_125_000m, compra.TotalPagar);
        Assert.Equal(
            EstadoInventarioCompraCafe.PendienteSecado,
            compra.Inventario!.Estado);
        var incentivo = Assert.Single(compra.Incentivos);
        Assert.Equal(
            ModalidadIncentivoCompraCafe.ValorFijoPorKg,
            incentivo.ModalidadAplicada);
        Assert.Equal(500m, incentivo.ValorAplicado);
        Assert.Equal(125_000m, incentivo.MontoCalculado);
    }

    [Fact]
    public async Task CreateCompra_SinIncentivo_ReturnsCreatedWithoutIncentivos()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-sin-incentivo@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "910123456", "Lucía Sin Incentivo");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);

        var response = await PostCompraAsync(client, caficultorId, tipoId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var compra = await response.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(compra);
        Assert.Empty(compra!.Incentivos);
        Assert.Equal(0m, compra.ValorIncentivos);
        Assert.Equal(2_000_000m, compra.ValorBase);
        Assert.Equal(2_000_000m, compra.TotalPagar);
    }

    [Fact]
    public async Task CreateCompra_ConIncentivoPorcentual_CalculaSobreElValorBase()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-incentivo-porcentual@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "920123456", "Mario Porcentual");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);

        var response = await PostCompraAsync(
            client,
            caficultorId,
            tipoId,
            incentivo: new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
                Valor = 10m,
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var compra = await response.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(compra);
        var incentivo = Assert.Single(compra!.Incentivos);
        Assert.Equal(
            ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
            incentivo.ModalidadAplicada);
        Assert.Equal(10m, incentivo.ValorAplicado);
        Assert.Equal(200_000m, incentivo.MontoCalculado);
        Assert.Equal(200_000m, compra.ValorIncentivos);
        Assert.Equal(2_200_000m, compra.TotalPagar);
    }

    [Fact]
    public async Task CreateCompra_ConIncentivoInvalido_ReturnsValidationProblem()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-incentivo-invalido@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "930123456", "Inés Inválida");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);

        var sinValor = await PostCompraAsync(
            client,
            caficultorId,
            tipoId,
            incentivo: new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                Valor = 0m,
            });
        await AssertValidationProblemAsync(sinValor, "Incentivo.Valor");

        var modalidadInvalida = await PostCompraAsync(
            client,
            caficultorId,
            tipoId,
            incentivo: new CreateCompraCafeIncentivoRequest
            {
                Modalidad = (ModalidadIncentivoCompraCafe)99,
                Valor = 10m,
            });
        await AssertValidationProblemAsync(modalidadInvalida, "Incentivo.Modalidad");
    }

    [Fact]
    public async Task GetCompraDetail_ReturnsIncentivosSecadoNullAndEventoRegistro()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-detalle@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "800123456", "Ana Gómez");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);

        var compraId = await CreateCompraAsync(
            client,
            caficultorId,
            tipoId,
            incentivo: new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                Valor = 500m,
            });

        var detail = await GetFromJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{compraId}");

        var incentivo = Assert.Single(detail.Incentivos);
        Assert.Equal(
            ModalidadIncentivoCompraCafe.ValorFijoPorKg,
            incentivo.ModalidadAplicada);
        Assert.Equal(500m, incentivo.ValorAplicado);
        Assert.Equal(125_000m, incentivo.MontoCalculado);
        Assert.Empty(detail.Secados);
        Assert.NotNull(detail.Inventario);
        Assert.Equal(0m, detail.Inventario!.PesoDisponibleKg);
        var evento = Assert.Single(detail.Eventos);
        Assert.Equal(TipoEventoCompraCafe.Registro, evento.TipoEvento);
        Assert.NotNull(detail.RegistradoPorUsuarioId);
    }

    [Fact]
    public async Task GetCompras_FiltersByFechaCaficultorTipoYNumero()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-filtros@test.local");

        var caficultorA = await CreateCaficultorAsync(client, "111", "Caficultor A");
        var caficultorB = await CreateCaficultorAsync(client, "222", "Caficultor B");
        var tipoLavado = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);
        var tipoSeco = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);

        var compraLavadoA = await CreateCompraAsync(client, caficultorA, tipoLavado);
        var compraSecoB = await CreateCompraAsync(client, caficultorB, tipoSeco);
        var compraLavadoA2 = await CreateCompraAsync(client, caficultorA, tipoLavado);

        var secado = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraLavadoA}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 200m,
                fechaPesajeFinal = Today,
                completo = true,
            });
        Assert.Equal(HttpStatusCode.Created, secado.StatusCode);

        var byFecha = await GetFromJsonAsync<CompraCafeResumenDto[]>(
            client,
            $"/api/v1/compras/compras?fechaDesde={Today:yyyy-MM-dd}&fechaHasta={Today:yyyy-MM-dd}");
        Assert.Equal(3, byFecha.Length);

        var compraLavadoA2Numero = byFecha
            .Single(x => x.CompraCafeId == compraLavadoA2)
            .NumeroCompra;

        var byCaficultor = await GetFromJsonAsync<CompraCafeResumenDto[]>(
            client,
            $"/api/v1/compras/compras?caficultorId={caficultorA}");
        Assert.Equal(2, byCaficultor.Length);

        var byTipo = await GetFromJsonAsync<CompraCafeResumenDto[]>(
            client,
            $"/api/v1/compras/compras?tipoCompraCafeId={tipoSeco}");
        var seco = Assert.Single(byTipo);
        Assert.Equal(compraSecoB, seco.CompraCafeId);
        Assert.Equal(250m, seco.PesoInicialKg);
        Assert.Equal(250m, seco.PesoFinalKg);

        var lavadoCompletado = Assert.Single(byFecha, x => x.CompraCafeId == compraLavadoA);
        Assert.Equal(250m, lavadoCompletado.PesoInicialKg);
        Assert.Equal(200m, lavadoCompletado.PesoFinalKg);

        var lavadoPendiente = Assert.Single(byFecha, x => x.CompraCafeId == compraLavadoA2);
        Assert.Equal(250m, lavadoPendiente.PesoInicialKg);
        Assert.Equal(250m, lavadoPendiente.PesoFinalKg);

        var byNumero = await GetFromJsonAsync<CompraCafeResumenDto[]>(
            client,
            $"/api/v1/compras/compras?numeroCompra={compraLavadoA2Numero}");
        var porNumero = Assert.Single(byNumero);
        Assert.Equal(compraLavadoA2, porNumero.CompraCafeId);
    }

    [Fact]
    public async Task GetInventario_FiltroEstado_DerivaEstadoOperativo()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(
            factory,
            "compras-filtro-estado-derivado@test.local");

        var caficultorId = await CreateCaficultorAsync(
            client,
            "555",
            "Caficultor Estado Derivado");
        var tipoLavado = await CreateTipoAsync(
            client,
            "LAVADO",
            "Café lavado",
            requiereSecado: true);
        var tipoSeco = await CreateTipoAsync(
            client,
            "SECO",
            "Café seco",
            requiereSecado: false);

        var completa = await CreateCompraAsync(client, caficultorId, tipoLavado);
        var incompleta = await CreateCompraAsync(client, caficultorId, tipoLavado);
        var sinSecado = await CreateCompraAsync(client, caficultorId, tipoLavado);
        var seco = await CreateCompraAsync(client, caficultorId, tipoSeco);

        var secadoCompleto = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{completa}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 200m,
                completo = true,
            });
        Assert.Equal(HttpStatusCode.Created, secadoCompleto.StatusCode);

        var secadoParcial = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{incompleta}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 100m,
                completo = false,
            });
        Assert.Equal(HttpStatusCode.Created, secadoParcial.StatusCode);

        var disponibles = await GetFromJsonAsync<InventarioCompraCafeResumenDto[]>(
            client,
            $"/api/v1/compras/inventario?estado={(int)EstadoInventarioCompraCafe.Disponible}");
        Assert.Equal(2, disponibles.Length);
        Assert.Contains(disponibles, x => x.CompraCafeId == completa);
        Assert.Contains(disponibles, x => x.CompraCafeId == seco);
        Assert.All(
            disponibles,
            x => Assert.Equal(EstadoInventarioCompraCafe.Disponible, x.Estado));

        var enSecado = await GetFromJsonAsync<InventarioCompraCafeResumenDto[]>(
            client,
            $"/api/v1/compras/inventario?estado={(int)EstadoInventarioCompraCafe.EnSecado}");
        Assert.Equal(incompleta, Assert.Single(enSecado).CompraCafeId);

        var pendientes = await GetFromJsonAsync<InventarioCompraCafeResumenDto[]>(
            client,
            $"/api/v1/compras/inventario?estado={(int)EstadoInventarioCompraCafe.PendienteSecado}");
        Assert.Equal(sinSecado, Assert.Single(pendientes).CompraCafeId);

        var estadoInvalido = await GetFromJsonAsync<InventarioCompraCafeResumenDto[]>(
            client,
            "/api/v1/compras/inventario?estado=99");
        Assert.Empty(estadoInvalido);
    }

    [Fact]
    public async Task GetCompras_ReturnsAscendingByFechaCompraThenNumero()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-orden@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "333", "Caficultor Orden");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);

        // Se crean en orden no cronológico para comprobar que el orden lo define la API.
        var compraReciente = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-1));
        var compraAntigua = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-3));
        var compraIntermedia = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-2));
        var compraAntigua2 = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-3));

        var list = await GetFromJsonAsync<CompraCafeResumenDto[]>(
            client,
            "/api/v1/compras/compras");

        Assert.Equal(
            new[] { compraAntigua, compraAntigua2, compraIntermedia, compraReciente },
            list.Select(x => x.CompraCafeId));
        Assert.Equal(Today.AddDays(-3), list[0].FechaCompra.Date);
        Assert.True(list[0].NumeroCompra < list[1].NumeroCompra);
    }

    [Fact]
    public async Task GetInventario_ReturnsAscendingByFechaCompraThenNumero()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(
            factory,
            "compras-inventario-orden@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "444", "Caficultor Inventario");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);

        var compraReciente = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-1));
        var compraAntigua = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-3));
        var compraIntermedia = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-2));
        var compraAntigua2 = await CreateCompraAsync(
            client, caficultorId, tipoId, fechaCompra: Today.AddDays(-3));

        var list = await GetFromJsonAsync<InventarioCompraCafeResumenDto[]>(
            client,
            "/api/v1/compras/inventario");

        Assert.Equal(
            new[] { compraAntigua, compraAntigua2, compraIntermedia, compraReciente },
            list.Select(x => x.CompraCafeId));
        Assert.Equal(Today.AddDays(-3), list[0].FechaCompra.Date);
        Assert.True(list[0].NumeroCompra < list[1].NumeroCompra);
    }

    [Fact]
    public async Task RegistrarSecado_ReturnsCreatedWithReductionAndFrozenPayment()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-secado@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "700123456", "Luis Ramírez");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-3),
                pesoFinalKg = 200m,
                fechaPesajeFinal = Today.AddDays(-1),
                completo = true,
                observacion = "Secado de prueba",
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(detail);
        Assert.Equal(
            EstadoInventarioCompraCafe.Disponible,
            detail!.Inventario!.Estado);
        Assert.Equal(250m, detail.PesoInicialKg);
        Assert.Equal(200m, detail.PesoFinalKg);
        var secado = Assert.Single(detail.Secados);
        Assert.True(secado.Completo);
        Assert.Equal(200m, secado.PesoFinalKg);
        Assert.Equal(50m, secado.ReduccionKg);
        Assert.Equal(20m, secado.ReduccionPorcentaje);
        Assert.Equal(200m, detail.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detail.Inventario.PesoPendienteSecadoKg);
        Assert.Equal(2_000_000m, detail.ValorBase);
        Assert.Equal(2_000_000m, detail.TotalPagar);
        Assert.Contains(detail.Eventos, x => x.TipoEvento == TipoEventoCompraCafe.SecadoRegistrado);

        var persisted = await GetFromJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{compraId}");
        Assert.Equal(
            EstadoInventarioCompraCafe.Disponible,
            persisted.Inventario!.Estado);
        Assert.Equal(20m, persisted.Secados.Single().ReduccionPorcentaje);
        Assert.Equal(2_000_000m, persisted.TotalPagar);
    }

    [Fact]
    public async Task ActualizarSecado_ParcialYCompletar_BloqueaCambios()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-secado-editable@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "710123456", "Marta Editable");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var creado = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-4),
                pesoFinalKg = 90m,
                fechaPesajeFinal = Today.AddDays(-2),
                completo = false,
                observacion = "Primer corte",
            });
        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        var parcial = await creado.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(parcial);
        Assert.False(parcial!.Secados.Single().Completo);
        Assert.Equal(90m, parcial.Inventario!.PesoDisponibleKg);
        Assert.Equal(160m, parcial.Inventario.PesoPendienteSecadoKg);

        var actualizadoResponse = await client.PutAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-3),
                pesoFinalKg = 120m,
                fechaPesajeFinal = Today.AddDays(-1),
                completo = false,
                observacion = "Segundo corte",
            });
        Assert.Equal(HttpStatusCode.NoContent, actualizadoResponse.StatusCode);
        var actualizado = await GetFromJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{compraId}");
        Assert.False(actualizado.Secados.Single().Completo);
        Assert.Equal(120m, actualizado.Secados.Single().PesoFinalKg);
        Assert.Equal(120m, actualizado.Inventario!.PesoDisponibleKg);
        Assert.Equal(130m, actualizado.Inventario.PesoPendienteSecadoKg);
        Assert.Single(
            actualizado.MovimientosInventario,
            x => x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.EntradaSecado &&
                 x.PesoKg == 120m);

        var completadoResponse = await client.PutAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-3),
                pesoFinalKg = 200m,
                fechaPesajeFinal = Today,
                completo = true,
                observacion = "Secado terminado",
            });
        Assert.Equal(HttpStatusCode.NoContent, completadoResponse.StatusCode);
        var completado = await GetFromJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{compraId}");
        Assert.Equal(
            EstadoInventarioCompraCafe.Disponible,
            completado.Inventario!.Estado);
        Assert.True(completado.Secados.Single().Completo);
        Assert.Equal(0m, completado.Inventario!.PesoPendienteSecadoKg);
        Assert.Equal(200m, completado.Inventario.PesoDisponibleKg);

        var bloqueado = await client.PutAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-3),
                pesoFinalKg = 150m,
                fechaPesajeFinal = Today,
                completo = false,
            });
        await AssertValidationProblemAsync(
            bloqueado,
            nameof(SecadoCompraCafe.Completo));
    }

    [Fact]
    public async Task RegistrarSecado_SegundoRegistro_ReturnsBadRequest()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-secado-unico@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "720123456", "Nicolás Único");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var primero = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 90m,
                fechaPesajeFinal = Today.AddDays(-1),
                completo = false,
            });
        Assert.Equal(HttpStatusCode.Created, primero.StatusCode);

        var segundo = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 100m,
                fechaPesajeFinal = Today.AddDays(-1),
                completo = false,
            });
        await AssertValidationProblemAsync(segundo, nameof(SecadoCompraCafe));
    }

    [Fact]
    public async Task RegistrarSecado_EnTipoSeco_ReturnsBadRequest()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-secado-seco@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "600123456", "Sofía Torres");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-1),
                pesoFinalKg = 200m,
                fechaPesajeFinal = Today,
                completo = true,
            });

        await AssertValidationProblemAsync(response, nameof(CompraCafe.RequiereSecadoAplicado));
    }

    public static IEnumerable<object?[]> PreciosCargaInvalidos =>
    [
        [null],
        [0m],
        [-1m],
        [1000.123m],
    ];

    [Theory]
    [MemberData(nameof(PreciosCargaInvalidos))]
    public async Task CreateCompra_ConPrecioCargaInvalido_ReturnsValidationProblem(
        decimal? precioCarga)
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-precio-invalido@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "500123456", "Carlos Ruiz");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);

        var response = await PostCompraAsync(
            client,
            caficultorId,
            tipoId,
            precioCarga: precioCarga);

        await AssertValidationProblemAsync(
            response,
            nameof(CreateCompraCafeRequest.PrecioCarga));
    }

    [Fact]
    public async Task CreateCompra_WithoutPermission_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "compras-sin-permiso@test.local",
            (Permissions.Modulos.ComprasCaficultores, Permissions.Actions.Ver));
        using var client = await factory.CreateAuthenticatedClientAsync("compras-sin-permiso@test.local");

        var response = await client.PostAsJsonAsync("/api/v1/compras/compras", new
        {
            caficultorId = 1,
            tipoCompraCafeId = 1,
            pesoInicialKg = 250m,
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ComprasEndpoints_WithoutAuthentication_ReturnsUnauthorized()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = factory.CreateClient();

        var list = await client.GetAsync("/api/v1/compras/compras");
        var create = await client.PostAsJsonAsync("/api/v1/compras/compras", new
        {
            caficultorId = 1,
            tipoCompraCafeId = 1,
            pesoInicialKg = 250m,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
    }

    [Fact]
    public async Task PreciosEndpoints_NoLongerExist()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-sin-precios@test.local");

        var listado = await client.GetAsync("/api/v1/compras/precios");
        var vigente = await client.GetAsync(
            $"/api/v1/compras/precios/vigente?fecha={Today:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.NotFound, listado.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, vigente.StatusCode);
    }

    [Fact]
    public async Task IncentivosEndpoints_NoLongerExist()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-sin-incentivos@test.local");

        var listado = await client.GetAsync("/api/v1/compras/incentivos");
        var crear = await client.PostAsJsonAsync("/api/v1/compras/incentivos", new
        {
            codigo = "PCT10",
            nombre = "Bono del 10%",
            modalidad = (int)ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
            valor = 10m,
        });

        Assert.Equal(HttpStatusCode.NotFound, listado.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, crear.StatusCode);
    }

    [Fact]
    public async Task InventarioEndpoints_ReturnsSaldoYMovimientos()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-inventario@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "900123456", "Elena Inventario");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId, pesoInicialKg: 250m);

        var list = await GetFromJsonAsync<InventarioCompraCafeResumenDto[]>(
            client,
            "/api/v1/compras/inventario");
        var item = Assert.Single(list);
        Assert.Equal(compraId, item.CompraCafeId);
        Assert.Equal(250m, item.PesoInicialKg);
        Assert.Equal(250m, item.PesoDisponibleKg);
        Assert.Equal(EstadoInventarioCompraCafe.Disponible, item.Estado);

        var detail = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compraId}");
        Assert.Equal(250m, detail.Inventario.PesoDisponibleKg);
        Assert.Single(detail.Movimientos);

        var movimientos = await GetFromJsonAsync<MovimientoInventarioCompraCafeDto[]>(
            client,
            $"/api/v1/compras/inventario/{compraId}/movimientos");
        Assert.Equal(
            TipoMovimientoInventarioCompraCafe.EntradaCompra,
            Assert.Single(movimientos).TipoMovimiento);
    }

    [Fact]
    public async Task InventarioCompra_ConsumosYReversion_ActualizanEstadoOperativo()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var permissions = AllComprasPermissions
            .Concat(
            [
                (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
                (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
                (Permissions.Modulos.InventarioLotes, Permissions.Actions.Eliminar),
            ])
            .ToArray();
        await factory.SeedUserWithPermissionsAsync(
            "compras-estado-consumo@test.local",
            permissions);
        using var client = await factory.CreateAuthenticatedClientAsync(
            "compras-estado-consumo@test.local");

        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var inicial = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compra.CompraCafeId}");
        Assert.Equal(
            EstadoInventarioCompraCafe.Disponible,
            inicial.Inventario.Estado);

        async Task<int> ConsumirEnLoteAsync(decimal pesoKg)
        {
            var response = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
            {
                codigoLote = $"LOTE-ESTADO-{Guid.NewGuid():N}"[..32],
                fechaProduccion = DateTime.UtcNow.AddDays(-1),
                observacion = "Consumo de prueba",
                tipoTuesteCafeId = compra.TipoTuesteCafeId,
                consumos = new[]
                {
                    new { compraCafeId = compra.CompraCafeId, pesoKg },
                },
                ingresos = new[]
                {
                    new
                    {
                        presentacionCafeId = catalogs.Presentacion250Id,
                        tipoCafeId = catalogs.TipoGranoId,
                        cantidadPaquetes = 1,
                    },
                },
            });
            var errorBody = response.IsSuccessStatusCode
                ? string.Empty
                : await response.Content.ReadAsStringAsync();
            Assert.True(
                response.StatusCode == HttpStatusCode.Created,
                $"Crear lote falló ({response.StatusCode}): {errorBody}");
            var body = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>();
            return body!["loteCafeId"];
        }

        var loteParcial = await ConsumirEnLoteAsync(30m);
        var parcial = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compra.CompraCafeId}");
        Assert.Equal(
            EstadoInventarioCompraCafe.ParcialmenteUtilizada,
            parcial.Inventario.Estado);

        var loteTotal = await ConsumirEnLoteAsync(70m);
        var agotada = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compra.CompraCafeId}");
        Assert.Equal(EstadoInventarioCompraCafe.Agotada, agotada.Inventario.Estado);

        var deleteTotal = await client.DeleteAsync(
            $"/api/v1/inventario/lotes/{loteTotal}");
        Assert.Equal(HttpStatusCode.NoContent, deleteTotal.StatusCode);
        var trasReversaTotal = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compra.CompraCafeId}");
        Assert.Equal(
            EstadoInventarioCompraCafe.ParcialmenteUtilizada,
            trasReversaTotal.Inventario.Estado);

        var deleteParcial = await client.DeleteAsync(
            $"/api/v1/inventario/lotes/{loteParcial}");
        Assert.Equal(HttpStatusCode.NoContent, deleteParcial.StatusCode);
        var restaurada = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compra.CompraCafeId}");
        Assert.Equal(
            EstadoInventarioCompraCafe.Disponible,
            restaurada.Inventario.Estado);
    }

    [Fact]
    public async Task InventarioCompra_EnSecadoConConsumo_ConservaEstadoEnSecadoHastaCompletar()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var permissions = AllComprasPermissions
            .Concat(
            [
                (Permissions.Modulos.InventarioLotes, Permissions.Actions.Ver),
                (Permissions.Modulos.InventarioLotes, Permissions.Actions.Crear),
            ])
            .ToArray();
        await factory.SeedUserWithPermissionsAsync(
            "compras-en-secado-consumo@test.local",
            permissions);
        using var client = await factory.CreateAuthenticatedClientAsync(
            "compras-en-secado-consumo@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();

        var caficultorId = await CreateCaficultorAsync(
            client,
            "900777888",
            "Caficultor Secado Consumo");
        var tipoLavado = await CreateTipoAsync(
            client,
            "LAVADO",
            "Café lavado",
            requiereSecado: true);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoLavado);

        var secadoParcial = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 100m,
                completo = false,
            });
        Assert.Equal(HttpStatusCode.Created, secadoParcial.StatusCode);

        var lote = await client.PostAsJsonAsync("/api/v1/inventario/lotes", new
        {
            codigoLote = $"LOTE-ENSECADO-{Guid.NewGuid():N}"[..32],
            fechaProduccion = DateTime.UtcNow.AddDays(-1),
            observacion = "Consumo durante secado parcial",
            tipoTuesteCafeId = catalogs.TipoTuesteCafeId,
            consumos = new[]
            {
                new { compraCafeId = compraId, pesoKg = 40m },
            },
            ingresos = new[]
            {
                new
                {
                    presentacionCafeId = catalogs.Presentacion250Id,
                    tipoCafeId = catalogs.TipoGranoId,
                    cantidadPaquetes = 1,
                },
            },
        });
        var loteError = lote.IsSuccessStatusCode
            ? string.Empty
            : await lote.Content.ReadAsStringAsync();
        Assert.True(
            lote.StatusCode == HttpStatusCode.Created,
            $"Crear lote falló ({lote.StatusCode}): {loteError}");

        var duranteSecado = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compraId}");
        Assert.Equal(EstadoInventarioCompraCafe.EnSecado, duranteSecado.Inventario.Estado);
        Assert.Equal(60m, duranteSecado.Inventario.PesoDisponibleKg);
        Assert.Equal(40m, duranteSecado.Inventario.PesoConsumidoKg);

        var completar = await client.PutAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 200m,
                completo = true,
            });
        Assert.Equal(HttpStatusCode.NoContent, completar.StatusCode);

        var trasCompletar = await GetFromJsonAsync<InventarioCompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/inventario/{compraId}");
        Assert.Equal(
            EstadoInventarioCompraCafe.ParcialmenteUtilizada,
            trasCompletar.Inventario.Estado);
        Assert.Equal(160m, trasCompletar.Inventario.PesoDisponibleKg);
        Assert.Equal(40m, trasCompletar.Inventario.PesoConsumidoKg);
    }

    [Fact]
    public async Task ConsultaConSoloComprasVer_PermiteComprasEInventarioYMovimientos()
    {
        await using var factory = new ProyectoCafeApiFactory();
        int compraId;
        using (var setup = await CreateComprasClientAsync(factory, "compras-consulta-setup@test.local"))
        {
            var caficultorId = await CreateCaficultorAsync(setup, "460123456", "Rosa Consulta");
            var tipoId = await CreateTipoAsync(setup, "SECO", "Caf� seco", requiereSecado: false);
            compraId = await CreateCompraAsync(setup, caficultorId, tipoId);
        }

        await factory.SeedUserWithPermissionsAsync(
            "compras-solo-ver@test.local",
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver));
        using var viewer = await factory.CreateAuthenticatedClientAsync("compras-solo-ver@test.local");

        var compras = await viewer.GetAsync("/api/v1/compras/compras");
        Assert.Equal(HttpStatusCode.OK, compras.StatusCode);

        var detalleCompra = await viewer.GetAsync($"/api/v1/compras/compras/{compraId}");
        Assert.Equal(HttpStatusCode.OK, detalleCompra.StatusCode);

        var inventario = await viewer.GetAsync("/api/v1/compras/inventario");
        Assert.Equal(HttpStatusCode.OK, inventario.StatusCode);

        var detalleInventario = await viewer.GetAsync($"/api/v1/compras/inventario/{compraId}");
        Assert.Equal(HttpStatusCode.OK, detalleInventario.StatusCode);

        var movimientos = await viewer.GetAsync(
            $"/api/v1/compras/inventario/{compraId}/movimientos");
        Assert.Equal(HttpStatusCode.OK, movimientos.StatusCode);
    }

    [Fact]
    public async Task ConsultaConSoloComprasInventarioVer_YaNoPermiteConsultar()
    {
        await using var factory = new ProyectoCafeApiFactory();
        int compraId;
        using (var setup = await CreateComprasClientAsync(factory, "compras-retirada-setup@test.local"))
        {
            var caficultorId = await CreateCaficultorAsync(setup, "470123456", "Rosa Retirada");
            var tipoId = await CreateTipoAsync(setup, "SECO", "Caf� seco", requiereSecado: false);
            compraId = await CreateCompraAsync(setup, caficultorId, tipoId);
        }

        await factory.SeedUserWithPermissionsAsync(
            "compras-inventario-ver@test.local",
            (Permissions.Modulos.ComprasInventario, Permissions.Actions.Ver));
        using var viewer = await factory.CreateAuthenticatedClientAsync("compras-inventario-ver@test.local");

        var endpoints = new[]
        {
            "/api/v1/compras/compras",
            $"/api/v1/compras/compras/{compraId}",
            "/api/v1/compras/inventario",
            $"/api/v1/compras/inventario/{compraId}",
            $"/api/v1/compras/inventario/{compraId}/movimientos",
        };

        foreach (var endpoint in endpoints)
        {
            var response = await viewer.GetAsync(endpoint);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Fact]
    public async Task ConsultaConSoloComprasInventarioCrear_YaNoPermiteConsultar()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var compra = await factory.SeedCompraCafeConSaldoAsync();

        await factory.SeedUserWithPermissionsAsync(
            "compras-inventario-crear@test.local",
            (Permissions.Modulos.ComprasInventario, Permissions.Actions.Crear));
        using var client = await factory.CreateAuthenticatedClientAsync("compras-inventario-crear@test.local");

        var endpoints = new[]
        {
            "/api/v1/compras/compras",
            $"/api/v1/compras/compras/{compra.CompraCafeId}",
            "/api/v1/compras/inventario",
            $"/api/v1/compras/inventario/{compra.CompraCafeId}",
            $"/api/v1/compras/inventario/{compra.CompraCafeId}/movimientos",
        };

        foreach (var endpoint in endpoints)
        {
            var response = await client.GetAsync(endpoint);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Fact]
    public async Task CreateCompra_ConSoloPermisoCrear_SiguePermitido()
    {
        await using var factory = new ProyectoCafeApiFactory();
        int caficultorId;
        int tipoId;
        int variedadId;
        using (var setup = await CreateComprasClientAsync(factory, "compras-crear-solo-setup@test.local"))
        {
            caficultorId = await CreateCaficultorAsync(setup, "480123456", "Rosa Crear");
            tipoId = await CreateTipoAsync(setup, "SECO", "Caf� seco", requiereSecado: false);
            variedadId = await GetOrCreateVariedadAsync(setup);
        }

        await factory.SeedUserWithPermissionsAsync(
            "compras-solo-crear@test.local",
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Crear));
        using var creator = await factory.CreateAuthenticatedClientAsync("compras-solo-crear@test.local");

        var response = await creator.PostAsJsonAsync("/api/v1/compras/compras", new
        {
            caficultorId,
            fechaCompra = Today,
            tipoCompraCafeId = tipoId,
            variedadCafeId = variedadId,
            pesoInicialKg = 250m,
            precioCarga = 1_000_000m,
            observacion = "Compra de prueba",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCompra_ConSoloPermisoEliminar_SiguePermitido()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var compra = await factory.SeedCompraCafeConSaldoAsync();

        await factory.SeedUserWithPermissionsAsync(
            "compras-solo-eliminar@test.local",
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Eliminar));
        using var eliminator = await factory.CreateAuthenticatedClientAsync("compras-solo-eliminar@test.local");

        var response = await eliminator.DeleteAsync(
            $"/api/v1/compras/compras/{compra.CompraCafeId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task RegistrarSecado_ConservaSuPermisoEspecifico()
    {
        await using var factory = new ProyectoCafeApiFactory();
        int compraId;
        using (var setup = await CreateComprasClientAsync(factory, "compras-secado-setup@test.local"))
        {
            var caficultorId = await CreateCaficultorAsync(setup, "490123456", "Rosa Secado");
            var tipoId = await CreateTipoAsync(setup, "LAVADO", "Caf� lavado", requiereSecado: true);
            compraId = await CreateCompraAsync(setup, caficultorId, tipoId);
        }

        await factory.SeedUserWithPermissionsAsync(
            "compras-secado-sin-permiso@test.local",
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver));
        using var viewer = await factory.CreateAuthenticatedClientAsync(
            "compras-secado-sin-permiso@test.local");
        var forbidden = await viewer.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 200m,
                completo = true,
            });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "compras-secado-crear@test.local",
            (Permissions.Modulos.ComprasSecado, Permissions.Actions.Crear));
        using var secador = await factory.CreateAuthenticatedClientAsync("compras-secado-crear@test.local");
        var allowed = await secador.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 200m,
                completo = true,
            });
        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
    }

    [Fact]
    public async Task DeleteCompra_ElegibleEliminaCascadaYReutilizaNumero()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-eliminar@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "940123456", "Elena Eliminar");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var detail = await GetFromJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{compraId}");
        Assert.True(detail.PuedeEliminarse);
        Assert.Null(detail.MotivoBloqueoEliminacion);

        var response = await client.DeleteAsync($"/api/v1/compras/compras/{compraId}");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var notFound = await client.GetAsync($"/api/v1/compras/compras/{compraId}");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

        var inventario = await GetFromJsonAsync<InventarioCompraCafeResumenDto[]>(
            client,
            "/api/v1/compras/inventario");
        Assert.Empty(inventario);

        var nextResponse = await PostCompraAsync(client, caficultorId, tipoId);
        Assert.Equal(HttpStatusCode.Created, nextResponse.StatusCode);
        var next = await nextResponse.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(next);
        Assert.Equal(1, next!.NumeroCompra);
    }

    [Fact]
    public async Task DeleteCompra_ConSecadoSinLote_EliminaEnCascada()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-eliminar-secado@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "950123456", "Mateo Secado");
        var tipoId = await CreateTipoAsync(client, "LAVADO", "Café lavado", requiereSecado: true);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var secado = await client.PostAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}/secado",
            new
            {
                fechaRecoleccion = Today.AddDays(-2),
                pesoFinalKg = 90m,
                completo = false,
            });
        Assert.Equal(HttpStatusCode.Created, secado.StatusCode);

        var detail = await GetFromJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{compraId}");
        Assert.True(detail.PuedeEliminarse);
        Assert.Null(detail.MotivoBloqueoEliminacion);

        var delete = await client.DeleteAsync($"/api/v1/compras/compras/{compraId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var persisted = await client.GetAsync($"/api/v1/compras/compras/{compraId}");
        Assert.Equal(HttpStatusCode.NotFound, persisted.StatusCode);
    }

    [Fact]
    public async Task UpdateCompra_ConPermisoEditar_ActualizaYDevuelveNoContent()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-editar@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "960123456", "Lucía Editar");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var response = await client.PutAsJsonAsync(
            $"/api/v1/compras/compras/{compraId}",
            new
            {
                caficultorId,
                fechaCompra = Today.AddDays(-1),
                tipoCompraCafeId = tipoId,
                variedadCafeId = await GetOrCreateVariedadAsync(client),
                pesoInicialKg = 300m,
                precioCarga = 500_000m,
                incentivo = new
                {
                    modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                    valor = 100m,
                },
                observacion = "Actualizada por endpoint",
            });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var detail = await GetFromJsonAsync<CompraCafeDetalleDto>(
            client,
            $"/api/v1/compras/compras/{compraId}");
        Assert.Equal(300m, detail.PesoInicialKg);
        Assert.Equal(1_200_000m, detail.ValorBase);
        Assert.Equal(30_000m, detail.ValorIncentivos);
        Assert.Equal(1_230_000m, detail.TotalPagar);
        Assert.Equal("Actualizada por endpoint", detail.Observacion);
        Assert.Equal(300m, detail.Inventario!.PesoDisponibleKg);
        Assert.True(detail.PuedeEditarse);
        Assert.Contains(detail.Eventos, x => x.TipoEvento == TipoEventoCompraCafe.Edicion);
    }

    [Fact]
    public async Task UpdateCompra_SinPermisoEditar_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "compras-sin-editar@test.local",
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver),
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Crear));
        using var client = await factory.CreateAuthenticatedClientAsync("compras-sin-editar@test.local");

        var response = await client.PutAsJsonAsync(
            "/api/v1/compras/compras/1",
            new
            {
                caficultorId = 1,
                fechaCompra = Today,
                tipoCompraCafeId = 1,
                variedadCafeId = 1,
                pesoInicialKg = 100m,
                precioCarga = 1_000m,
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCompra_SinPermisoEliminar_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        await factory.SeedUserWithPermissionsAsync(
            "compras-sin-eliminar@test.local",
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver),
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Crear));
        using var client = await factory.CreateAuthenticatedClientAsync("compras-sin-eliminar@test.local");

        var response = await client.DeleteAsync("/api/v1/compras/compras/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AjustarInventario_ConPermisoEditar_DevuelveDetalleActualizado()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-ajuste@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "970123456", "Camila Ajuste");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId, pesoInicialKg: 250m);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/compras/inventario/{compraId}/ajustes",
            new
            {
                pesoDisponibleObjetivoKg = 300m,
                observacion = "Conteo físico de inventario",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(detail);
        Assert.Equal(300m, detail!.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detail.Inventario.PesoConsumidoKg);
        var ajuste = Assert.Single(
            detail.MovimientosInventario,
            x => x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.AjustePositivo);
        Assert.Equal(50m, ajuste.PesoKg);
        Assert.Equal("Conteo físico de inventario", ajuste.Observacion);
        Assert.Equal($"AJUSTE-{detail.NumeroCompra}", ajuste.Referencia);
        Assert.NotNull(ajuste.UsuarioId);

        var segundo = await client.PostAsJsonAsync(
            $"/api/v1/compras/inventario/{compraId}/ajustes",
            new
            {
                pesoDisponibleObjetivoKg = 280m,
                observacion = "Corrección de conteo",
            });
        Assert.Equal(HttpStatusCode.OK, segundo.StatusCode);
        var updated = await segundo.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.Equal(280m, updated!.Inventario!.PesoDisponibleKg);
        Assert.Contains(
            updated.MovimientosInventario,
            x => x.TipoMovimiento ==
                     TipoMovimientoInventarioCompraCafe.AjusteNegativo &&
                 x.PesoKg == 20m);
    }

    [Fact]
    public async Task AjustarInventario_SinObservacion_ReturnsValidationProblem()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-ajuste-invalido@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "971123456", "Camila Inválida");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/compras/inventario/{compraId}/ajustes",
            new
            {
                pesoDisponibleObjetivoKg = 300m,
                observacion = "   ",
            });

        await AssertValidationProblemAsync(
            response,
            nameof(AjustarInventarioCompraCafeRequest.Observacion));
    }

    [Fact]
    public async Task AjustarInventario_SinPermisoEditar_ReturnsForbidden()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var compra = await factory.SeedCompraCafeConSaldoAsync();
        await factory.SeedUserWithPermissionsAsync(
            "compras-ajuste-sin-permiso@test.local",
            (Permissions.Modulos.ComprasCompras, Permissions.Actions.Ver),
            (Permissions.Modulos.ComprasInventario, Permissions.Actions.Crear));
        using var client = await factory.CreateAuthenticatedClientAsync(
            "compras-ajuste-sin-permiso@test.local");

        var response = await client.PostAsJsonAsync(
            $"/api/v1/compras/inventario/{compra.CompraCafeId}/ajustes",
            new
            {
                pesoDisponibleObjetivoKg = 500m,
                observacion = "Sin permiso de edición",
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AjustarInventario_ConLoteVigente_ReturnsValidationProblem()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-ajuste-lote@test.local");

        var caficultorId = await CreateCaficultorAsync(client, "972123456", "Camila Lote");
        var tipoId = await CreateTipoAsync(client, "SECO", "Café seco", requiereSecado: false);
        var compraId = await CreateCompraAsync(client, caficultorId, tipoId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
            var lote = new LoteCafeTerminado
            {
                CodigoLote = $"LOTE-AJUSTE-{Guid.NewGuid():N}"[..20],
                FechaProduccion = Today,
                Estado = EstadoLoteCafe.Activo,
                CreadoEn = DateTime.UtcNow,
            };
            db.LotesCafeTerminado.Add(lote);
            await db.SaveChangesAsync();
            db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = compraId,
                LoteCafeId = lote.LoteCafeId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
                PesoKg = 10m,
                FechaMovimiento = DateTime.UtcNow,
                CreadoEn = DateTime.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        var response = await client.PostAsJsonAsync(
            $"/api/v1/compras/inventario/{compraId}/ajustes",
            new
            {
                pesoDisponibleObjetivoKg = 300m,
                observacion = "Ajuste con lote vigente",
            });

        await AssertValidationProblemAsync(response, "Compra");
    }

    [Fact]
    public async Task AjustarInventario_Inexistente_ReturnsNotFound()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-ajuste-inexistente@test.local");

        var response = await client.PostAsJsonAsync(
            "/api/v1/compras/inventario/999/ajustes",
            new
            {
                pesoDisponibleObjetivoKg = 10m,
                observacion = "Compra inexistente",
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCompra_Inexistente_ReturnsNotFound()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateComprasClientAsync(factory, "compras-eliminar-inexistente@test.local");

        var response = await client.DeleteAsync("/api/v1/compras/compras/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<HttpClient> CreateComprasClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, AllComprasPermissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<int> CreateCaficultorAsync(
        HttpClient client,
        string numeroIdentificacion,
        string nombre)
    {
        var response = await client.PostAsJsonAsync("/api/v1/compras/caficultores", new
        {
            tipoIdentificacion = "CC",
            numeroIdentificacion,
            nombre,
            telefono = "3001234567",
            vereda = "La Esperanza",
            finca = "El Mirador",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>();
        Assert.NotNull(body);
        return body!.CaficultorId;
    }

    private static async Task<int> CreateTipoAsync(
        HttpClient client,
        string codigo,
        string nombre,
        bool requiereSecado,
        decimal porcentajePrecioCarga = 100m)
    {
        var response = await client.PostAsJsonAsync("/api/v1/compras/tipos-compra", new
        {
            codigo,
            nombre,
            requiereSecado,
            porcentajePrecioCarga,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>();
        Assert.NotNull(body);
        return body!.TipoCompraCafeId;
    }

    private static async Task<HttpResponseMessage> PostCompraAsync(
        HttpClient client,
        int caficultorId,
        int tipoCompraCafeId,
        decimal pesoInicialKg = 250m,
        decimal? precioCarga = 1_000_000m,
        CreateCompraCafeIncentivoRequest? incentivo = null,
        DateTime? fechaCompra = null)
    {
        var variedadCafeId = await GetOrCreateVariedadAsync(client);

        return await client.PostAsJsonAsync("/api/v1/compras/compras", new
        {
            caficultorId,
            fechaCompra = fechaCompra ?? Today,
            tipoCompraCafeId,
            variedadCafeId,
            pesoInicialKg,
            precioCarga,
            incentivo,
            observacion = "Compra de prueba",
        });
    }

    private static async Task<int> GetOrCreateVariedadAsync(HttpClient client)
    {
        var list = await client.GetFromJsonAsync<VariedadCafeDto[]>("/api/v1/compras/variedades");
        if (list is { Length: > 0 })
        {
            return list[0].VariedadCafeId;
        }

        var response = await client.PostAsJsonAsync("/api/v1/compras/variedades", new
        {
            codigo = "CASTILLO",
            nombre = "Castillo",
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<IdResponse>();
        return body!.VariedadCafeId;
    }

    private static async Task<int> CreateCompraAsync(
        HttpClient client,
        int caficultorId,
        int tipoCompraCafeId,
        decimal pesoInicialKg = 250m,
        CreateCompraCafeIncentivoRequest? incentivo = null,
        decimal? precioCarga = 1_000_000m,
        DateTime? fechaCompra = null)
    {
        var response = await PostCompraAsync(
            client,
            caficultorId,
            tipoCompraCafeId,
            pesoInicialKg,
            precioCarga,
            incentivo,
            fechaCompra);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CompraCafeDetalleDto>();
        Assert.NotNull(body);
        return body!.CompraCafeId;
    }

    private static async Task<T> GetFromJsonAsync<T>(HttpClient client, string url)
    {
        var value = await client.GetFromJsonAsync<T>(url);
        Assert.NotNull(value);
        return value!;
    }

    private static async Task AssertValidationProblemAsync(
        HttpResponseMessage response,
        string expectedErrorKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedErrorKey),
            $"Se esperaba el error '{expectedErrorKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");
    }

    private sealed class IdResponse
    {
        public int CaficultorId { get; set; }
        public int TipoCompraCafeId { get; set; }
        public int VariedadCafeId { get; set; }
    }
}
