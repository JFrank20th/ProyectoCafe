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
    IIncentivoCompraCafeRepository incentivos,
    ICompraCafeRepository compras,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly ICaficultorRepository _caficultores = caficultores;
    private readonly ITipoCompraCafeRepository _tiposCompra = tiposCompra;
    private readonly IVariedadCafeRepository _variedades = variedades;
    private readonly IIncentivoCompraCafeRepository _incentivos = incentivos;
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
            : OperationResult<CompraCafeDetalleDto>.Success(MapDetalle(compra));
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

        var incentivosSeleccionados = new List<IncentivoCompraCafe>();
        if (data.IncentivoIds.Count > 0)
        {
            var disponibles = await _incentivos.ListAsync(ct);

            foreach (var incentivoId in data.IncentivoIds)
            {
                var incentivo = disponibles.FirstOrDefault(
                    x => x.IncentivoCompraCafeId == incentivoId);

                if (incentivo is null || incentivo.Estado != EstadoCatalogoCafe.Activo)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(CreateCompraCafeRequest.IncentivoIds),
                        "Uno de los incentivos no existe o no está activo."));
                }

                incentivosSeleccionados.Add(incentivo);
            }
        }

        var valorBase = CompraCafeReglas.CalcularValorBase(
            data.PesoInicialKg,
            data.PrecioCarga,
            tipoCompra.PorcentajePrecioCarga,
            tipoCompra.ValorAdicionalPorKg);

        var incentivosAplicados = new List<CompraCafeIncentivo>();
        decimal valorIncentivos = 0m;

        foreach (var incentivo in incentivosSeleccionados)
        {
            var monto = CompraCafeReglas.CalcularMontoIncentivo(
                incentivo.Modalidad,
                incentivo.Valor,
                data.PesoInicialKg,
                valorBase);

            valorIncentivos += monto;

            incentivosAplicados.Add(new CompraCafeIncentivo
            {
                IncentivoCompraCafeId = incentivo.IncentivoCompraCafeId,
                CodigoAplicado = incentivo.Codigo,
                NombreAplicado = incentivo.Nombre,
                ModalidadAplicada = incentivo.Modalidad,
                ValorAplicado = incentivo.Valor,
                MontoCalculado = monto,
            });
        }

        valorIncentivos = CompraCafeReglas.RedondearMoneda(valorIncentivos);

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
            ValorAdicionalPorKgAplicado = tipoCompra.ValorAdicionalPorKg,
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

                return OperationResult<CompraCafeDetalleDto>.Success(MapDetalle(compra));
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

                var pesoEntradaActual = compra.Secados.Sum(x => x.PesoEntradaKg);
                var pendiente = compra.PesoInicialKg - pesoEntradaActual;

                if (pendiente <= InventarioCompraCafeReglas.ToleranciaKg)
                {
                    return OperationResult<CompraCafeDetalleDto>.Validation(Error(
                        nameof(RegistrarSecadoCompraCafeRequest.PesoEntradaKg),
                        "No hay café pendiente de secado en esta compra."));
                }

                if (!TryNormalizeSecado(
                        request,
                        pendiente,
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
                    data.PesoEntradaKg,
                    data.PesoFinalKg);

                var secado = new SecadoCompraCafe
                {
                    CompraCafeId = compra.CompraCafeId,
                    FechaRecoleccion = data.FechaRecoleccion,
                    PesoEntradaKg = data.PesoEntradaKg,
                    PesoFinalKg = data.PesoFinalKg,
                    FechaPesajeFinal = data.FechaPesajeFinal,
                    ReduccionKg = reduccion.ReduccionKg,
                    ReduccionPorcentaje = reduccion.ReduccionPorcentaje,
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
                    FechaMovimiento = data.FechaPesajeFinal,
                    Referencia = $"SECADO-{compra.NumeroCompra}-{compra.Secados.Count}",
                    Observacion = data.Observacion,
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                var pendienteNuevo =
                    compra.PesoInicialKg - (pesoEntradaActual + data.PesoEntradaKg);

                compra.Estado = pendienteNuevo <= InventarioCompraCafeReglas.ToleranciaKg
                    ? EstadoCompraCafe.SecadoCompletado
                    : EstadoCompraCafe.Registrada;
                compra.ActualizadoEn = now;
                compra.Eventos.Add(new CompraCafeEvento
                {
                    TipoEvento = TipoEventoCompraCafe.SecadoRegistrado,
                    FechaEvento = now,
                    Descripcion = "Etapa de secado registrada.",
                    UsuarioId = usuarioId,
                    CreadoEn = now,
                });

                await _unitOfWork.SaveChangesAsync(token);

                return OperationResult<CompraCafeDetalleDto>.Success(MapDetalle(compra));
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

        var incentivoIds = request.IncentivoIds ?? [];
        if (incentivoIds.Any(x => x <= 0))
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.IncentivoIds),
                "Uno de los incentivos seleccionados no es válido.");
        }
        else if (incentivoIds.Distinct().Count() != incentivoIds.Count)
        {
            AddError(
                errors,
                nameof(CreateCompraCafeRequest.IncentivoIds),
                "No se puede repetir un incentivo en la misma compra.");
        }
        else
        {
            data.IncentivoIds = incentivoIds;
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
        decimal pesoPendienteKg,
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

        if (request.PesoEntradaKg <= 0)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.PesoEntradaKg),
                "El peso de entrada debe ser mayor que cero.");
        }
        else if (CompraCafeReglas.RedondearPeso(request.PesoEntradaKg) !=
                 request.PesoEntradaKg)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.PesoEntradaKg),
                "El peso de entrada no puede tener más de 3 decimales.");
        }
        else if (request.PesoEntradaKg >
                 pesoPendienteKg + InventarioCompraCafeReglas.ToleranciaKg)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.PesoEntradaKg),
                "El peso de entrada no puede superar el pendiente de secado.");
        }
        else
        {
            data.PesoEntradaKg = request.PesoEntradaKg;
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
        else if (request.PesoFinalKg > request.PesoEntradaKg)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.PesoFinalKg),
                "El peso final no puede superar el peso de entrada.");
        }
        else
        {
            data.PesoFinalKg = request.PesoFinalKg;
        }

        var fechaPesaje = (request.FechaPesajeFinal ?? now).Date;
        if (request.FechaPesajeFinal is not null &&
            request.FechaPesajeFinal.Value == default)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.FechaPesajeFinal),
                "La fecha de pesaje final no es válida.");
        }
        else if (fechaRecoleccion != default && fechaPesaje < fechaRecoleccion)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.FechaPesajeFinal),
                "La fecha de pesaje final no puede ser anterior a la recolección.");
        }
        else if (fechaPesaje > now.Date)
        {
            AddError(
                errors,
                nameof(RegistrarSecadoCompraCafeRequest.FechaPesajeFinal),
                "La fecha de pesaje final no puede ser futura.");
        }
        else
        {
            data.FechaPesajeFinal = fechaPesaje;
        }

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
            PrecioCargaAplicado = compra.PrecioCargaAplicado,
            PesoCargaKgAplicado = compra.PesoCargaKgAplicado,
            PorcentajePrecioCargaAplicado = compra.PorcentajePrecioCargaAplicado,
            ValorAdicionalPorKgAplicado = compra.ValorAdicionalPorKgAplicado,
            ValorBase = compra.ValorBase,
            ValorIncentivos = compra.ValorIncentivos,
            TotalPagar = compra.TotalPagar,
            Estado = compra.Estado,
            Observacion = compra.Observacion,
            CreadoEn = compra.CreadoEn,
        };

    private static CompraCafeDetalleDto MapDetalle(CompraCafe compra) =>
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
            PrecioCargaAplicado = compra.PrecioCargaAplicado,
            PesoCargaKgAplicado = compra.PesoCargaKgAplicado,
            PorcentajePrecioCargaAplicado = compra.PorcentajePrecioCargaAplicado,
            ValorAdicionalPorKgAplicado = compra.ValorAdicionalPorKgAplicado,
            ValorBase = compra.ValorBase,
            ValorIncentivos = compra.ValorIncentivos,
            TotalPagar = compra.TotalPagar,
            Estado = compra.Estado,
            Observacion = compra.Observacion,
            RegistradoPorUsuarioId = compra.RegistradoPorUsuarioId,
            CreadoEn = compra.CreadoEn,
            ActualizadoEn = compra.ActualizadoEn,
            Incentivos = compra.Incentivos
                .OrderBy(x => x.CompraCafeIncentivoId)
                .Select(x => new CompraCafeIncentivoDto
                {
                    CompraCafeIncentivoId = x.CompraCafeIncentivoId,
                    IncentivoCompraCafeId = x.IncentivoCompraCafeId,
                    CodigoAplicado = x.CodigoAplicado,
                    NombreAplicado = x.NombreAplicado,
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
        public List<int> IncentivoIds { get; set; } = new();
        public string? Observacion { get; set; }
    }

    private sealed class SecadoNormalizado
    {
        public DateTime FechaRecoleccion { get; set; }
        public decimal PesoEntradaKg { get; set; }
        public decimal PesoFinalKg { get; set; }
        public DateTime FechaPesajeFinal { get; set; }
        public string? Observacion { get; set; }
    }
}
