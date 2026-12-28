using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Compras;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

public sealed class CompraCafeService(
    ICaficultorRepository caficultores,
    ITipoCompraCafeRepository tiposCompra,
    IVariedadCafeRepository variedades,
    ICompraCafeRepository compras,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly ICaficultorRepository _caficultores = caficultores;
    private readonly ITipoCompraCafeRepository _tiposCompra = tiposCompra;
    private readonly IVariedadCafeRepository _variedades = variedades;
    private readonly ICompraCafeRepository _compras = compras;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<CompraCafeResumenDto>> GetComprasAsync(
        CompraCafeFiltro? filtro,
        CancellationToken ct)
    {
        var list = await _compras.ListAsync(filtro, ct);
        return list.Select(MapResumen).ToArray();
    }

    public async Task<OperationResult<CompraCafeDetalleDto>> GetCompraAsync(
        int compraCafeId,
        CancellationToken ct)
    {
        var compra = await _compras.FindAsync(compraCafeId, ct);
        return compra is null
            ? OperationResult<CompraCafeDetalleDto>.NotFound()
            : OperationResult<CompraCafeDetalleDto>.Success(
                await MapDetalleAsync(compra, ct));
    }

    public async Task<OperationResult<CompraCafeDetalleDto>> CreateCompraAsync(
        CreateCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        if (!TryNormalizeCreate(request, BusinessTime.GetToday(_timeProvider), out var data, out var errors))
        {
            return OperationResult<CompraCafeDetalleDto>.Validation(errors);
        }

        var caficultor = await _caficultores.FindAsync(data.CaficultorId, ct);
        if (caficultor is null || caficultor.Estado != EstadoCatalogoCafe.Activo)
        {
            return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                nameof(CreateCompraCafeRequest.CaficultorId),
                "El caficultor no existe o no está activo."));
        }

        var tipoCompra = await _tiposCompra.FindAsync(data.TipoCompraCafeId, ct);
        if (tipoCompra is null || tipoCompra.Estado != EstadoCatalogoCafe.Activo)
        {
            return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                nameof(CreateCompraCafeRequest.TipoCompraCafeId),
                "El tipo de compra no existe o no está activo."));
        }

        var variedad = await _variedades.FindAsync(data.VariedadCafeId, ct);
        if (variedad is null || variedad.Estado != EstadoCatalogoCafe.Activo)
        {
            return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                nameof(CreateCompraCafeRequest.VariedadCafeId),
                "La variedad no existe o no está activa."));
        }

        var valorBase = CompraCafeReglas.CalcularValorBase(
            data.PesoInicialKg,
            data.PrecioCarga,
            tipoCompra.PorcentajePrecioCarga);

        var incentivosAplicados = new List<CompraCafeIncentivo>();
        decimal valorIncentivos = 0m;

        if (data.Incentivo is { } incentivo)
        {
            var monto = CompraCafeReglas.CalcularMontoIncentivo(
                incentivo.Modalidad,
                incentivo.Valor,
                data.PesoInicialKg,
                valorBase);

            valorIncentivos = monto;

            incentivosAplicados.Add(new CompraCafeIncentivo
            {
                ModalidadAplicada = incentivo.Modalidad,
                ValorAplicado = incentivo.Valor,
                MontoCalculado = monto,
            });
        }

        var compra = new CompraCafe
        {
            FechaCompra = data.FechaCompra,
            CaficultorId = caficultor.CaficultorId,
            TipoCompraCafeId = tipoCompra.TipoCompraCafeId,
            VariedadCafeId = variedad.VariedadCafeId,
            PesoInicialKg = data.PesoInicialKg,
            CaficultorNombreAplicado = caficultor.Nombre,
            CaficultorIdentificacionAplicada = caficultor.NumeroIdentificacion,
            TipoCompraCodigoAplicado = tipoCompra.Codigo,
            TipoCompraNombreAplicado = tipoCompra.Nombre,
            VariedadCodigoAplicado = variedad.Codigo,
            VariedadNombreAplicado = variedad.Nombre,
            RequiereSecadoAplicado = tipoCompra.RequiereSecado,
            PrecioCargaAplicado = data.PrecioCarga,
            PesoCargaKgAplicado = CompraCafeReglas.PesoCargaKg,
            PorcentajePrecioCargaAplicado = tipoCompra.PorcentajePrecioCarga,
            ValorBase = valorBase,
            ValorIncentivos = valorIncentivos,
            TotalPagar = CompraCafeReglas.RedondearMoneda(valorBase + valorIncentivos),
            Observacion = data.Observacion,
            RegistradoPorUsuarioId = usuarioId,
            CreadoEn = now,
            Incentivos = incentivosAplicados,
        };

        compra.Eventos.Add(new CompraCafeEvento
        {
            TipoEvento = TipoEventoCompraCafe.Registro,
            FechaEvento = now,
            Descripcion = "Registro de compra de café.",
            UsuarioId = usuarioId,
            CreadoEn = now,
        });

        // Inventario de materia prima en la misma transacción de la compra.
        // Los tipos sin secado entran completos de inmediato; los que requieren
        // secado esperan su primera etapa.
        var inventario = new InventarioCompraCafe
        {
            CompraCafe = compra,
            PesoDisponibleKg = tipoCompra.RequiereSecado ? 0m : data.PesoInicialKg,
            PesoConsumidoKg = 0m,
            CreadoEn = now,
        };
        compra.Inventario = inventario;

        if (!tipoCompra.RequiereSecado)
        {
            compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafe = compra,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.EntradaCompra,
                PesoKg = data.PesoInicialKg,
                FechaMovimiento = now,
                Referencia = $"COMPRA-{compra.NumeroCompra}",
                Observacion = "Entrada inicial de la compra.",
                UsuarioId = usuarioId,
                CreadoEn = now,
            });
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                compra.NumeroCompra = await _compras.GetNextNumeroAsync(token);

                foreach (var movimiento in compra.MovimientosInventario.Where(
                             x => x.TipoMovimiento ==
                                  TipoMovimientoInventarioCompraCafe.EntradaCompra))
                {
                    movimiento.Referencia = $"COMPRA-{compra.NumeroCompra}";
                }

                await _compras.AddAsync(compra, token);
                await _unitOfWork.SaveChangesAsync(token);

                return OperationResult<CompraCafeDetalleDto>.Success(
                    await MapDetalleAsync(compra, token));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CompraCafeDetalleDto>.Conflict();
        }
    }

    public async Task<OperationResult<CompraCafeDetalleDto>> UpdateCompraAsync(
        int compraCafeId,
        UpdateCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct) =>
        await UpdateCompraCoreAsync(
            compraCafeId,
            new CreateCompraCafeRequest
            {
                CaficultorId = request.CaficultorId,
                FechaCompra = request.FechaCompra,
                TipoCompraCafeId = request.TipoCompraCafeId,
                VariedadCafeId = request.VariedadCafeId,
                PesoInicialKg = request.PesoInicialKg,
                PrecioCarga = request.PrecioCarga,
                Incentivo = request.Incentivo,
                Observacion = request.Observacion,
            },
            usuarioId,
            ct);

    public async Task<OperationResult<CompraCafeDetalleDto>> UpdateCompraAsync(
        int compraCafeId,
        CreateCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct) =>
        await UpdateCompraCoreAsync(compraCafeId, request, usuarioId, ct);

    public Task<OperationResult<CompraCafeDetalleDto>> ActualizarCompraAsync(
        int compraCafeId,
        UpdateCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct) =>
        UpdateCompraAsync(compraCafeId, request, usuarioId, ct);

    public Task<OperationResult<CompraCafeDetalleDto>> ActualizarCompraAsync(
        int compraCafeId,
        CreateCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct) =>
        UpdateCompraAsync(compraCafeId, request, usuarioId, ct);

    private async Task<OperationResult<CompraCafeDetalleDto>> UpdateCompraCoreAsync(
        int compraCafeId,
        CreateCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _compras.LockCompraAsync(compraCafeId, token);

                var compra = await _compras.FindAsync(compraCafeId, token);
                if (compra is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.NotFound();
                }

                if (!TryNormalizeCreate(request, BusinessTime.GetToday(_timeProvider), out var data, out var errors))
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(errors);
                }

                var elegibilidad = await EvaluarElegibilidadAsync(compra, token);
                if (!elegibilidad.PuedeEditar)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        "Compra",
                        MensajeBloqueoEdicion(elegibilidad.MotivoBloqueoEdicion!.Value)));
                }

                var caficultor = await _caficultores.FindAsync(data.CaficultorId, token);
                if (caficultor is null || caficultor.Estado != EstadoCatalogoCafe.Activo)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(CreateCompraCafeRequest.CaficultorId),
                        "El caficultor no existe o no está activo."));
                }

                var tipoCompra = await _tiposCompra.FindAsync(data.TipoCompraCafeId, token);
                if (tipoCompra is null || tipoCompra.Estado != EstadoCatalogoCafe.Activo)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(CreateCompraCafeRequest.TipoCompraCafeId),
                        "El tipo de compra no existe o no está activo."));
                }

                var variedad = await _variedades.FindAsync(data.VariedadCafeId, token);
                if (variedad is null || variedad.Estado != EstadoCatalogoCafe.Activo)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(CreateCompraCafeRequest.VariedadCafeId),
                        "La variedad no existe o no está activa."));
                }

                if (tipoCompra.RequiereSecado != compra.RequiereSecadoAplicado &&
                    compra.Secados.Count > 0)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(UpdateCompraCafeRequest.TipoCompraCafeId),
                        "No se puede cambiar el tipo de compra porque modifica si requiere secado y ya existe un secado registrado."));
                }

                if (!TryActualizarInventarioTrasEdicion(
                        compra,
                        data.PesoInicialKg,
                        tipoCompra.RequiereSecado,
                        now,
                        usuarioId,
                        out var inventarioErrors))
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(inventarioErrors);
                }

                var valorBase = CompraCafeReglas.CalcularValorBase(
                    data.PesoInicialKg,
                    data.PrecioCarga,
                    tipoCompra.PorcentajePrecioCarga);

                decimal valorIncentivos = 0m;
                CompraCafeIncentivo? nuevoIncentivo = null;

                if (data.Incentivo is { } incentivo)
                {
                    var monto = CompraCafeReglas.CalcularMontoIncentivo(
                        incentivo.Modalidad,
                        incentivo.Valor,
                        data.PesoInicialKg,
                        valorBase);

                    valorIncentivos = monto;
                    nuevoIncentivo = new CompraCafeIncentivo
                    {
                        ModalidadAplicada = incentivo.Modalidad,
                        ValorAplicado = incentivo.Valor,
                        MontoCalculado = monto,
                    };
                }

                compra.FechaCompra = data.FechaCompra;
                compra.CaficultorId = caficultor.CaficultorId;
                compra.CaficultorNombreAplicado = caficultor.Nombre;
                compra.CaficultorIdentificacionAplicada = caficultor.NumeroIdentificacion;
                compra.TipoCompraCafeId = tipoCompra.TipoCompraCafeId;
                compra.TipoCompraCodigoAplicado = tipoCompra.Codigo;
                compra.TipoCompraNombreAplicado = tipoCompra.Nombre;
                compra.RequiereSecadoAplicado = tipoCompra.RequiereSecado;
                compra.VariedadCafeId = variedad.VariedadCafeId;
                compra.VariedadCodigoAplicado = variedad.Codigo;
                compra.VariedadNombreAplicado = variedad.Nombre;
                compra.PesoInicialKg = data.PesoInicialKg;
                compra.PrecioCargaAplicado = data.PrecioCarga;
                compra.PesoCargaKgAplicado = CompraCafeReglas.PesoCargaKg;
                compra.PorcentajePrecioCargaAplicado = tipoCompra.PorcentajePrecioCarga;
                compra.ValorBase = valorBase;
                compra.ValorIncentivos = valorIncentivos;
                compra.TotalPagar = CompraCafeReglas.RedondearMoneda(valorBase + valorIncentivos);
                compra.Observacion = data.Observacion;
                compra.ActualizadoEn = now;

                var incentivoExistente = compra.Incentivos
                    .OrderBy(x => x.CompraCafeIncentivoId)
                    .FirstOrDefault();
                if (nuevoIncentivo is not null)
                {
                    if (incentivoExistente is null)
                    {
                        compra.Incentivos.Add(nuevoIncentivo);
                    }
                    else
                    {
                        incentivoExistente.ModalidadAplicada = nuevoIncentivo.ModalidadAplicada;
                        incentivoExistente.ValorAplicado = nuevoIncentivo.ValorAplicado;
                        incentivoExistente.MontoCalculado = nuevoIncentivo.MontoCalculado;
                    }
                }
                else if (incentivoExistente is not null)
                {
                    compra.Incentivos.Remove(incentivoExistente);
                }

                compra.Eventos.Add(new CompraCafeEvento
                {
                    CompraCafeId = compra.CompraCafeId,
                    TipoEvento = TipoEventoCompraCafe.Edicion,
                    FechaEvento = now,
                    Descripcion = "Actualización de compra de café.",
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                await _unitOfWork.SaveChangesAsync(token);

                return OperationResult<CompraCafeDetalleDto>.Success(
                    await MapDetalleAsync(compra, token));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CompraCafeDetalleDto>.Conflict();
        }
    }

    public async Task<OperationResult> DeleteCompraAsync(
        int compraCafeId,
        CancellationToken ct)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _compras.LockCompraAsync(compraCafeId, token);

                var compra = await _compras.FindAsync(compraCafeId, token);
                if (compra is null)
                {
                    return OperationResult.NotFound();
                }

                var elegibilidad = await EvaluarElegibilidadAsync(compra, token);
                if (!elegibilidad.PuedeEliminar)
                {
                    return OperationResult.Validation(Error(
                        "Compra",
                        MensajeBloqueoEliminacion(
                            elegibilidad.MotivoBloqueoEliminacion!.Value)));
                }

                _compras.Remove(compra);
                await _unitOfWork.SaveChangesAsync(token);
                return OperationResult.Success();
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public async Task<OperationResult<CompraCafeDetalleDto>> AjustarInventarioAsync(
        int compraCafeId,
        AjustarInventarioCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _compras.LockCompraAsync(compraCafeId, token);

                var compra = await _compras.FindAsync(compraCafeId, token);
                if (compra is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.NotFound();
                }

                if (!TryNormalizeAjuste(request, out var data, out var errors))
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(errors);
                }

                var elegibilidad = await EvaluarElegibilidadAsync(compra, token);
                if (!elegibilidad.PuedeAjustarInventario)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        "Compra",
                        MensajeBloqueoAjusteInventario(
                            elegibilidad.MotivoBloqueoAjusteInventario!.Value)));
                }

                if (compra.Inventario is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(InventarioCompraCafe),
                        "La compra no tiene inventario de materia prima."));
                }

                var saldoActual = CompraCafeReglas.RedondearPeso(
                    compra.Inventario.PesoDisponibleKg);
                var objetivo = CompraCafeReglas.RedondearPeso(data.PesoDisponibleKg);
                var diferencia = CompraCafeReglas.RedondearPeso(
                    objetivo - saldoActual);

                if (Math.Abs(diferencia) >
                    InventarioCompraCafeReglas.ToleranciaKg)
                {
                    var tipoMovimiento = diferencia > 0m
                        ? TipoMovimientoInventarioCompraCafe.AjustePositivo
                        : TipoMovimientoInventarioCompraCafe.AjusteNegativo;
                    var pesoAjuste = Math.Abs(diferencia);
                    var nuevoSaldo = CompraCafeReglas.RedondearPeso(
                        saldoActual +
                        (tipoMovimiento ==
                         TipoMovimientoInventarioCompraCafe.AjustePositivo
                            ? pesoAjuste
                            : -pesoAjuste));

                    if (nuevoSaldo < 0m)
                    {
                        return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                            nameof(AjustarInventarioCompraCafeRequest
                                .PesoDisponibleObjetivoKg),
                            "El saldo disponible de materia prima no puede quedar negativo."));
                    }

                    compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
                    {
                        CompraCafeId = compra.CompraCafeId,
                        TipoMovimiento = tipoMovimiento,
                        PesoKg = pesoAjuste,
                        FechaMovimiento = now,
                        Referencia = $"AJUSTE-{compra.NumeroCompra}",
                        Observacion = data.Observacion,
                        UsuarioId = usuarioId,
                        CreadoEn = now,
                    });

                    compra.Inventario.PesoDisponibleKg = nuevoSaldo;
                    compra.Inventario.ActualizadoEn = now;
                    compra.ActualizadoEn = now;

                    await _unitOfWork.SaveChangesAsync(token);
                }

                return OperationResult<CompraCafeDetalleDto>.Success(
                    await MapDetalleAsync(compra, token));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CompraCafeDetalleDto>.Conflict();
        }
    }

    public async Task<OperationResult<CompraCafeDetalleDto>> RegistrarSecadoAsync(
        int compraCafeId,
        RegistrarSecadoCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _compras.LockCompraAsync(compraCafeId, token);

                var compra = await _compras.FindAsync(compraCafeId, token);
                if (compra is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.NotFound();
                }

                if (!compra.RequiereSecadoAplicado)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(CompraCafe.RequiereSecadoAplicado),
                        "El tipo de compra no requiere secado."));
                }

                if (compra.Secados.Any(s => s.Completo))
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        "Estado",
                        "La compra ya tiene el secado completado."));
                }

                if (compra.Secados.Count > 0)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(SecadoCompraCafe),
                        "La compra ya tiene un registro de secado."));
                }

                if (!TryNormalizeSecado(
                        request,
                        compra.PesoInicialKg,
                        BusinessTime.GetToday(_timeProvider),
                        out var data,
                        out var errors))
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(errors);
                }

                if (compra.Inventario is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(InventarioCompraCafe),
                        "La compra no tiene inventario de materia prima."));
                }

                var reduccion = CompraCafeReglas.CalcularReduccion(
                    compra.PesoInicialKg,
                    data.PesoFinalKg);

                var secado = new SecadoCompraCafe
                {
                    CompraCafeId = compra.CompraCafeId,
                    FechaRecoleccion = data.FechaRecoleccion,
                    PesoFinalKg = data.PesoFinalKg,
                    FechaPesajeFinal = data.FechaPesajeFinal,
                    ReduccionKg = reduccion.ReduccionKg,
                    ReduccionPorcentaje = reduccion.ReduccionPorcentaje,
                    Completo = data.Completo,
                    Observacion = data.Observacion,
                    RegistradoPorUsuarioId = usuarioId,
                    CreadoEn = now,
                };

                compra.Secados.Add(secado);
                compra.Inventario.PesoDisponibleKg = CompraCafeReglas.RedondearPeso(
                    compra.Inventario.PesoDisponibleKg + data.PesoFinalKg);
                compra.Inventario.ActualizadoEn = now;

                compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
                {
                    CompraCafeId = compra.CompraCafeId,
                    SecadoCompraCafe = secado,
                    TipoMovimiento = TipoMovimientoInventarioCompraCafe.EntradaSecado,
                    PesoKg = data.PesoFinalKg,
                    FechaMovimiento = data.FechaPesajeFinal is { } fechaPesaje
                        ? BusinessTime.ToUtcStartOfBusinessDay(fechaPesaje)
                        : now,
                    Referencia = $"SECADO-{compra.NumeroCompra}",
                    Observacion = data.Observacion,
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                compra.ActualizadoEn = now;
                compra.Eventos.Add(new CompraCafeEvento
                {
                    TipoEvento = TipoEventoCompraCafe.SecadoRegistrado,
                    FechaEvento = now,
                    Descripcion = data.Completo
                        ? "Secado completado."
                        : "Registro de secado.",
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                await _unitOfWork.SaveChangesAsync(token);

                return OperationResult<CompraCafeDetalleDto>.Success(
                    await MapDetalleAsync(compra, token));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CompraCafeDetalleDto>.Conflict();
        }
    }

    public async Task<OperationResult<CompraCafeDetalleDto>> ActualizarSecadoAsync(
        int compraCafeId,
        RegistrarSecadoCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                await _compras.LockCompraAsync(compraCafeId, token);

                var compra = await _compras.FindAsync(compraCafeId, token);
                if (compra is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.NotFound();
                }

                if (!compra.RequiereSecadoAplicado)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(CompraCafe.RequiereSecadoAplicado),
                        "El tipo de compra no requiere secado."));
                }

                var secado = compra.Secados
                    .OrderBy(x => x.SecadoCompraCafeId)
                    .FirstOrDefault();
                if (secado is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.NotFound();
                }

                if (secado.Completo)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(SecadoCompraCafe.Completo),
                        "El secado ya está completo y no admite cambios."));
                }

                if (!TryNormalizeSecado(
                        request,
                        compra.PesoInicialKg,
                        BusinessTime.GetToday(_timeProvider),
                        out var data,
                        out var errors))
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(errors);
                }

                if (compra.Inventario is null)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(InventarioCompraCafe),
                        "La compra no tiene inventario de materia prima."));
                }

                var diferenciaPesoFinal = data.PesoFinalKg - secado.PesoFinalKg;
                var disponibilidadNueva = CompraCafeReglas.RedondearPeso(
                    compra.Inventario.PesoDisponibleKg + diferenciaPesoFinal);

                if (disponibilidadNueva < -InventarioCompraCafeReglas.ToleranciaKg)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(RegistrarSecadoCompraCafeRequest.PesoFinalKg),
                        "El saldo disponible de materia prima no puede quedar negativo."));
                }

                if (disponibilidadNueva < 0m)
                {
                    disponibilidadNueva = 0m;
                }

                var reduccion = CompraCafeReglas.CalcularReduccion(
                    compra.PesoInicialKg,
                    data.PesoFinalKg);

                secado.FechaRecoleccion = data.FechaRecoleccion;
                secado.PesoFinalKg = data.PesoFinalKg;
                secado.FechaPesajeFinal = data.FechaPesajeFinal;
                secado.ReduccionKg = reduccion.ReduccionKg;
                secado.ReduccionPorcentaje = reduccion.ReduccionPorcentaje;
                secado.Completo = data.Completo;
                secado.Observacion = data.Observacion;
                secado.ActualizadoEn = now;

                compra.Inventario.PesoDisponibleKg = disponibilidadNueva;
                compra.Inventario.ActualizadoEn = now;

                var movimiento = compra.MovimientosInventario
                    .OrderBy(x => x.MovimientoInventarioCompraCafeId)
                    .FirstOrDefault(x =>
                        x.SecadoCompraCafeId == secado.SecadoCompraCafeId &&
                        x.TipoMovimiento ==
                        TipoMovimientoInventarioCompraCafe.EntradaSecado);

                if (movimiento is null)
                {
                    var fechaMovimientoSecado = data.FechaPesajeFinal is { } fechaPesajeNueva
                        ? BusinessTime.ToUtcStartOfBusinessDay(fechaPesajeNueva)
                        : now;

                    compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
                    {
                        CompraCafeId = compra.CompraCafeId,
                        SecadoCompraCafeId = secado.SecadoCompraCafeId,
                        TipoMovimiento = TipoMovimientoInventarioCompraCafe.EntradaSecado,
                        PesoKg = data.PesoFinalKg,
                        FechaMovimiento = fechaMovimientoSecado,
                        Referencia = $"SECADO-{compra.NumeroCompra}",
                        Observacion = data.Observacion,
                        UsuarioId = usuarioId,
                        CreadoEn = now,
                    });
                }
                else
                {
                    movimiento.PesoKg = data.PesoFinalKg;
                    movimiento.FechaMovimiento = data.FechaPesajeFinal is { } fechaPesajeExistente
                        ? BusinessTime.ToUtcStartOfBusinessDay(fechaPesajeExistente)
                        : now;
                    movimiento.Observacion = data.Observacion;
                }

                compra.ActualizadoEn = now;
                compra.Eventos.Add(new CompraCafeEvento
                {
                    TipoEvento = TipoEventoCompraCafe.SecadoRegistrado,
                    FechaEvento = now,
                    Descripcion = data.Completo
                        ? "Secado completado."
                        : "Actualización de secado.",
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                await _unitOfWork.SaveChangesAsync(token);

                return OperationResult<CompraCafeDetalleDto>.Success(
                    await MapDetalleAsync(compra, token));
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CompraCafeDetalleDto>.Conflict();
        }
    }

    private static bool TryNormalizeAjuste(
        AjustarInventarioCompraCafeRequest request,
        out AjusteInventarioNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new AjusteInventarioNormalizado();
        errors = new Dictionary<string, string[]>();

        var pesoObjetivo = request.PesoDisponibleObjetivoKg ??
                           request.PesoDisponibleKg;
        if (pesoObjetivo is null)
        {
            AddError(
                errors,
                nameof(AjustarInventarioCompraCafeRequest.PesoDisponibleObjetivoKg),
                "El peso disponible objetivo es requerido.");
        }
        else if (pesoObjetivo < 0m)
        {
            AddError(
                errors,
                nameof(AjustarInventarioCompraCafeRequest.PesoDisponibleObjetivoKg),
                "El peso disponible objetivo no puede ser negativo.");
        }
        else if (CompraCafeReglas.RedondearPeso(pesoObjetivo.Value) !=
                 pesoObjetivo.Value)
        {
            AddError(
                errors,
                nameof(AjustarInventarioCompraCafeRequest.PesoDisponibleObjetivoKg),
                "El peso disponible objetivo no puede tener más de 3 decimales.");
        }
        else
        {
            data.PesoDisponibleKg = pesoObjetivo.Value;
        }

        var observacion = NormalizeOptional(request.Observacion);
        if (observacion is null)
        {
            AddError(
                errors,
                nameof(AjustarInventarioCompraCafeRequest.Observacion),
                "La observación es requerida.");
        }
        else if (observacion.Length > 250)
        {
            AddError(
                errors,
                nameof(AjustarInventarioCompraCafeRequest.Observacion),
                "La observación no puede exceder 250 caracteres.");
        }
        else
        {
            data.Observacion = observacion;
        }

        return errors.Count == 0;
    }

    private static bool TryNormalizeCreate(
        CreateCompraCafeRequest request,
        DateOnly today,
        out CompraNormalizada data,
        out Dictionary<string, string[]> errors)
    {
        data = new CompraNormalizada();
        errors = new Dictionary<string, string[]>();

        if (request.CaficultorId <= 0)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.CaficultorId),
                "El caficultor es requerido.");
        }
        else
        {
            data.CaficultorId = request.CaficultorId;
        }

        if (request.TipoCompraCafeId <= 0)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.TipoCompraCafeId),
                "El tipo de compra es requerido.");
        }
        else
        {
            data.TipoCompraCafeId = request.TipoCompraCafeId;
        }

        if (request.VariedadCafeId <= 0)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.VariedadCafeId),
                "La variedad es requerida.");
        }
        else
        {
            data.VariedadCafeId = request.VariedadCafeId;
        }

        var fechaCompra = request.FechaCompra ?? today;
        if (fechaCompra > today)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.FechaCompra),
                "La fecha de la compra no puede ser futura.");
        }
        else
        {
            data.FechaCompra = fechaCompra;
        }

        if (request.PesoInicialKg <= 0)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.PesoInicialKg),
                "El peso inicial debe ser mayor que cero.");
        }
        else if (CompraCafeReglas.RedondearPeso(request.PesoInicialKg) !=
                 request.PesoInicialKg)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.PesoInicialKg),
                "El peso inicial no puede tener más de 3 decimales.");
        }
        else
        {
            data.PesoInicialKg = request.PesoInicialKg;
        }

        if (request.PrecioCarga is null)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.PrecioCarga),
                "El precio de la carga es requerido.");
        }
        else if (request.PrecioCarga <= 0)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.PrecioCarga),
                "El precio de la carga debe ser mayor que cero.");
        }
        else if (CompraCafeReglas.RedondearMoneda(request.PrecioCarga.Value) !=
                 request.PrecioCarga)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.PrecioCarga),
                "El precio de la carga no puede tener más de 2 decimales.");
        }
        else
        {
            data.PrecioCarga = request.PrecioCarga.Value;
        }

        if (request.Incentivo is { } incentivoRequest)
        {
            var incentivo = new IncentivoNormalizado();
            var incentivoValido = true;

            if (!Enum.IsDefined(incentivoRequest.Modalidad))
            {
                AddError(
                    errors,
                    "Incentivo.Modalidad",
                    "La modalidad del incentivo no es válida.");
                incentivoValido = false;
            }
            else
            {
                incentivo.Modalidad = incentivoRequest.Modalidad;
            }

            if (incentivoRequest.Valor is null || incentivoRequest.Valor <= 0)
            {
                AddError(
                    errors,
                    "Incentivo.Valor",
                    "El valor del incentivo debe ser mayor que cero.");
                incentivoValido = false;
            }
            else if (CompraCafeReglas.RedondearPorcentaje(incentivoRequest.Valor.Value) !=
                     incentivoRequest.Valor)
            {
                AddError(
                    errors,
                    "Incentivo.Valor",
                    "El valor del incentivo no puede tener más de 4 decimales.");
                incentivoValido = false;
            }
            else if (incentivoRequest.Modalidad ==
                         ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase &&
                     incentivoRequest.Valor > 100)
            {
                AddError(
                    errors,
                    "Incentivo.Valor",
                    "El porcentaje del incentivo no puede exceder 100.");
                incentivoValido = false;
            }
            else
            {
                incentivo.Valor = incentivoRequest.Valor.Value;
            }

            if (incentivoValido)
            {
                data.Incentivo = incentivo;
            }
        }

        var observacion = NormalizeOptional(request.Observacion);
        if (observacion is { Length: > 250 })
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.Observacion),
                "La observación no puede exceder 250 caracteres.");
        }
        else
        {
            data.Observacion = observacion;
        }

        return errors.Count == 0;
    }

    private static bool TryNormalizeSecado(
        RegistrarSecadoCompraCafeRequest request,
        decimal pesoInicialKg,
        DateOnly today,
        out SecadoNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new SecadoNormalizado();
        errors = new Dictionary<string, string[]>();

        var fechaRecoleccion = request.FechaRecoleccion;
        if (fechaRecoleccion == default)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.FechaRecoleccion),
                "La fecha de recolección es requerida.");
        }
        else if (fechaRecoleccion > today)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.FechaRecoleccion),
                "La fecha de recolección no puede ser futura.");
        }
        else
        {
            data.FechaRecoleccion = fechaRecoleccion;
        }

        if (request.PesoFinalKg <= 0)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.PesoFinalKg),
                "El peso final debe ser mayor que cero.");
        }
        else if (CompraCafeReglas.RedondearPeso(request.PesoFinalKg) !=
                 request.PesoFinalKg)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.PesoFinalKg),
                "El peso final no puede tener más de 3 decimales.");
        }
        else if (request.PesoFinalKg > pesoInicialKg)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.PesoFinalKg),
                "El peso final no puede superar el peso inicial de la compra.");
        }
        else
        {
            data.PesoFinalKg = request.PesoFinalKg;
        }

        data.Completo = request.Completo;

        // La fecha de pesaje final ya no la envía el cliente. Se registra
        // automáticamente con la fecha actual al completar el secado y queda
        // vacía mientras el secado permanezca parcial.
        data.FechaPesajeFinal = request.Completo ? today : null;

        var observacion = NormalizeOptional(request.Observacion);
        if (observacion is { Length: > 250 })
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.Observacion),
                "La observación no puede exceder 250 caracteres.");
        }
        else
        {
            data.Observacion = observacion;
        }

        return errors.Count == 0;
    }

    private static decimal CalcularPesoFinalKg(CompraCafe compra)
    {
        if (!compra.RequiereSecadoAplicado)
        {
            return compra.PesoInicialKg;
        }

        var secadosCompletos = compra.Secados
            .Where(secado => secado.Completo)
            .ToArray();
        var pesoFinalSecado = secadosCompletos.Sum(secado => secado.PesoFinalKg);
        var secadoCompleto = secadosCompletos.Any(secado => secado.PesoFinalKg > 0m);

        return CosteoReglas.CalcularPesoBaseCompra(
            compra.PesoInicialKg,
            pesoFinalSecado,
            secadoCompleto);
    }

    private static CompraCafeResumenDto MapResumen(CompraCafe compra) =>
        new()
        {
            CompraCafeId = compra.CompraCafeId,
            NumeroCompra = compra.NumeroCompra,
            FechaCompra = compra.FechaCompra,
            CaficultorId = compra.CaficultorId,
            CaficultorNombreAplicado = compra.CaficultorNombreAplicado,
            CaficultorIdentificacionAplicada =
                compra.CaficultorIdentificacionAplicada,
            TipoCompraCafeId = compra.TipoCompraCafeId,
            TipoCompraCodigoAplicado = compra.TipoCompraCodigoAplicado,
            TipoCompraNombreAplicado = compra.TipoCompraNombreAplicado,
            VariedadCafeId = compra.VariedadCafeId,
            VariedadCodigoAplicado = compra.VariedadCodigoAplicado,
            VariedadNombreAplicado = compra.VariedadNombreAplicado,
            RequiereSecadoAplicado = compra.RequiereSecadoAplicado,
            PesoInicialKg = compra.PesoInicialKg,
            PesoFinalKg = CalcularPesoFinalKg(compra),
            PrecioCargaAplicado = compra.PrecioCargaAplicado,
            PesoCargaKgAplicado = compra.PesoCargaKgAplicado,
            PorcentajePrecioCargaAplicado = compra.PorcentajePrecioCargaAplicado,
            ValorBase = compra.ValorBase,
            ValorIncentivos = compra.ValorIncentivos,
            TotalPagar = compra.TotalPagar,
            Observacion = compra.Observacion,
            CreadoEn = compra.CreadoEn,
        };

    private Task<CompraCafeElegibilidad> EvaluarElegibilidadAsync(
        CompraCafe compra,
        CancellationToken ct) =>
        new CompraCafeElegibilidadService(_compras).EvaluarAsync(compra, ct);

    private static bool TryActualizarInventarioTrasEdicion(
        CompraCafe compra,
        decimal nuevoPesoInicialKg,
        bool nuevoRequiereSecado,
        DateTime now,
        int? usuarioId,
        out Dictionary<string, string[]> errors)
    {
        errors = new Dictionary<string, string[]>();

        if (compra.Inventario is null)
        {
            errors = Error(
                nameof(InventarioCompraCafe),
                "La compra no tiene inventario de materia prima.");
            return false;
        }

        var secado = compra.Secados
            .OrderBy(x => x.SecadoCompraCafeId)
            .FirstOrDefault();
        if (secado is not null && nuevoPesoInicialKg < secado.PesoFinalKg)
        {
            errors = Error(
                nameof(UpdateCompraCafeRequest.PesoInicialKg),
                "El peso inicial no puede ser menor que el peso final del secado registrado.");
            return false;
        }

        var entradasCompra = compra.MovimientosInventario
            .Where(x =>
                x.TipoMovimiento ==
                TipoMovimientoInventarioCompraCafe.EntradaCompra)
            .OrderBy(x => x.MovimientoInventarioCompraCafeId)
            .ToList();
        var entradasSecado = compra.MovimientosInventario
            .Where(x =>
                x.TipoMovimiento ==
                TipoMovimientoInventarioCompraCafe.EntradaSecado)
            .OrderBy(x => x.MovimientoInventarioCompraCafeId)
            .ToList();

        var totalEntradaCompraAnterior = entradasCompra.Sum(x => x.PesoKg);
        var totalEntradaCompraNueva = nuevoRequiereSecado ? 0m : nuevoPesoInicialKg;
        var totalEntradaSecadoAnterior = entradasSecado.Sum(x => x.PesoKg);
        var totalEntradaSecadoNueva = secado is null
            ? totalEntradaSecadoAnterior
            : secado.PesoFinalKg;

        var delta = CompraCafeReglas.RedondearPeso(
            (totalEntradaCompraNueva - totalEntradaCompraAnterior) +
            (totalEntradaSecadoNueva - totalEntradaSecadoAnterior));
        var disponibilidadNueva = CompraCafeReglas.RedondearPeso(
            compra.Inventario.PesoDisponibleKg + delta);

        if (disponibilidadNueva < -InventarioCompraCafeReglas.ToleranciaKg)
        {
            errors = Error(
                nameof(UpdateCompraCafeRequest.PesoInicialKg),
                "El saldo disponible de materia prima no puede quedar negativo.");
            return false;
        }

        if (disponibilidadNueva < 0m)
        {
            disponibilidadNueva = 0m;
        }

        if (secado is not null)
        {
            var reduccion = CompraCafeReglas.CalcularReduccion(
                nuevoPesoInicialKg,
                secado.PesoFinalKg);
            secado.ReduccionKg = reduccion.ReduccionKg;
            secado.ReduccionPorcentaje = reduccion.ReduccionPorcentaje;
            secado.ActualizadoEn = now;
        }

        if (nuevoRequiereSecado)
        {
            foreach (var movimiento in entradasCompra)
            {
                compra.MovimientosInventario.Remove(movimiento);
            }
        }
        else if (entradasCompra.Count == 0)
        {
            compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = compra.CompraCafeId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.EntradaCompra,
                PesoKg = nuevoPesoInicialKg,
                FechaMovimiento = now,
                Referencia = $"COMPRA-{compra.NumeroCompra}",
                Observacion = "Entrada inicial de la compra.",
                UsuarioId = usuarioId,
                CreadoEn = now,
            });
        }
        else
        {
            entradasCompra[0].PesoKg = nuevoPesoInicialKg;
            foreach (var movimiento in entradasCompra.Skip(1))
            {
                compra.MovimientosInventario.Remove(movimiento);
            }
        }

        if (secado is not null)
        {
            var entradaSecado = entradasSecado.FirstOrDefault(x =>
                x.SecadoCompraCafeId == secado.SecadoCompraCafeId);
            if (entradaSecado is null)
            {
                compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
                {
                    CompraCafeId = compra.CompraCafeId,
                    SecadoCompraCafeId = secado.SecadoCompraCafeId,
                    TipoMovimiento = TipoMovimientoInventarioCompraCafe.EntradaSecado,
                    PesoKg = secado.PesoFinalKg,
                    FechaMovimiento = secado.FechaPesajeFinal is { } fechaPesaje
                        ? BusinessTime.ToUtcStartOfBusinessDay(fechaPesaje)
                        : now,
                    Referencia = $"SECADO-{compra.NumeroCompra}",
                    Observacion = secado.Observacion,
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });
            }
            else
            {
                entradaSecado.PesoKg = secado.PesoFinalKg;
                foreach (var movimiento in entradasSecado.Where(x =>
                             !ReferenceEquals(x, entradaSecado)))
                {
                    compra.MovimientosInventario.Remove(movimiento);
                }
            }
        }

        compra.Inventario.PesoDisponibleKg = disponibilidadNueva;
        compra.Inventario.ActualizadoEn = now;

        return true;
    }

    private static string MensajeBloqueoEdicion(
        MotivoBloqueoEliminacionCompraCafe motivo) =>
        motivo switch
        {
            MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado =>
                "La compra está asociada a un lote de café tostado vigente. No se puede editar mientras exista esa asociación.",
            MotivoBloqueoEliminacionCompraCafe.CostosLote =>
                "La compra tiene costos históricos asociados y no puede modificarse.",
            _ => "La compra tiene dependencias asociadas y no se puede editar.",
        };

    private static string MensajeBloqueoAjusteInventario(
        MotivoBloqueoEliminacionCompraCafe motivo) =>
        motivo switch
        {
            MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado =>
                "La compra está asociada a un lote de café tostado vigente. No se puede ajustar el inventario mientras exista esa asociación.",
            _ => "La compra tiene dependencias asociadas y no se puede ajustar el inventario.",
        };

    private static string MensajeBloqueoEliminacion(
        MotivoBloqueoEliminacionCompraCafe motivo) =>
        motivo switch
        {
            MotivoBloqueoEliminacionCompraCafe.AsociadoLoteCafeTostado =>
                "La compra está asociada a un lote de café tostado vigente. No se puede eliminar sin afectar la trazabilidad.",
            MotivoBloqueoEliminacionCompraCafe.SecadoRegistrado =>
                "La compra tiene un secado registrado. No se puede eliminar sin afectar el proceso de secado.",
            MotivoBloqueoEliminacionCompraCafe.ConsumidaPorLotes =>
                "La compra ha sido consumida por lotes o tiene reversas de consumo. No se puede eliminar sin afectar la trazabilidad.",
            MotivoBloqueoEliminacionCompraCafe.MovimientosInventario =>
                "La compra tiene movimientos de inventario posteriores a la entrada inicial. No se puede eliminar sin afectar el inventario.",
            MotivoBloqueoEliminacionCompraCafe.CostosLote =>
                "La compra tiene costos de lote asociados. No se puede eliminar sin afectar el costeo.",
            MotivoBloqueoEliminacionCompraCafe.SaldoConsumido =>
                "La compra tiene saldo consumido en inventario. No se puede eliminar sin afectar el inventario.",
            _ => "La compra tiene dependencias asociadas y no se puede eliminar.",
        };

    private async Task<CompraCafeDetalleDto> MapDetalleAsync(
        CompraCafe compra,
        CancellationToken ct)
    {
        var elegibilidad = await EvaluarElegibilidadAsync(compra, ct);

        return new CompraCafeDetalleDto
        {
            CompraCafeId = compra.CompraCafeId,
            NumeroCompra = compra.NumeroCompra,
            FechaCompra = compra.FechaCompra,
            CaficultorId = compra.CaficultorId,
            CaficultorNombreAplicado = compra.CaficultorNombreAplicado,
            CaficultorIdentificacionAplicada =
                compra.CaficultorIdentificacionAplicada,
            TipoCompraCafeId = compra.TipoCompraCafeId,
            TipoCompraCodigoAplicado = compra.TipoCompraCodigoAplicado,
            TipoCompraNombreAplicado = compra.TipoCompraNombreAplicado,
            VariedadCafeId = compra.VariedadCafeId,
            VariedadCodigoAplicado = compra.VariedadCodigoAplicado,
            VariedadNombreAplicado = compra.VariedadNombreAplicado,
            RequiereSecadoAplicado = compra.RequiereSecadoAplicado,
            PesoInicialKg = compra.PesoInicialKg,
            PesoFinalKg = CalcularPesoFinalKg(compra),
            PrecioCargaAplicado = compra.PrecioCargaAplicado,
            PesoCargaKgAplicado = compra.PesoCargaKgAplicado,
            PorcentajePrecioCargaAplicado = compra.PorcentajePrecioCargaAplicado,
            ValorBase = compra.ValorBase,
            ValorIncentivos = compra.ValorIncentivos,
            TotalPagar = compra.TotalPagar,
            Observacion = compra.Observacion,
            RegistradoPorUsuarioId = compra.RegistradoPorUsuarioId,
            CreadoEn = compra.CreadoEn,
            ActualizadoEn = compra.ActualizadoEn,
            PuedeEditarse = elegibilidad.PuedeEditar,
            MotivoBloqueoEdicion = elegibilidad.MotivoBloqueoEdicion,
            PuedeAjustarInventario = elegibilidad.PuedeAjustarInventario,
            MotivoBloqueoAjusteInventario = elegibilidad.MotivoBloqueoAjusteInventario,
            PuedeEliminarse = elegibilidad.PuedeEliminar,
            MotivoBloqueoEliminacion = elegibilidad.MotivoBloqueoEliminacion,
            Incentivos = compra.Incentivos
                .OrderBy(x => x.CompraCafeIncentivoId)
                .Select(x => new CompraCafeIncentivoDto
                {
                    CompraCafeIncentivoId = x.CompraCafeIncentivoId,
                    ModalidadAplicada = x.ModalidadAplicada,
                    ValorAplicado = x.ValorAplicado,
                    MontoCalculado = x.MontoCalculado,
                })
                .ToList(),
            Secados = compra.Secados
                .OrderBy(x => x.FechaRecoleccion)
                .ThenBy(x => x.SecadoCompraCafeId)
                .Select(ComprasCafeMapping.MapSecado)
                .ToList(),
            Inventario = ComprasCafeMapping.MapInventario(compra),
            MovimientosInventario = compra.MovimientosInventario
                .OrderBy(x => x.FechaMovimiento)
                .ThenBy(x => x.MovimientoInventarioCompraCafeId)
                .Select(ComprasCafeMapping.MapMovimiento)
                .ToList(),
            ConsumosLote = compra.MovimientosInventario
                .Where(x =>
                    x.TipoMovimiento ==
                    TipoMovimientoInventarioCompraCafe.ConsumoLote &&
                    x.ConsumoVigente &&
                    x.LoteCafeId.HasValue)
                .OrderBy(x => x.FechaMovimiento)
                .ThenBy(x => x.MovimientoInventarioCompraCafeId)
                .Select(x => new CompraCafeConsumoLoteDto
                {
                    MovimientoInventarioCompraCafeId = x.MovimientoInventarioCompraCafeId,
                    LoteCafeId = x.LoteCafeId!.Value,
                    CodigoLote = x.LoteCafe?.CodigoLote ?? string.Empty,
                    PesoKg = x.PesoKg,
                    FechaMovimiento = x.FechaMovimiento,
                    EsMezcla = x.LoteCafe?.EsMezcla ?? false,
                    PesoMateriaPrimaKg = x.LoteCafe?.PesoMateriaPrimaKg,
                    PesoProducidoKg = x.LoteCafe?.PesoProducidoKg,
                })
                .ToList(),
            Eventos = compra.Eventos
                .OrderBy(x => x.FechaEvento)
                .ThenBy(x => x.CompraCafeEventoId)
                .Select(x => new CompraCafeEventoDto
                {
                    CompraCafeEventoId = x.CompraCafeEventoId,
                    TipoEvento = x.TipoEvento,
                    FechaEvento = x.FechaEvento,
                    Descripcion = x.Descripcion,
                    UsuarioId = x.UsuarioId,
                })
                .ToList(),
        };
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };

    private static void AddError(
        Dictionary<string, string[]> errors,
        string key,
        string message)
    {
        if (errors.TryGetValue(key, out var current))
        {
            errors[key] = [.. current, message];
            return;
        }

        errors[key] = [message];
    }

    private sealed class CompraNormalizada
    {
        public int CaficultorId { get; set; }
        public int TipoCompraCafeId { get; set; }
        public int VariedadCafeId { get; set; }
        public DateOnly FechaCompra { get; set; }
        public decimal PesoInicialKg { get; set; }
        public decimal PrecioCarga { get; set; }
        public IncentivoNormalizado? Incentivo { get; set; }
        public string? Observacion { get; set; }
    }

    private sealed class IncentivoNormalizado
    {
        public ModalidadIncentivoCompraCafe Modalidad { get; set; }
        public decimal Valor { get; set; }
    }

    private sealed class AjusteInventarioNormalizado
    {
        public decimal PesoDisponibleKg { get; set; }
        public string Observacion { get; set; } = string.Empty;
    }

    private sealed class SecadoNormalizado
    {
        public DateOnly FechaRecoleccion { get; set; }
        public decimal PesoFinalKg { get; set; }
        public DateOnly? FechaPesajeFinal { get; set; }
        public bool Completo { get; set; }
        public string? Observacion { get; set; }
    }
}
