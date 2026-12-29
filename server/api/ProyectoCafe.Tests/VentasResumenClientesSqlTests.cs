using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Application.Services;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Infrastructure.Data;
using ProyectoCafe.Tests.Infrastructure;

namespace ProyectoCafe.Tests;

/// <summary>
/// Verifica que la consulta agrupada por cliente se traduzca y ejecute en
/// SQL Server (no solo en el proveedor InMemory) con agregaciones de detalles
/// y pagos.
/// </summary>
[Collection("SqlIntegration")]
public sealed class VentasResumenClientesSqlTests
{
    private readonly ProyectoCafeSqlIntegrationFactory _factory;

    public VentasResumenClientesSqlTests(ProyectoCafeSqlIntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ResumenClientes_AgregaEnSqlServerSinProductoCartesiano()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProyectoCafeDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<VentaService>();

        var now = DateTime.UtcNow;
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var presentacion = new PresentacionCafe
        {
            Codigo = $"SQL-P-{suffix}",
            Nombre = $"SQL Presentación {suffix}",
            PesoUnitarioGramos = 250,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var tipoCafe = new TipoCafe
        {
            Codigo = $"SQL-T-{suffix}",
            Nombre = $"SQL Tipo {suffix}",
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        db.PresentacionesCafe.Add(presentacion);
        db.TiposCafe.Add(tipoCafe);
        await db.SaveChangesAsync();

        var precio = new PrecioVenta
        {
            Nombre = $"SQL Precio {suffix}",
            PresentacionCafeId = presentacion.PresentacionCafeId,
            Precio = 20_000m,
            Estado = EstadoCatalogoCafe.Activo,
            CreadoEn = now,
        };
        var cliente1 = NuevoCliente($"SQL Cliente A {suffix}", $"SA-{suffix}", EstadoCatalogoCafe.Activo, now);
        var cliente2 = NuevoCliente($"SQL Cliente B {suffix}", $"SB-{suffix}", EstadoCatalogoCafe.Inactivo, now);
        db.PreciosVenta.Add(precio);
        db.Clientes.AddRange(cliente1, cliente2);
        await db.SaveChangesAsync();

        var siguienteNumero = (await db.Ventas.MaxAsync(v => (int?)v.NumeroVenta) ?? 0) + 1;
        var venta1 = NuevaVenta(
            siguienteNumero,
            cliente1.ClienteId,
            EstadoVenta.Registrada,
            50_000m,
            now.AddMinutes(-3),
            now,
            presentacion.PresentacionCafeId,
            tipoCafe.TipoCafeId,
            precio.PrecioVentaId,
            cantidad: 2,
            pagos: [(20_000m, false), (5_000m, true)]);
        var venta2 = NuevaVenta(
            siguienteNumero + 1,
            cliente1.ClienteId,
            EstadoVenta.Cancelada,
            30_000m,
            now.AddMinutes(-2),
            now,
            presentacion.PresentacionCafeId,
            tipoCafe.TipoCafeId,
            precio.PrecioVentaId,
            cantidad: 1,
            pagos: []);
        var venta3 = NuevaVenta(
            siguienteNumero + 2,
            cliente2.ClienteId,
            EstadoVenta.Registrada,
            40_000m,
            now.AddMinutes(-1),
            now,
            presentacion.PresentacionCafeId,
            tipoCafe.TipoCafeId,
            precio.PrecioVentaId,
            cantidad: 2,
            pagos: [(40_000m, false)]);
        db.Ventas.AddRange(venta1, venta2, venta3);
        await db.SaveChangesAsync();

        try
        {
            var resultado = await service.GetVentasResumenClientesAsync(
                new VentaFiltro
                {
                    ClienteId = [cliente1.ClienteId, cliente2.ClienteId],
                },
                pagina: 1,
                tamanoPagina: 25,
                ordenarPor: null,
                direccion: null,
                CancellationToken.None);

            Assert.True(resultado.IsSuccess);
            var resumen = resultado.Value!;
            Assert.Equal(2, resumen.TotalGrupos);
            Assert.Equal(3, resumen.TotalVentas);
            Assert.Equal(2, resumen.TotalVentasRegistradas);
            Assert.Equal(1, resumen.TotalVentasNoComputables);
            Assert.Equal(90_000m, resumen.Resumen.Total);
            Assert.Equal(60_000m, resumen.Resumen.Pagado);
            Assert.Equal(4, resumen.Resumen.Productos);
            Assert.Equal(30_000m, resumen.Resumen.Saldo);

            Assert.Equal(
                new[] { cliente1.ClienteId, cliente2.ClienteId },
                resumen.Items.Select(x => x.ClienteId!.Value).ToArray());

            var grupo1 = resumen.Items[0];
            Assert.Equal(1, grupo1.VentasRegistradas);
            Assert.Equal(1, grupo1.VentasNoComputables);
            Assert.Equal(2, grupo1.Unidades);
            Assert.Equal(50_000m, grupo1.Total);
            Assert.Equal(20_000m, grupo1.Pagado);
            Assert.Equal(30_000m, grupo1.Saldo);
            Assert.Equal(now.AddMinutes(-2), grupo1.UltimaVenta);

            var grupo2 = resumen.Items[1];
            Assert.Equal(1, grupo2.VentasRegistradas);
            Assert.Equal(0, grupo2.VentasNoComputables);
            Assert.Equal(2, grupo2.Unidades);
            Assert.Equal(40_000m, grupo2.Total);
            Assert.Equal(40_000m, grupo2.Pagado);
            Assert.Equal(0m, grupo2.Saldo);
        }
        finally
        {
            // Limpia solo los datos únicos creados por esta prueba en la base local/CI.
            var ventaIds = new[] { venta1.VentaId, venta2.VentaId, venta3.VentaId };
            db.ChangeTracker.Clear();
            await db.PagosVenta.Where(p => ventaIds.Contains(p.VentaId)).ExecuteDeleteAsync();
            await db.VentaDetalles.Where(d => ventaIds.Contains(d.VentaId)).ExecuteDeleteAsync();
            await db.Ventas.Where(v => ventaIds.Contains(v.VentaId)).ExecuteDeleteAsync();
            await db.PreciosVenta
                .Where(p => p.PrecioVentaId == precio.PrecioVentaId)
                .ExecuteDeleteAsync();
            await db.Clientes
                .Where(c => c.ClienteId == cliente1.ClienteId || c.ClienteId == cliente2.ClienteId)
                .ExecuteDeleteAsync();
            await db.PresentacionesCafe
                .Where(p => p.PresentacionCafeId == presentacion.PresentacionCafeId)
                .ExecuteDeleteAsync();
            await db.TiposCafe
                .Where(t => t.TipoCafeId == tipoCafe.TipoCafeId)
                .ExecuteDeleteAsync();
        }
    }

    private static Cliente NuevoCliente(
        string nombre,
        string identificacion,
        EstadoCatalogoCafe estado,
        DateTime now) =>
        new()
        {
            TipoIdentificacion = "NIT",
            NumeroIdentificacion = identificacion,
            Nombre = nombre,
            Estado = estado,
            CreadoEn = now,
        };

    private static Venta NuevaVenta(
        int numeroVenta,
        int clienteId,
        EstadoVenta estado,
        decimal total,
        DateTime fechaVenta,
        DateTime now,
        int presentacionCafeId,
        int tipoCafeId,
        int precioVentaId,
        int cantidad,
        (decimal Monto, bool Anulado)[] pagos) =>
        new()
        {
            NumeroVenta = numeroVenta,
            ClienteId = clienteId,
            Estado = estado,
            EstadoEntrega = EstadoEntregaVenta.PendientePreparacion,
            Total = total,
            FechaVenta = fechaVenta,
            CreadoEn = now,
            Detalles =
            [
                new VentaDetalle
                {
                    PresentacionCafeId = presentacionCafeId,
                    TipoCafeId = tipoCafeId,
                    PrecioVentaId = precioVentaId,
                    CantidadPaquetes = cantidad,
                    PrecioUnitario = total / cantidad,
                    Subtotal = total,
                    CreadoEn = now,
                },
            ],
            Pagos = pagos.Select((pago, index) => new PagoVenta
            {
                Monto = pago.Monto,
                FechaPago = DateOnly.FromDateTime(fechaVenta),
                MetodoPago = "Efectivo",
                Referencia = $"SQL Pago {index + 1}",
                CreadoEn = now,
                AnuladoEn = pago.Anulado ? now : null,
            }).ToList(),
        };
}
