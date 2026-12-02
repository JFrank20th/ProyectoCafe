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
public sealed class LoteCafeCostosTests
{
    private static readonly (string Modulo, string Accion)[] Permissions =
    [
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Editar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioLotes, ProyectoCafe.API.Auth.Permissions.Actions.Eliminar),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasInventario, ProyectoCafe.API.Auth.Permissions.Actions.Crear),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioPresentaciones, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposCafe, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.InventarioTiposTueste, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.ComprasCompras, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.CostosConceptos, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
        (ProyectoCafe.API.Auth.Permissions.Modulos.CostosLotes, ProyectoCafe.API.Auth.Permissions.Actions.Ver),
    ];

    [Fact]
    public async Task AltaDeLote_GeneraMateriaPrimaYEstimadosEnLaMismaTransaccion()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "lote-costos-alta@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, DateTime.UtcNow.Date.AddDays(-30));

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
        Assert.Equal(2, costos.Costos.Count);

        var totalPagar = await GetTotalPagarCompraAsync(factory, compra.CompraCafeId);
        var materia = Assert.Single(
            costos.Costos,
            x => x.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica);
        Assert.Equal(TipoCosteo.Real, materia.TipoCosteo);
        Assert.NotNull(materia.MovimientoInventarioCompraCafeId);
        Assert.Equal(30m, materia.BaseCantidad);
        Assert.Equal(totalPagar / 100m, materia.TarifaAplicada);
        Assert.Equal(Math.Round(30m * (totalPagar / 100m), 2, MidpointRounding.AwayFromZero), materia.Monto);

        var tostion = Assert.Single(
            costos.Costos,
            x => x.ConceptoCodigoAplicado == "MAQUILA_TOSTION");
        Assert.Equal(TipoCosteo.Estimado, tostion.TipoCosteo);
        Assert.Equal(25m, tostion.BaseCantidad);
        Assert.Equal(37_500m, tostion.Monto);

        Assert.Equal(costos.TotalReal, materia.Monto);
        Assert.Equal(37_500m, costos.TotalEstimado);
        Assert.Equal(0m, costos.TotalAjustes);
    }

    [Fact]
    public async Task RegularizacionDeLote_GeneraCostosFaltantesSoloSiAplicaLaFecha()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "lote-costos-regulariza@test.local");
        var historico = await factory.SeedLoteCafeHistoricoAsync(
            "LOTE-COSTOS-HISTORICO",
            cantidadPaquetes: 20,
            pesoUnitarioGramos: 250);
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, DateTime.UtcNow.Date.AddDays(-30));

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

        var materia = Assert.Single(
            costos.Costos,
            x => x.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica);
        Assert.Equal(10m, materia.BaseCantidad);
        Assert.Equal(
            Math.Round(10m * (totalPagar / 100m), 2, MidpointRounding.AwayFromZero),
            materia.Monto);

        var tostion = Assert.Single(
            costos.Costos,
            x => x.ConceptoCodigoAplicado == "MAQUILA_TOSTION");
        Assert.Equal(5m, tostion.BaseCantidad);
        Assert.Equal(7_500m, tostion.Monto);
    }

    [Fact]
    public async Task RegularizacionDeLoteAnteriorAFechaInicio_NoGeneraCostos()
    {
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "lote-costos-historico@test.local");
        var historico = await factory.SeedLoteCafeHistoricoAsync(
            "LOTE-COSTOS-ANTIGUO",
            cantidadPaquetes: 20,
            pesoUnitarioGramos: 250);
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, DateTime.UtcNow.Date.AddDays(-5));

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
        await using var factory = new ProyectoCafeApiFactory();
        using var client = await CreateClientAsync(factory, "lote-costos-elimina@test.local");
        var catalogs = await factory.SeedInventarioCafeCatalogsAsync();
        var compra = await factory.SeedCompraCafeConSaldoAsync(pesoInicialKg: 100m);
        await SeedCostosAsync(factory, DateTime.UtcNow.Date.AddDays(-30));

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
        Assert.Equal(2, antes.Costos.Count);

        var delete = await client.DeleteAsync($"/api/v1/inventario/lotes/{loteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var rows = await db.CostosLote
            .AsNoTracking()
            .Where(x => x.LoteCafeId == loteId)
            .ToListAsync();

        Assert.Equal(2, rows.Count);
        Assert.All(rows, x => Assert.Equal(EstadoCosto.Anulado, x.EstadoCosto));
    }

    private static async Task SeedCostosAsync(
        ProyectoCafeApiFactory factory,
        DateTime fechaInicioCosteo)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var now = DateTime.UtcNow;

        if (!await db.ConceptosCosto.AnyAsync(c => c.Codigo == "MATERIA_PRIMA"))
        {
            db.ConceptosCosto.Add(new ConceptoCosto
            {
                Codigo = "MATERIA_PRIMA",
                Nombre = "Materia prima",
                Etapa = EtapaCosto.Produccion,
                Categoria = CategoriaCosto.MateriaPrima,
                BaseCalculo = BaseCalculoConcepto.Manual,
                MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
                EsSistema = true,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            });
        }

        var tostion = await db.ConceptosCosto.SingleOrDefaultAsync(
            c => c.Codigo == "MAQUILA_TOSTION");
        if (tostion is null)
        {
            tostion = new ConceptoCosto
            {
                Codigo = "MAQUILA_TOSTION",
                Nombre = "Tostión",
                Etapa = EtapaCosto.Produccion,
                Categoria = CategoriaCosto.Maquila,
                BaseCalculo = BaseCalculoConcepto.PorKgProducido,
                MetodoDistribucion = MetodoDistribucionCosto.PorKgNeto,
                GeneraEstimadoAutomatico = true,
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            };
            db.ConceptosCosto.Add(tostion);
        }

        if (!await db.TarifasConcepto.AnyAsync(t =>
                t.ConceptoCostoId == tostion.ConceptoCostoId))
        {
            db.TarifasConcepto.Add(new TarifaConcepto
            {
                ConceptoCostoId = tostion.ConceptoCostoId,
                Valor = 1_500m,
                VigenteDesde = new DateTime(2020, 1, 1),
                Estado = EstadoCatalogoCafe.Activo,
                CreadoEn = now,
            });
        }

        var parametros = await db.ParametrosCosteo.SingleOrDefaultAsync(
            p => p.ParametroCosteoId == ParametroCosteo.FilaUnicaId);
        if (parametros is null)
        {
            db.ParametrosCosteo.Add(new ParametroCosteo
            {
                ParametroCosteoId = ParametroCosteo.FilaUnicaId,
                FechaInicioCosteo = fechaInicioCosteo.Date,
                CreadoEn = now,
            });
        }
        else
        {
            parametros.FechaInicioCosteo = fechaInicioCosteo.Date;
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
                fechaProduccion = DateTime.UtcNow.AddDays(-1),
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
