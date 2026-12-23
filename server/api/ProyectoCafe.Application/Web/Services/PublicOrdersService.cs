using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Application.Web.Dtos;
using ProyectoCafe.Application.Web.Security;
using ProyectoCafe.Application.Web.Validation;
using ProyectoCafe.Domain.Entities.Web;

namespace ProyectoCafe.Application.Web.Services;

public sealed class PublicOrdersService(
    IWebPedidoRepository pedidos,
    IWebProductoRepository productos,
    IWebAjusteSitioRepository ajustes,
    IVentaRepository ventas,
    IUnitOfWork unitOfWork,
    IOptions<WebOrdersOptions> options,
    TimeProvider timeProvider,
    ILogger<PublicOrdersService> logger)
{
    private const decimal DefaultTarifaEnvio = 12000m;
    private const decimal DefaultUmbralEnvioGratis = 150000m;

    private readonly IWebPedidoRepository _pedidos = pedidos;
    private readonly IWebProductoRepository _productos = productos;
    private readonly IWebAjusteSitioRepository _ajustes = ajustes;
    private readonly IVentaRepository _ventas = ventas;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly WebOrdersOptions _options = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<PublicOrdersService> _logger = logger;

    public async Task<OperationResult<CreatePublicOrderResponse>> CreateOrderAsync(
        CreatePublicOrderRequest request,
        string? idempotencyKey,
        CancellationToken ct)
    {
        var key = (idempotencyKey ?? string.Empty).Trim();
        if (key.Length == 0)
        {
            return OperationResult<CreatePublicOrderResponse>.Validation(
                WebValidation.Error("Idempotency-Key", "La cabecera Idempotency-Key es requerida."));
        }

        if (key.Length > 128)
        {
            return OperationResult<CreatePublicOrderResponse>.Validation(
                WebValidation.Error("Idempotency-Key", "Idempotency-Key no puede exceder 128 caracteres."));
        }

        if (!string.IsNullOrWhiteSpace(request.Honeypot))
        {
            return OperationResult<CreatePublicOrderResponse>.Validation(
                WebValidation.Error("Honeypot", "No se pudo procesar la solicitud."));
        }

        var existingByKey = await _pedidos.FindByIdempotencyKeyAsync(key, ct);
        if (existingByKey is not null)
        {
            return OperationResult<CreatePublicOrderResponse>.Success(
                MapCreateResponse(existingByKey, token: null, isReplay: true));
        }

        if (!TryNormalizeRequest(request, out var normalized, out var errors))
        {
            return OperationResult<CreatePublicOrderResponse>.Validation(errors);
        }

        var ajuste = await _ajustes.FindAsync(ct);
        if (normalized.MetodoEntrega == MetodoEntregaPedido.Recogida &&
            ajuste is { HabilitarRecogida: false })
        {
            return OperationResult<CreatePublicOrderResponse>.Validation(
                WebValidation.Error(nameof(CreatePublicOrderRequest.MetodoEntrega), "La recogida no está habilitada."));
        }

        var resolvedItems = new List<ResolvedOrderItem>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in normalized.Items)
        {
            var itemKey = $"{item.ProductoSlug}|{item.PresentacionGramos}|{item.Molienda}";
            if (!seenKeys.Add(itemKey))
            {
                return OperationResult<CreatePublicOrderResponse>.Validation(
                    WebValidation.Error(nameof(CreatePublicOrderRequest.Items), "No repitas el mismo producto y variante en varias líneas."));
            }

            var variant = await _productos.FindVariantBySlugAsync(
                item.ProductoSlug,
                item.PresentacionGramos,
                item.Molienda,
                ct);
            if (variant is null || !variant.Activo ||
                variant.ProductoPublico is null ||
                variant.ProductoPublico.Estado != EstadoContenidoPublico.Publicado)
            {
                return OperationResult<CreatePublicOrderResponse>.Validation(
                    WebValidation.Error(nameof(CreatePublicOrderRequest.Items), $"El producto '{item.ProductoSlug}' no está disponible."));
            }

            if (variant.StockPublico < item.Cantidad)
            {
                return OperationResult<CreatePublicOrderResponse>.Conflict(
                    $"No hay stock suficiente para '{variant.ProductoPublico.Nombre}'.");
            }

            resolvedItems.Add(new ResolvedOrderItem(item, variant.ProductoPublicoVarianteId));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var codigo = await GenerateUniqueCodeAsync(ct);
        var rawToken = OrderTokens.GenerateQueryToken();
        var tokenHash = OrderTokens.HashQueryToken(rawToken);
        var tokenLifetimeHours = Math.Max(1, _options.TokenLifetimeHours);
        var expiraEn = now.AddHours(tokenLifetimeHours);

        try
        {
            var result = await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var existing = await _pedidos.FindByIdempotencyKeyAsync(key, token);
                if (existing is not null)
                {
                    return OperationResult<CreatePublicOrderResponse>.Success(
                        MapCreateResponse(existing, token: null, isReplay: true));
                }

                var variantIds = resolvedItems
                    .Select(x => x.VariantId)
                    .Distinct()
                    .OrderBy(id => id)
                    .ToArray();
                foreach (var variantId in variantIds)
                {
                    await _productos.LockVariantAsync(variantId, token);
                }

                var lines = new List<PedidoPublicoItem>();
                var stockUpdates = new List<(ProductoPublicoVariante Variant, int Quantity)>();
                decimal subtotal = 0m;

                foreach (var resolved in resolvedItems)
                {
                    var variant = await _productos.FindVariantForUpdateAsync(resolved.VariantId, token);
                    var product = variant?.ProductoPublico;
                    if (variant is null || !variant.Activo || product is null ||
                        product.Estado != EstadoContenidoPublico.Publicado)
                    {
                        return OperationResult<CreatePublicOrderResponse>.Conflict(
                            $"El producto '{resolved.Request.ProductoSlug}' ya no está disponible.");
                    }

                    if (variant.StockPublico < resolved.Request.Cantidad)
                    {
                        return OperationResult<CreatePublicOrderResponse>.Conflict(
                            $"No hay stock suficiente para '{product.Nombre}'.");
                    }

                    var lineSubtotal = RoundMoney(variant.Precio * resolved.Request.Cantidad);
                    subtotal += lineSubtotal;

                    lines.Add(new PedidoPublicoItem
                    {
                        ProductoPublicoVarianteId = variant.ProductoPublicoVarianteId,
                        NombreProducto = product.Nombre,
                        SlugProducto = product.Slug,
                        PresentacionGramos = variant.PresentacionGramos,
                        Molienda = variant.Molienda,
                        PrecioUnitario = variant.Precio,
                        Cantidad = resolved.Request.Cantidad,
                        Subtotal = lineSubtotal,
                        LoteCafeId = product.LoteCafeId,
                        CreadoEn = now,
                    });
                    stockUpdates.Add((variant, resolved.Request.Cantidad));
                }

                subtotal = RoundMoney(subtotal);
                var envio = CalculateShipping(normalized.MetodoEntrega, subtotal, ajuste);
                var total = RoundMoney(subtotal + envio);

                foreach (var (variant, quantity) in stockUpdates)
                {
                    variant.StockPublico -= quantity;
                    variant.ActualizadoEn = now;
                }

                var pedido = new PedidoPublico
                {
                    CodigoPublico = codigo,
                    TokenConsultaHash = tokenHash,
                    TokenConsultaExpiraEn = expiraEn,
                    Estado = EstadoPedidoPublico.Nuevo,
                    EstadoPago = EstadoPagoPedidoPublico.Pendiente,
                    ClienteNombre = normalized.ClienteNombre,
                    ClienteEmail = normalized.ClienteEmail,
                    ClienteTelefono = normalized.ClienteTelefono,
                    ClienteDocumento = normalized.ClienteDocumento,
                    MetodoEntrega = normalized.MetodoEntrega,
                    DireccionEntrega = normalized.DireccionEntrega,
                    Ciudad = normalized.Ciudad,
                    Departamento = normalized.Departamento,
                    CodigoPostal = normalized.CodigoPostal,
                    MetodoPago = normalized.MetodoPago,
                    Moneda = "COP",
                    Subtotal = subtotal,
                    Envio = envio,
                    Total = total,
                    IdempotencyKey = key,
                    Notas = normalized.Notas,
                    AceptaHabeasData = normalized.AceptaHabeasData,
                    UtmSource = normalized.UtmSource,
                    UtmMedium = normalized.UtmMedium,
                    UtmCampaign = normalized.UtmCampaign,
                    CreadoEn = now,
                    Items = lines,
                };
                pedido.Eventos.Add(new PedidoPublicoEvento
                {
                    TipoEvento = TipoEventoPedidoPublico.Creacion,
                    EstadoNuevo = EstadoPedidoPublico.Nuevo,
                    EstadoPagoNuevo = EstadoPagoPedidoPublico.Pendiente,
                    FechaEvento = now,
                    CreadoEn = now,
                });

                await _pedidos.AddAsync(pedido, token);
                await _unitOfWork.SaveChangesAsync(token);

                return OperationResult<CreatePublicOrderResponse>.Success(
                    MapCreateResponse(pedido, rawToken, isReplay: false));
            }, ct);

            if (result.IsSuccess && result.Value is { EsReintentoIdempotente: false })
            {
                _logger.LogInformation(
                    "Pedido público {CodigoPedido} creado.",
                    result.Value.CodigoPublico);
            }

            return result;
        }
        catch (ConcurrencyConflictException)
        {
            var existing = await _pedidos.FindByIdempotencyKeyAsync(key, ct);
            if (existing is not null)
            {
                return OperationResult<CreatePublicOrderResponse>.Success(
                    MapCreateResponse(existing, token: null, isReplay: true));
            }

            return OperationResult<CreatePublicOrderResponse>.Conflict(
                "El pedido no se pudo completar por concurrencia; vuelve a intentarlo.");
        }
    }

    public async Task<OperationResult<PublicOrderStatusDto>> GetOrderStatusAsync(
        string codigoPublico,
        string? token,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(codigoPublico) || string.IsNullOrWhiteSpace(token))
        {
            return OperationResult<PublicOrderStatusDto>.NotFound();
        }

        var pedido = await _pedidos.FindByCodigoAsync(codigoPublico.Trim(), ct);
        if (pedido is null || !OrderTokens.VerifyQueryToken(token, pedido.TokenConsultaHash))
        {
            return OperationResult<PublicOrderStatusDto>.NotFound();
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (pedido.TokenConsultaExpiraEn <= now)
        {
            return OperationResult<PublicOrderStatusDto>.NotFound();
        }

        return OperationResult<PublicOrderStatusDto>.Success(new PublicOrderStatusDto
        {
            CodigoPublico = pedido.CodigoPublico,
            Estado = pedido.Estado,
            EstadoPago = pedido.EstadoPago,
            MetodoEntrega = pedido.MetodoEntrega,
            MetodoPago = pedido.MetodoPago,
            Moneda = pedido.Moneda,
            Subtotal = pedido.Subtotal,
            Envio = pedido.Envio,
            Total = pedido.Total,
            CreadoEn = pedido.CreadoEn,
            ActualizadoEn = pedido.ActualizadoEn,
            Items = pedido.Items
                .OrderBy(i => i.PedidoPublicoItemId)
                .Select(i => new OrderSnapshotItemDto
                {
                    NombreProducto = i.NombreProducto,
                    SlugProducto = i.SlugProducto,
                    PresentacionGramos = i.PresentacionGramos,
                    Molienda = i.Molienda,
                    PrecioUnitario = i.PrecioUnitario,
                    Cantidad = i.Cantidad,
                    Subtotal = i.Subtotal,
                })
                .ToArray(),
        });
    }

    public async Task<PagedResult<AdminOrderSummaryDto>> GetAdminOrdersAsync(
        AdminOrderFilter filter,
        CancellationToken ct)
    {
        var sanitized = new AdminOrderFilter
        {
            Estado = filter.Estado,
            EstadoPago = filter.EstadoPago,
            FechaDesde = filter.FechaDesde,
            FechaHasta = filter.FechaHasta,
            Codigo = string.IsNullOrWhiteSpace(filter.Codigo) ? null : filter.Codigo.Trim(),
            Page = Math.Max(1, filter.Page),
            PageSize = Math.Clamp(filter.PageSize, 1, 200),
        };

        var (items, total) = await _pedidos.ListAdminAsync(sanitized, ct);
        return new PagedResult<AdminOrderSummaryDto>
        {
            Items = items.Select(MapAdminSummary).ToArray(),
            Page = sanitized.Page,
            PageSize = sanitized.PageSize,
            Total = total,
        };
    }

    public async Task<OperationResult<AdminOrderDetailDto>> GetAdminOrderAsync(
        int id,
        CancellationToken ct)
    {
        var pedido = await _pedidos.FindByIdAsync(id, ct);
        return pedido is null
            ? OperationResult<AdminOrderDetailDto>.NotFound()
            : OperationResult<AdminOrderDetailDto>.Success(MapAdminDetail(pedido));
    }

    public async Task<OperationResult> ChangeOrderStateAsync(
        int id,
        EstadoPedidoPublico nuevoEstado,
        string? nota,
        int? usuarioId,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(nuevoEstado))
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(nuevoEstado), "El estado no es válido."));
        }

        var noteError = WebValidation.ValidateOptional(nota, "La nota", 1000);
        if (noteError is not null)
        {
            return OperationResult.Validation(WebValidation.Error(nameof(nota), noteError));
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var pedido = await _pedidos.FindByIdAsync(id, token);
                if (pedido is null)
                {
                    return OperationResult.NotFound();
                }

                if (pedido.Estado == nuevoEstado)
                {
                    return OperationResult.Conflict("El pedido ya está en ese estado.");
                }

                if (!IsTransitionAllowed(pedido.Estado, nuevoEstado))
                {
                    return OperationResult.Conflict("Transición de estado no permitida.");
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var previous = pedido.Estado;

                if (nuevoEstado == EstadoPedidoPublico.Cancelado)
                {
                    var variantIds = pedido.Items
                        .Where(i => i.ProductoPublicoVarianteId.HasValue)
                        .Select(i => i.ProductoPublicoVarianteId!.Value)
                        .Distinct()
                        .OrderBy(v => v)
                        .ToArray();

                    foreach (var variantId in variantIds)
                    {
                        await _productos.LockVariantAsync(variantId, token);
                    }

                    foreach (var variantId in variantIds)
                    {
                        var variant = await _productos.FindVariantForUpdateAsync(variantId, token);
                        if (variant is null)
                        {
                            continue;
                        }

                        var quantity = pedido.Items
                            .Where(i => i.ProductoPublicoVarianteId == variantId)
                            .Sum(i => i.Cantidad);
                        variant.StockPublico += quantity;
                        variant.ActualizadoEn = now;
                    }
                }

                pedido.Estado = nuevoEstado;
                pedido.ActualizadoEn = now;
                pedido.Eventos.Add(new PedidoPublicoEvento
                {
                    TipoEvento = TipoEventoPedidoPublico.CambioEstado,
                    EstadoAnterior = previous,
                    EstadoNuevo = nuevoEstado,
                    UsuarioId = usuarioId,
                    FechaEvento = now,
                    Nota = Clean(nota),
                    CreadoEn = now,
                });

                await _unitOfWork.SaveChangesAsync(token);
                return OperationResult.Success();
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict(
                "El pedido fue modificado por otra operación; vuelve a consultarlo.");
        }
    }

    public async Task<OperationResult> MarkPaymentAsync(
        int id,
        EstadoPagoPedidoPublico nuevoEstadoPago,
        string? nota,
        int? usuarioId,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(nuevoEstadoPago))
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(nuevoEstadoPago), "El estado de pago no es válido."));
        }

        var noteError = WebValidation.ValidateOptional(nota, "La nota", 1000);
        if (noteError is not null)
        {
            return OperationResult.Validation(WebValidation.Error(nameof(nota), noteError));
        }

        var pedido = await _pedidos.FindByIdAsync(id, ct);
        if (pedido is null)
        {
            return OperationResult.NotFound();
        }

        if (pedido.EstadoPago == nuevoEstadoPago)
        {
            return OperationResult.Conflict("El pedido ya tiene ese estado de pago.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var previous = pedido.EstadoPago;
        pedido.EstadoPago = nuevoEstadoPago;
        pedido.ActualizadoEn = now;
        pedido.Eventos.Add(new PedidoPublicoEvento
        {
            TipoEvento = TipoEventoPedidoPublico.CambioPago,
            EstadoPagoAnterior = previous,
            EstadoPagoNuevo = nuevoEstadoPago,
            UsuarioId = usuarioId,
            FechaEvento = now,
            Nota = Clean(nota),
            CreadoEn = now,
        });

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict(
                "El pedido fue modificado por otra operación; vuelve a consultarlo.");
        }
    }

    public async Task<OperationResult> AddInternalNoteAsync(
        int id,
        string? nota,
        int? usuarioId,
        CancellationToken ct)
    {
        var normalized = (nota ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(nota), "La nota es requerida."));
        }

        if (normalized.Length > 1000)
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(nota), "La nota no puede exceder 1000 caracteres."));
        }

        var pedido = await _pedidos.FindByIdAsync(id, ct);
        if (pedido is null)
        {
            return OperationResult.NotFound();
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        pedido.Eventos.Add(new PedidoPublicoEvento
        {
            TipoEvento = TipoEventoPedidoPublico.NotaInterna,
            UsuarioId = usuarioId,
            FechaEvento = now,
            Nota = normalized,
            CreadoEn = now,
        });
        pedido.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict(
                "El pedido fue modificado por otra operación; vuelve a consultarlo.");
        }
    }

    public async Task<OperationResult> ConvertToSaleAsync(
        int id,
        int ventaId,
        int? usuarioId,
        CancellationToken ct)
    {
        if (ventaId <= 0)
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(ventaId), "La venta es requerida."));
        }

        var pedido = await _pedidos.FindByIdAsync(id, ct);
        if (pedido is null)
        {
            return OperationResult.NotFound();
        }

        if (pedido.VentaId.HasValue)
        {
            return OperationResult.Conflict("El pedido ya fue convertido en venta.");
        }

        if (pedido.Estado == EstadoPedidoPublico.Cancelado)
        {
            return OperationResult.Conflict("No se puede convertir un pedido cancelado.");
        }

        var venta = await _ventas.FindAsync(ventaId, ct);
        if (venta is null)
        {
            return OperationResult.Validation(
                WebValidation.Error(nameof(ventaId), "La venta no existe."));
        }

        if (await _pedidos.AnyByVentaIdAsync(ventaId, id, ct))
        {
            return OperationResult.Conflict("La venta ya está asociada a otro pedido.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        pedido.VentaId = ventaId;
        pedido.ActualizadoEn = now;
        pedido.Eventos.Add(new PedidoPublicoEvento
        {
            TipoEvento = TipoEventoPedidoPublico.ConversionVenta,
            VentaId = ventaId,
            UsuarioId = usuarioId,
            FechaEvento = now,
            Nota = $"Pedido convertido en venta #{venta.NumeroVenta}.",
            CreadoEn = now,
        });

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict(
                "El pedido fue modificado por otra operación; vuelve a consultarlo.");
        }
    }

    private async Task<string> GenerateUniqueCodeAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = OrderTokens.GeneratePublicCode();
            if (!await _pedidos.CodigoExistsAsync(code, ct))
            {
                return code;
            }
        }

        throw new InvalidOperationException("No se pudo generar un código público único.");
    }

    private static decimal CalculateShipping(
        MetodoEntregaPedido metodoEntrega,
        decimal subtotal,
        AjusteSitio? ajuste)
    {
        if (metodoEntrega == MetodoEntregaPedido.Recogida)
        {
            return 0m;
        }

        var tarifa = ajuste?.TarifaEnvio ?? DefaultTarifaEnvio;
        var umbral = ajuste?.UmbralEnvioGratis ?? DefaultUmbralEnvioGratis;
        if (umbral > 0m && subtotal >= umbral)
        {
            return 0m;
        }

        return RoundMoney(Math.Max(0m, tarifa));
    }

    private static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static bool IsTransitionAllowed(
        EstadoPedidoPublico actual,
        EstadoPedidoPublico nuevo)
    {
        if (actual is EstadoPedidoPublico.Cancelado or EstadoPedidoPublico.Entregado)
        {
            return false;
        }

        if (nuevo == EstadoPedidoPublico.Cancelado)
        {
            return true;
        }

        return (int)nuevo > (int)actual;
    }

    private static bool TryNormalizeRequest(
        CreatePublicOrderRequest request,
        out NormalizedOrder data,
        out Dictionary<string, string[]> errors)
    {
        data = new NormalizedOrder();
        errors = new Dictionary<string, string[]>();

        NormalizeRequired(errors, nameof(CreatePublicOrderRequest.ClienteNombre), request.ClienteNombre, 150, "El nombre", out var nombre);
        data.ClienteNombre = nombre;

        var emailError = WebValidation.ValidateEmail(request.ClienteEmail);
        if (emailError is not null)
        {
            AddError(errors, nameof(CreatePublicOrderRequest.ClienteEmail), emailError);
        }
        else
        {
            data.ClienteEmail = (request.ClienteEmail ?? string.Empty).Trim();
        }

        var phoneError = WebValidation.ValidatePhone(request.ClienteTelefono);
        if (phoneError is not null)
        {
            AddError(errors, nameof(CreatePublicOrderRequest.ClienteTelefono), phoneError);
        }
        else
        {
            data.ClienteTelefono = (request.ClienteTelefono ?? string.Empty).Trim();
        }

        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.ClienteDocumento), request.ClienteDocumento, 30, out var documento);
        data.ClienteDocumento = documento;

        if (!Enum.IsDefined(request.MetodoEntrega))
        {
            AddError(errors, nameof(CreatePublicOrderRequest.MetodoEntrega), "El método de entrega no es válido.");
        }
        else
        {
            data.MetodoEntrega = request.MetodoEntrega;
        }

        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.DireccionEntrega), request.DireccionEntrega, 250, out var direccion);
        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.Ciudad), request.Ciudad, 100, out var ciudad);
        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.Departamento), request.Departamento, 100, out var departamento);
        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.CodigoPostal), request.CodigoPostal, 20, out var postal);
        data.DireccionEntrega = direccion;
        data.Ciudad = ciudad;
        data.Departamento = departamento;
        data.CodigoPostal = postal;

        if (request.MetodoEntrega == MetodoEntregaPedido.Envio)
        {
            if (string.IsNullOrWhiteSpace(direccion))
            {
                AddError(errors, nameof(CreatePublicOrderRequest.DireccionEntrega), "La dirección es requerida para envío.");
            }

            if (string.IsNullOrWhiteSpace(ciudad))
            {
                AddError(errors, nameof(CreatePublicOrderRequest.Ciudad), "La ciudad es requerida para envío.");
            }

            if (string.IsNullOrWhiteSpace(departamento))
            {
                AddError(errors, nameof(CreatePublicOrderRequest.Departamento), "El departamento es requerido para envío.");
            }
        }

        if (!Enum.IsDefined(request.MetodoPago))
        {
            AddError(errors, nameof(CreatePublicOrderRequest.MetodoPago), "El método de pago no es válido.");
        }
        else
        {
            data.MetodoPago = request.MetodoPago;
        }

        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.Notas), request.Notas, 500, out var notas);
        data.Notas = notas;

        if (!request.AceptaHabeasData)
        {
            AddError(errors, nameof(CreatePublicOrderRequest.AceptaHabeasData), "Debes aceptar la política de Habeas Data.");
        }
        else
        {
            data.AceptaHabeasData = true;
        }

        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.UtmSource), request.UtmSource, 100, out var utmSource);
        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.UtmMedium), request.UtmMedium, 100, out var utmMedium);
        NormalizeOptional(errors, nameof(CreatePublicOrderRequest.UtmCampaign), request.UtmCampaign, 100, out var utmCampaign);
        data.UtmSource = utmSource;
        data.UtmMedium = utmMedium;
        data.UtmCampaign = utmCampaign;

        var items = request.Items ?? [];
        if (items.Count == 0)
        {
            AddError(errors, nameof(CreatePublicOrderRequest.Items), "El pedido debe tener al menos un producto.");
        }
        else if (items.Count > 20)
        {
            AddError(errors, nameof(CreatePublicOrderRequest.Items), "El pedido no puede tener más de 20 líneas.");
        }

        var normalizedItems = new List<NormalizedOrderItem>();
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var prefix = $"{nameof(CreatePublicOrderRequest.Items)}[{index}]";
            var slug = (item.ProductoSlug ?? string.Empty).Trim().ToLowerInvariant();
            var slugError = WebValidation.SlugError(slug);
            if (slugError is not null)
            {
                AddError(errors, prefix + ".ProductoSlug", slugError);
            }

            if (!ProductoPublicoVariante.PresentacionesPermitidas.Contains(item.PresentacionGramos))
            {
                AddError(errors, prefix + ".PresentacionGramos", "El gramaje debe ser 250, 340, 500 o 1000.");
            }

            if (!Enum.IsDefined(item.Molienda))
            {
                AddError(errors, prefix + ".Molienda", "La molienda no es válida.");
            }

            if (item.Cantidad <= 0)
            {
                AddError(errors, prefix + ".Cantidad", "La cantidad debe ser mayor que cero.");
            }
            else if (item.Cantidad > 20)
            {
                AddError(errors, prefix + ".Cantidad", "La cantidad máxima por línea es 20.");
            }

            normalizedItems.Add(new NormalizedOrderItem
            {
                ProductoSlug = slug,
                PresentacionGramos = item.PresentacionGramos,
                Molienda = item.Molienda,
                Cantidad = item.Cantidad,
            });
        }

        data.Items = normalizedItems;
        return errors.Count == 0;
    }

    private static CreatePublicOrderResponse MapCreateResponse(
        PedidoPublico pedido,
        string? token,
        bool isReplay) =>
        new()
        {
            PedidoPublicoId = pedido.PedidoPublicoId,
            CodigoPublico = pedido.CodigoPublico,
            TokenConsulta = token,
            TokenConsultaExpiraEn = pedido.TokenConsultaExpiraEn,
            Estado = pedido.Estado,
            EstadoPago = pedido.EstadoPago,
            Moneda = pedido.Moneda,
            Subtotal = pedido.Subtotal,
            Envio = pedido.Envio,
            Total = pedido.Total,
            EsReintentoIdempotente = isReplay,
            Items = pedido.Items
                .OrderBy(i => i.PedidoPublicoItemId)
                .Select(i => new OrderSnapshotItemDto
                {
                    NombreProducto = i.NombreProducto,
                    SlugProducto = i.SlugProducto,
                    PresentacionGramos = i.PresentacionGramos,
                    Molienda = i.Molienda,
                    PrecioUnitario = i.PrecioUnitario,
                    Cantidad = i.Cantidad,
                    Subtotal = i.Subtotal,
                })
                .ToArray(),
        };

    private static AdminOrderSummaryDto MapAdminSummary(PedidoPublico pedido) =>
        new()
        {
            PedidoPublicoId = pedido.PedidoPublicoId,
            CodigoPublico = pedido.CodigoPublico,
            Estado = pedido.Estado,
            EstadoPago = pedido.EstadoPago,
            ClienteNombre = pedido.ClienteNombre,
            ClienteEmail = pedido.ClienteEmail,
            ClienteTelefono = pedido.ClienteTelefono,
            Moneda = pedido.Moneda,
            Total = pedido.Total,
            VentaId = pedido.VentaId,
            CreadoEn = pedido.CreadoEn,
            ActualizadoEn = pedido.ActualizadoEn,
        };

    private static AdminOrderDetailDto MapAdminDetail(PedidoPublico pedido) =>
        new()
        {
            PedidoPublicoId = pedido.PedidoPublicoId,
            CodigoPublico = pedido.CodigoPublico,
            Estado = pedido.Estado,
            EstadoPago = pedido.EstadoPago,
            ClienteNombre = pedido.ClienteNombre,
            ClienteEmail = pedido.ClienteEmail,
            ClienteTelefono = pedido.ClienteTelefono,
            ClienteDocumento = pedido.ClienteDocumento,
            MetodoEntrega = pedido.MetodoEntrega,
            DireccionEntrega = pedido.DireccionEntrega,
            Ciudad = pedido.Ciudad,
            Departamento = pedido.Departamento,
            CodigoPostal = pedido.CodigoPostal,
            MetodoPago = pedido.MetodoPago,
            Moneda = pedido.Moneda,
            Subtotal = pedido.Subtotal,
            Envio = pedido.Envio,
            Total = pedido.Total,
            Notas = pedido.Notas,
            AceptaHabeasData = pedido.AceptaHabeasData,
            UtmSource = pedido.UtmSource,
            UtmMedium = pedido.UtmMedium,
            UtmCampaign = pedido.UtmCampaign,
            VentaId = pedido.VentaId,
            CreadoEn = pedido.CreadoEn,
            ActualizadoEn = pedido.ActualizadoEn,
            Items = pedido.Items
                .OrderBy(i => i.PedidoPublicoItemId)
                .Select(i => new AdminOrderItemDto
                {
                    PedidoPublicoItemId = i.PedidoPublicoItemId,
                    NombreProducto = i.NombreProducto,
                    SlugProducto = i.SlugProducto,
                    PresentacionGramos = i.PresentacionGramos,
                    Molienda = i.Molienda,
                    PrecioUnitario = i.PrecioUnitario,
                    Cantidad = i.Cantidad,
                    Subtotal = i.Subtotal,
                    LoteCafeId = i.LoteCafeId,
                })
                .ToArray(),
            Eventos = pedido.Eventos
                .OrderBy(e => e.FechaEvento)
                .ThenBy(e => e.PedidoPublicoEventoId)
                .Select(e => new AdminOrderEventDto
                {
                    PedidoPublicoEventoId = e.PedidoPublicoEventoId,
                    TipoEvento = e.TipoEvento,
                    EstadoAnterior = e.EstadoAnterior,
                    EstadoNuevo = e.EstadoNuevo,
                    EstadoPagoAnterior = e.EstadoPagoAnterior,
                    EstadoPagoNuevo = e.EstadoPagoNuevo,
                    UsuarioId = e.UsuarioId,
                    VentaId = e.VentaId,
                    FechaEvento = e.FechaEvento,
                    Nota = e.Nota,
                })
                .ToArray(),
        };

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void NormalizeRequired(
        Dictionary<string, string[]> errors,
        string key,
        string? value,
        int maxLength,
        string label,
        out string normalized)
    {
        normalized = (value ?? string.Empty).Trim();
        var error = WebValidation.ValidateRequired(normalized, label, maxLength);
        if (error is not null)
        {
            AddError(errors, key, error);
        }
    }

    private static void NormalizeOptional(
        Dictionary<string, string[]> errors,
        string key,
        string? value,
        int maxLength,
        out string? normalized)
    {
        normalized = Clean(value);
        var error = WebValidation.ValidateOptional(normalized, key, maxLength);
        if (error is not null)
        {
            AddError(errors, key, error);
        }
    }

    private static void AddError(Dictionary<string, string[]> errors, string key, string message)
    {
        if (errors.TryGetValue(key, out var current))
        {
            errors[key] = [.. current, message];
            return;
        }

        errors[key] = [message];
    }

    private sealed record ResolvedOrderItem(
        NormalizedOrderItem Request,
        int VariantId);

    private sealed class NormalizedOrder
    {
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteEmail { get; set; } = string.Empty;
        public string ClienteTelefono { get; set; } = string.Empty;
        public string? ClienteDocumento { get; set; }
        public MetodoEntregaPedido MetodoEntrega { get; set; }
        public string? DireccionEntrega { get; set; }
        public string? Ciudad { get; set; }
        public string? Departamento { get; set; }
        public string? CodigoPostal { get; set; }
        public MetodoPagoPedido MetodoPago { get; set; }
        public string? Notas { get; set; }
        public bool AceptaHabeasData { get; set; }
        public string? UtmSource { get; set; }
        public string? UtmMedium { get; set; }
        public string? UtmCampaign { get; set; }
        public List<NormalizedOrderItem> Items { get; set; } = [];
    }

    private sealed class NormalizedOrderItem
    {
        public string ProductoSlug { get; set; } = string.Empty;
        public int PresentacionGramos { get; set; }
        public MoliendaPublica Molienda { get; set; }
        public int Cantidad { get; set; }
    }
}
