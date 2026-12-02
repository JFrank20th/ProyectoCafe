using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.API.Auth;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

public sealed class CostosLoteEndpointTests
{
    private static readonly (string Modulo, string Accion)[] AllCostosLotePermissions =
    [
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Crear),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar),
        (Permissions.Modulos.CostosLotes, Permissions.Actions.Eliminar),
    ];

    [Fact]
    public async Task CostosLote_CrudYContrato()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(
            factory,
            "costos-lote-crud@test.local",
            AllCostosLotePermissions);
        var escenario = await SeedEscenarioAsync(factory);

        var listado = await GetCostosAsync(client, escenario.Lote.Lote.LoteCafeId);
        Assert.Equal(escenario.Lote.Lote.LoteCafeId, listado.LoteCafeId);
        Assert.Equal("LOTE-ENDPOINT", listado.CodigoLote);
        Assert.False(listado.LoteTieneVentas);
        Assert.Equal(3, listado.Costos.Count);
        Assert.Contains(
            listado.Costos,
            x => x.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica);

        var create = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos",
            new
            {
                conceptoCostoId = escenario.Manual.ConceptoCostoId,
                tipoCosteo = (int)TipoCosteo.Real,
                monto = 1_000m,
                fechaCosto = "2026-11-15",
                proveedorNombre = "Servicios integrales",
                referenciaDocumento = "FAC-100",
                observacion = "Factura real",
            });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);
        var created = await create.Content.ReadFromJsonAsync<CostoLoteDto>();
        Assert.NotNull(created);
        Assert.Equal(TipoCosteo.Real, created!.TipoCosteo);
        Assert.Equal(OrigenCosto.Manual, created.OrigenCosto);
        Assert.Equal(1_000m, created.Monto);
        Assert.Equal("SERVICIO_MANUAL", created.ConceptoCodigoAplicado);
        Assert.Equal("Servicios integrales", created.ProveedorNombre);
        Assert.Equal("FAC-100", created.ReferenciaDocumento);
        Assert.Equal(1, created.UsuarioId);

        var update = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{created.CostoLoteId}",
            new
            {
                monto = 1_250m,
                observacion = "Monto corregido",
            });

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var despues = await GetCostosAsync(client, escenario.Lote.Lote.LoteCafeId);
        var updated = Assert.Single(
            despues.Costos,
            x => x.CostoLoteId == created.CostoLoteId);
        Assert.Equal(1_250m, updated.Monto);
        Assert.Equal("Monto corregido", updated.Observacion);

        var ajuste = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/ajustes",
            new
            {
                costoRelacionadoId = created.CostoLoteId,
                monto = -100m,
                motivo = "Descuento del proveedor",
                fechaCosto = "2026-11-16",
            });

        Assert.Equal(HttpStatusCode.Created, ajuste.StatusCode);
        var ajusteBody = await ajuste.Content.ReadFromJsonAsync<CostoLoteDto>();
        Assert.NotNull(ajusteBody);
        Assert.Equal(TipoCosteo.Ajuste, ajusteBody!.TipoCosteo);
        Assert.Equal(OrigenCosto.Ajuste, ajusteBody.OrigenCosto);
        Assert.Equal(created.CostoLoteId, ajusteBody.CostoRelacionadoId);
        Assert.Equal(-100m, ajusteBody.Monto);

        var delete = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{created.CostoLoteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var final = await GetCostosAsync(client, escenario.Lote.Lote.LoteCafeId);
        var anulado = Assert.Single(
            final.Costos,
            x => x.CostoLoteId == created.CostoLoteId);
        Assert.Equal(EstadoCosto.Anulado, anulado.EstadoCosto);
        Assert.Single(
            final.Costos,
            x => x.CostoLoteId == ajusteBody.CostoLoteId);
    }

    [Fact]
    public async Task Endpoints_RequierenPermisoCostosLotes()
    {
        await using var factory = new ProyectoCafeApiFactory();
        var escenario = await SeedEscenarioAsync(factory);

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-ver@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Ver));
        using var ver = await factory.CreateAuthenticatedClientAsync("costos-lote-ver@test.local");

        Assert.Equal(
            HttpStatusCode.OK,
            (await ver.GetAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await ver.PostAsJsonAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos",
                new { conceptoCostoId = escenario.Manual.ConceptoCostoId, monto = 10m })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await ver.PutAsJsonAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{escenario.CostoManualId}",
                new { monto = 10m })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await ver.DeleteAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{escenario.CostoManualId}")).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-crear@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Crear));
        using var crear = await factory.CreateAuthenticatedClientAsync("costos-lote-crear@test.local");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await crear.GetAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Created,
            (await crear.PostAsJsonAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos",
                new
                {
                    conceptoCostoId = escenario.Manual.ConceptoCostoId,
                    tipoCosteo = (int)TipoCosteo.Real,
                    monto = 10m,
                    fechaCosto = "2026-11-15",
                })).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-editar@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Editar));
        using var editar = await factory.CreateAuthenticatedClientAsync("costos-lote-editar@test.local");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await editar.PutAsJsonAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{escenario.CostoManualId}",
                new { monto = 20m })).StatusCode);

        await factory.SeedUserWithPermissionsAsync(
            "costos-lote-eliminar@test.local",
            (Permissions.Modulos.CostosLotes, Permissions.Actions.Eliminar));
        using var eliminar = await factory.CreateAuthenticatedClientAsync("costos-lote-eliminar@test.local");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await eliminar.DeleteAsync(
                $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{escenario.CostoManualId}")).StatusCode);
    }

    [Fact]
    public async Task ValidacionesYNoEncontrados()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(
            factory,
            "costos-lote-validaciones@test.local",
            AllCostosLotePermissions);
        var escenario = await SeedEscenarioAsync(factory);

        var inexistente = await client.GetAsync("/api/v1/costos/lotes/999999/costos");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);

        var loteInexistente = await client.PostAsJsonAsync(
            "/api/v1/costos/lotes/999999/costos",
            new
            {
                conceptoCostoId = escenario.Manual.ConceptoCostoId,
                monto = 100m,
            });
        Assert.Equal(HttpStatusCode.NotFound, loteInexistente.StatusCode);

        var sinConcepto = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos",
            new { monto = 100m });
        await AssertValidationAsync(
            sinConcepto,
            nameof(RegistrarCostoLoteRequest.ConceptoCostoId));

        var montoInvalido = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos",
            new
            {
                conceptoCostoId = escenario.Manual.ConceptoCostoId,
                monto = 100.001m,
            });
        await AssertValidationAsync(
            montoInvalido,
            nameof(RegistrarCostoLoteRequest.Monto));

        var montoNegativo = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos",
            new
            {
                conceptoCostoId = escenario.Manual.ConceptoCostoId,
                monto = -5m,
            });
        await AssertValidationAsync(
            montoNegativo,
            nameof(RegistrarCostoLoteRequest.Monto));

        var fechaFutura = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos",
            new
            {
                conceptoCostoId = escenario.Manual.ConceptoCostoId,
                monto = 100m,
                fechaCosto = DateTime.UtcNow.Date.AddDays(3),
            });
        await AssertValidationAsync(
            fechaFutura,
            nameof(RegistrarCostoLoteRequest.FechaCosto));

        var putInexistente = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/999999",
            new { monto = 10m });
        Assert.Equal(HttpStatusCode.NotFound, putInexistente.StatusCode);

        var deleteInexistente = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/999999");
        Assert.Equal(HttpStatusCode.NotFound, deleteInexistente.StatusCode);

        var deleteMateria = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{escenario.CostoMateriaPrimaId}");
        await AssertValidationAsync(deleteMateria, nameof(CostoLote.CostoLoteId));

        await SeedVentaAsync(factory, escenario.Lote);

        var updatePostVenta = await client.PutAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{escenario.CostoManualId}",
            new { monto = 500m });
        await AssertValidationAsync(updatePostVenta, nameof(CostoLote.CostoLoteId));

        var deletePostVenta = await client.DeleteAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/costos/{escenario.CostoManualId}");
        await AssertValidationAsync(deletePostVenta, nameof(CostoLote.CostoLoteId));

        var ajustePostVenta = await client.PostAsJsonAsync(
            $"/api/v1/costos/lotes/{escenario.Lote.Lote.LoteCafeId}/ajustes",
            new
            {
                costoRelacionadoId = escenario.CostoManualId,
                monto = 50m,
                motivo = "Ajuste posterior a la venta",
                fechaCosto = "2026-11-16",
            });
        Assert.Equal(HttpStatusCode.Created, ajustePostVenta.StatusCode);
    }

    private static async Task<Escenario> SeedEscenarioAsync(ProyectoCafeApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();

        await CostoLoteTestData.SeedParametrosAsync(db, new DateTime(2026, 1, 1));
        await CostoLoteTestData.SeedMateriaPrimaAsync(db);
        var manual = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "SERVICIO_MANUAL",
            BaseCalculoConcepto.Manual,
            categoria: CategoriaCosto.Servicio);
        var tostion = await CostoLoteTestData.SeedConceptoAsync(
            db,
            "MAQUILA_TOSTION",
            BaseCalculoConcepto.PorKgProducido,
            generaEstimado: true,
            categoria: CategoriaCosto.Maquila);
        await CostoLoteTestData.SeedTarifaAsync(db, tostion, 1_500m);

        var compra = await CostoLoteTestData.SeedCompraAsync(db, 100_000m, 100m);
        var presentacion = await CostoLoteTestData.SeedPresentacionAsync(db, "250G", 250);
        var tipo = await CostoLoteTestData.SeedTipoCafeAsync(db, "GRANO");
        var lote = await CostoLoteTestData.SeedLoteAsync(
            db,
            "LOTE-ENDPOINT",
            CostoLoteTestData.FechaProduccion,
            [new ConsumoCompraSeed(compra, 10m)],
            [new IngresoLoteSeed(presentacion, tipo, 10)]);

        var service = scope.ServiceProvider.GetRequiredService<CostoLoteService>();
        await service.GenerarCostosInicialesAsync(lote.Lote.LoteCafeId, default);

        var materia = await db.CostosLote.SingleAsync(
            x => x.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica);

        var creado = await service.RegistrarCostoAsync(
            lote.Lote.LoteCafeId,
            new RegistrarCostoLoteRequest
            {
                ConceptoCostoId = manual.ConceptoCostoId,
                TipoCosteo = TipoCosteo.Real,
                Monto = 1_000m,
                FechaCosto = CostoLoteTestData.FechaProduccion,
            },
            usuarioId: 1,
            default);

        if (!creado.IsSuccess)
        {
            throw new InvalidOperationException(
                string.Join("; ", creado.Errors.SelectMany(x => x.Value)));
        }

        return new Escenario(
            lote,
            manual,
            creado.Value!.CostoLoteId,
            materia.CostoLoteId);
    }

    private static async Task SeedVentaAsync(
        ProyectoCafeApiFactory factory,
        LoteSeedResult lote)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        await CostoLoteTestData.SeedVentaAsync(
            db,
            lote,
            lote.Existencias[0],
            cantidadPaquetes: 1,
            precioUnitario: 10_000m);
    }

    private static async Task<CostosLoteDto> GetCostosAsync(
        HttpClient client,
        int loteId)
    {
        var response = await client.GetAsync($"/api/v1/costos/lotes/{loteId}/costos");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<CostosLoteDto>();
        Assert.NotNull(dto);
        return dto!;
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email,
        IReadOnlyList<(string Modulo, string Accion)> permissions)
    {
        await factory.SeedUserWithPermissionsAsync(email, permissions.ToArray());
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task AssertValidationAsync(
        HttpResponseMessage response,
        string expectedKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(
            problem!.Errors.ContainsKey(expectedKey),
            $"Se esperaba el error '{expectedKey}'. Errores: {string.Join(", ", problem.Errors.Keys)}");
    }

    private sealed record Escenario(
        LoteSeedResult Lote,
        ConceptoCosto Manual,
        int CostoManualId,
        int CostoMateriaPrimaId);
}
