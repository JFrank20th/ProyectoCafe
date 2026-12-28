using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica que el alta, la regularización y la eliminación de un lote ejecuten
/// el costeo dentro de la misma transacción que los movimientos de inventario.
/// </summary>
public sealed class LoteCafeCostosTests : ProyectoCafeApiTestBase, IClassFixture<ProyectoCafeApiFactory>
{
    public LoteCafeCostosTests(ProyectoCafeApiFactory factory) : base(factory)
    {
    }
    private static readonly (string Modulo, string Accion)[] Permissions =
    [
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Editar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Eliminar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioPresentaciones, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposCafe, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposTueste, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasCompras, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.CostosLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
    ];

    [Fact]
    public async Task AltaDeLote_GeneraUnSoloCostoConsolidadoDeMateriaPrimaSinEstimados()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-costos-alta@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-30));

        var loteId = await CreateLoteAsync(
            client,
            "LOTE-COSTOS-ALTA",
            compra.TipoTuesteCafeId,
            compra.CompraCafeId,
            30m,
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId,
            100);

        var costos = await GetCostosAsync(client, loteId);
        var materia = Assert.Single(costos.Costos);
        Assert.Equal(ClaseCostoLote.MateriaPrima, materia.ClaseCostoLote);
        Assert.Equal(OrigenCosto.MateriaPrimaAutomatica, materia.OrigenCosto);
        Assert.Equal(TipoCosteo.Real, materia.TipoCosteo);
        Assert.Null(materia.ConceptoCostoId);
        Assert.Null(materia.MovimientoInventarioCompraCafeId);
        Assert.Equal("MATERIA_PRIMA", materia.ConceptoCodigoAplicado);
        Assert.Equal("Materia prima", materia.ConceptoNombreAplicado);

        var totalPagar = await GetTotalPagarCompraAsync(factory, compra.CompraCafeId);
        var costoKg = Math.Round(totalPagar / 100m, 4, MidpointRounding.AwayFromZero);
        Assert.Equal(30m, materia.BaseCantidad);
        Assert.Equal(costoKg, materia.TarifaAplicada);
        Assert.Equal(
            Math.Round(30m * costoKg, 2, MidpointRounding.AwayFromZero),
            materia.Monto);
        Assert.Equal(costos.TotalReal, materia.Monto);
        Assert.Equal(0m, costos.TotalEstimado);
        Assert.Equal(0m, costos.TotalAjustes);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var detalle = await db.CostosLoteMateriaPrimaDetalle
            .AsNoTracking()
            .SingleAsync(x => x.CostoLoteId == materia.CostoLoteId);
        Assert.Equal(compra.CompraCafeId, detalle.CompraCafeId);
        Assert.Equal(30m, detalle.PesoConsumidoKg);
        Assert.Equal(materia.Monto, detalle.Monto);
        Assert.False(await db.CostosLote.AnyAsync(x =>
            x.LoteCafeId == loteId && x.TipoCosteo == TipoCosteo.Estimado));
    }

    [Fact]
    public async Task RegularizacionDeLote_SincronizaMateriaPrimaSinGenerarEstimados()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-costos-regulariza@test.local");
        var historico = await factory.SeedLoteCafeHistoricoAsync(
            "LOTE-COSTOS-HISTORICO",
            cantidadPaquetes: 20,
            pesoUnitarioGramos: 250);
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-30));

        var response = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{historico.LoteCafeId}/regularizar-trazabilidad",
            new
            {
                consumos = new[]
                {
                    new { compraCafeId = compra.CompraCafeId, pesoKg = 10m },
                },
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var costos = await GetCostosAsync(client, historico.LoteCafeId);
        var totalPagar = await GetTotalPagarCompraAsync(factory, compra.CompraCafeId);

        var materia = Assert.Single(costos.Costos);
        Assert.Equal(ClaseCostoLote.MateriaPrima, materia.ClaseCostoLote);
        Assert.Equal(OrigenCosto.MateriaPrimaAutomatica, materia.OrigenCosto);
        Assert.Equal(10m, materia.BaseCantidad);
        var costoKg = Math.Round(totalPagar / 100m, 4, MidpointRounding.AwayFromZero);
        Assert.Equal(
            Math.Round(10m * costoKg, 2, MidpointRounding.AwayFromZero),
            materia.Monto);
        Assert.Equal(0m, costos.TotalEstimado);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        Assert.Equal(1, await db.CostosLoteMateriaPrimaDetalle.CountAsync(x =>
            x.CostoLoteId == materia.CostoLoteId));
        Assert.False(await db.CostosLote.AnyAsync(x =>
            x.LoteCafeId == historico.LoteCafeId &&
            x.TipoCosteo == TipoCosteo.Estimado));
    }

    [Fact]
    public async Task RegularizacionDeLoteAnteriorAFechaInicio_NoGeneraCostos()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-costos-historico@test.local");
        var historico = await factory.SeedLoteCafeHistoricoAsync(
            "LOTE-COSTOS-ANTIGUO",
            cantidadPaquetes: 20,
            pesoUnitarioGramos: 250);
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-5));

        var response = await client.PostAsJsonAsync(
            $"/api/v1/inventario/lotes/{historico.LoteCafeId}/regularizar-trazabilidad",
            new
            {
                consumos = new[]
                {
                    new { compraCafeId = compra.CompraCafeId, pesoKg = 10m },
                },
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var costos = await GetCostosAsync(client, historico.LoteCafeId);
        Assert.Empty(costos.Costos);
    }

    [Fact]
    public async Task EliminacionDeLote_AnulaCostosSinBorrarlos()
    {
        var factory = Factory;
        using var client = await CreateClientAsync(factory, "lote-costos-elimina@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-30));

        var loteId = await CreateLoteAsync(
            client,
            "LOTE-COSTOS-ELIMINA",
            compra.TipoTuesteCafeId,
            compra.CompraCafeId,
            15m,
            catalogs.Presentacion250Id,
            catalogs.TipoGranoId,
            20);

        var antes = await GetCostosAsync(client, loteId);
        var unico = Assert.Single(antes.Costos);

        var delete = await client.DeleteAsync($"/api/v1/inventario/lotes/{loteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var rows = await db.CostosLote
            .AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .ToListAsync();

        var row = Assert.Single(rows);
        Assert.Equal(unico.CostoLoteId, row.CostoLoteId);
        Assert.Equal(EstadoCosto.Anulado, row.EstadoCosto);
        Assert.Equal(
            1,
            await db.CostosLoteMateriaPrimaDetalle.CountAsync(x =>
                x.CostoLoteId == row.CostoLoteId));
    }

    private static async Task SeedCostosAsync(
        ProyectoCafeApiFactory factory,
        DateOnly fechaInicioCosteo)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        var parametros = await db.ParametrosCosteo.SingleOrDefaultAsync(
            p => p.ParametroCosteoId == ParametroCosteo.FilaUnicaId);
        if (parametros is null)
        {
            db.ParametrosCosteo.Add(new ParametroCosteo
            {
                ParametroCosteoId = ParametroCosteo.FilaUnicaId,
                FechaInicioCosteo = fechaInicioCosteo.ToDateOnly(),
                CreadoEn = now,
            });
        }
        else
        {
            parametros.FechaInicioCosteo = fechaInicioCosteo.ToDateOnly();
        }

        await db.SaveChangesAsync();
    }

    private static async Task<decimal> GetTotalPagarCompraAsync(
        ProyectoCafeApiFactory factory,
        int compraCafeId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        return await db.ComprasCafe
            .AsNoTracking()
            .Where(x => x.CompraCafeId == compraCafeId)
            .Select(x => x.TotalPagar)
            .SingleAsync();
    }

    private static async Task<HttpClient> CreateClientAsync(
        ProyectoCafeApiFactory factory,
        string email)
    {
        await factory.SeedUserWithPermissionsAsync(email, Permissions);
        return await factory.CreateAuthenticatedClientAsync(email);
    }

    private static async Task<int> CreateLoteAsync(
        HttpClient client,
        string codigoLote,
        int tipoTuesteCafeId,
        int compraCafeId,
        decimal pesoKg,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/inventario/lotes",
            new
            {
                codigoLote,
                fechaProduccion = ProyectoCafe.Application.Common.BusinessTime.ToBusinessDate(DateTime.UtcNow).AddDays(-1).ToDateOnly(),
                observacion = "Lote de prueba de costos.",
                tipoTuesteCafeId,
                consumos = new[]
                {
                    new { compraCafeId, pesoKg },
                },
                ingresos = new[]
                {
                    new
                    {
                        presentacionCafeId,
                        tipoCafeId,
                        cantidadPaquetes,
                    },
                },
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        Assert.NotNull(body);
        return body!["loteCafeId"];
    }

    private static async Task<CostosLoteDto> GetCostosAsync(
        HttpClient client,
        int loteId)
    {
        var costos = await client.GetFromJsonAsync<CostosLoteDto>(
            $"/api/v1/costos/lotes/{loteId}/costos");
        Assert.NotNull(costos);
        return costos!;
    }
}
