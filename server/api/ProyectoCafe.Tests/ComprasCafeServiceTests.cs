using Microsoft.EntityFrameworkCore;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Infrastructure.Repositories;

namespace ProyectoCafe.Tests;

public sealed class ComprasCafeServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static DateOnly Today => DateOnly.FromDateTime(Now.UtcDateTime);

    [Fact]
    public async Task CreateCompra_Lavado_CalculaValorBaseAl50PorCiento()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, porcentajePrecioCarga: 50m);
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
    }

    [Fact]
    public async Task CreateCompra_Oreado_CalculaValorBaseAl50PorCiento()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, porcentajePrecioCarga: 50m);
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
    }

    [Fact]
    public async Task CreateCompra_Oreado_CalculaIncentivoPorcentualSobreElValorBase()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, porcentajePrecioCarga: 50m);
        var service = CreateCompraService(db);

        var result = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivo: new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
                    Valor = 10m,
                }),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        var incentivo = Assert.Single(detalle.Incentivos);
        Assert.Equal(1_000_000m, detalle.ValorBase);
        Assert.Equal(100_000m, incentivo.MontoCalculado);
        Assert.Equal(100_000m, detalle.ValorIncentivos);
        Assert.Equal(1_100_000m, detalle.TotalPagar);
    }

    [Fact]
    public async Task CreateCompra_SinIncentivo_CalculaValorBaseConCargaDe125Kg()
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
        Assert.Empty(detalle.Secados);
        Assert.NotNull(detalle.Inventario);
        Assert.Equal(0m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(
            EstadoInventarioCompraCafe.PendienteSecado,
            detalle.Inventario.Estado);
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
            CompraRequest(
                seed,
                incentivo: new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                    Valor = 500m,
                }),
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
                incentivo: new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
                    Valor = 10m,
                }),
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
    public async Task CreateCompra_ConIncentivoInvalido_RetornaValidationFailed()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var casos = new (CreateCompraCafeIncentivoRequest Incentivo, string Clave)[]
        {
            (new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                Valor = null,
            }, "Incentivo.Valor"),
            (new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                Valor = 0m,
            }, "Incentivo.Valor"),
            (new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                Valor = -1m,
            }, "Incentivo.Valor"),
            (new CreateCompraCafeIncentivoRequest
            {
                Modalidad = (ModalidadIncentivoCompraCafe)99,
                Valor = 10m,
            }, "Incentivo.Modalidad"),
            (new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
                Valor = 100.0001m,
            }, "Incentivo.Valor"),
            (new CreateCompraCafeIncentivoRequest
            {
                Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                Valor = 1.00001m,
            }, "Incentivo.Valor"),
        };

        foreach (var (incentivo, clave) in casos)
        {
            var result = await service.CreateCompraAsync(
                CompraRequest(seed, incentivo: incentivo),
                usuarioId: null,
                CancellationToken.None);

            Assert.Equal(OperationStatus.ValidationFailed, result.Status);
            Assert.True(result.Errors.ContainsKey(clave));
            Assert.Null(result.Value);
        }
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
                incentivo: new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                    Valor = 500m,
                }),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.RegistrarSecadoAsync(
            compraId,
            new RegistrarSecadoCompraCafeRequest
            {
                FechaRecoleccion = Today.AddDays(-2).ToDateOnly(),
                PesoFinalKg = 200m,
                FechaPesajeFinal = Today.ToDateOnly(),
                Completo = true,
                Observacion = "Secado al sol",
            },
            usuarioId: 9,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(
            EstadoInventarioCompraCafe.Disponible,
            detalle.Inventario!.Estado);
        var secado = Assert.Single(detalle.Secados);
        Assert.Equal(200m, secado.PesoFinalKg);
        Assert.True(secado.Completo);
        Assert.Equal(Today, secado.FechaPesajeFinal);
        Assert.Equal(50m, secado.ReduccionKg);
        Assert.Equal(20m, secado.ReduccionPorcentaje);
        Assert.Equal(9, secado.RegistradoPorUsuarioId);
        Assert.Equal(200m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalle.Inventario.PesoPendienteSecadoKg);
        Assert.Equal(2_125_000m, detalle.TotalPagar);
        Assert.Equal(2_000_000m, detalle.ValorBase);
        Assert.Equal(125_000m, detalle.ValorIncentivos);
        Assert.Contains(
            detalle.Eventos,
            x => x.TipoEvento == TipoEventoCompraCafe.SecadoRegistrado);
    }

    [Fact]
    public async Task RegistrarSecado_SinFechaRecoleccion_ReturnsValidationError()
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
            new RegistrarSecadoCompraCafeRequest
            {
                FechaRecoleccion = default,
                PesoFinalKg = 200m,
                Completo = true,
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(
            nameof(RegistrarSecadoCompraCafeRequest.FechaRecoleccion)));
    }

    [Fact]
    public async Task RegistrarSecado_Parcial_LiberaSaldoYPendiente()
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
            SecadoRequest(pesoFinalKg: 90m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(
            EstadoInventarioCompraCafe.EnSecado,
            detalle.Inventario!.Estado);
        var secado = Assert.Single(detalle.Secados);
        Assert.False(secado.Completo);
        Assert.Null(secado.FechaPesajeFinal);
        Assert.Equal(90m, secado.PesoFinalKg);
        Assert.Equal(160m, secado.ReduccionKg);
        Assert.Equal(64m, secado.ReduccionPorcentaje);
        Assert.Equal(90m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(160m, detalle.Inventario.PesoPendienteSecadoKg);
        Assert.Equal(90m, detalle.Inventario.PesoFinalSecadoKg);
        Assert.Equal(
            EstadoInventarioCompraCafe.EnSecado,
            detalle.Inventario.Estado);
        var movimiento = Assert.Single(detalle.MovimientosInventario);
        Assert.Equal(
            TipoMovimientoInventarioCompraCafe.EntradaSecado,
            movimiento.TipoMovimiento);
        Assert.Equal(90m, movimiento.PesoKg);
    }

    [Fact]
    public async Task RegistrarSecado_CompletoIgnoraLaFechaDePesajeEnviadaPorElCliente()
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
            new RegistrarSecadoCompraCafeRequest
            {
                FechaRecoleccion = Today.AddDays(-2).ToDateOnly(),
                PesoFinalKg = 200m,
                FechaPesajeFinal = Today.AddDays(-5).ToDateOnly(),
                Completo = true,
                Observacion = "Secado completo",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        var secado = Assert.Single(detalle.Secados);
        Assert.Equal(Today, secado.FechaPesajeFinal);
        var movimiento = Assert.Single(
            detalle.MovimientosInventario,
            x => x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.EntradaSecado);
        Assert.Equal(
            BusinessTime.ToUtcStartOfBusinessDay(Today),
            movimiento.FechaMovimiento);
    }

    [Fact]
    public async Task ActualizarSecado_Parcial_ReemplazaPesosYMovimientoUnico()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var creado = await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 90m),
            usuarioId: null,
            CancellationToken.None);
        var secadoId = Assert.IsType<CompraCafeDetalleDto>(creado.Value)
            .Secados.Single().SecadoCompraCafeId;

        var result = await service.ActualizarSecadoAsync(
            compraId,
            new RegistrarSecadoCompraCafeRequest
            {
                FechaRecoleccion = Today.AddDays(-3).ToDateOnly(),
                PesoFinalKg = 100m,
                FechaPesajeFinal = Today.AddDays(-1).ToDateOnly(),
                Completo = false,
                Observacion = "Ajuste parcial",
            },
            usuarioId: 11,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(
            EstadoInventarioCompraCafe.EnSecado,
            detalle.Inventario!.Estado);
        var secado = Assert.Single(detalle.Secados);
        Assert.Equal(secadoId, secado.SecadoCompraCafeId);
        Assert.False(secado.Completo);
        Assert.Equal(100m, secado.PesoFinalKg);
        Assert.Equal(Today.AddDays(-3), secado.FechaRecoleccion);
        Assert.Null(secado.FechaPesajeFinal);
        Assert.Equal("Ajuste parcial", secado.Observacion);
        Assert.Equal(150m, secado.ReduccionKg);
        Assert.Equal(60m, secado.ReduccionPorcentaje);
        Assert.Equal(100m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(150m, detalle.Inventario.PesoPendienteSecadoKg);
        var movimiento = Assert.Single(
            detalle.MovimientosInventario,
            x => x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.EntradaSecado);
        Assert.Equal(100m, movimiento.PesoKg);
        Assert.Equal(secadoId, movimiento.SecadoCompraCafeId);
        Assert.Contains(
            detalle.Eventos,
            x => x.TipoEvento == TipoEventoCompraCafe.SecadoRegistrado &&
                 x.Descripcion == "Actualización de secado.");
    }

    [Fact]
    public async Task ActualizarSecado_AlCompletar_BloqueaCambiosPosteriores()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 90m),
            usuarioId: null,
            CancellationToken.None);

        var completado = await service.ActualizarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 200m, completo: true),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, completado.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(completado.Value);
        Assert.Equal(
            EstadoInventarioCompraCafe.Disponible,
            detalle.Inventario!.Estado);
        var secado = Assert.Single(detalle.Secados);
        Assert.True(secado.Completo);
        Assert.Equal(200m, secado.PesoFinalKg);
        Assert.Equal(Today, secado.FechaPesajeFinal);
        Assert.Equal(0m, detalle.Inventario!.PesoPendienteSecadoKg);
        Assert.Contains(
            detalle.Eventos,
            x => x.TipoEvento == TipoEventoCompraCafe.SecadoRegistrado &&
                 x.Descripcion == "Secado completado.");

        var segundoIntento = await service.ActualizarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 150m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, segundoIntento.Status);
        Assert.True(segundoIntento.Errors.ContainsKey(
            nameof(SecadoCompraCafe.Completo)));
    }

    [Fact]
    public async Task RegistrarSecado_SegundoRegistro_RetornaValidationFailed()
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
            SecadoRequest(pesoFinalKg: 90m),
            usuarioId: null,
            CancellationToken.None);
        var segundo = await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 100m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, primero.Status);
        Assert.Equal(OperationStatus.ValidationFailed, segundo.Status);
        Assert.True(segundo.Errors.ContainsKey(nameof(SecadoCompraCafe)));

        var detalle = await service.GetCompraAsync(compraId, CancellationToken.None);
        Assert.Single(Assert.IsType<CompraCafeDetalleDto>(detalle.Value).Secados);
    }

    [Fact]
    public async Task ActualizarSecado_QueDejaSaldoNegativo_RetornaValidationFailed()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 200m),
            usuarioId: null,
            CancellationToken.None);

        var inventario = await db.InventariosCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        inventario.PesoDisponibleKg = 50m;
        inventario.PesoConsumidoKg = 150m;
        await db.SaveChangesAsync();

        var result = await service.ActualizarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 100m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(
            nameof(RegistrarSecadoCompraCafeRequest.PesoFinalKg)));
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
                FechaRecoleccion = Today.AddDays(-1).ToDateOnly(),
                PesoFinalKg = 200m,
                FechaPesajeFinal = Today.ToDateOnly(),
                Completo = true,
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.False(creada.Value.RequiereSecadoAplicado);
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
            SecadoRequest(pesoFinalKg: 260m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey(
            nameof(RegistrarSecadoCompraCafeRequest.PesoFinalKg)));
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
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await service.GetCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal("María Caficultora", detalle.CaficultorNombreAplicado);
        Assert.Equal("1234567890", detalle.CaficultorIdentificacionAplicada);
        Assert.Equal(1_000_000m, detalle.PrecioCargaAplicado);
        Assert.Equal(100m, detalle.PorcentajePrecioCargaAplicado);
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
        Assert.Equal(EstadoInventarioCompraCafe.Disponible, detalle.Inventario.Estado);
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
    public async Task UpdateCompra_SinLote_RecalculaSnapshotsInventarioYEvento()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivo: new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                    Valor = 500m,
                }),
            usuarioId: 7,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        var numeroCompra = creada.Value.NumeroCompra;
        var creadoEn = creada.Value.CreadoEn;

        var otroCaficultor = new Caficultor
        {
            TipoIdentificacion = "CC",
            NumeroIdentificacion = "999888777",
            Nombre = "Carlos Nuevo",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        var otraVariedad = new VariedadCafe
        {
            Codigo = "BORBON",
            Nombre = "Borbón",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        var otroTipo = new TipoCompraCafe
        {
            Codigo = "NATURAL",
            Nombre = "Café natural",
            RequiereSecado = false,
            PorcentajePrecioCarga = 50m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        db.Caficultores.Add(otroCaficultor);
        db.VariedadesCafe.Add(otraVariedad);
        db.TiposCompraCafe.Add(otroTipo);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await service.UpdateCompraAsync(
            compraId,
            new UpdateCompraCafeRequest
            {
                CaficultorId = otroCaficultor.CaficultorId,
                FechaCompra = Today.AddDays(-2).ToDateOnly(),
                TipoCompraCafeId = otroTipo.TipoCompraCafeId,
                VariedadCafeId = otraVariedad.VariedadCafeId,
                PesoInicialKg = 300m,
                PrecioCarga = 2_000_000m,
                Incentivo = new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
                    Valor = 10m,
                },
                Observacion = "Compra editada",
            },
            usuarioId: 12,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(compraId, detalle.CompraCafeId);
        Assert.Equal(numeroCompra, detalle.NumeroCompra);
        Assert.Equal(creadoEn, detalle.CreadoEn);
        Assert.Equal(7, detalle.RegistradoPorUsuarioId);
        Assert.Equal(2_400_000m, detalle.ValorBase);
        Assert.Equal(240_000m, detalle.ValorIncentivos);
        Assert.Equal(2_640_000m, detalle.TotalPagar);
        Assert.Equal(50m, detalle.PorcentajePrecioCargaAplicado);
        Assert.Equal(125m, detalle.PesoCargaKgAplicado);
        Assert.Equal(2_000_000m, detalle.PrecioCargaAplicado);
        Assert.Equal(300m, detalle.PesoInicialKg);
        Assert.Equal("Carlos Nuevo", detalle.CaficultorNombreAplicado);
        Assert.Equal("999888777", detalle.CaficultorIdentificacionAplicada);
        Assert.Equal("NATURAL", detalle.TipoCompraCodigoAplicado);
        Assert.Equal("Café natural", detalle.TipoCompraNombreAplicado);
        Assert.Equal("BORBON", detalle.VariedadCodigoAplicado);
        Assert.Equal("Borbón", detalle.VariedadNombreAplicado);
        Assert.False(detalle.RequiereSecadoAplicado);
        Assert.Equal("Compra editada", detalle.Observacion);
        Assert.Equal(Today.AddDays(-2), detalle.FechaCompra);
        Assert.NotNull(detalle.ActualizadoEn);
        var incentivo = Assert.Single(detalle.Incentivos);
        Assert.Equal(
            ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase,
            incentivo.ModalidadAplicada);
        Assert.Equal(10m, incentivo.ValorAplicado);
        Assert.Equal(240_000m, incentivo.MontoCalculado);
        var movimiento = Assert.Single(detalle.MovimientosInventario);
        Assert.Equal(TipoMovimientoInventarioCompraCafe.EntradaCompra, movimiento.TipoMovimiento);
        Assert.Equal(300m, movimiento.PesoKg);
        Assert.Equal(300m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalle.Inventario.PesoConsumidoKg);
        Assert.Contains(
            detalle.Eventos,
            x => x.TipoEvento == TipoEventoCompraCafe.Edicion &&
                 x.UsuarioId == 12);
    }

    [Fact]
    public async Task UpdateCompra_SinIncentivo_EliminaIncentivoExistente()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivo: new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                    Valor = 500m,
                }),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, precioCarga: 500_000m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Empty(detalle.Incentivos);
        Assert.Equal(0m, detalle.ValorIncentivos);
        Assert.Equal(1_000_000m, detalle.TotalPagar);
        db.ChangeTracker.Clear();
        Assert.False(await db.ComprasCafeIncentivos.AnyAsync(x =>
            x.CompraCafeId == compraId));
    }

    [Theory]
    [InlineData(EstadoLoteCafe.Activo)]
    [InlineData(EstadoLoteCafe.Agotado)]
    [InlineData(EstadoLoteCafe.Bloqueado)]
    public async Task UpdateCompra_ConLoteVigente_SeBloquea(
        EstadoLoteCafe estadoLote)
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        await AddLoteYMovimientoAsync(db, compraId, estadoLote);
        db.ChangeTracker.Clear();

        var result = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, pesoKg: 200m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey("Compra"));
        db.ChangeTracker.Clear();
        var persistida = await db.ComprasCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraId);
        Assert.Equal(250m, persistida.PesoInicialKg);
    }

    [Fact]
    public async Task UpdateCompra_ConLoteEliminado_SePermite()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        await AddLoteYMovimientoAsync(db, compraId, EstadoLoteCafe.Eliminado);
        db.ChangeTracker.Clear();

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.True(detalle.PuedeEditarse);
        Assert.Null(detalle.MotivoBloqueoEdicion);
        Assert.True(detalle.PuedeAjustarInventario);
        Assert.Null(detalle.MotivoBloqueoAjusteInventario);

        var result = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, pesoKg: 200m, precioCarga: 500_000m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        Assert.Equal(200m, result.Value!.PesoInicialKg);
        Assert.Equal(800_000m, result.Value.TotalPagar);
        Assert.Equal(200m, result.Value.Inventario!.PesoDisponibleKg);
    }

    [Fact]
    public async Task UpdateCompra_ConCostosHistoricos_SePermite()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var lote = new LoteCafeTerminado
        {
            CodigoLote = "LOTE-COSTO-EDICION",
            FechaProduccion = Today.ToDateOnly(),
            Estado = EstadoLoteCafe.Eliminado,
            CreadoEn = Now.UtcDateTime,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();
        var movimiento = await db.MovimientosInventarioCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        db.CostosLote.Add(new CostoLote
        {
            LoteCafeId = lote.LoteCafeId,
            ClaseCostoLote = ClaseCostoLote.MateriaPrima,
            Concepto = "Materia prima",
            ConceptoCodigoAplicado = "MATERIA_PRIMA",
            ConceptoNombreAplicado = "Materia prima",
            EtapaAplicada = EtapaCosto.Produccion,
            CategoriaAplicada = CategoriaCosto.MateriaPrima,
            TipoCosteo = TipoCosteo.Real,
            OrigenCosto = OrigenCosto.MateriaPrimaAutomatica,
            MovimientoInventarioCompraCafeId =
                movimiento.MovimientoInventarioCompraCafeId,
            BaseCantidad = 10m,
            TarifaAplicada = 100m,
            Monto = 1_000m,
            FechaCosto = Today.ToDateOnly(),
            EstadoCosto = EstadoCosto.Activo,
            CreadoEn = Now.UtcDateTime,
            DetallesMateriaPrima =
            [
                new CostoLoteMateriaPrimaDetalle
                {
                    MovimientoInventarioCompraCafeId =
                        movimiento.MovimientoInventarioCompraCafeId,
                    CompraCafeId = compraId,
                    PesoConsumidoKg = 10m,
                    CostoKg = 100m,
                    Monto = 1_000m,
                    NumeroCompra = 1,
                    FechaCompra = Today.ToDateOnly(),
                    PesoInicialKg = 250m,
                    PesoFinalKg = 0m,
                    TotalPagar = 2_000_000m,
                    SecadoCompleto = false,
                },
            ],
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.True(detalle.PuedeEditarse);
        Assert.False(detalle.PuedeEliminarse);
        Assert.Equal(
            MotivoBloqueoEliminacionCompraCafe.CostosLote,
            detalle.MotivoBloqueoEliminacion);

        var result = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, precioCarga: 500_000m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        Assert.Equal(1_000_000m, result.Value!.TotalPagar);
    }

    [Fact]
    public async Task UpdateCompra_CambioDeTipoQueModificaSecadoConSecadoExistente_SeBloquea()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: true);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 200m, completo: true),
            usuarioId: null,
            CancellationToken.None);

        var tipoSinSecado = new TipoCompraCafe
        {
            Codigo = "SECO2",
            Nombre = "Café seco 2",
            RequiereSecado = false,
            PorcentajePrecioCarga = 100m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        db.TiposCompraCafe.Add(tipoSinSecado);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await service.UpdateCompraAsync(
            compraId,
            new UpdateCompraCafeRequest
            {
                CaficultorId = seed.Caficultor.CaficultorId,
                FechaCompra = Today.ToDateOnly(),
                TipoCompraCafeId = tipoSinSecado.TipoCompraCafeId,
                VariedadCafeId = seed.Variedad.VariedadCafeId,
                PesoInicialKg = 250m,
                PrecioCarga = 1_000_000m,
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(
            nameof(UpdateCompraCafeRequest.TipoCompraCafeId),
            result.Errors.Keys);
        db.ChangeTracker.Clear();
        var persistida = await db.ComprasCafe.AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraId);
        Assert.True(persistida.RequiereSecadoAplicado);
    }

    [Fact]
    public async Task UpdateCompra_CambioDeTipoQueModificaSecadoSinSecado_ActualizaInventario()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var tipoConSecado = new TipoCompraCafe
        {
            Codigo = "LAVADO2",
            Nombre = "Café lavado 2",
            RequiereSecado = true,
            PorcentajePrecioCarga = 100m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };
        db.TiposCompraCafe.Add(tipoConSecado);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await service.UpdateCompraAsync(
            compraId,
            new UpdateCompraCafeRequest
            {
                CaficultorId = seed.Caficultor.CaficultorId,
                FechaCompra = Today.ToDateOnly(),
                TipoCompraCafeId = tipoConSecado.TipoCompraCafeId,
                VariedadCafeId = seed.Variedad.VariedadCafeId,
                PesoInicialKg = 250m,
                PrecioCarga = 1_000_000m,
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.True(detalle.RequiereSecadoAplicado);
        Assert.Equal(0m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(
            EstadoInventarioCompraCafe.PendienteSecado,
            detalle.Inventario.Estado);
        Assert.DoesNotContain(
            detalle.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.EntradaCompra);
    }

    [Fact]
    public async Task UpdateCompra_ConSecado_RecalculaPesoYReduccionYConservaDisponible()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: true);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 200m, completo: true),
            usuarioId: null,
            CancellationToken.None);
        db.ChangeTracker.Clear();

        var result = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, pesoKg: 300m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        var secado = Assert.Single(detalle.Secados);
        Assert.Equal(200m, secado.PesoFinalKg);
        Assert.Equal(100m, secado.ReduccionKg);
        Assert.Equal(33.3333m, secado.ReduccionPorcentaje);
        Assert.Equal(200m, detalle.Inventario!.PesoDisponibleKg);
        var movimientos = detalle.MovimientosInventario
            .Where(x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.EntradaSecado)
            .ToArray();
        Assert.Single(movimientos);
        Assert.Equal(200m, movimientos[0].PesoKg);

        var invalido = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, pesoKg: 150m),
            usuarioId: null,
            CancellationToken.None);
        Assert.Equal(OperationStatus.ValidationFailed, invalido.Status);
        Assert.Contains(nameof(UpdateCompraCafeRequest.PesoInicialKg), invalido.Errors.Keys);
    }

    [Fact]
    public async Task UpdateCompra_ConservaAjusteManualYValidaSaldoDisponible()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
        {
            CompraCafeId = compraId,
            TipoMovimiento = TipoMovimientoInventarioCompraCafe.AjustePositivo,
            PesoKg = 5m,
            FechaMovimiento = Now.UtcDateTime,
            CreadoEn = Now.UtcDateTime,
        });
        var inventario = await db.InventariosCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        inventario.PesoDisponibleKg = 255m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, pesoKg: 300m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(305m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(5m, detalle.Inventario.PesoAjustadoKg);
        Assert.Contains(
            detalle.MovimientosInventario,
            x => x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.AjustePositivo &&
                 x.PesoKg == 5m);

        db.ChangeTracker.Clear();
        var inventarioPersistido = await db.InventariosCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        inventarioPersistido.PesoDisponibleKg = 40m;
        inventarioPersistido.PesoConsumidoKg = 210m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var invalido = await service.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, pesoKg: 100m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, invalido.Status);
        Assert.Contains(nameof(UpdateCompraCafeRequest.PesoInicialKg), invalido.Errors.Keys);
    }

    [Fact]
    public async Task UpdateCompra_ConflictoDeConcurrencia_RetornaConflict()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var conflictService = CreateCompraService(db, new ConflictUnitOfWork());
        var result = await conflictService.UpdateCompraAsync(
            compraId,
            UpdateRequest(seed, pesoKg: 200m),
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Conflict, result.Status);
    }

    [Fact]
    public async Task DeleteCompra_SinSecadoConInventarioDisponible_EliminaEnCascada()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(
                seed,
                incentivo: new CreateCompraCafeIncentivoRequest
                {
                    Modalidad = ModalidadIncentivoCompraCafe.ValorFijoPorKg,
                    Valor = 500m,
                }),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        Assert.True(creada.Value.PuedeEliminarse);
        Assert.Null(creada.Value.MotivoBloqueoEliminacion);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.True(detalle.PuedeEliminarse);
        Assert.Null(detalle.MotivoBloqueoEliminacion);
        Assert.Equal(250m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(
            TipoMovimientoInventarioCompraCafe.EntradaCompra,
            Assert.Single(detalle.MovimientosInventario).TipoMovimiento);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        db.ChangeTracker.Clear();
        Assert.False(await db.ComprasCafe.AnyAsync());
        Assert.False(await db.ComprasCafeIncentivos.AnyAsync());
        Assert.False(await db.EventosCompraCafe.AnyAsync());
        Assert.False(await db.InventariosCompraCafe.AnyAsync());
        Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync());
        Assert.Equal(
            OperationStatus.NotFound,
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Status);
    }

    [Fact]
    public async Task DeleteCompra_RequiereSecadoSinSecadoRegistrado_EsEliminable()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: true);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.True(detalle.PuedeEliminarse);
        Assert.Empty(detalle.Secados);
        Assert.Empty(detalle.MovimientosInventario);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        db.ChangeTracker.Clear();
        Assert.False(await db.ComprasCafe.AnyAsync());
        Assert.False(await db.InventariosCompraCafe.AnyAsync());
        Assert.False(await db.EventosCompraCafe.AnyAsync());
    }

    [Fact]
    public async Task DeleteCompra_ConSecadoParcial_EliminaEnCascada()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: true);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        var secado = await service.RegistrarSecadoAsync(
            compraId,
            SecadoRequest(pesoFinalKg: 90m, completo: false),
            usuarioId: null,
            CancellationToken.None);
        Assert.Equal(OperationStatus.Success, secado.Status);

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.True(detalle.PuedeEditarse);
        Assert.True(detalle.PuedeEliminarse);
        Assert.Null(detalle.MotivoBloqueoEliminacion);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        db.ChangeTracker.Clear();
        Assert.False(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.False(await db.SecadosCompraCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.False(await db.InventariosCompraCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.False(await db.EventosCompraCafe.AnyAsync(x => x.CompraCafeId == compraId));
    }

    [Fact]
    public async Task DeleteCompra_ConConsumoYReversaDeLoteEliminado_EliminaEnCascada()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var lote = new LoteCafeTerminado
        {
            CodigoLote = "LOTE-REVERTIDO",
            FechaProduccion = Today.ToDateOnly(),
            Estado = EstadoLoteCafe.Eliminado,
            CreadoEn = Now.UtcDateTime,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        db.MovimientosInventarioCompraCafe.AddRange(
            new MovimientoInventarioCompraCafe
            {
                CompraCafeId = compraId,
                LoteCafeId = lote.LoteCafeId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
                PesoKg = 10m,
                FechaMovimiento = Now.UtcDateTime,
                CreadoEn = Now.UtcDateTime,
            },
            new MovimientoInventarioCompraCafe
            {
                CompraCafeId = compraId,
                LoteCafeId = lote.LoteCafeId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ReversaConsumo,
                PesoKg = 10m,
                FechaMovimiento = Now.UtcDateTime,
                CreadoEn = Now.UtcDateTime,
            });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.Equal(250m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalle.Inventario.PesoConsumidoKg);
        Assert.True(detalle.PuedeEditarse);
        Assert.True(detalle.PuedeEliminarse);
        Assert.Null(detalle.MotivoBloqueoEliminacion);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        db.ChangeTracker.Clear();
        Assert.False(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compraId));
        Assert.True(await db.LotesCafeTerminado.AnyAsync(x =>
            x.LoteCafeId == lote.LoteCafeId));
    }

    [Theory]
    [InlineData(EstadoLoteCafe.Activo)]
    [InlineData(EstadoLoteCafe.Agotado)]
    [InlineData(EstadoLoteCafe.Bloqueado)]
    public async Task DeleteCompra_ConLoteVigente_SeBloquea(
        EstadoLoteCafe estadoLote)
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        var lote = await AddLoteYMovimientoAsync(db, compraId, estadoLote);

        db.ChangeTracker.Clear();
        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.False(detalle.PuedeEditarse);
        Assert.Equal(
            MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado,
            detalle.MotivoBloqueoEdicion);
        Assert.False(detalle.PuedeAjustarInventario);
        Assert.Equal(
            MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado,
            detalle.MotivoBloqueoAjusteInventario);
        Assert.False(detalle.PuedeEliminarse);
        Assert.Equal(
            MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado,
            detalle.MotivoBloqueoEliminacion);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        db.ChangeTracker.Clear();
        Assert.True(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.True(await db.MovimientosInventarioCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compraId && x.LoteCafeId == lote.LoteCafeId));
    }

    [Fact]
    public async Task DeleteCompra_ConAjusteInventarioSinLote_EliminaEnCascada()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
        {
            CompraCafeId = compraId,
            TipoMovimiento = TipoMovimientoInventarioCompraCafe.AjustePositivo,
            PesoKg = 5m,
            FechaMovimiento = Now.UtcDateTime,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.True(detalle.PuedeEliminarse);
        Assert.Null(detalle.MotivoBloqueoEliminacion);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        db.ChangeTracker.Clear();
        Assert.False(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync(x => x.CompraCafeId == compraId));
    }

    [Fact]
    public async Task DeleteCompra_ConSaldoConsumidoSinLote_EliminaEnCascada()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var inventario = await db.InventariosCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        inventario.PesoDisponibleKg = 200m;
        inventario.PesoConsumidoKg = 50m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.True(detalle.PuedeEliminarse);
        Assert.Null(detalle.MotivoBloqueoEliminacion);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        db.ChangeTracker.Clear();
        Assert.False(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.False(await db.InventariosCompraCafe.AnyAsync(x => x.CompraCafeId == compraId));
    }

    [Fact]
    public async Task DeleteCompra_ConDetalleDeCostoLoteMateriaPrima_SeBloquea()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var lote = new LoteCafeTerminado
        {
            CodigoLote = "LOTE-COSTO-COMPRA",
            FechaProduccion = Today.ToDateOnly(),
            CreadoEn = Now.UtcDateTime,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        var movimiento = await db.MovimientosInventarioCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        var costoLote = new CostoLote
        {
            LoteCafeId = lote.LoteCafeId,
            ClaseCostoLote = ClaseCostoLote.MateriaPrima,
            Concepto = "Materia prima",
            ConceptoCodigoAplicado = "MATERIA_PRIMA",
            ConceptoNombreAplicado = "Materia prima",
            EtapaAplicada = EtapaCosto.Produccion,
            CategoriaAplicada = CategoriaCosto.MateriaPrima,
            TipoCosteo = TipoCosteo.Real,
            OrigenCosto = OrigenCosto.MateriaPrimaAutomatica,
            BaseCantidad = 10m,
            TarifaAplicada = 100m,
            Monto = 1_000m,
            FechaCosto = Today.ToDateOnly(),
            EstadoCosto = EstadoCosto.Activo,
            CreadoEn = Now.UtcDateTime,
            DetallesMateriaPrima =
            [
                new CostoLoteMateriaPrimaDetalle
                {
                    MovimientoInventarioCompraCafeId =
                        movimiento.MovimientoInventarioCompraCafeId,
                    CompraCafeId = compraId,
                    PesoConsumidoKg = 10m,
                    CostoKg = 100m,
                    Monto = 1_000m,
                    NumeroCompra = 1,
                    FechaCompra = Today.ToDateOnly(),
                    PesoInicialKg = 100m,
                    PesoFinalKg = 0m,
                    TotalPagar = 1_000m,
                    SecadoCompleto = false,
                },
            ],
        };
        db.CostosLote.Add(costoLote);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.False(detalle.PuedeEliminarse);
        Assert.Equal(
            MotivoBloqueoEliminacionCompraCafe.CostosLote,
            detalle.MotivoBloqueoEliminacion);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        db.ChangeTracker.Clear();
        Assert.True(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.True(await db.CostosLote.AnyAsync());
        Assert.True(await db.CostosLoteMateriaPrimaDetalle.AnyAsync());
    }

    [Fact]
    public async Task DeleteCompra_ConCostoLoteLegadoAsociado_SeBloquea()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var lote = new LoteCafeTerminado
        {
            CodigoLote = "LOTE-COSTO-COMPRA-LEGADO",
            FechaProduccion = Today.ToDateOnly(),
            CreadoEn = Now.UtcDateTime,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        var movimiento = await db.MovimientosInventarioCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        db.CostosLote.Add(new CostoLote
        {
            LoteCafeId = lote.LoteCafeId,
            ConceptoCostoId = null,
            EtapaAplicada = EtapaCosto.Produccion,
            CategoriaAplicada = CategoriaCosto.MateriaPrima,
            ConceptoCodigoAplicado = "MATERIA_PRIMA",
            ConceptoNombreAplicado = "Materia prima",
            TipoCosteo = TipoCosteo.Real,
            OrigenCosto = OrigenCosto.MateriaPrimaAutomatica,
            MovimientoInventarioCompraCafeId =
                movimiento.MovimientoInventarioCompraCafeId,
            BaseCantidad = 10m,
            TarifaAplicada = 100m,
            Monto = 1_000m,
            FechaCosto = Today.ToDateOnly(),
            EstadoCosto = EstadoCosto.Activo,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var detalle = Assert.IsType<CompraCafeDetalleDto>(
            (await service.GetCompraAsync(compraId, CancellationToken.None)).Value);
        Assert.False(detalle.PuedeEliminarse);
        Assert.Equal(
            MotivoBloqueoEliminacionCompraCafe.CostosLote,
            detalle.MotivoBloqueoEliminacion);

        var result = await service.DeleteCompraAsync(compraId, CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        db.ChangeTracker.Clear();
        Assert.True(await db.ComprasCafe.AnyAsync(x => x.CompraCafeId == compraId));
        Assert.True(await db.CostosLote.AnyAsync());
    }

    [Fact]
    public async Task DeleteCompra_Inexistente_RetornaNotFound()
    {
        await using var db = CreateDbContext();
        var service = CreateCompraService(db);

        var result = await service.DeleteCompraAsync(999, CancellationToken.None);

        Assert.Equal(OperationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task AjustarInventario_PesoMayor_RegistraAjustePositivoYConservaConsumido()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        var lote = new LoteCafeTerminado
        {
            CodigoLote = "LOTE-CONSUMO-AJUSTE",
            FechaProduccion = Today.ToDateOnly(),
            Estado = EstadoLoteCafe.Eliminado,
            CreadoEn = Now.UtcDateTime,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();
        db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
        {
            CompraCafeId = compraId,
            LoteCafeId = lote.LoteCafeId,
            TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
            PesoKg = 40m,
            FechaMovimiento = Now.UtcDateTime,
            CreadoEn = Now.UtcDateTime,
        });
        var inventario = await db.InventariosCompraCafe
            .SingleAsync(x => x.CompraCafeId == compraId);
        inventario.PesoDisponibleKg = 210m;
        inventario.PesoConsumidoKg = 40m;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await service.AjustarInventarioAsync(
            compraId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 260m,
                Observacion = "  Conteo físico de bodega  ",
            },
            usuarioId: 42,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(260m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(40m, detalle.Inventario.PesoConsumidoKg);
        Assert.Equal(Now.UtcDateTime, detalle.Inventario.ActualizadoEn);
        var ajuste = Assert.Single(
            detalle.MovimientosInventario,
            x => x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.AjustePositivo);
        Assert.Equal(50m, ajuste.PesoKg);
        Assert.Equal(Now.UtcDateTime, ajuste.FechaMovimiento);
        Assert.Equal(42, ajuste.UsuarioId);
        Assert.Equal($"AJUSTE-{detalle.NumeroCompra}", ajuste.Referencia);
        Assert.Equal("Conteo físico de bodega", ajuste.Observacion);

        db.ChangeTracker.Clear();
        await AssertLedgerInvariantsAsync(db, compraId);
        var persistido = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraId);
        Assert.Equal(260m, persistido.PesoDisponibleKg);
        Assert.Equal(40m, persistido.PesoConsumidoKg);
    }

    [Fact]
    public async Task AjustarInventario_PesoMenor_RegistraAjusteNegativo()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);

        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.AjustarInventarioAsync(
            compraId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 200m,
                Observacion = "Merma detectada en revisión",
            },
            usuarioId: 9,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(200m, detalle.Inventario!.PesoDisponibleKg);
        Assert.Equal(0m, detalle.Inventario.PesoConsumidoKg);
        var ajuste = Assert.Single(
            detalle.MovimientosInventario,
            x => x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.AjusteNegativo);
        Assert.Equal(50m, ajuste.PesoKg);
        Assert.Equal(9, ajuste.UsuarioId);

        db.ChangeTracker.Clear();
        await AssertLedgerInvariantsAsync(db, compraId);
    }

    [Fact]
    public async Task AjustarInventario_ObjetivoCero_RegistraAjusteNegativoHastaCero()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.AjustarInventarioAsync(
            compraId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 0m,
                Observacion = "Saldo agotado según conteo",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        Assert.Equal(0m, result.Value!.Inventario!.PesoDisponibleKg);
        Assert.Contains(
            result.Value.MovimientosInventario,
            x => x.TipoMovimiento ==
                     TipoMovimientoInventarioCompraCafe.AjusteNegativo &&
                 x.PesoKg == 250m);

        db.ChangeTracker.Clear();
        await AssertLedgerInvariantsAsync(db, compraId);
    }

    [Fact]
    public async Task AjustarInventario_DiferenciaDentroDeTolerancia_NoRegistraMovimiento()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;

        var result = await service.AjustarInventarioAsync(
            compraId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 250.001m,
                Observacion = "Diferencia dentro de tolerancia",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        var detalle = Assert.IsType<CompraCafeDetalleDto>(result.Value);
        Assert.Equal(250m, detalle.Inventario!.PesoDisponibleKg);
        Assert.DoesNotContain(
            detalle.MovimientosInventario,
            x => x.TipoMovimiento is
                TipoMovimientoInventarioCompraCafe.AjustePositivo or
                TipoMovimientoInventarioCompraCafe.AjusteNegativo);
        Assert.Single(detalle.MovimientosInventario);
    }

    [Fact]
    public async Task AjustarInventario_ConLoteVigente_SeBloquea()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        await AddLoteYMovimientoAsync(db, compraId, EstadoLoteCafe.Activo);
        db.ChangeTracker.Clear();

        var result = await service.AjustarInventarioAsync(
            compraId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 300m,
                Observacion = "Intento con lote vigente",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey("Compra"));
        db.ChangeTracker.Clear();
        Assert.False(await db.MovimientosInventarioCompraCafe.AnyAsync(x =>
            x.CompraCafeId == compraId &&
            (x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.AjustePositivo ||
             x.TipoMovimiento ==
                 TipoMovimientoInventarioCompraCafe.AjusteNegativo)));
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraId);
        Assert.Equal(250m, inventario.PesoDisponibleKg);
    }

    [Fact]
    public async Task AjustarInventario_ConLoteEliminado_SePermite()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);
        var compraId = creada.Value!.CompraCafeId;
        await AddLoteYMovimientoAsync(db, compraId, EstadoLoteCafe.Eliminado);
        db.ChangeTracker.Clear();

        var result = await service.AjustarInventarioAsync(
            compraId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 260m,
                Observacion = "Ajuste tras eliminar lote",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Success, result.Status);
        Assert.Equal(260m, result.Value!.Inventario!.PesoDisponibleKg);
        Assert.Contains(
            result.Value.MovimientosInventario,
            x => x.TipoMovimiento ==
                     TipoMovimientoInventarioCompraCafe.AjustePositivo &&
                 x.PesoKg == 10m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AjustarInventario_SinObservacion_RetornaValidacion(
        string? observacion)
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        var result = await service.AjustarInventarioAsync(
            creada.Value!.CompraCafeId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 300m,
                Observacion = observacion,
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(
            nameof(AjustarInventarioCompraCafeRequest.Observacion),
            result.Errors.Keys);
    }

    [Fact]
    public async Task AjustarInventario_ObservacionMayorA250_RetornaValidacion()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        var result = await service.AjustarInventarioAsync(
            creada.Value!.CompraCafeId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 300m,
                Observacion = new string('a', 251),
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(
            nameof(AjustarInventarioCompraCafeRequest.Observacion),
            result.Errors.Keys);
    }

    public static IEnumerable<object?[]> PesosObjetivoInvalidos =>
    [
        [null],
        [-1m],
        [10.1234m],
    ];

    [Theory]
    [MemberData(nameof(PesosObjetivoInvalidos))]
    public async Task AjustarInventario_PesoObjetivoInvalido_RetornaValidacion(
        decimal? pesoObjetivo)
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        var result = await service.AjustarInventarioAsync(
            creada.Value!.CompraCafeId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = pesoObjetivo,
                Observacion = "Validación de peso",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.ValidationFailed, result.Status);
        Assert.Contains(
            nameof(AjustarInventarioCompraCafeRequest.PesoDisponibleObjetivoKg),
            result.Errors.Keys);
    }

    [Fact]
    public async Task AjustarInventario_Inexistente_RetornaNotFound()
    {
        await using var db = CreateDbContext();
        var service = CreateCompraService(db);

        var result = await service.AjustarInventarioAsync(
            999,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 10m,
                Observacion = "Compra inexistente",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task AjustarInventario_ConflictoDeConcurrencia_RetornaConflict()
    {
        await using var db = CreateDbContext();
        var seed = await SeedCatalogosAsync(db, requiereSecado: false);
        var service = CreateCompraService(db);
        var creada = await service.CreateCompraAsync(
            CompraRequest(seed),
            usuarioId: null,
            CancellationToken.None);

        var conflictService = CreateCompraService(db, new ConflictUnitOfWork());
        var result = await conflictService.AjustarInventarioAsync(
            creada.Value!.CompraCafeId,
            new AjustarInventarioCompraCafeRequest
            {
                PesoDisponibleObjetivoKg = 300m,
                Observacion = "Conflicto simulado",
            },
            usuarioId: null,
            CancellationToken.None);

        Assert.Equal(OperationStatus.Conflict, result.Status);
    }

    private static async Task AssertLedgerInvariantsAsync(
        ProyectoCafeDbContext db,
        int compraId)
    {
        var inventario = await db.InventariosCompraCafe
            .AsNoTracking()
            .SingleAsync(x => x.CompraCafeId == compraId);
        var movimientos = await db.MovimientosInventarioCompraCafe
            .AsNoTracking()
            .Where(x => x.CompraCafeId == compraId)
            .ToListAsync();

        var saldo = CompraCafeReglas.RedondearPeso(movimientos.Sum(x =>
            InventarioCompraCafeReglas.PesoConSigno(
                x.TipoMovimiento,
                x.PesoKg)));
        var consumido = CompraCafeReglas.RedondearPeso(
            movimientos
                .Where(x => x.TipoMovimiento ==
                            TipoMovimientoInventarioCompraCafe.ConsumoLote)
                .Sum(x => x.PesoKg) -
            movimientos
                .Where(x => x.TipoMovimiento ==
                            TipoMovimientoInventarioCompraCafe.ReversaConsumo)
                .Sum(x => x.PesoKg));

        Assert.Equal(saldo, inventario.PesoDisponibleKg);
        Assert.Equal(consumido, inventario.PesoConsumidoKg);
        Assert.True(inventario.PesoDisponibleKg >= 0m);
        Assert.True(inventario.PesoConsumidoKg >= 0m);
    }

    private static UpdateCompraCafeRequest UpdateRequest(
        SeedData seed,
        decimal pesoKg = 250m,
        decimal? precioCarga = 1_000_000m,
        CreateCompraCafeIncentivoRequest? incentivo = null) =>
        new()
        {
            CaficultorId = seed.Caficultor.CaficultorId,
            FechaCompra = Today.ToDateOnly(),
            TipoCompraCafeId = seed.Tipo.TipoCompraCafeId,
            VariedadCafeId = seed.Variedad.VariedadCafeId,
            PesoInicialKg = pesoKg,
            PrecioCarga = precioCarga,
            Incentivo = incentivo,
            Observacion = "Compra de prueba",
        };

    private static async Task<LoteCafeTerminado> AddLoteYMovimientoAsync(
        ProyectoCafeDbContext db,
        int compraId,
        EstadoLoteCafe estadoLote)
    {
        var lote = new LoteCafeTerminado
        {
            CodigoLote = $"LOTE-{Guid.NewGuid():N}"[..20],
            FechaProduccion = Today.ToDateOnly(),
            Estado = estadoLote,
            CreadoEn = Now.UtcDateTime,
        };
        db.LotesCafeTerminado.Add(lote);
        await db.SaveChangesAsync();

        db.MovimientosInventarioCompraCafe.Add(new MovimientoInventarioCompraCafe
        {
            CompraCafeId = compraId,
            LoteCafeId = lote.LoteCafeId,
            TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
            PesoKg = 10m,
            FechaMovimiento = Now.UtcDateTime,
            CreadoEn = Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
        return lote;
    }

    private static RegistrarSecadoCompraCafeRequest SecadoRequest(
        decimal pesoFinalKg,
        bool completo = false) =>
        new()
        {
            FechaRecoleccion = Today.AddDays(-1).ToDateOnly(),
            PesoFinalKg = pesoFinalKg,
            FechaPesajeFinal = Today.ToDateOnly(),
            Completo = completo,
        };

    private static CreateCompraCafeRequest CompraRequest(
        SeedData seed,
        decimal pesoKg = 250m,
        CreateCompraCafeIncentivoRequest? incentivo = null,
        decimal? precioCarga = 1_000_000m) =>
        new()
        {
            CaficultorId = seed.Caficultor.CaficultorId,
            FechaCompra = Today.ToDateOnly(),
            TipoCompraCafeId = seed.Tipo.TipoCompraCafeId,
            VariedadCafeId = seed.Variedad.VariedadCafeId,
            PesoInicialKg = pesoKg,
            PrecioCarga = precioCarga,
            Incentivo = incentivo,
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
        decimal porcentajePrecioCarga = 100m)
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
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = Now.UtcDateTime,
        };

        db.Caficultores.Add(caficultor);
        db.VariedadesCafe.Add(variedad);
        db.TiposCompraCafe.Add(tipo);

        await db.SaveChangesAsync();

        return new SeedData(caficultor, variedad, tipo);
    }

    private static CompraCafeService CreateCompraService(
        ProyectoCafeDbContext db,
        IUnitOfWork? unitOfWork = null) =>
        new(
            new CaficultorRepository(db),
            new TipoCompraCafeRepository(db),
            new VariedadCafeRepository(db),
            new CompraCafeRepository(db),
            unitOfWork ?? new UnitOfWork(db),
            new FixedTimeProvider(Now));

    private sealed record SeedData(
        Caficultor Caficultor,
        VariedadCafe Variedad,
        TipoCompraCafe Tipo);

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
