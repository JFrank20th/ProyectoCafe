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
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeCreate(request, now, out var data, out var errors))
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
            Estado = EstadoCompraCafe.Registrada,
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

                var motivo = await ObtenerMotivoBloqueoEliminacionAsync(compra, token);
                if (motivo is not null)
                {
                    return OperationResult.Validation(Error(
                        "Compra",
                        MensajeBloqueoEliminacion(motivo.Value)));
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

    public async Task<OperationResult<CompraCafeDetalleDto>> RegistrarSecadoAsync(
        int compraCafeId,
        RegistrarSecadoCompraCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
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

                if (compra.Estado == EstadoCompraCafe.SecadoCompletado)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(CompraCafe.Estado),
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
                        now,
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
                    FechaMovimiento = data.FechaPesajeFinal ?? now.Date,
                    Referencia = $"SECADO-{compra.NumeroCompra}",
                    Observacion = data.Observacion,
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                compra.Estado = data.Completo
                    ? EstadoCompraCafe.SecadoCompletado
                    : EstadoCompraCafe.Registrada;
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
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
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
                        now,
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
                    compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
                    {
                        CompraCafeId = compra.CompraCafeId,
                        SecadoCompraCafeId = secado.SecadoCompraCafeId,
                        TipoMovimiento = TipoMovimientoInventarioCompraCafe.EntradaSecado,
                        PesoKg = data.PesoFinalKg,
                        FechaMovimiento = data.FechaPesajeFinal ?? now.Date,
                        Referencia = $"SECADO-{compra.NumeroCompra}",
                        Observacion = data.Observacion,
                        UsuarioId = usuarioId,
                        CreadoEn = now,
                    });
                }
                else
                {
                    movimiento.PesoKg = data.PesoFinalKg;
                    movimiento.FechaMovimiento = data.FechaPesajeFinal ?? now.Date;
                    movimiento.Observacion = data.Observacion;
                }

                compra.Estado = data.Completo
                    ? EstadoCompraCafe.SecadoCompletado
                    : EstadoCompraCafe.Registrada;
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

    private static bool TryNormalizeCreate(
        CreateCompraCafeRequest request,
        DateTime now,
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

        var fechaCompra = (request.FechaCompra ?? now).Date;
        if (fechaCompra > now.Date)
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
        DateTime now,
        out SecadoNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new SecadoNormalizado();
        errors = new Dictionary<string, string[]>();

        var fechaRecoleccion = request.FechaRecoleccion.Date;
        if (fechaRecoleccion == default)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.FechaRecoleccion),
                "La fecha de recolección es requerida.");
        }
        else if (fechaRecoleccion > now.Date)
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
        data.FechaPesajeFinal = request.Completo ? now.Date : null;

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
            Estado = compra.Estado,
            Observacion = compra.Observacion,
            CreadoEn = compra.CreadoEn,
        };

    private async Task<MotivoBloqueoEliminacionCompraCafe?>
        ObtenerMotivoBloqueoEliminacionAsync(
            CompraCafe compra,
            CancellationToken ct)
    {
        if (compra.Secados.Count > 0 ||
            compra.Estado == EstadoCompraCafe.SecadoCompletado ||
            compra.Eventos.Any(x =>
                x.TipoEvento == TipoEventoCompraCafe.SecadoRegistrado))
        {
            return MotivoBloqueoEliminacionCompraCafe.SecadoRegistrado;
        }

        if (compra.MovimientosInventario.Any(x =>
                x.LoteCafeId.HasValue ||
                x.TipoMovimiento is
                    TipoMovimientoInventarioCompraCafe.ConsumoLote or
                    TipoMovimientoInventarioCompraCafe.ReversaConsumo))
        {
            return MotivoBloqueoEliminacionCompraCafe.ConsumidaPorLotes;
        }

        var entradasCompra = compra.MovimientosInventario.Count(x =>
            x.TipoMovimiento == TipoMovimientoInventarioCompraCafe.EntradaCompra);

        if (compra.MovimientosInventario.Any(x =>
                x.TipoMovimiento !=
                    TipoMovimientoInventarioCompraCafe.EntradaCompra ||
                x.SecadoCompraCafeId.HasValue) ||
            entradasCompra > 1 ||
            (compra.RequiereSecadoAplicado && entradasCompra > 0))
        {
            return MotivoBloqueoEliminacionCompraCafe.MovimientosInventario;
        }

        if (compra.Inventario is
            {
                PesoConsumidoKg: var consumido,
            } &&
            consumido > InventarioCompraCafeReglas.ToleranciaKg)
        {
            return MotivoBloqueoEliminacionCompraCafe.SaldoConsumido;
        }

        if (await _compras.TieneCostosLoteAsync(compra.CompraCafeId, ct))
        {
            return MotivoBloqueoEliminacionCompraCafe.CostosLote;
        }

        return null;
    }

    private static string MensajeBloqueoEliminacion(
        MotivoBloqueoEliminacionCompraCafe motivo) =>
        motivo switch
        {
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
        var motivoBloqueo = await ObtenerMotivoBloqueoEliminacionAsync(compra, ct);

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
            Estado = compra.Estado,
            Observacion = compra.Observacion,
            RegistradoPorUsuarioId = compra.RegistradoPorUsuarioId,
            CreadoEn = compra.CreadoEn,
            ActualizadoEn = compra.ActualizadoEn,
            PuedeEliminarse = motivoBloqueo is null,
            MotivoBloqueoEliminacion = motivoBloqueo,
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
        public DateTime FechaCompra { get; set; }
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

    private sealed class SecadoNormalizado
    {
        public DateTime FechaRecoleccion { get; set; }
        public decimal PesoFinalKg { get; set; }
        public DateTime? FechaPesajeFinal { get; set; }
        public bool Completo { get; set; }
        public string? Observacion { get; set; }
    }
}
