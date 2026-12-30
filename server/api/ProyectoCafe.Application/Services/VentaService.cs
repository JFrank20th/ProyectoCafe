using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Application.DTOs.Ventas;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

public sealed class VentaService(
    IVentaRepository ventas,
    IClienteRepository clientes,
    ICatalogoCafeRepository catalogos,
    IPrecioVentaRepository precios,
    ILoteCafeRepository lotes,
    IVendedorRepository vendedores,
    IReglaComisionRepository reglas,
    ICostoLoteRepository costosLote,
    CostoLoteCalculadora calculadora,
    ComisionVentaService comisiones,
    IUsuarioRepository usuarios,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private const string VentasVentasModulo = "Ventas.Ventas";
    private const string ObsequioAccion = "Obsequio";

    private readonly IVentaRepository _ventas = ventas;
    private readonly IClienteRepository _clientes = clientes;
    private readonly ICatalogoCafeRepository _catalogos = catalogos;
    private readonly IPrecioVentaRepository _precios = precios;
    private readonly ILoteCafeRepository _lotes = lotes;
    private readonly IVendedorRepository _vendedores = vendedores;
    private readonly IReglaComisionRepository _reglas = reglas;
    private readonly ICostoLoteRepository _costosLote = costosLote;
    private readonly CostoLoteCalculadora _calculadora = calculadora;
    private readonly ComisionVentaService _comisiones = comisiones;
    private readonly IUsuarioRepository _usuarios = usuarios;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<OperationResult<VentaListadoDto>> GetVentasAsync(
        VentaFiltro? filtro,
        int pagina,
        int tamanoPagina,
        CancellationToken ct)
    {
        filtro ??= new VentaFiltro();
        if (filtro.FechaDesde.HasValue &&
            filtro.FechaHasta.HasValue &&
            filtro.FechaDesde.Value > filtro.FechaHasta.Value)
        {
            return OperationResult<VentaListadoDto>.Validation(Error(
                "fechaHasta",
                "La fecha hasta no puede ser anterior a la fecha desde."));
        }

        var paginaNormalizada = Math.Max(1, pagina);
        var tamanoNormalizado = Math.Clamp(tamanoPagina, 1, 100);
        var resultado = await _ventas.ListarVentasAsync(
            filtro,
            paginaNormalizada,
            tamanoNormalizado,
            ct);
        var totalPaginas = resultado.Total == 0
            ? 0
            : (resultado.Total + tamanoNormalizado - 1) / tamanoNormalizado;

        return OperationResult<VentaListadoDto>.Success(new VentaListadoDto
        {
            Items = resultado.Items,
            Total = resultado.Total,
            Pagina = paginaNormalizada,
            TamanoPagina = tamanoNormalizado,
            TotalPaginas = totalPaginas,
            Resumen = resultado.Resumen,
        });
    }

    public async Task<OperationResult<VentaResumenClientesDto>> GetVentasResumenClientesAsync(
        VentaFiltro? filtro,
        int pagina,
        int tamanoPagina,
        string? ordenarPor,
        string? direccion,
        CancellationToken ct)
    {
        filtro ??= new VentaFiltro();
        if (filtro.FechaDesde.HasValue &&
            filtro.FechaHasta.HasValue &&
            filtro.FechaDesde.Value > filtro.FechaHasta.Value)
        {
            return OperationResult<VentaResumenClientesDto>.Validation(Error(
                "fechaHasta",
                "La fecha hasta no puede ser anterior a la fecha desde."));
        }

        var ordenNormalizado = string.IsNullOrWhiteSpace(ordenarPor)
            ? "total"
            : ordenarPor.Trim().ToLowerInvariant();
        VentaResumenClientesOrden? orden = ordenNormalizado switch
        {
            "cliente" => VentaResumenClientesOrden.Cliente,
            "ventas" => VentaResumenClientesOrden.Ventas,
            "unidades" => VentaResumenClientesOrden.Unidades,
            "total" => VentaResumenClientesOrden.Total,
            "pagado" => VentaResumenClientesOrden.Pagado,
            "saldo" => VentaResumenClientesOrden.Saldo,
            "ultimaventa" => VentaResumenClientesOrden.UltimaVenta,
            _ => null,
        };
        if (orden is null)
        {
            return OperationResult<VentaResumenClientesDto>.Validation(Error(
                "ordenarPor",
                "El campo de ordenamiento no es válido."));
        }

        var direccionNormalizada = string.IsNullOrWhiteSpace(direccion)
            ? "desc"
            : direccion.Trim().ToLowerInvariant();
        bool? descendente = direccionNormalizada switch
        {
            "asc" => false,
            "desc" => true,
            _ => null,
        };
        if (descendente is null)
        {
            return OperationResult<VentaResumenClientesDto>.Validation(Error(
                "direccion",
                "La dirección de ordenamiento no es válida."));
        }

        var paginaNormalizada = Math.Max(1, pagina);
        var tamanoNormalizado = Math.Clamp(tamanoPagina, 1, 100);
        var resultado = await _ventas.ListarVentasResumenClientesAsync(
            filtro,
            paginaNormalizada,
            tamanoNormalizado,
            orden.Value,
            descendente.Value,
            ct);
        var totalPaginas = resultado.TotalGrupos == 0
            ? 0
            : (resultado.TotalGrupos + tamanoNormalizado - 1) / tamanoNormalizado;

        return OperationResult<VentaResumenClientesDto>.Success(new VentaResumenClientesDto
        {
            Items = resultado.Items,
            TotalGrupos = resultado.TotalGrupos,
            TotalVentas = resultado.TotalVentas,
            TotalVentasRegistradas = resultado.TotalVentasRegistradas,
            TotalVentasNoComputables = resultado.TotalVentasNoComputables,
            Pagina = paginaNormalizada,
            TamanoPagina = tamanoNormalizado,
            TotalPaginas = totalPaginas,
            Resumen = resultado.Resumen,
        });
    }

    public async Task<IReadOnlyList<LoteVentaOpcionDto>> GetLotesVentaAsync(CancellationToken ct)
    {
        var rows = await _lotes.ListLotesAsync(ct);
        return rows
            .Select(row => new LoteVentaOpcionDto
            {
                LoteCafeId = row.LoteCafeId,
                CodigoLote = row.CodigoLote,
                FechaProduccion = row.FechaProduccion,
            })
            .ToArray();
    }

    public async Task<OperationResult<VentaDto>> GetVentaAsync(int ventaId, CancellationToken ct)
    {
        var venta = await _ventas.FindAsync(ventaId, ct);
        return venta is null
            ? OperationResult<VentaDto>.NotFound()
            : OperationResult<VentaDto>.Success(Map(venta));
    }

    /// <summary>
    /// Vista previa sin escritura para el formulario de venta. Devuelve costo,
    /// precio, utilidad y margen del SKU; si el lote no está costeado lo informa
    /// con una advertencia y tipo <see cref="TipoCosteoAplicado.SinCosto"/>.
    /// </summary>
    public async Task<OperationResult<PrevisualizacionVentaDto>> PrevisualizarVentaAsync(
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        int cantidadPaquetes,
        int? precioVentaId,
        bool esObsequio,
        CancellationToken ct)
    {
        if (cantidadPaquetes <= 0)
        {
            return OperationResult<PrevisualizacionVentaDto>.Validation(Error(
                nameof(cantidadPaquetes),
                "La cantidad debe ser mayor que cero."));
        }

        var lote = await _lotes.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<PrevisualizacionVentaDto>.Validation(Error(
                nameof(loteCafeId),
                "El lote no existe."));
        }

        var presentacion = await _catalogos.FindPresentacionAsync(presentacionCafeId, ct);
        if (presentacion is null)
        {
            return OperationResult<PrevisualizacionVentaDto>.Validation(Error(
                nameof(presentacionCafeId),
                "La presentación no existe."));
        }

        var tipoCafe = await _catalogos.FindTipoCafeAsync(tipoCafeId, ct);
        if (tipoCafe is null)
        {
            return OperationResult<PrevisualizacionVentaDto>.Validation(Error(
                nameof(tipoCafeId),
                "El tipo de café no existe."));
        }

        PrecioVenta? precio;
        if (precioVentaId is { } id)
        {
            precio = await _precios.FindAsync(id, ct);
            if (precio is null || precio.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<PrevisualizacionVentaDto>.Validation(Error(
                    nameof(precioVentaId),
                    "La tarifa no existe o no está activa."));
            }

            if (precio.PresentacionCafeId != presentacionCafeId)
            {
                return OperationResult<PrevisualizacionVentaDto>.Validation(Error(
                    nameof(precioVentaId),
                    "La tarifa no corresponde a la presentación."));
            }
        }
        else
        {
            precio = await _precios.FindActivoByPresentacionAsync(presentacionCafeId, ct);
        }

        var costo = await _calculadora.ObtenerCostoAplicadoAsync(
            loteCafeId,
            presentacionCafeId,
            tipoCafeId,
            ct);

        decimal? subtotal = esObsequio
            ? 0m
            : precio is null
                ? null
                : precio.Precio * cantidadPaquetes;
        decimal? costoUnitarioProduccion = costo?.CostoUnitarioProduccion;
        decimal? costoProduccionTotal = costoUnitarioProduccion.HasValue
            ? CosteoReglas.RedondearMoneda(costoUnitarioProduccion.Value * cantidadPaquetes)
            : null;
        decimal? costoUnitarioMateriaPrima = costo?.CostoUnitarioMateriaPrima;
        decimal? costoMateriaPrimaTotal = costoUnitarioMateriaPrima.HasValue
            ? CosteoReglas.RedondearMoneda(
                costoUnitarioMateriaPrima.Value * cantidadPaquetes)
            : null;

        decimal? utilidad = subtotal.HasValue && costoProduccionTotal.HasValue
            ? CosteoReglas.RedondearMoneda(subtotal.Value - costoProduccionTotal.Value)
            : null;
        decimal? margen = subtotal is > 0m && utilidad.HasValue
            ? CosteoReglas.RedondearPorcentaje(utilidad.Value / subtotal.Value * 100m)
            : null;

        string? advertencia = null;
        if (esObsequio)
        {
            advertencia = costo is null || !costoUnitarioProduccion.HasValue
                ? "Línea de obsequio: precio y subtotal en cero. El lote no tiene costeo registrado; no se puede calcular utilidad ni margen."
                : precio is null
                    ? "Línea de obsequio: precio y subtotal en cero. No hay una tarifa de venta activa para la presentación."
                    : "Línea de obsequio: precio y subtotal en cero; la utilidad refleja solo el costo del producto.";
        }
        else if (costo is null || !costoUnitarioProduccion.HasValue)
        {
            advertencia = "El lote no tiene costeo registrado; no se puede calcular utilidad ni margen.";
        }
        else if (precio is null)
        {
            advertencia = "No hay una tarifa de venta activa para la presentación.";
        }

        return OperationResult<PrevisualizacionVentaDto>.Success(new PrevisualizacionVentaDto
        {
            LoteCafeId = loteCafeId,
            CodigoLote = lote.CodigoLote,
            PresentacionCafeId = presentacionCafeId,
            PresentacionCodigo = presentacion.Codigo,
            PresentacionNombre = presentacion.Nombre,
            TipoCafeId = tipoCafeId,
            TipoCafeCodigo = tipoCafe.Codigo,
            TipoCafeNombre = tipoCafe.Nombre,
            CantidadPaquetes = cantidadPaquetes,
            PrecioVentaId = precio?.PrecioVentaId,
            PrecioUnitario = esObsequio ? 0m : precio?.Precio,
            PrecioReferenciaUnitario = esObsequio ? precio?.Precio : null,
            Subtotal = subtotal,
            EsObsequio = esObsequio,
            CostoUnitarioMateriaPrima = costoUnitarioMateriaPrima,
            CostoMateriaPrimaTotal = costoMateriaPrimaTotal,
            CostoUnitarioProduccion = costoUnitarioProduccion,
            CostoProduccionTotal = costoProduccionTotal,
            Utilidad = utilidad,
            MargenPorcentaje = margen,
            TipoCosteoAplicado = costo?.TipoCosteoAplicado ?? TipoCosteoAplicado.SinCosto,
            Advertencia = advertencia,
        });
    }

    public async Task<OperationResult<int>> CreateVentaAsync(
        CreateVentaRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);
        var today = BusinessTime.GetToday(_timeProvider);

        if (request.Detalles is null || request.Detalles.Count == 0)
        {
            return OperationResult<int>.Validation(Error(
                nameof(CreateVentaRequest.Detalles),
                "La venta debe tener al menos un producto."));
        }

        if (!Enum.IsDefined(request.EstadoEntrega))
        {
            return OperationResult<int>.Validation(Error(
                nameof(CreateVentaRequest.EstadoEntrega),
                "El estado de entrega no es válido."));
        }

        Cliente? cliente = null;
        if (request.ClienteId.HasValue)
        {
            cliente = await _clientes.FindAsync(request.ClienteId.Value, ct);
            if (cliente is null)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.ClienteId),
                    "El cliente no existe."));
            }

            if (cliente.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.ClienteId),
                    "El cliente no está activo."));
            }
        }

        var fechaVenta = request.FechaVenta is { } fechaSolicitada
            ? BusinessTime.NormalizeUtc(fechaSolicitada)
            : now;
        if (fechaVenta > now)
        {
            return OperationResult<int>.Validation(Error(
                nameof(CreateVentaRequest.FechaVenta),
                "La fecha de la venta no puede ser futura."));
        }

        Vendedor? vendedor = null;
        ReglaComision? reglaComision = null;

        if (request.VendedorId.HasValue)
        {
            vendedor = await _vendedores.FindAsync(request.VendedorId.Value, ct);
            if (vendedor is null)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.VendedorId),
                    "El vendedor no existe."));
            }

            if (vendedor.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.VendedorId),
                    "El vendedor no está activo."));
            }

            if (vendedor.ReglaComisionId is not { } reglaComisionId)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.VendedorId),
                    "El vendedor no tiene una regla de comisión asignada."));
            }

            reglaComision = await _reglas.FindAsync(reglaComisionId, ct);
            if (reglaComision is null ||
                reglaComision.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.VendedorId),
                    "La regla de comisión del vendedor no existe o no está activa."));
            }

            if (!EstaVigente(reglaComision, fechaVenta))
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.VendedorId),
                    "La regla de comisión del vendedor no está vigente en la fecha de la venta."));
            }
        }

        var tieneLineasObsequio = request.Detalles.Any(detalle => detalle.EsObsequio);
        if (tieneLineasObsequio)
        {
            var tienePermisoObsequio =
                usuarioId.HasValue &&
                await _usuarios.HasPermissionAsync(
                    usuarioId.Value,
                    VentasVentasModulo,
                    ObsequioAccion,
                    ct);
            if (!tienePermisoObsequio)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaDetalleRequest.EsObsequio),
                    "No tiene permiso para registrar líneas de obsequio."));
            }
        }

        var detalles = new List<VentaDetalle>();
        var loteIds = new List<int>();
        decimal total = 0m;

        foreach (var detalleRequest in request.Detalles)
        {
            if (detalleRequest.CantidadPaquetes <= 0)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaDetalleRequest.CantidadPaquetes),
                    "La cantidad debe ser mayor que cero."));
            }

            if (detalleRequest.LoteCafeId <= 0)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaDetalleRequest.LoteCafeId),
                    "El lote es requerido."));
            }

            string? motivoObsequio = null;
            if (detalleRequest.EsObsequio)
            {
                motivoObsequio = (detalleRequest.MotivoObsequio ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(motivoObsequio))
                {
                    return OperationResult<int>.Validation(Error(
                        nameof(CreateVentaDetalleRequest.MotivoObsequio),
                        "El motivo del obsequio es requerido."));
                }

                if (motivoObsequio.Length > 250)
                {
                    return OperationResult<int>.Validation(Error(
                        nameof(CreateVentaDetalleRequest.MotivoObsequio),
                        "El motivo del obsequio no puede exceder 250 caracteres."));
                }
            }

            var presentacion = await _catalogos.FindPresentacionAsync(detalleRequest.PresentacionCafeId, ct);
            if (presentacion is null || presentacion.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaDetalleRequest.PresentacionCafeId),
                    "La presentación no existe o no está activa."));
            }

            var tipoCafe = await _catalogos.FindTipoCafeAsync(detalleRequest.TipoCafeId, ct);
            if (tipoCafe is null || tipoCafe.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaDetalleRequest.TipoCafeId),
                    "El tipo de café no existe o no está activo."));
            }

            var tarifa = await _precios.FindAsync(detalleRequest.PrecioVentaId, ct);
            if (tarifa is null || tarifa.Estado != EstadoCatalogoCafe.Activo)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaDetalleRequest.PrecioVentaId),
                    "La tarifa no existe o no está activa."));
            }

            if (tarifa.PresentacionCafeId != detalleRequest.PresentacionCafeId)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaDetalleRequest.PrecioVentaId),
                    "La tarifa no corresponde a la presentación."));
            }

            var subtotal = detalleRequest.EsObsequio
                ? 0m
                : tarifa.Precio * detalleRequest.CantidadPaquetes;
            var descuentoMonto = 0m;
            decimal? descuentoPorcentaje = null;

            if (detalleRequest.Descuento is { } descuentoRequest)
            {
                if (detalleRequest.EsObsequio)
                {
                    return OperationResult<int>.Validation(Error(
                        nameof(CreateVentaDetalleRequest.Descuento),
                        "Una línea de obsequio no admite descuento."));
                }

                if (!Enum.IsDefined(descuentoRequest.Modalidad))
                {
                    return OperationResult<int>.Validation(Error(
                        nameof(CreateDescuentoVentaDetalleRequest.Modalidad),
                        "La modalidad de descuento no es válida."));
                }

                if (descuentoRequest.Valor <= 0m)
                {
                    return OperationResult<int>.Validation(Error(
                        nameof(CreateDescuentoVentaDetalleRequest.Valor),
                        "El valor del descuento debe ser mayor que cero."));
                }

                if (descuentoRequest.Modalidad == ModalidadDescuento.Porcentaje)
                {
                    var porcentaje = CosteoReglas.RedondearPorcentaje(
                        descuentoRequest.Valor);
                    if (porcentaje <= 0m || porcentaje >= 100m)
                    {
                        return OperationResult<int>.Validation(Error(
                            nameof(CreateDescuentoVentaDetalleRequest.Valor),
                            "El porcentaje de descuento debe ser mayor que 0 y menor que 100."));
                    }

                    descuentoPorcentaje = porcentaje;
                    descuentoMonto = CosteoReglas.RedondearMoneda(
                        subtotal * porcentaje / 100m);
                }
                else
                {
                    descuentoMonto = CosteoReglas.RedondearMoneda(
                        descuentoRequest.Valor);
                }

                if (descuentoMonto <= 0m || descuentoMonto >= subtotal)
                {
                    return OperationResult<int>.Validation(Error(
                        nameof(CreateVentaDetalleRequest.Descuento),
                        "El descuento debe ser mayor que 0 y estrictamente menor al subtotal bruto de la línea."));
                }
            }

            total += subtotal - descuentoMonto;

            detalles.Add(new VentaDetalle
            {
                PresentacionCafeId = detalleRequest.PresentacionCafeId,
                PresentacionCafe = presentacion,
                TipoCafeId = detalleRequest.TipoCafeId,
                TipoCafe = tipoCafe,
                PrecioVentaId = detalleRequest.PrecioVentaId,
                PrecioVenta = tarifa,
                LoteCafeId = detalleRequest.LoteCafeId,
                CantidadPaquetes = detalleRequest.CantidadPaquetes,
                PrecioUnitario = detalleRequest.EsObsequio ? 0m : tarifa.Precio,
                Subtotal = subtotal,
                DescuentoMonto = descuentoMonto,
                DescuentoPorcentaje = descuentoPorcentaje,
                EsObsequio = detalleRequest.EsObsequio,
                MotivoObsequio = motivoObsequio,
                PrecioReferenciaUnitario = detalleRequest.EsObsequio
                    ? tarifa.Precio
                    : null,
                CreadoEn = now,
            });

            loteIds.Add(detalleRequest.LoteCafeId);
        }

        if (total <= 0m && request.Pagos is { Count: > 0 })
        {
            return OperationResult<int>.Validation(Error(
                nameof(CreateVentaRequest.Pagos),
                "La venta no admite pagos porque su total es cero."));
        }

        var pagosValidados = new List<PagoVentaService.PagoVentaValidado>();
        var totalPagos = 0m;
        foreach (var pagoRequest in request.Pagos ?? [])
        {
            if (pagoRequest is null)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(CreateVentaRequest.Pagos),
                    "El pago no es válido."));
            }

            var validacionPago = PagoVentaService.ValidarPago(
                pagoRequest,
                today);
            if (!validacionPago.IsSuccess)
            {
                return OperationResult<int>.Validation(
                    validacionPago.Errors.ToDictionary(pair => pair.Key, pair => pair.Value));
            }

            var pagoValidado = validacionPago.Value!;
            var validacionSaldo = PagoVentaService.ValidarMontoContraSaldo(
                pagoValidado.Monto,
                total - totalPagos);
            if (validacionSaldo is not null)
            {
                return OperationResult<int>.Validation(
                    validacionSaldo.Errors.ToDictionary(pair => pair.Key, pair => pair.Value));
            }

            pagosValidados.Add(pagoValidado);
            totalPagos += pagoValidado.Monto;
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var numeroVenta = await _ventas.GetNextNumeroAsync(token);

                foreach (var loteId in loteIds.Distinct().OrderBy(id => id))
                {
                    await _costosLote.LockLoteAsync(loteId, token);
                }

                var lotesAfectados = new HashSet<int>();
                var costosPorSku = new Dictionary<(int LoteCafeId, int PresentacionCafeId, int TipoCafeId), CostoAplicadoSkuDto?>();
                var todasLineasPagadasConCosto = true;
                decimal costoProduccionComputable = 0m;

                async Task<CostoAplicadoSkuDto?> ObtenerCostoAsync(
                    int loteCafeId,
                    int presentacionCafeId,
                    int tipoCafeId,
                    CancellationToken token)
                {
                    var key = (loteCafeId, presentacionCafeId, tipoCafeId);
                    if (!costosPorSku.TryGetValue(key, out var costo))
                    {
                        costo = await _calculadora.ObtenerCostoAplicadoAsync(
                            loteCafeId,
                            presentacionCafeId,
                            tipoCafeId,
                            token);
                        costosPorSku[key] = costo;
                    }

                    return costo;
                }

                for (var index = 0; index < detalles.Count; index++)
                {
                    var detalle = detalles[index];
                    var loteCafeId = loteIds[index];

                    var lote = await _lotes.FindLoteAsync(loteCafeId, token);
                    if (lote is null || lote.Estado != EstadoLoteCafe.Activo)
                    {
                        return OperationResult<int>.Validation(Error(
                            nameof(CreateVentaDetalleRequest.LoteCafeId),
                            "El lote no existe o no está activo."));
                    }

                    if (request.FechaVenta.HasValue &&
                        BusinessTime.ToBusinessDate(fechaVenta) < lote.FechaProduccion)
                    {
                        return OperationResult<int>.Validation(Error(
                            nameof(CreateVentaRequest.FechaVenta),
                            "La fecha de la venta no puede ser anterior a la fecha de producción de los lotes seleccionados."));
                    }

                    var consumos = await _lotes.ListConsumosAsync([loteCafeId], token);
                    if (!EsTrazabilidadCompleta(lote.PesoMateriaPrimaKg, consumos))
                    {
                        return OperationResult<int>.Validation(Error(
                            nameof(CreateVentaDetalleRequest.LoteCafeId),
                            "El lote no tiene trazabilidad de materia prima. Regulice su trazabilidad antes de venderlo."));
                    }

                    var existencia = await _lotes.FindExistenciaAsync(
                        loteCafeId,
                        detalle.PresentacionCafeId,
                        detalle.TipoCafeId,
                        token);

                    if (existencia is null || existencia.CantidadPaquetes < detalle.CantidadPaquetes)
                    {
                        return OperationResult<int>.Validation(Error(
                            nameof(CreateVentaDetalleRequest.CantidadPaquetes),
                            "No hay existencias suficientes en el lote seleccionado."));
                    }

                    existencia.CantidadPaquetes -= detalle.CantidadPaquetes;
                    existencia.ActualizadoEn = now;

                    var costoAplicado = await ObtenerCostoAsync(
                        loteCafeId,
                        detalle.PresentacionCafeId,
                        detalle.TipoCafeId,
                        token);

                    if (costoAplicado?.CostoUnitarioProduccion is { } costoUnitarioProduccion)
                    {
                        detalle.CostoUnitarioProduccionAplicado = costoUnitarioProduccion;
                        detalle.CostoProduccionTotalAplicado = CosteoReglas.RedondearMoneda(
                            costoUnitarioProduccion * detalle.CantidadPaquetes);
                        detalle.TipoCosteoAplicado = costoAplicado.TipoCosteoAplicado;
                        if (!detalle.EsObsequio)
                        {
                            costoProduccionComputable += detalle.CostoProduccionTotalAplicado.Value;
                        }

                        if (costoAplicado.CostoUnitarioMateriaPrima is { } costoUnitarioMateriaPrima)
                        {
                            detalle.CostoUnitarioMateriaPrimaAplicado =
                                costoUnitarioMateriaPrima;
                            detalle.CostoMateriaPrimaTotalAplicado =
                                CosteoReglas.RedondearMoneda(
                                    costoUnitarioMateriaPrima * detalle.CantidadPaquetes);
                        }
                    }
                    else
                    {
                        // Lote sin costeo: se conserva la venta y se marca
                        // explícitamente para excluirla de márgenes.
                        detalle.TipoCosteoAplicado = TipoCosteoAplicado.SinCosto;
                        if (!detalle.EsObsequio)
                        {
                            todasLineasPagadasConCosto = false;
                        }
                    }

                    var movimiento = new MovimientoLoteCafe
                    {
                        LoteCafeExistencia = existencia,
                        TipoMovimiento = TipoMovimientoLoteCafe.Salida,
                        OrigenMovimiento = OrigenMovimientoLoteCafe.Venta,
                        CantidadPaquetes = detalle.CantidadPaquetes,
                        PesoNetoKg = Math.Round(
                            (decimal)detalle.CantidadPaquetes * existencia.PesoUnitarioGramos / 1000m,
                            3,
                            MidpointRounding.AwayFromZero),
                        FechaMovimiento = fechaVenta,
                        Referencia = $"VENTA-{numeroVenta}",
                        Observacion = $"Venta {numeroVenta} - {detalle.PresentacionCafe?.Nombre ?? string.Empty} / {detalle.TipoCafe?.Nombre ?? string.Empty}",
                        UsuarioId = usuarioId,
                        CreadoEn = now,
                    };

                    await _lotes.AddMovimientoAsync(movimiento, token);
                    lotesAfectados.Add(loteCafeId);
                }

                foreach (var loteId in lotesAfectados)
                {
                    var lote = await _lotes.FindLoteAsync(loteId, token);
                    if (lote is null)
                    {
                        return OperationResult<int>.Validation(Error(
                            nameof(CreateVentaDetalleRequest.LoteCafeId),
                            "El lote fue eliminado o ya no está disponible. La venta no se registró."));
                    }

                    var totalPaquetes = await _lotes.GetTotalPaquetesAsync(loteId, token);
                    var nuevoEstado = lote.Estado;

                    if (totalPaquetes == 0 && lote.Estado == EstadoLoteCafe.Activo)
                    {
                        nuevoEstado = EstadoLoteCafe.Agotado;
                    }
                    else if (totalPaquetes > 0 && lote.Estado == EstadoLoteCafe.Agotado)
                    {
                        nuevoEstado = EstadoLoteCafe.Activo;
                    }

                    if (nuevoEstado != lote.Estado)
                    {
                        lote.Estado = nuevoEstado;
                    }

                    lote.ActualizadoEn = now;
                }

                var venta = new Venta
                {
                    NumeroVenta = numeroVenta,
                    FechaVenta = fechaVenta,
                    ClienteId = request.ClienteId,
                    Cliente = cliente,
                    VendedorId = vendedor?.VendedorId,
                    Vendedor = vendedor,
                    Estado = EstadoVenta.Registrada,
                    EstadoEntrega = request.EstadoEntrega,
                    Observacion = NormalizeOptional(request.Observacion),
                    Total = total,
                    CreadoEn = now,
                    Detalles = detalles,
                };

                var unidadesComputables = detalles
                    .Where(detalle => !detalle.EsObsequio)
                    .Sum(detalle => detalle.CantidadPaquetes);

                if (vendedor is not null &&
                    reglaComision is not null &&
                    unidadesComputables > 0 &&
                    total > 0m)
                {
                    if (reglaComision.Modalidad == ModalidadComision.PorcentajeUtilidad &&
                        !todasLineasPagadasConCosto)
                    {
                        return OperationResult<int>.Validation(Error(
                            nameof(CreateVentaRequest.VendedorId),
                            "La regla de comisión por utilidad exige costo aplicado en todas las líneas. " +
                            "Seleccione un lote costeado o cambie la regla del vendedor."));
                    }

                    var comision = await _comisiones.RegistrarComisionAsync(
                        venta,
                        vendedor,
                        reglaComision,
                        total,
                        unidadesComputables,
                        todasLineasPagadasConCosto ? costoProduccionComputable : null,
                        now,
                        usuarioId,
                        token);

                    if (!comision.IsSuccess)
                    {
                        return OperationResult<int>.Validation(
                            new Dictionary<string, string[]>(comision.Errors));
                    }
                }

                await _ventas.AddAsync(venta, token);
                await _unitOfWork.SaveChangesAsync(token);

                if (pagosValidados.Count > 0)
                {
                    foreach (var pagoValidado in pagosValidados)
                    {
                        var pago = PagoVentaService.CrearPago(venta, pagoValidado, usuarioId, now);
                        pago.VentaId = venta.VentaId;
                        venta.Pagos.Add(pago);
                    }

                    await _unitOfWork.SaveChangesAsync(token);
                }

                return OperationResult<int>.Success(venta.VentaId);
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateEstadoEntregaAsync(
        int ventaId,
        EstadoEntregaVenta estadoEntrega,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(estadoEntrega))
        {
            return OperationResult.Validation(Error(
                nameof(UpdateEstadoEntregaVentaRequest.EstadoEntrega),
                "El estado de entrega no es válido."));
        }

        var now = BusinessTime.GetUtcNow(_timeProvider);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var venta = await _ventas.FindAsync(ventaId, token);
                if (venta is null)
                {
                    return OperationResult.NotFound();
                }

                if (venta.Estado is EstadoVenta.Cancelada or EstadoVenta.Anulada)
                {
                    return OperationResult.Validation(Error(
                        nameof(UpdateEstadoEntregaVentaRequest.EstadoEntrega),
                        "No se puede actualizar la entrega de una venta cancelada o anulada."));
                }

                venta.EstadoEntrega = estadoEntrega;
                venta.ActualizadoEn = now;

                await _unitOfWork.SaveChangesAsync(token);
                return OperationResult.Success();
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public async Task<OperationResult> CancelVentaAsync(
        int ventaId,
        string motivo,
        int? usuarioId,
        CancellationToken ct)
    {
        return await ChangeSaleStatusAsync(
            ventaId,
            EstadoVenta.Cancelada,
            motivo,
            usuarioId,
            "CANCELACION",
            ct);
    }

    public async Task<OperationResult> AnulateVentaAsync(
        int ventaId,
        string motivo,
        int? usuarioId,
        CancellationToken ct)
    {
        return await ChangeSaleStatusAsync(
            ventaId,
            EstadoVenta.Anulada,
            motivo,
            usuarioId,
            "ANULACION",
            ct);
    }

    private async Task<OperationResult> ChangeSaleStatusAsync(
        int ventaId,
        EstadoVenta nuevoEstado,
        string motivo,
        int? usuarioId,
        string referenciaPrefijo,
        CancellationToken ct)
    {
        var motivoNormalizado = (motivo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(motivoNormalizado))
        {
            return OperationResult.Validation(Error(
                nameof(motivo),
                "El motivo es requerido."));
        }

        if (motivoNormalizado.Length > 250)
        {
            return OperationResult.Validation(Error(
                nameof(motivo),
                "El motivo no puede exceder 250 caracteres."));
        }

        var now = BusinessTime.GetUtcNow(_timeProvider);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var venta = await _ventas.FindAsync(ventaId, token);
                if (venta is null)
                {
                    return OperationResult.NotFound();
                }

                if (venta.Estado != EstadoVenta.Registrada)
                {
                    return OperationResult.Validation(Error(
                        nameof(EstadoVenta),
                        "La venta ya está cancelada o anulada."));
                }

                foreach (var loteId in venta.Detalles
                             .Where(d => d.LoteCafeId.HasValue)
                             .Select(d => d.LoteCafeId!.Value)
                             .Distinct()
                             .OrderBy(id => id))
                {
                    await _costosLote.LockLoteAsync(loteId, token);
                }

                if (venta.ComisionVenta is { } comision &&
                    comision.EstadoComision != EstadoComision.Anulada)
                {
                    // La comisión se conserva con su monto y snapshots; solo
                    // cambia de estado para auditoría.
                    comision.EstadoComision = EstadoComision.Anulada;
                    comision.AnuladaEn = now;
                    comision.MotivoAnulacion = motivoNormalizado;
                    comision.UsuarioId = usuarioId ?? comision.UsuarioId;
                    comision.ActualizadoEn = now;
                }

                var movimientos = await _lotes.ListMovimientosByReferenciaAsync(
                    $"VENTA-{venta.NumeroVenta}",
                    TipoMovimientoLoteCafe.Salida,
                    token);

                if (movimientos.Count == 0)
                {
                    return OperationResult.Validation(Error(
                        nameof(Venta.NumeroVenta),
                        "No se encontraron movimientos de salida asociados a la venta."));
                }

                var lotesAfectados = new HashSet<int>();

                foreach (var movimiento in movimientos)
                {
                    var existencia = movimiento.LoteCafeExistencia;
                    if (existencia is null)
                    {
                        return OperationResult.Validation(Error(
                            nameof(MovimientoLoteCafe.LoteCafeExistenciaId),
                            "No se pudo identificar la existencia original de la venta."));
                    }

                    existencia.CantidadPaquetes += movimiento.CantidadPaquetes;
                    existencia.ActualizadoEn = now;

                    var movimientoInverso = new MovimientoLoteCafe
                    {
                        LoteCafeExistencia = existencia,
                        TipoMovimiento = TipoMovimientoLoteCafe.AjustePositivo,
                        OrigenMovimiento = referenciaPrefijo == "CANCELACION"
                            ? OrigenMovimientoLoteCafe.CancelacionVenta
                            : OrigenMovimientoLoteCafe.AnulacionVenta,
                        CantidadPaquetes = movimiento.CantidadPaquetes,
                        PesoNetoKg = movimiento.PesoNetoKg,
                        FechaMovimiento = now,
                        Referencia = $"{referenciaPrefijo}-VENTA-{venta.NumeroVenta}",
                        Observacion = $"{referenciaPrefijo} de venta {venta.NumeroVenta}",
                        UsuarioId = usuarioId,
                        CreadoEn = now,
                    };

                    await _lotes.AddMovimientoAsync(movimientoInverso, token);
                    lotesAfectados.Add(existencia.LoteCafeId);
                }

                foreach (var loteId in lotesAfectados)
                {
                    var lote = await _lotes.FindLoteAsync(loteId, token);
                    if (lote is null)
                    {
                        continue;
                    }

                    if (lote.Estado == EstadoLoteCafe.Agotado)
                    {
                        // La restauracion de esta operacion siempre devuelve paquetes
                        // al lote, por lo que un lote agotado vuelve a estar activo.
                        lote.Estado = EstadoLoteCafe.Activo;
                    }

                    lote.ActualizadoEn = now;
                }

                if (nuevoEstado == EstadoVenta.Cancelada)
                {
                    venta.Estado = EstadoVenta.Cancelada;
                    venta.CanceladoEn = now;
                    venta.CanceladoPorUsuarioId = usuarioId;
                    venta.MotivoCancelacion = motivoNormalizado;
                }
                else
                {
                    venta.Estado = EstadoVenta.Anulada;
                    venta.AnuladoEn = now;
                    venta.AnuladoPorUsuarioId = usuarioId;
                    venta.MotivoAnulacion = motivoNormalizado;
                }

                venta.ActualizadoEn = now;

                await _unitOfWork.SaveChangesAsync(token);
                return OperationResult.Success();
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static bool EsTrazabilidadCompleta(
        decimal? pesoMateriaPrimaKg,
        IReadOnlyList<LoteCafeConsumoRow> consumos) =>
        consumos.Count > 0 ||
        (pesoMateriaPrimaKg.HasValue && pesoMateriaPrimaKg.Value > 0m);

    private static bool EstaVigente(ReglaComision regla, DateTime fecha)
    {
        var fechaNegocio = BusinessTime.ToBusinessDate(fecha);
        return regla.VigenteDesde <= fechaNegocio &&
            (regla.VigenteHasta is null || regla.VigenteHasta.Value >= fechaNegocio);
    }

    private static VentaDto Map(Venta venta)
    {
        var detalles = venta.Detalles.Select(detail =>
        {
            var ajustes = detail.AjustesCosto
                .OrderBy(ajuste => ajuste.FechaAjuste)
                .ThenBy(ajuste => ajuste.AjusteCostoVentaId)
                .ToArray();
            var costoAjustes = CosteoReglas.RedondearMoneda(
                ajustes.Sum(ajuste => ajuste.Monto));
            var tieneCostoEfectivo =
                detail.CostoProduccionTotalAplicado.HasValue ||
                ajustes.Length > 0;
            var costoActualizado = tieneCostoEfectivo
                ? CosteoReglas.RedondearMoneda(
                    (detail.CostoProduccionTotalAplicado ?? 0m) + costoAjustes)
                : (decimal?)null;
            var costoUnitarioActualizado = costoActualizado.HasValue
                ? ajustes.Length > 0
                    ? ajustes[^1].CostoUnitarioNuevo
                    : detail.CostoUnitarioProduccionAplicado
                : null;
            var subtotalNeto = detail.Subtotal - detail.DescuentoMonto;
            decimal? utilidadLinea = costoActualizado.HasValue
                ? CosteoReglas.RedondearMoneda(
                    subtotalNeto - costoActualizado.Value)
                : null;
            decimal? margenLinea = utilidadLinea.HasValue && subtotalNeto > 0m
                ? CosteoReglas.RedondearPorcentaje(
                    utilidadLinea.Value / subtotalNeto * 100m)
                : null;

            return new VentaDetalleDto
            {
                VentaDetalleId = detail.VentaDetalleId,
                PresentacionCafeId = detail.PresentacionCafeId,
                PresentacionCodigo = detail.PresentacionCafe?.Codigo ?? string.Empty,
                PresentacionNombre = detail.PresentacionCafe?.Nombre ?? string.Empty,
                TipoCafeId = detail.TipoCafeId,
                TipoCafeCodigo = detail.TipoCafe?.Codigo ?? string.Empty,
                TipoCafeNombre = detail.TipoCafe?.Nombre ?? string.Empty,
                PrecioVentaId = detail.PrecioVentaId,
                CantidadPaquetes = detail.CantidadPaquetes,
                PrecioUnitario = detail.PrecioUnitario,
                Subtotal = detail.Subtotal,
                DescuentoMonto = detail.DescuentoMonto,
                DescuentoPorcentaje = detail.DescuentoPorcentaje,
                SubtotalNeto = subtotalNeto,
                EsObsequio = detail.EsObsequio,
                MotivoObsequio = detail.MotivoObsequio,
                PrecioReferenciaUnitario = detail.PrecioReferenciaUnitario,
                LoteCafeId = detail.LoteCafeId,
                CodigoLote = detail.LoteCafe?.CodigoLote,
                CostoUnitarioMateriaPrimaAplicado =
                    detail.CostoUnitarioMateriaPrimaAplicado,
                CostoUnitarioProduccionAplicado =
                    detail.CostoUnitarioProduccionAplicado,
                CostoMateriaPrimaTotalAplicado =
                    detail.CostoMateriaPrimaTotalAplicado,
                CostoProduccionTotalAplicado =
                    detail.CostoProduccionTotalAplicado,
                CostoUnitarioProduccionActualizado = costoUnitarioActualizado,
                CostoProduccionTotalAjustes = costoAjustes,
                CostoProduccionTotalActualizado = costoActualizado,
                TipoCosteoAplicado = detail.TipoCosteoAplicado,
                UtilidadLinea = utilidadLinea,
                MargenLinea = margenLinea,
                AjustesCosto = ajustes.Select(ajuste => new AjusteCostoVentaDto
                {
                    AjusteCostoVentaId = ajuste.AjusteCostoVentaId,
                    CostoLoteId = ajuste.CostoLoteId,
                    Concepto = ajuste.CostoLote?.Concepto
                        ?? ajuste.CostoLote?.ConceptoNombreAplicado,
                    CantidadPaquetes = ajuste.CantidadPaquetes,
                    CostoUnitarioAnterior = ajuste.CostoUnitarioAnterior,
                    CostoUnitarioNuevo = ajuste.CostoUnitarioNuevo,
                    Monto = ajuste.Monto,
                    FechaAjuste = ajuste.FechaAjuste,
                    UsuarioId = ajuste.UsuarioId,
                    Observacion = ajuste.Observacion,
                }).ToList(),
            };
        }).ToList();

        decimal? costoProduccionOriginal = detalles.Count > 0 &&
            detalles.All(d => d.CostoProduccionTotalAplicado.HasValue)
                ? CosteoReglas.RedondearMoneda(
                    detalles.Sum(d => d.CostoProduccionTotalAplicado!.Value))
                : null;
        var costoProduccionAjustes = CosteoReglas.RedondearMoneda(
            detalles.Sum(d => d.CostoProduccionTotalAjustes));
        decimal? costoProduccionAplicado = detalles.Count > 0 &&
            detalles.All(d => d.CostoProduccionTotalActualizado.HasValue)
                ? CosteoReglas.RedondearMoneda(
                    detalles.Sum(d => d.CostoProduccionTotalActualizado!.Value))
                : null;
        decimal? utilidadBruta = costoProduccionAplicado.HasValue
            ? CosteoReglas.RedondearMoneda(venta.Total - costoProduccionAplicado.Value)
            : null;
        decimal? margenBruto = utilidadBruta.HasValue && venta.Total > 0m
            ? CosteoReglas.RedondearPorcentaje(
                utilidadBruta.Value / venta.Total * 100m)
            : null;
        var descuentoTotal = CosteoReglas.RedondearMoneda(
            detalles.Sum(detail => detail.DescuentoMonto));

        return new VentaDto
        {
            VentaId = venta.VentaId,
            NumeroVenta = venta.NumeroVenta,
            FechaVenta = venta.FechaVenta,
            ClienteId = venta.ClienteId,
            ClienteNombre = venta.Cliente?.Nombre,
            VendedorId = venta.VendedorId,
            VendedorNombre = venta.Vendedor?.Nombre,
            Estado = venta.Estado,
            EstadoEntrega = venta.EstadoEntrega,
            CanceladoEn = venta.CanceladoEn,
            MotivoCancelacion = venta.MotivoCancelacion,
            AnuladoEn = venta.AnuladoEn,
            MotivoAnulacion = venta.MotivoAnulacion,
            EstadoPago = venta.EstadoPago,
            MontoPagado = venta.MontoPagado,
            SaldoPendiente = venta.SaldoPendiente,
            Observacion = venta.Observacion,
            Total = venta.Total,
            DescuentoTotal = descuentoTotal,
            CostoProduccionAplicado = costoProduccionAplicado,
            CostoProduccionOriginal = costoProduccionOriginal,
            CostoProduccionAjustes = costoProduccionAjustes,
            UtilidadBruta = utilidadBruta,
            MargenBruto = margenBruto,
            Comision = venta.ComisionVenta is null
                ? null
                : MapComision(venta.ComisionVenta, venta),
            CreadoEn = venta.CreadoEn,
            Detalles = detalles,
            Pagos = venta.Pagos.Select(pago => new PagoVentaDto
            {
                PagoVentaId = pago.PagoVentaId,
                VentaId = pago.VentaId,
                Monto = pago.Monto,
                FechaPago = pago.FechaPago,
                MetodoPago = pago.MetodoPago,
                Referencia = pago.Referencia,
                UsuarioId = pago.UsuarioId,
                CreadoEn = pago.CreadoEn,
                AnuladoEn = pago.AnuladoEn,
                AnuladoPorUsuarioId = pago.AnuladoPorUsuarioId,
                MotivoAnulacion = pago.MotivoAnulacion,
            }).ToList(),
        };
    }

    private static ComisionVentaDto MapComision(ComisionVenta comision, Venta venta) =>
        new()
        {
            ComisionVentaId = comision.ComisionVentaId,
            VentaId = comision.VentaId,
            NumeroVenta = venta.NumeroVenta,
            VendedorId = comision.VendedorId,
            VendedorNombre = comision.Vendedor?.Nombre ??
                comision.VendedorNombreAplicado,
            ReglaComisionId = comision.ReglaComisionId,
            VendedorNombreAplicado = comision.VendedorNombreAplicado,
            ModalidadAplicada = comision.ModalidadAplicada,
            ValorAplicado = comision.ValorAplicado,
            BaseCalculo = comision.BaseCalculo,
            Monto = comision.Monto,
            EstadoComision = comision.EstadoComision,
            FechaCalculo = comision.FechaCalculo,
            FechaPago = comision.FechaPago,
            ReferenciaPago = comision.ReferenciaPago,
            AnuladaEn = comision.AnuladaEn,
            MotivoAnulacion = comision.MotivoAnulacion,
            UsuarioId = comision.UsuarioId,
            Observacion = comision.Observacion,
            CreadoEn = comision.CreadoEn,
            ActualizadoEn = comision.ActualizadoEn,
        };

    private static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };
}