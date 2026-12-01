using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests;

public sealed class ComprasCafeServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static DateTime Today => Now.UtcDateTime.Date;

    [Fact]
    public async Task CreateCompra_Lavado_CalculaValorBaseAl50PorCiento()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(
            db,
            porcentajePrecioCarga: 50m,
            valorAdicionalPorKg: 0m);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(1_000_000m, detalle.ValorBase);
        Assert.Equal(1_000_000m, detalle.TotalPagar);
        Assert.Equal(50m, detalle.PorcentajePrecioCargaAplicado);
        Assert.Equal(0m, detalle.ValorAdicionalPorKgAplicado);
    }

    [Fact]
    public async Task CreateCompra_Oreado_CalculaValorBaseAl50PorCientoConValorAdicional()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(
            db,
            porcentajePrecioCarga: 50m,
            valorAdicionalPorKg: 500m);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(1_125_000m, detalle.ValorBase);
        Assert.Equal(1_125_000m, detalle.TotalPagar);
        Assert.Equal(50m, detalle.PorcentajePrecioCargaAplicado);
        Assert.Equal(500m, detalle.ValorAdicionalPorKgAplicado);
    }

    [Fact]
    public async Task CreateCompra_Oreado_CalculaIncentivosSobreElValorBaseAjustado()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(
            db,
            porcentajePrecioCarga: 50m,
            valorAdicionalPorKg: 500m);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivoIds: [seed.IncentivoPorcentaje.IncentivoCompraCafeId]),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        var incentivo = Assert.Single(detalle.Incentivos);
        Assert.Equal(1_125_000m, detalle.ValorBase);
        Assert.Equal(112_500m, incentivo.MontoCalculado);
        Assert.Equal(112_500m, detalle.ValorIncentivos);
        Assert.Equal(1_237_500m, detalle.TotalPagar);
    }

    [Fact]
    public async Task CreateCompra_SinIncentivos_CalculaValorBaseConCargaDe125Kg()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: 7,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(1, detalle.NumeroCompra);
        Assert.Equal(2_000_000m, detalle.ValorBase);
        Assert.Equal(0m, detalle.ValorIncentivos);
        Assert.Equal(2_000_000m, detalle.TotalPagar);
        Assert.Equal(125m, detalle.PesoCargaKgAplicado);
        Assert.Equal(1_000_000m, detalle.PrecioCargaAplicado);
        Assert.Equal(100m, detalle.PorcentajePrecioCargaAplicado);
        Assert.Equal(0m, detalle.ValorAdicionalPorKgAplicado);
        Assert.Equal(seed.Caficultor.Nombre, detalle.CaficultorNombreAplicado);
        Assert.Equal(
            seed.Caficultor.NumeroIdentificacion,
            detalle.CaficultorIdentificacionAplicada);
        Assert.Equal(seed.Tipo.Codigo, detalle.TipoCompraCodigoAplicado);
        Assert.Equal(seed.Tipo.Nombre, detalle.TipoCompraNombreAplicado);
        Assert.Equal(seed.Variedad.VariedadCafeId, detalle.VariedadCafeId);
        Assert.Equal(seed.Variedad.Codigo, detalle.VariedadCodigoAplicado);
        Assert.Equal(seed.Variedad.Nombre, detalle.VariedadNombreAplicado);
        Assert.True(detalle.RequiereSecadoAplicado);
        Assert.Equal(EstadoCompraCafe.Registrada, detalle.Estado);
        Assert.Empty(detalle.Secados);
        Assert.NotNull(detalle.Inventario);
        Assert.Equal(0m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Single(detalle.Eventos);
        Assert.Equal(
            TipoEventoCompraCafe.Registro,
            detalle.Eventos[0].TipoEvento);
    }

    [Fact]
    public async Task CreateCompra_SinVariedad_ReturnsValidationError()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var request = CompraRequest(seed);
        request.VariedadCafeId = 0;

        var result = await service.CreateCompraAsync(
            request,
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(CreateCompraCafeRequest.VariedadCafeId), result.Errors.Keys);
    }

    [Fact]
    public async Task CreateCompra_ConVariedadInactiva_ReturnsValidationError()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        seed.Variedad.Estado = EstadoCatalogoCafe.Inactivo;
        await db.SaveChangesAsync();
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(nameof(CreateCompraCafeRequest.VariedadCafeId), result.Errors.Keys);
    }

    [Fact]
    public async Task CreateCompra_ConIncentivoFijoPorKg_CalculaMontoSobreElPeso()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed, incentivoIds: [seed.IncentivoFijo.IncentivoCompraCafeId]),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        var incentivo = Assert.Single(detalle.Incentivos);
        Assert.Equal(125_000m, incentivo.MontoCalculado);
        Assert.Equal(125_000m, detalle.ValorIncentivos);
        Assert.Equal(2_125_000m, detalle.TotalPagar);
        Assert.Equal(
            ModalidadIncentivoCompraCafe.ValorFijoPorKg,
            incentivo.ModalidadAplicada);
    }

    [Fact]
    public async Task CreateCompra_ConIncentivoPorcentual_CalculaMontoSobreValorBase()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivoIds: [seed.IncentivoPorcentaje.IncentivoCompraCafeId]),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        var incentivo = Assert.Single(detalle.Incentivos);
        Assert.Equal(200_000m, incentivo.MontoCalculado);
        Assert.Equal(200_000m, detalle.ValorIncentivos);
        Assert.Equal(2_200_000m, detalle.TotalPagar);
        Assert.Equal(
            ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
            incentivo.ModalidadAplicada);
    }

    [Fact]
    public async Task CreateCompra_ConDosIncentivos_LosSumaSinCascada()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivoIds:
                [
                    seed.IncentivoFijo.IncentivoCompraCafeId,
                    seed.IncentivoPorcentaje.IncentivoCompraCafeId,
                ]),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(2, detalle.Incentivos.Count);
        Assert.Contains(
            detalle.Incentivos,
            x => x.MontoCalculado == 125_000m);
        Assert.Contains(
            detalle.Incentivos,
            x => x.MontoCalculado == 200_000m);
        Assert.Equal(325_000m, detalle.ValorIncentivos);
        Assert.Equal(2_325_000m, detalle.TotalPagar);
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
    public async Task CreateCompra_ConPrecioCargaInvalido_RetornaValidationFailed(
        decimal? precioCarga)
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed, precioCarga: precioCarga),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(
            nameof(CreateCompraCafeRequest.PrecioCarga)));
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task CreateCompra_ConPreciosManualesDistintos_ConservaCadaLiquidacion()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var primera = await service.CreateCompraAsync(
            CompraRequest(seed, precioCarga: 1_000_000m),
            usuarioId: null,
            CancellationToken.None);
        var segunda = await service.CreateCompraAsync(
            CompraRequest(seed, precioCarga: 2_000_000m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, primera.Status);
        Assert.Equal(OperationStatus.Success, segunda.Status);

        var detallePrimera = Assert.IsType<CompraCafeDetalleDto>(primera.Value);
        var detalleSegunda = Assert.IsType<CompraCafeDetalleDto>(segunda.Value);

        Assert.Equal(1_000_000m, detallePrimera.PrecioCargaAplicado);
        Assert.Equal(2_000_000m, detallePrimera.ValorBase);
        Assert.Equal(2_000_000m, detallePrimera.TotalPagar);
        Assert.Equal(2_000_000m, detalleSegunda.PrecioCargaAplicado);
        Assert.Equal(4_000_000m, detalleSegunda.ValorBase);
        Assert.Equal(4_000_000m, detalleSegunda.TotalPagar);

        var persistidaPrimera = await service.GetCompraAsync(
            detallePrimera.CompraCafeId,
            CancellationToken.None);
        var persistidaSegunda = await service.GetCompraAsync(
            detalleSegunda.CompraCafeId,
            CancellationToken.None);

        Assert.Equal(
            1_000_000m,
            Assert.IsType<CompraCafeDetalleDto>(persistidaPrimera.Value)
                .PrecioCargaAplicado);
        Assert.Equal(
            2_000_000m,
            Assert.IsType<CompraCafeDetalleDto>(persistidaSegunda.Value)
                .PrecioCargaAplicado);
    }

    [Fact]
    public async Task CreateCompra_ConIncentivoRepetido_RetornaValidationFailed()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);
        var incentivoId = seed.IncentivoFijo.IncentivoCompraCafeId;

        var result = await service.CreateCompraAsync(
            CompraRequest(seed, incentivoIds: [incentivoId, incentivoId]),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(
            nameof(CreateCompraCafeRequest.IncentivoIds)));
    }

    [Fact]
    public async Task CreateCompra_ConIncentivoInactivo_RetornaValidationFailed()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);

        seed.IncentivoFijo.Estado = EstadoCatalogoCafe.Inactivo;
        await db.SaveChangesAsync();

        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed, incentivoIds: [seed.IncentivoFijo.IncentivoCompraCafeId]),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(
            nameof(CreateCompraCafeRequest.IncentivoIds)));
    }

    [Fact]
    public async Task CreateCompra_ConPesoInicialInvalido_RetornaValidationFailed()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var cero = await service.CreateCompraAsync(
            CompraRequest(seed, pesoKg: 0m),
            usuarioId: null,
            CancellationToken.None);

        var masDecimales = await service.CreateCompraAsync(
            CompraRequest(seed, pesoKg: 250.1234m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, cero.Status);
        Assert.True(cero.Errors.ContainsKey(
            nameof(CreateCompraCafeRequest.PesoInicialKg)));
        Assert.Equal(OperationStatus.ValidationFailed, masDecimales.Status);
        Assert.True(masDecimales.Errors.ContainsKey(
            nameof(CreateCompraCafeRequest.PesoInicialKg)));
    }

    [Fact]
    public async Task RegistrarSecado_250A200_CalculaReduccionYConservaElPago()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivoIds:
                [
                    seed.IncentivoFijo.IncentivoCompraCafeId,
                    seed.IncentivoPorcentaje.IncentivoCompraCafeId,
                ]),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.RegistrarSecadoAsync(
            compraId,
            new RegistrarSecadoCompraCafeRequest
            {
                FechaRecoleccion = Today.AddDays(-2),
                PesoEntradaKg = 250m,
                PesoFinalKg = 200m,
                FechaPesajeFinal = Today,
                Observacion = "Secado al sol",
            },
            usuarioId: 9,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(EstadoCompraCafe.SecadoCompletado, detalle.Estado);
        var secado = Assert.Single(detalle.Secados);
        Assert.Equal(250m, secado.PesoEntradaKg);
        Assert.Equal(200m, secado.PesoFinalKg);
        Assert.Equal(50m, secado.ReduccionKg);
        Assert.Equal(20m, secado.ReduccionPorcentaje);
        Assert.Equal(9, secado.RegistradoPorUsuarioId);
        Assert.Equal(200m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(2_325_000m, detalle.TotalPagar);
        Assert.Equal(2_000_000m, detalle.ValorBase);
        Assert.Equal(325_000m, detalle.ValorIncentivos);
        Assert.Contains(
            detalle.Eventos,
            x => x.TipoEvento == TipoEventoCompraCafe.SecadoRegistrado);
    }

    [Fact]
    public async Task RegistrarSecado_EnTipoQueNoLoRequiere_RetornaValidationFailed()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.RegistrarSecadoAsync(
            compraId,
            new RegistrarSecadoCompraCafeRequest
            {
                FechaRecoleccion = Today.AddDays(-1),
                PesoEntradaKg = 250m,
                PesoFinalKg = 200m,
                FechaPesajeFinal = Today,
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.False(creada.Value.RequiereSecadoAplicado);
    }

    [Fact]
    public async Task RegistrarSecado_VariasEtapasLiberanSaldoYDeclaranPendienteCero()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var primero = await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoEntradaKg: 120m, pesoFinalKg: 90m),
            usuarioId: null,
            CancellationToken.None);
        var segundo = await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoEntradaKg: 130m, pesoFinalKg: 100m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, primero.Status);
        Assert.Equal(OperationStatus.Success, segundo.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(segundo.Value);
        Assert.Equal(2, detalle.Secados.Count);
        Assert.Equal(190m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalle.Inventario.PesoPendienteSecadoKg);
        Assert.Equal(EstadoCompraCafe.SecadoCompletado, detalle.Estado);
    }

    [Fact]
    public async Task RegistrarSecado_ConPesoFinalMayorAlInicial_RetornaValidationFailed()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoEntradaKg: 260m, pesoFinalKg: 260m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(
            nameof(RegistrarSecadoCompraCafeRequest.PesoEntradaKg)));
    }

    [Fact]
    public async Task GetCompra_UsaSnapshotsAunqueCambienElCaficultorYElTipo()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        seed.Caficultor.Nombre = "Nombre modificado";
        seed.Tipo.PorcentajePrecioCarga = 50m;
        seed.Tipo.ValorAdicionalPorKg = 500m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await service.GetCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal("María Caficultora", detalle.CaficultorNombreAplicado);
        Assert.Equal("1234567890", detalle.CaficultorIdentificacionAplicada);
        Assert.Equal(1_000_000m, detalle.PrecioCargaAplicado);
        Assert.Equal(100m, detalle.PorcentajePrecioCargaAplicado);
        Assert.Equal(0m, detalle.ValorAdicionalPorKgAplicado);
        Assert.Equal(2_000_000m, detalle.ValorBase);
        Assert.Equal(2_000_000m, detalle.TotalPagar);
    }

    [Fact]
    public async Task CreateCompra_CuandoLaPersistenciaReportaConflicto_RetornaConflict()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db, new ConflictUnitOfWork());

        var result = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Conflict, result.Status);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task CreateCompra_SinSecado_CreaInventarioYEntradaInmediata()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.NotNull(detalle.Inventario);
        Assert.Equal(250m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalle.Inventario.PesoPendienteSecadoKg);
        Assert.Equal(EstadoInventarioCompraCafe.SecadoCompletado, detalle.Inventario.Estado);
        var movimiento = Assert.Single(detalle.MovimientosInventario);
        Assert.Equal(
            TipoMovimientoInventarioCompraCafe.EntradaCompra,
            movimiento.TipoMovimiento);
        Assert.Equal(250m, movimiento.PesoKg);
    }

    [Fact]
    public async Task CreateCompra_ConSecado_CreaInventarioEnCeroSinMovimiento()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(0m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(250m, detalle.Inventario.PesoPendienteSecadoKg);
        Assert.Equal(EstadoInventarioCompraCafe.PendienteSecado, detalle.Inventario.Estado);
        Assert.Empty(detalle.MovimientosInventario);
    }

    [Fact]
    public async Task RegistrarAjustes_RespetaSaldoYExigeMotivo()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var compras = CreateCompraService(db);
        var inventario = CreateInventarioService(db);

        var creada = await compras.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var sinMotivo = await inventario.RegistrarAjusteAsync(
            compraId,
            new AjusteInventarioCompraCafeRequest
            {
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.AjustePositivo,
                PesoKg = 10m,
                Observacion = "  ",
            },
            usuarioId: 3,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, sinMotivo.Status);
        Assert.Contains(
            nameof(AjusteInventarioCompraCafeRequest.Observacion),
            sinMotivo.Errors.Keys);

        var positivo = await inventario.RegistrarAjusteAsync(
            compraId,
            new AjusteInventarioCompraCafeRequest
            {
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.AjustePositivo,
                PesoKg = 10m,
                Observacion = "Corrección de pesaje.",
            },
            usuarioId: 3,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, positivo.Status);
        Assert.Equal(260m, positivo.Value!.Inventario.PesoDisponibleKg);
        Assert.Equal(10m, positivo.Value.Inventario.PesoAjustadoKg);

        var negativo = await inventario.RegistrarAjusteAsync(
            compraId,
            new AjusteInventarioCompraCafeRequest
            {
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.AjusteNegativo,
                PesoKg = 260m,
                Observacion = "Retiro total autorizado.",
            },
            usuarioId: 3,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, negativo.Status);
        Assert.Equal(0m, negativo.Value!.Inventario.PesoDisponibleKg);
        Assert.Equal(-250m, negativo.Value.Inventario.PesoAjustadoKg);
        Assert.Equal(EstadoInventarioCompraCafe.Agotada, negativo.Value.Inventario.Estado);

        var excedido = await inventario.RegistrarAjusteAsync(
            compraId,
            new AjusteInventarioCompraCafeRequest
            {
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.AjusteNegativo,
                PesoKg = 1m,
                Observacion = "No hay saldo.",
            },
            usuarioId: 3,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, excedido.Status);
        Assert.Contains(
            nameof(AjusteInventarioCompraCafeRequest.PesoKg),
            excedido.Errors.Keys);
    }

    private static InventarioCompraCafeService CreateInventarioService(
        ProyectoCafeDbContext db) =>
        new(
            new InventarioCompraCafeRepository(db),
            new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private static RegistrarSecadoCompraCafeRequest SecadoRequest(
        decimal pesoFinalKg,
        decimal pesoEntradaKg = 250m) =>
        new()
        {
            FechaRecoleccion = Today.AddDays(-1),
            PesoEntradaKg = pesoEntradaKg,
            PesoFinalKg = pesoFinalKg,
            FechaPesajeFinal = Today,
        };

    private static CreateCompraCafeRequest CompraRequest(
        SeedData seed,
        decimal pesoKg = 250m,
        List<int>? incentivoIds = null,
        decimal? precioCarga = 1_000_000m) =>
        new()
        {
            CaficultorId = seed.Caficultor.CaficultorId,
            FechaCompra = Today,
            TipoCompraCafeId = seed.Tipo.TipoCompraCafeId,
            VariedadCafeId = seed.Variedad.VariedadCafeId,
            PesoInicialKg = pesoKg,
            PrecioCarga = precioCarga,
            IncentivoIds = incentivoIds ?? [],
            Observacion = "Compra de prueba",
        };

    private static ProyectoCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProyectoCafeDbContext>()
            .UseInMemoryDatabase($"compras-cafe-service-{Guid.NewGuid():N}")
            .Options;

        return new ProyectoCafeDbContext(options);
    }

    private static async Task<SeedData> SeedCatalogosAsync(
        ProyectoCafeDbContext db,
        bool requiereSecado = true,
        decimal porcentajePrecioCarga = 100m,
        decimal valorAdicionalPorKg = 0m)
    {
        var caficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = "1234567890",
            Nombre = "María Caficultora",
            Telefono = "3001234567",
            Vereda = "La Esperanza",
            Finca = "El Mirador",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        var variedad = new VariedadCafe
        {
            Codigo = "CASTILLO",
            Nombre = "Castillo",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        var tipo = new TipoCompraCafe
        {
            Codigo = requiereSecado ? "LAVADO" : "SECO",
            Nombre = requiereSecado ? "Café lavado" : "Café seco",
            RequiereSecado = requiereSecado,
            PorcentajePrecioCarga = porcentajePrecioCarga,
            ValorAdicionalPorKg = valorAdicionalPorKg,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        var incentivoFijo = new IncentivoCompraCafe
        {
            Codigo = "FIX500",
            Nombre = "Bono fijo por kg",
            Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
            Valor = 500m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        var incentivoPorcentaje = new IncentivoCompraCafe
        {
            Codigo = "PCT10",
            Nombre = "Bono del 10%",
            Modalidad = ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
            Valor = 10m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        db.Caficultores.Add(caficultor);
        db.VariedadesCafe.Add(variedad);
        db.TiposCompraCafe.Add(tipo);
        db.IncentivosCompraCafe.AddRange(incentivoFijo, incentivoPorcentaje);

        await db.SaveChangesAsync();

        return new SeedData(caficultor, variedad, tipo, incentivoFijo, incentivoPorcentaje);
    }

    private static CompraCafeService CreateCompraService(
        ProyectoCafeDbContext db,
        IUnitOfWork? unitOfWork = null) =>
        new(
            new CaficultorRepository(db),
            new TipoCompraCafeRepository(db),
            new VariedadCafeRepository(db),
            new IncentivoCompraCafeRepository(db),
            new CompraCafeRepository(db),
            unitOfWork ?? new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private sealed record SeedData(
        Caficultor Caficultor,
        VariedadCafe Variedad,
        TipoCompraCafe Tipo,
        IncentivoCompraCafe IncentivoFijo,
        IncentivoCompraCafe IncentivoPorcentaje);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class ConflictUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken ct) =>
            Task.FromException(new ConcurrencyConflictException("Conflicto simulado."));

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken ct) =>
            operation(ct);
    }
}
