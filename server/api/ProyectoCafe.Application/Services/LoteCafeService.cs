using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Inventario;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Casos de uso de lotes, existencias y movimientos de café terminado. Las
/// reglas de saldo se ejecutan dentro de una transacción y las escrituras se
/// delegan a Infrastructure.
/// </summary>
public sealed class LoteCafeService(
    ILoteCafeRepository lotes,
    ICatalogoCafeRepository catalogos,
    IVariedadCafeRepository variedades,
    ITipoCompraCafeRepository tiposCompra,
    IInventarioCompraCafeRepository inventarios,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    CostoLoteService costos)
{
    private readonly ILoteCafeRepository _lotes = lotes;
    private readonly ICatalogoCafeRepository _catalogos = catalogos;
    private readonly IVariedadCafeRepository _variedades = variedades;
    private readonly ITipoCompraCafeRepository _tiposCompra = tiposCompra;
    private readonly IInventarioCompraCafeRepository _inventarios = inventarios;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly CostoLoteService _costos = costos;

    public async Task<OperationResult<int>> CreateLoteAsync(
        CreateLoteCafeRequest request,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        if (!TryNormalizeLote(
                request,
                BusinessTime.GetToday(_timeProvider),
                out var data,
                out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        var catalogErrors = new Dictionary<string, string[]>();
        await ValidateLoteCatalogosAsync(data, catalogErrors, ct);
        if (catalogErrors.Count > 0)
        {
            return OperationResult<int>.Validation(catalogErrors);
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(
                token => CreateLoteInTransactionAsync(data, now, token),
                ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    private async Task<OperationResult<int>> CreateLoteInTransactionAsync(
        LoteNormalizado data,
        DateTime now,
        CancellationToken ct)
    {
        // Bloquea en orden ascendente todas las compras consumidas para
        // serializar el consumo con ediciones, ajustes y eliminación de compras.
        await LockComprasAsync(
            data.Consumos.Select(x => x.CompraCafeId),
            ct);

        if (await _lotes.CodigoExistsAsync(data.CodigoLote, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(CreateLoteCafeRequest.CodigoLote),
                "Ya existe un lote con ese código."));
        }

        var errors = new Dictionary<string, string[]>();
        var comprasConsumidas = new List<(
            ConsumoNormalizado Consumo,
            InventarioCompraCafe Inventario)>();
        var materiaPrimaInsuficiente = false;

        foreach (var consumo in data.Consumos)
        {
            var inventario = await _inventarios.FindByCompraIdAsync(
                consumo.CompraCafeId,
                ct);

            if (inventario?.CompraCafe is null)
            {
                materiaPrimaInsuficiente = true;
                AddError(
                    errors,
                    nameof(CreateLoteCafeRequest.Consumos),
                    $"La compra {consumo.CompraCafeId} no existe o no tiene inventario de materia prima.");
                continue;
            }

            if (inventario.PesoDisponibleKg <=
                InventarioCompraCafeReglas.ToleranciaKg)
            {
                materiaPrimaInsuficiente = true;
                AddError(
                    errors,
                    nameof(CreateLoteCafeRequest.Consumos),
                    $"La compra {inventario.CompraCafe.NumeroCompra} no tiene saldo disponible.");
                continue;
            }

            if (consumo.PesoKg > inventario.PesoDisponibleKg)
            {
                materiaPrimaInsuficiente = true;
                AddError(
                    errors,
                    nameof(CreateLoteCafeRequest.Consumos),
                    $"El consumo de la compra {inventario.CompraCafe.NumeroCompra} supera el saldo disponible de {CompraCafeReglas.RedondearPeso(inventario.PesoDisponibleKg)} kg.");
                continue;
            }

            comprasConsumidas.Add((consumo, inventario));
        }

        if (errors.Count > 0)
        {
            if (materiaPrimaInsuficiente)
            {
                // Mensaje general que el cliente muestra como causa principal del
                // bloqueo, además del detalle por compra.
                const string key = nameof(CreateLoteCafeRequest.Consumos);
                const string mensaje =
                    "No hay materia prima suficiente para realizar la producción.";
                errors[key] = errors.TryGetValue(key, out var detalle)
                    ? [mensaje, .. detalle]
                    : [mensaje];
            }

            return OperationResult<int>.Validation(errors);
        }

        var variedades = comprasConsumidas
            .Select(x => x.Inventario.CompraCafe!.VariedadCafeId)
            .Distinct()
            .ToArray();
        var tiposCompra = comprasConsumidas
            .Select(x => x.Inventario.CompraCafe!.TipoCompraCafeId)
            .Distinct()
            .ToArray();
        var esMezcla = variedades.Length > 1 || tiposCompra.Length > 1;

        var pesoMateriaPrima = CompraCafeReglas.RedondearPeso(
            comprasConsumidas.Sum(x => x.Consumo.PesoKg));
        var pesoProducido = CompraCafeReglas.RedondearPeso(
            data.Ingresos.Sum(x => CalcularPesoNetoKg(
                x.CantidadPaquetes,
                x.PesoUnitarioGramos)));

        var lote = new LoteCafeTerminado
        {
            CodigoLote = data.CodigoLote,
            FechaProduccion = data.FechaProduccion,
            FechaEnvasado = data.FechaEnvasado,
            FechaVencimiento = data.FechaVencimiento,
            Observacion = data.Observacion,
            VariedadCafeId = esMezcla ? null : variedades[0],
            TipoTuesteCafeId = data.TipoTuesteCafeId,
            TipoCompraCafeId = esMezcla ? null : tiposCompra[0],
            EsMezcla = esMezcla,
            PesoMateriaPrimaKg = pesoMateriaPrima,
            PesoProducidoKg = pesoProducido,
            Estado = EstadoLoteCafe.Activo,
            CreadoEn = now,
        };

        await _lotes.AddLoteAsync(lote, ct);

        foreach (var (consumo, inventario) in comprasConsumidas)
        {
            var compra = inventario.CompraCafe!;

            inventario.PesoDisponibleKg = CompraCafeReglas.RedondearPeso(
                inventario.PesoDisponibleKg - consumo.PesoKg);
            inventario.PesoConsumidoKg = CompraCafeReglas.RedondearPeso(
                inventario.PesoConsumidoKg + consumo.PesoKg);
            inventario.ActualizadoEn = now;
            compra.ActualizadoEn = now;

            compra.MovimientosInventario.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = compra.CompraCafeId,
                LoteCafe = lote,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
                PesoKg = consumo.PesoKg,
                FechaMovimiento = now,
                Referencia = $"LOTE-{data.CodigoLote}",
                Observacion = "Consumo de materia prima al crear el lote.",
                CreadoEn = now,
            });
        }

        foreach (var ingreso in data.Ingresos)
        {
            var existencia = new LoteCafeExistencia
            {
                LoteCafe = lote,
                PresentacionCafeId = ingreso.PresentacionCafeId,
                TipoCafeId = ingreso.TipoCafeId,
                CantidadPaquetes = ingreso.CantidadPaquetes,
                PesoUnitarioGramos = ingreso.PesoUnitarioGramos,
                CreadoEn = now,
            };

            await _lotes.AddExistenciaAsync(existencia, ct);
            await _lotes.AddMovimientoAsync(new MovimientoLoteCafe
            {
                LoteCafeExistencia = existencia,
                TipoMovimiento = TipoMovimientoLoteCafe.Ingreso,
                OrigenMovimiento = OrigenMovimientoLoteCafe.ProduccionInicial,
                CantidadPaquetes = ingreso.CantidadPaquetes,
                PesoNetoKg = CalcularPesoNetoKg(
                    ingreso.CantidadPaquetes,
                    ingreso.PesoUnitarioGramos),
                FechaMovimiento = now,
                Observacion = "Producción inicial del lote.",
                CreadoEn = now,
            }, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);

        // El lote y sus consumos ya tienen Id. El costeo inicial se genera en la
        // misma transacción para que no exista un lote visible sin su ledger.
        await _costos.GenerarCostosInicialesAsync(lote.LoteCafeId, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult<int>.Success(lote.LoteCafeId);
    }

    public async Task<IReadOnlyList<LoteCafeResumenDto>> GetLotesAsync(CancellationToken ct)
    {
        var rows = await _lotes.ListLotesAsync(ct);
        var variedades = await _variedades.ListAsync(ct);
        var tiposTueste = await _catalogos.ListTiposTuesteAsync(ct);
        var tiposCompra = await _tiposCompra.ListAsync(ct);
        var loteIds = rows.Select(x => x.LoteCafeId).ToArray();
        var consumos = await _lotes.ListConsumosAsync(loteIds, ct);
        var produccionInicial = await _lotes.ListProduccionInicialAsync(loteIds, ct);

        var paquetesProduccionPorLote = produccionInicial
            .GroupBy(x => x.LoteCafeId)
            .ToDictionary(
                x => x.Key,
                x => x
                    .GroupBy(p => p.PresentacionCafeId)
                    .Select(g =>
                    {
                        var first = g.First();
                        return new PaqueteProduccionInicialCafeDto
                        {
                            PresentacionCafeId = g.Key,
                            PresentacionNombre = first.PresentacionNombre,
                            PesoUnitarioGramos = first.PesoUnitarioGramos,
                            CantidadPaquetes = g.Sum(p => p.CantidadPaquetes),
                        };
                    })
                    .OrderBy(p => p.PesoUnitarioGramos)
                    .ThenBy(p => p.PresentacionNombre, StringComparer.OrdinalIgnoreCase)
                    .ToList());

        var variedadNames = variedades.ToDictionary(x => x.VariedadCafeId, x => x.Nombre);
        var tipoTuesteNames = tiposTueste.ToDictionary(x => x.TipoTuesteCafeId, x => x.Nombre);
        var tipoCompraNames = tiposCompra.ToDictionary(x => x.TipoCompraCafeId, x => x.Nombre);
        var consumosPorLote = consumos
            .GroupBy(x => x.LoteCafeId)
            .ToDictionary(x => x.Key, x => (IReadOnlyList<LoteCafeConsumoRow>)x.ToArray());
        var parametros = await _costos.GetParametrosCosteoAsync(ct);
        var lotesConVentasActivas = await _lotes.ListLoteIdsConVentasActivasAsync(
            loteIds,
            ct);
        var lotesConMovimientosBloqueantes =
            await _lotes.ListLoteIdsConMovimientosBloqueantesAsync(loteIds, ct);

        var result = new List<LoteCafeResumenDto>(rows.Count);
        foreach (var row in rows)
        {
            var consumosLote = consumosPorLote.GetValueOrDefault(row.LoteCafeId) ?? [];
            var elegibilidad = LoteCafeElegibilidadEvaluador.Evaluar(
                new LoteCafeElegibilidadContexto(
                    row.Estado,
                    row.FechaProduccion,
                    EsTrazabilidadCompleta(row.PesoMateriaPrimaKg, consumosLote),
                    lotesConVentasActivas.Contains(row.LoteCafeId),
                    lotesConMovimientosBloqueantes.Contains(row.LoteCafeId),
                    parametros));

            result.Add(MapResumen(
                row,
                variedadNames,
                tipoTuesteNames,
                tipoCompraNames,
                consumosLote,
                paquetesProduccionPorLote.GetValueOrDefault(row.LoteCafeId) ?? [],
                elegibilidad));
        }

        return result;
    }

    public async Task<OperationResult<LoteCafeDetalleDto>> GetLoteAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var lote = await _lotes.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<LoteCafeDetalleDto>.NotFound();
        }

        var existencias = await _lotes.ListExistenciasAsync(loteCafeId, ct);
        var consumos = await _lotes.ListConsumosAsync([loteCafeId], ct);
        var trazabilidadCompleta = EsTrazabilidadCompleta(
            lote.PesoMateriaPrimaKg,
            consumos);
        var elegibilidad = LoteCafeElegibilidadEvaluador.Evaluar(
            new LoteCafeElegibilidadContexto(
                lote.Estado,
                lote.FechaProduccion,
                trazabilidadCompleta,
                await _lotes.TieneVentasActivasAsync(loteCafeId, ct),
                await _lotes.TieneMovimientosBloqueantesAsync(loteCafeId, ct),
                await _costos.GetParametrosCosteoAsync(ct)));

        var variedad = lote.VariedadCafeId.HasValue
            ? await _variedades.FindAsync(lote.VariedadCafeId.Value, ct)
            : null;
        var tipoTueste = lote.TipoTuesteCafeId.HasValue
            ? await _catalogos.FindTipoTuesteAsync(lote.TipoTuesteCafeId.Value, ct)
            : null;
        var tipoCompra = lote.TipoCompraCafeId.HasValue
            ? await _tiposCompra.FindAsync(lote.TipoCompraCafeId.Value, ct)
            : null;

        var variedades = DeriveVariedades(
            consumos,
            lote.VariedadCafeId,
            variedad?.Nombre);
        var tipos = DeriveTiposCompra(
            consumos,
            lote.TipoCompraCafeId,
            tipoCompra?.Nombre);

        return OperationResult<LoteCafeDetalleDto>.Success(new LoteCafeDetalleDto
        {
            LoteCafeId = lote.LoteCafeId,
            CodigoLote = lote.CodigoLote,
            FechaProduccion = lote.FechaProduccion,
            FechaEnvasado = lote.FechaEnvasado,
            FechaVencimiento = lote.FechaVencimiento,
            Estado = lote.Estado,
            Observacion = lote.Observacion,
            CreadoEn = lote.CreadoEn,
            ActualizadoEn = lote.ActualizadoEn,
            VariedadCafeId = lote.VariedadCafeId,
            VariedadCafeNombre = variedad?.Nombre,
            TipoTuesteCafeId = lote.TipoTuesteCafeId,
            TipoTuesteCafeNombre = tipoTueste?.Nombre,
            TipoCompraCafeId = lote.TipoCompraCafeId,
            TipoCompraCafeNombre = tipoCompra?.Nombre,
            EsMezcla = lote.EsMezcla,
            PesoMateriaPrimaKg = lote.PesoMateriaPrimaKg,
            PesoProducidoKg = lote.PesoProducidoKg,
            RendimientoPorcentaje = CalcularRendimiento(
                lote.PesoMateriaPrimaKg,
                lote.PesoProducidoKg),
            TrazabilidadCompleta = trazabilidadCompleta,
            TrazabilidadRegularizadaEn = lote.TrazabilidadRegularizadaEn,
            RegularizadoPorUsuarioId = lote.RegularizadoPorUsuarioId,
            PuedeEliminarse = elegibilidad.PuedeEliminarse,
            PuedeEditarMateriaPrima = elegibilidad.PuedeEditarMateriaPrima,
            PuedeEditarLote = elegibilidad.PuedeEditarLote,
            MotivosNoEditarMateriaPrima =
                elegibilidad.MotivosNoEditarMateriaPrima.ToList(),
            MotivosNoEditarLote = elegibilidad.MotivosNoEditarLote.ToList(),
            MotivosNoEliminarLote = elegibilidad.MotivosNoEliminarLote.ToList(),
            Variedades = variedades,
            TiposCompra = tipos,
            Consumos = consumos.Select(MapConsumo).ToList(),
            TotalPaquetes = existencias.Sum(x => x.CantidadPaquetes),
            TotalPesoNetoKg = Redondear(existencias.Sum(
                x => CalcularPesoNetoKg(x.CantidadPaquetes, x.PesoUnitarioGramos))),
        });
    }

    public async Task<OperationResult<IReadOnlyList<ExistenciaCafeDto>>> GetExistenciasAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        if (await _lotes.FindLoteAsync(loteCafeId, ct) is null)
        {
            return OperationResult<IReadOnlyList<ExistenciaCafeDto>>.NotFound();
        }

        var existencias = await _lotes.ListExistenciasAsync(loteCafeId, ct);
        return OperationResult<IReadOnlyList<ExistenciaCafeDto>>.Success(
            existencias.Select(MapExistencia).ToArray());
    }

    public async Task<IReadOnlyList<ExistenciaCafeDto>> GetAllExistenciasAsync(
        CancellationToken ct)
    {
        var existencias = await _lotes.ListAllExistenciasAsync(ct);
        return existencias.Select(MapExistencia).ToArray();
    }

    public async Task<OperationResult<IReadOnlyList<MovimientoCafeDto>>> GetMovimientosAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        if (await _lotes.FindLoteAsync(loteCafeId, ct) is null)
        {
            return OperationResult<IReadOnlyList<MovimientoCafeDto>>.NotFound();
        }

        var movimientos = await _lotes.ListMovimientosAsync(loteCafeId, ct);
        return OperationResult<IReadOnlyList<MovimientoCafeDto>>.Success(
            movimientos.Select(MapMovimiento).ToArray());
    }

    public async Task<IReadOnlyList<MovimientoCafeDto>> GetMovimientosByReferenciaAsync(
        string referencia,
        CancellationToken ct)
    {
        var normalized = (referencia ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            return [];
        }

        var movimientos = await _lotes.ListMovimientosRowsByReferenciaAsync(
            normalized,
            ct);

        return movimientos.Select(MapMovimiento).ToArray();
    }

    public async Task<OperationResult<MovimientoCafeDto>> RegisterMovementAsync(
        int loteCafeId,
        RegistrarMovimientoRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        if (!TryNormalizeMovement(request, now, out var data, out var errors))
        {
            return OperationResult<MovimientoCafeDto>.Validation(errors);
        }

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(
                token => RegisterMovementInTransactionAsync(loteCafeId, data, usuarioId, token),
                ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<MovimientoCafeDto>.Conflict();
        }
    }

    private async Task<OperationResult<MovimientoCafeDto>> RegisterMovementInTransactionAsync(
        int loteCafeId,
        MovimientoNormalizado data,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);
        var errors = new Dictionary<string, string[]>();

        var lote = await _lotes.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<MovimientoCafeDto>.NotFound();
        }

        var consumos = await _lotes.ListConsumosAsync([loteCafeId], ct);
        if (!EsTrazabilidadCompleta(lote.PesoMateriaPrimaKg, consumos))
        {
            AddError(
                errors,
                "Trazabilidad",
                "El lote no tiene trazabilidad de materia prima. Regulice su trazabilidad antes de registrar movimientos.");
        }

        if (lote.Estado == EstadoLoteCafe.Bloqueado)
        {
            AddError(errors, "Estado", "El lote está bloqueado y no admite movimientos.");
        }

        if (BusinessTime.ToBusinessDate(data.FechaMovimiento) < lote.FechaProduccion)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.FechaMovimiento),
                "La fecha del movimiento no puede ser anterior a la fecha de tueste del lote.");
        }

        var presentacion = await _catalogos.FindPresentacionAsync(data.PresentacionCafeId, ct);
        if (presentacion is null)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.PresentacionCafeId),
                "La presentación no existe.");
        }
        else if (presentacion.Estado != EstadoCatalogoCafe.Activo)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.PresentacionCafeId),
                "La presentación está inactiva y no admite movimientos.");
        }

        var tipoCafe = await _catalogos.FindTipoCafeAsync(data.TipoCafeId, ct);
        if (tipoCafe is null)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.TipoCafeId),
                "El tipo de café no existe.");
        }
        else if (tipoCafe.Estado != EstadoCatalogoCafe.Activo)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.TipoCafeId),
                "El tipo de café está inactivo y no admite movimientos.");
        }

        if (errors.Count > 0 || presentacion is null || tipoCafe is null)
        {
            return OperationResult<MovimientoCafeDto>.Validation(errors);
        }

        var existencia = await _lotes.FindExistenciaAsync(
            loteCafeId,
            data.PresentacionCafeId,
            data.TipoCafeId,
            ct);

        var esEntrada = data.TipoMovimiento is
            TipoMovimientoLoteCafe.Ingreso or TipoMovimientoLoteCafe.AjustePositivo;

        if (esEntrada)
        {
            if (existencia is null)
            {
                existencia = new LoteCafeExistencia
                {
                    LoteCafeId = loteCafeId,
                    PresentacionCafeId = data.PresentacionCafeId,
                    TipoCafeId = data.TipoCafeId,
                    CantidadPaquetes = data.CantidadPaquetes,
                    PesoUnitarioGramos = presentacion.PesoUnitarioGramos,
                    CreadoEn = now,
                };
                await _lotes.AddExistenciaAsync(existencia, ct);
            }
            else
            {
                if (existencia.PesoUnitarioGramos != presentacion.PesoUnitarioGramos)
                {
                    return OperationResult<MovimientoCafeDto>.Validation(Error(
                        nameof(RegistrarMovimientoRequest.PresentacionCafeId),
                        "El peso de la presentación cambió. No se puede mezclar con existencias históricas del mismo SKU."));
                }

                var nuevaCantidad = (long)existencia.CantidadPaquetes + data.CantidadPaquetes;
                if (nuevaCantidad > int.MaxValue)
                {
                    return OperationResult<MovimientoCafeDto>.Validation(Error(
                        nameof(RegistrarMovimientoRequest.CantidadPaquetes),
                        "La cantidad resultante excede el máximo permitido."));
                }

                existencia.CantidadPaquetes = (int)nuevaCantidad;
                existencia.ActualizadoEn = now;
            }
        }
        else
        {
            if (existencia is null || existencia.CantidadPaquetes < data.CantidadPaquetes)
            {
                return OperationResult<MovimientoCafeDto>.Validation(Error(
                    nameof(RegistrarMovimientoRequest.CantidadPaquetes),
                    "No hay paquetes suficientes para registrar la salida o el ajuste negativo."));
            }

            existencia.CantidadPaquetes -= data.CantidadPaquetes;
            existencia.ActualizadoEn = now;
        }

        var movimiento = new MovimientoLoteCafe
        {
            LoteCafeExistencia = existencia,
            TipoMovimiento = data.TipoMovimiento,
            OrigenMovimiento = data.TipoMovimiento is
                TipoMovimientoLoteCafe.AjustePositivo or
                TipoMovimientoLoteCafe.AjusteNegativo
                ? OrigenMovimientoLoteCafe.Ajuste
                : OrigenMovimientoLoteCafe.Otro,
            CantidadPaquetes = data.CantidadPaquetes,
            PesoNetoKg = CalcularPesoNetoKg(data.CantidadPaquetes, presentacion.PesoUnitarioGramos),
            FechaMovimiento = data.FechaMovimiento,
            Referencia = data.Referencia,
            Observacion = data.Observacion,
            UsuarioId = usuarioId,
            CreadoEn = now,
        };

        await _lotes.AddMovimientoAsync(movimiento, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var totalPaquetes = await _lotes.GetTotalPaquetesAsync(loteCafeId, ct);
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

        // Se actualiza el lote en cada movimiento para que su RowVersion participe
        // en el control de concurrencia y dos movimientos simultáneos del mismo
        // lote no puedan dejar el estado Agotado/Activo inconsistente.
        lote.ActualizadoEn = now;
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult<MovimientoCafeDto>.Success(
            MapMovimiento(movimiento, loteCafeId, presentacion, tipoCafe));
    }

    /// <summary>
    /// Completa la trazabilidad de un lote histórico. Descuenta saldo actual de
    /// las compras seleccionadas y deja auditoría de la regularización.
    /// </summary>
    public async Task<OperationResult<LoteCafeDetalleDto>> RegularizarTrazabilidadAsync(
        int loteCafeId,
        RegularizarTrazabilidadLoteCafeRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        if (!TryNormalizeConsumos(request.Consumos, out var consumos, out var errors))
        {
            return OperationResult<LoteCafeDetalleDto>.Validation(errors);
        }

        try
        {
            var result = await _unitOfWork.ExecuteInTransactionAsync(
                token => RegularizarTrazabilidadInTransactionAsync(
                    loteCafeId,
                    consumos,
                    usuarioId,
                    now,
                    token),
                ct);

            if (!result.IsSuccess)
            {
                return MapFailure<LoteCafeDetalleDto>(result);
            }

            return await GetLoteAsync(result.Value, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<LoteCafeDetalleDto>.Conflict();
        }
    }

    private async Task<OperationResult<int>> RegularizarTrazabilidadInTransactionAsync(
        int loteCafeId,
        IReadOnlyList<ConsumoNormalizado> consumos,
        int? usuarioId,
        DateTime now,
        CancellationToken ct)
    {
        // Mismo orden de bloqueos que el alta y la eliminación de lotes:
        // compras ascendentes primero y luego el lote.
        await LockComprasAsync(
            consumos.Select(x => x.CompraCafeId),
            ct);
        await _lotes.LockLoteAsync(loteCafeId, ct);

        var lote = await _lotes.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<int>.NotFound();
        }

        var consumosExistentes = await _lotes.ListConsumosAsync([loteCafeId], ct);
        if (EsTrazabilidadCompleta(lote.PesoMateriaPrimaKg, consumosExistentes))
        {
            return OperationResult<int>.Validation(Error(
                nameof(RegularizarTrazabilidadLoteCafeRequest.Consumos),
                "El lote ya tiene trazabilidad completa y no requiere regularización."));
        }

        var errors = new Dictionary<string, string[]>();
        var compras = new List<(
            ConsumoNormalizado Consumo,
            InventarioCompraCafe Inventario)>();

        foreach (var consumo in consumos)
        {
            var inventario = await _inventarios.FindByCompraIdAsync(
                consumo.CompraCafeId,
                ct);

            if (inventario?.CompraCafe is null)
            {
                AddError(
                    errors,
                    nameof(RegularizarTrazabilidadLoteCafeRequest.Consumos),
                    $"La compra {consumo.CompraCafeId} no existe o no tiene inventario de materia prima.");
                continue;
            }

            if (inventario.PesoDisponibleKg <=
                InventarioCompraCafeReglas.ToleranciaKg)
            {
                AddError(
                    errors,
                    nameof(RegularizarTrazabilidadLoteCafeRequest.Consumos),
                    $"La compra {inventario.CompraCafe.NumeroCompra} no tiene saldo disponible para regularizar.");
                continue;
            }

            if (consumo.PesoKg > inventario.PesoDisponibleKg)
            {
                AddError(
                    errors,
                    nameof(RegularizarTrazabilidadLoteCafeRequest.Consumos),
                    $"El consumo de la compra {inventario.CompraCafe.NumeroCompra} supera el saldo disponible de {CompraCafeReglas.RedondearPeso(inventario.PesoDisponibleKg)} kg.");
                continue;
            }

            compras.Add((consumo, inventario));
        }

        if (errors.Count > 0)
        {
            return OperationResult<int>.Validation(errors);
        }

        var variedades = compras
            .Select(x => x.Inventario.CompraCafe!.VariedadCafeId)
            .Distinct()
            .ToArray();
        var tiposCompra = compras
            .Select(x => x.Inventario.CompraCafe!.TipoCompraCafeId)
            .Distinct()
            .ToArray();
        var esMezcla = variedades.Length > 1 || tiposCompra.Length > 1;

        var pesoMateriaPrima = CompraCafeReglas.RedondearPeso(
            compras.Sum(x => x.Consumo.PesoKg));

        foreach (var (consumo, inventario) in compras)
        {
            var compra = inventario.CompraCafe!;

            inventario.PesoDisponibleKg = CompraCafeReglas.RedondearPeso(
                inventario.PesoDisponibleKg - consumo.PesoKg);
            inventario.PesoConsumidoKg = CompraCafeReglas.RedondearPeso(
                inventario.PesoConsumidoKg + consumo.PesoKg);
            inventario.ActualizadoEn = now;
            compra.ActualizadoEn = now;

            await _inventarios.AddMovimientoAsync(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = compra.CompraCafeId,
                LoteCafeId = loteCafeId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
                PesoKg = consumo.PesoKg,
                FechaMovimiento = BusinessTime.ToUtcStartOfBusinessDay(lote.FechaProduccion),
                Referencia = $"REGULARIZACION-LOTE-{lote.CodigoLote}",
                Observacion = "Regularización de trazabilidad del lote histórico.",
                UsuarioId = usuarioId,
                CreadoEn = now,
            }, ct);
        }

        var pesoProducido = lote.PesoProducidoKg ??
            CompraCafeReglas.RedondearPeso(
                await _lotes.SumarPesoProduccionInicialAsync(loteCafeId, ct));

        lote.PesoMateriaPrimaKg = pesoMateriaPrima;
        lote.PesoProducidoKg = pesoProducido;
        lote.EsMezcla = esMezcla;
        lote.VariedadCafeId = esMezcla ? null : variedades[0];
        lote.TipoCompraCafeId = esMezcla ? null : tiposCompra[0];
        lote.TrazabilidadRegularizadaEn = now;
        lote.RegularizadoPorUsuarioId = usuarioId;
        lote.ActualizadoEn = now;

        await _unitOfWork.SaveChangesAsync(ct);

        // Genera únicamente los costos que falten. El servicio omite los lotes
        // históricos anteriores a FechaInicioCosteo.
        await _costos.GenerarCostosInicialesAsync(lote.LoteCafeId, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult<int>.Success(lote.LoteCafeId);
    }

    /// <summary>
    /// Edita los consumos de materia prima de un lote ya creado sin ventas
    /// activas ni movimientos bloqueantes. Versiona el ledger (marca los consumos
    /// anteriores como no vigentes y registra reversas y consumos nuevos), ajusta
    /// el inventario por deltas, guarda la auditoría y resincroniza el costo de
    /// materia prima dentro de la misma transacción.
    /// </summary>
    public async Task<OperationResult<LoteCafeDetalleDto>> ActualizarConsumosAsync(
        int loteCafeId,
        ActualizarConsumosLoteRequest request,
        int usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        if (!TryNormalizeActualizacionConsumos(
                request,
                out var consumos,
                out var observacion,
                out var validationErrors))
        {
            return OperationResult<LoteCafeDetalleDto>.Validation(validationErrors);
        }

        try
        {
            var result = await _unitOfWork.ExecuteInTransactionAsync(
                token => ActualizarConsumosInTransactionAsync(
                    loteCafeId,
                    consumos,
                    observacion,
                    usuarioId,
                    now,
                    token),
                ct);

            if (!result.IsSuccess)
            {
                return MapFailure<LoteCafeDetalleDto>(result);
            }

            return await GetLoteAsync(result.Value, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<LoteCafeDetalleDto>.Conflict();
        }
    }

    private async Task<OperationResult<int>> ActualizarConsumosInTransactionAsync(
        int loteCafeId,
        IReadOnlyList<ConsumoNormalizado> consumos,
        string observacion,
        int usuarioId,
        DateTime now,
        CancellationToken ct)
    {
        // Bloqueo en el mismo orden que el alta, regularización y eliminación:
        // compras (actuales y nuevas) ascendentes y luego el lote.
        var comprasActuales = await _inventarios.ListConsumoCompraIdsLoteAsync(
            loteCafeId,
            ct);
        var comprasBloqueadas = comprasActuales
            .Concat(consumos.Select(x => x.CompraCafeId))
            .Where(id => id > 0)
            .ToHashSet();
        await LockComprasAsync(comprasBloqueadas, ct);
        await _lotes.LockLoteAsync(loteCafeId, ct);

        var lote = await _lotes.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<int>.NotFound();
        }

        var consumosVigentes = await _inventarios.ListConsumosVigentesLoteForUpdateAsync(
            loteCafeId,
            ct);
        if (consumosVigentes.Any(x => !comprasBloqueadas.Contains(x.CompraCafeId)))
        {
            // Otra edición concurrente cambió la composición antes de obtener
            // el bloqueo del lote. No se adquieren compras nuevas después del
            // lote para preservar el orden global de bloqueos.
            return OperationResult<int>.Conflict();
        }

        var errors = new Dictionary<string, string[]>();
        var elegibilidad = LoteCafeElegibilidadEvaluador.Evaluar(
            new LoteCafeElegibilidadContexto(
                lote.Estado,
                lote.FechaProduccion,
                EsTrazabilidadCompleta(
                    lote.PesoMateriaPrimaKg,
                    consumosVigentes.Count),
                await _lotes.TieneVentasActivasAsync(loteCafeId, ct),
                await _lotes.TieneMovimientosBloqueantesAsync(loteCafeId, ct),
                await _costos.GetParametrosCosteoAsync(ct)));
        AgregarErroresEdicionMateriaPrima(
            errors,
            elegibilidad.MotivosNoEditarMateriaPrima);

        var keyConsumos = nameof(ActualizarConsumosLoteRequest.Consumos);
        var anterioresPorCompra = consumosVigentes
            .GroupBy(x => x.CompraCafeId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.PesoKg));
        var propuesta = consumos.ToDictionary(x => x.CompraCafeId, x => x.PesoKg);
        var inventarios = new Dictionary<int, InventarioCompraCafe>();

        foreach (var consumo in consumosVigentes)
        {
            if (consumo.CompraCafe?.Inventario is null)
            {
                AddError(
                    errors,
                    keyConsumos,
                    $"No se pudo identificar el inventario de la compra {consumo.CompraCafeId}.");
                continue;
            }

            inventarios.TryAdd(consumo.CompraCafeId, consumo.CompraCafe.Inventario);
        }

        var materiaPrimaInsuficiente = false;
        foreach (var consumo in consumos)
        {
            if (!inventarios.TryGetValue(consumo.CompraCafeId, out var inventario))
            {
                var encontrado = await _inventarios.FindByCompraIdAsync(
                    consumo.CompraCafeId,
                    ct);
                if (encontrado?.CompraCafe is null)
                {
                    materiaPrimaInsuficiente = true;
                    AddError(
                        errors,
                        keyConsumos,
                        $"La compra {consumo.CompraCafeId} no existe o no tiene inventario de materia prima.");
                    continue;
                }

                inventario = encontrado;
                inventarios[consumo.CompraCafeId] = inventario;
            }

            var consumoAnterior = anterioresPorCompra.GetValueOrDefault(
                consumo.CompraCafeId,
                0m);
            var disponibleParaConsumo = CompraCafeReglas.RedondearPeso(
                inventario.PesoDisponibleKg + consumoAnterior);
            if (consumo.PesoKg >
                inventario.PesoDisponibleKg +
                consumoAnterior +
                InventarioCompraCafeReglas.ToleranciaKg)
            {
                materiaPrimaInsuficiente = true;
                AddError(
                    errors,
                    keyConsumos,
                    $"El consumo de la compra {inventario.CompraCafe!.NumeroCompra} supera el saldo disponible de {disponibleParaConsumo} kg.");
            }
        }

        if (errors.Count > 0)
        {
            if (materiaPrimaInsuficiente)
            {
                const string mensaje =
                    "No hay materia prima suficiente para realizar la producción.";
                errors[keyConsumos] = errors.TryGetValue(keyConsumos, out var detalle)
                    ? [mensaje, .. detalle]
                    : [mensaje];
            }

            return OperationResult<int>.Validation(errors);
        }

        var comprasIntervenidas = anterioresPorCompra.Keys
            .Union(propuesta.Keys)
            .OrderBy(id => id)
            .ToArray();

        foreach (var compraCafeId in comprasIntervenidas)
        {
            var anterior = anterioresPorCompra.GetValueOrDefault(compraCafeId, 0m);
            var nuevo = propuesta.GetValueOrDefault(compraCafeId, 0m);
            var delta = CompraCafeReglas.RedondearPeso(nuevo - anterior);
            var inventario = inventarios[compraCafeId];

            inventario.PesoDisponibleKg = CompraCafeReglas.RedondearPeso(
                inventario.PesoDisponibleKg - delta);
            inventario.PesoConsumidoKg = Math.Max(
                0m,
                CompraCafeReglas.RedondearPeso(
                    inventario.PesoConsumidoKg + delta));
            inventario.ActualizadoEn = now;
            inventario.CompraCafe!.ActualizadoEn = now;
        }

        var variedades = consumos
            .Select(x => inventarios[x.CompraCafeId].CompraCafe!.VariedadCafeId)
            .Distinct()
            .ToArray();
        var tiposCompra = consumos
            .Select(x => inventarios[x.CompraCafeId].CompraCafe!.TipoCompraCafeId)
            .Distinct()
            .ToArray();
        var esMezcla = variedades.Length > 1 || tiposCompra.Length > 1;
        var pesoMateriaPrima = CompraCafeReglas.RedondearPeso(
            consumos.Sum(x => x.PesoKg));

        // No se modifica PesoProducidoKg ni las existencias del lote.
        lote.PesoMateriaPrimaKg = pesoMateriaPrima;
        lote.EsMezcla = esMezcla;
        lote.VariedadCafeId = esMezcla ? null : variedades[0];
        lote.TipoCompraCafeId = esMezcla ? null : tiposCompra[0];
        lote.ActualizadoEn = now;

        foreach (var consumo in consumosVigentes)
        {
            consumo.ConsumoVigente = false;
        }

        var edicion = new EdicionConsumoLote
        {
            LoteCafeId = loteCafeId,
            UsuarioId = usuarioId,
            FechaEdicion = now,
            Observacion = observacion,
            CreadoEn = now,
        };
        await _inventarios.AddEdicionConsumoLoteAsync(edicion, ct);

        // Primero se confirman la cabecera, los saldos y los consumos anteriores
        // marcados como no vigentes para liberar el índice único filtrado antes
        // de insertar los nuevos consumos vigentes.
        await _unitOfWork.SaveChangesAsync(ct);

        var referencia = $"EDICION-LOTE-{lote.CodigoLote}";
        var movimientos = new List<MovimientoInventarioCompraCafe>(
            consumosVigentes.Count + consumos.Count);
        foreach (var consumo in consumosVigentes)
        {
            movimientos.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = consumo.CompraCafeId,
                LoteCafeId = loteCafeId,
                EdicionConsumoLoteId = edicion.EdicionConsumoLoteId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ReversaConsumo,
                PesoKg = consumo.PesoKg,
                FechaMovimiento = now,
                Referencia = referencia,
                Observacion = observacion,
                UsuarioId = usuarioId,
                CreadoEn = now,
            });
        }

        foreach (var consumo in consumos)
        {
            movimientos.Add(new MovimientoInventarioCompraCafe
            {
                CompraCafeId = consumo.CompraCafeId,
                LoteCafeId = loteCafeId,
                EdicionConsumoLoteId = edicion.EdicionConsumoLoteId,
                TipoMovimiento = TipoMovimientoInventarioCompraCafe.ConsumoLote,
                PesoKg = consumo.PesoKg,
                FechaMovimiento = now,
                Referencia = referencia,
                Observacion = observacion,
                UsuarioId = usuarioId,
                ConsumoVigente = true,
                CreadoEn = now,
            });
        }

        await _inventarios.AddMovimientosAsync(movimientos, ct);

        var detalles = new List<EdicionConsumoLoteDetalle>();
        foreach (var compraCafeId in comprasIntervenidas)
        {
            var anterior = anterioresPorCompra.GetValueOrDefault(compraCafeId, 0m);
            var nuevo = propuesta.GetValueOrDefault(compraCafeId, 0m);
            detalles.Add(new EdicionConsumoLoteDetalle
            {
                EdicionConsumoLoteId = edicion.EdicionConsumoLoteId,
                CompraCafeId = compraCafeId,
                PesoAnteriorKg = anterior,
                PesoNuevoKg = nuevo,
            });
        }

        await _inventarios.AddEdicionConsumoLoteDetallesAsync(detalles, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        await _costos.SincronizarMateriaPrimaAsync(loteCafeId, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult<int>.Success(loteCafeId);
    }

    /// <summary>
    /// Edita el código y la fecha de tueste de un lote activo sin ventas activas.
    /// El vencimiento siempre se recalcula como tueste + 3 meses y no se
    /// reescriben las referencias históricas del ledger.
    /// </summary>
    public async Task<OperationResult<LoteCafeDetalleDto>> ActualizarLoteAsync(
        int loteCafeId,
        ActualizarLoteCafeRequest request,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        if (!TryNormalizeLoteEdicion(
                request,
                BusinessTime.GetToday(_timeProvider),
                out var data,
                out var validationErrors))
        {
            return OperationResult<LoteCafeDetalleDto>.Validation(validationErrors);
        }

        try
        {
            var result = await _unitOfWork.ExecuteInTransactionAsync(
                token => ActualizarLoteInTransactionAsync(loteCafeId, data, now, token),
                ct);

            if (!result.IsSuccess)
            {
                return MapFailure<LoteCafeDetalleDto>(result);
            }

            return await GetLoteAsync(result.Value, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<LoteCafeDetalleDto>.Conflict();
        }
    }

    private async Task<OperationResult<int>> ActualizarLoteInTransactionAsync(
        int loteCafeId,
        LoteEdicionNormalizado data,
        DateTime now,
        CancellationToken ct)
    {
        await _lotes.LockLoteAsync(loteCafeId, ct);

        var lote = await _lotes.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<int>.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var motivosEdicionLote = LoteCafeElegibilidadEvaluador.EvaluarEditarLote(
            lote.Estado,
            await _lotes.TieneVentasActivasAsync(loteCafeId, ct));
        AgregarErroresEdicionLote(errors, motivosEdicionLote);

        if (await _lotes.CodigoExistsExcludingAsync(data.CodigoLote, loteCafeId, ct))
        {
            AddError(
                errors,
                nameof(ActualizarLoteCafeRequest.CodigoLote),
                "Ya existe un lote con ese código.");
        }

        if (await _lotes.TieneFechasHistoricasAnterioresAsync(
                loteCafeId,
                data.FechaProduccion,
                ct))
        {
            AddError(
                errors,
                nameof(ActualizarLoteCafeRequest.FechaProduccion),
                "La fecha de tueste no puede ser posterior a la fecha de envasado, a los movimientos o a los costos ya registrados del lote.");
        }

        if (errors.Count > 0)
        {
            return OperationResult<int>.Validation(errors);
        }

        lote.CodigoLote = data.CodigoLote;
        lote.FechaProduccion = data.FechaProduccion;
        lote.FechaVencimiento = data.FechaVencimiento;
        lote.ActualizadoEn = now;

        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult<int>.Success(loteCafeId);
    }

    /// <summary>
    /// Elimina lógicamente un lote sin ventas activas ni movimientos bloqueantes
    /// (ajustes u otros). Revierte cada consumo vigente de materia prima y
    /// conserva el historial de producción, ventas y reversas de venta.
    /// </summary>
    public async Task<OperationResult> DeleteLoteAsync(
        int loteCafeId,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = BusinessTime.GetUtcNow(_timeProvider);

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var compraIds = await _inventarios.ListConsumoCompraIdsLoteAsync(
                    loteCafeId,
                    token);
                var comprasBloqueadas = compraIds
                    .Where(id => id > 0)
                    .ToHashSet();
                await LockComprasAsync(comprasBloqueadas, token);
                await _lotes.LockLoteAsync(loteCafeId, token);

                var lote = await _lotes.FindLoteAsync(loteCafeId, token);
                if (lote is null)
                {
                    return OperationResult.NotFound();
                }

                var motivosEliminacion =
                    LoteCafeElegibilidadEvaluador.EvaluarEliminarLote(
                        await _lotes.TieneVentasActivasAsync(loteCafeId, token),
                        await _lotes.TieneMovimientosBloqueantesAsync(
                            loteCafeId,
                            token));
                if (motivosEliminacion.Count > 0)
                {
                    var errors = new Dictionary<string, string[]>();
                    AgregarErroresEliminacionLote(errors, motivosEliminacion);
                    return OperationResult.Validation(errors);
                }

                var consumos = await _inventarios.ListConsumosLoteAsync(
                    loteCafeId,
                    token);
                if (consumos.Any(x => !comprasBloqueadas.Contains(x.CompraCafeId)))
                {
                    return OperationResult.Conflict();
                }

                foreach (var consumo in consumos)
                {
                    var inventario = consumo.CompraCafe?.Inventario;
                    if (inventario is null)
                    {
                        return OperationResult.Validation(Error(
                            "Consumos",
                            "No se pudo identificar el inventario de una compra consumida por el lote."));
                    }

                    inventario.PesoDisponibleKg = CompraCafeReglas.RedondearPeso(
                        inventario.PesoDisponibleKg + consumo.PesoKg);
                    inventario.PesoConsumidoKg = Math.Max(
                        0m,
                        CompraCafeReglas.RedondearPeso(
                            inventario.PesoConsumidoKg - consumo.PesoKg));
                    inventario.ActualizadoEn = now;
                    consumo.CompraCafe!.ActualizadoEn = now;

                    await _inventarios.AddMovimientoAsync(
                        new MovimientoInventarioCompraCafe
                        {
                            CompraCafeId = consumo.CompraCafeId,
                            LoteCafeId = loteCafeId,
                            TipoMovimiento =
                                TipoMovimientoInventarioCompraCafe.ReversaConsumo,
                            PesoKg = consumo.PesoKg,
                            FechaMovimiento = now,
                            Referencia = $"REVERSA-LOTE-{lote.CodigoLote}",
                            Observacion =
                                "Reversa de consumo por eliminación del lote.",
                            UsuarioId = usuarioId,
                            CreadoEn = now,
                        },
                        token);
                }

                lote.Estado = EstadoLoteCafe.Eliminado;
                lote.ActualizadoEn = now;

                await _costos.AnularCostosLoteAsync(loteCafeId, usuarioId, token);

                await _unitOfWork.SaveChangesAsync(token);
                return OperationResult.Success();
            }, ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    private async Task LockComprasAsync(
        IEnumerable<int> compraCafeIds,
        CancellationToken ct)
    {
        foreach (var compraCafeId in compraCafeIds
                     .Where(id => id > 0)
                     .Distinct()
                     .OrderBy(id => id))
        {
            await _inventarios.LockCompraAsync(compraCafeId, ct);
        }
    }

    private static bool TryNormalizeActualizacionConsumos(
        ActualizarConsumosLoteRequest request,
        out List<ConsumoNormalizado> normalized,
        out string observacion,
        out Dictionary<string, string[]> errors)
    {
        errors = new Dictionary<string, string[]>();
        normalized = NormalizeConsumos(
            request.Consumos,
            nameof(ActualizarConsumosLoteRequest.Consumos),
            "No se puede repetir una compra en el mismo lote.",
            errors);

        var observacionNormalizada = NormalizeOptionalText(request.Observacion);
        if (string.IsNullOrWhiteSpace(observacionNormalizada))
        {
            AddError(
                errors,
                nameof(ActualizarConsumosLoteRequest.Observacion),
                "La observación es requerida.");
            observacion = string.Empty;
        }
        else if (observacionNormalizada.Length > 250)
        {
            AddError(
                errors,
                nameof(ActualizarConsumosLoteRequest.Observacion),
                "La observación no puede exceder 250 caracteres.");
            observacion = string.Empty;
        }
        else
        {
            observacion = observacionNormalizada;
        }

        return errors.Count == 0;
    }

    private static bool TryNormalizeConsumos(
        IReadOnlyList<ConsumoLoteCafeRequest>? consumos,
        out List<ConsumoNormalizado> normalized,
        out Dictionary<string, string[]> errors)
    {
        errors = new Dictionary<string, string[]>();
        normalized = NormalizeConsumos(
            consumos,
            nameof(RegularizarTrazabilidadLoteCafeRequest.Consumos),
            "No se puede repetir una compra en la misma regularización.",
            errors);
        return errors.Count == 0;
    }

    private static List<ConsumoNormalizado> NormalizeConsumos(
        IReadOnlyList<ConsumoLoteCafeRequest>? consumos,
        string key,
        string duplicateMessage,
        Dictionary<string, string[]> errors)
    {
        var normalized = new List<ConsumoNormalizado>();

        if (consumos is null || consumos.Count == 0)
        {
            AddError(errors, key,
                "El lote debe consumir al menos una compra de materia prima.");
            return normalized;
        }

        var compras = new HashSet<int>();
        foreach (var consumo in consumos)
        {
            if (consumo.CompraCafeId <= 0)
            {
                AddError(errors, key, "La compra de materia prima es requerida.");
                continue;
            }

            if (!compras.Add(consumo.CompraCafeId))
            {
                AddError(errors, key, duplicateMessage);
                continue;
            }

            if (consumo.PesoKg <= 0m)
            {
                AddError(errors, key, "El peso consumido debe ser mayor que cero.");
                continue;
            }

            if (CompraCafeReglas.RedondearPeso(consumo.PesoKg) != consumo.PesoKg)
            {
                AddError(errors, key,
                    "El peso consumido no puede tener más de 3 decimales.");
                continue;
            }

            normalized.Add(new ConsumoNormalizado
            {
                CompraCafeId = consumo.CompraCafeId,
                PesoKg = consumo.PesoKg,
            });
        }

        return normalized;
    }

    private static OperationResult<T> MapFailure<T>(OperationResult result) =>
        result.Status switch
        {
            OperationStatus.NotFound => OperationResult<T>.NotFound(),
            OperationStatus.ValidationFailed => OperationResult<T>.Validation(
                result.Errors.ToDictionary(x => x.Key, x => x.Value)),
            OperationStatus.Conflict => OperationResult<T>.Conflict(),
            _ => OperationResult<T>.Conflict(),
        };

    private static bool TryNormalizeLoteEdicion(
        ActualizarLoteCafeRequest request,
        DateOnly today,
        out LoteEdicionNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new LoteEdicionNormalizado();
        errors = new Dictionary<string, string[]>();

        var codigo = NormalizeCode(request.CodigoLote);
        if (string.IsNullOrWhiteSpace(codigo))
        {
            AddError(
                errors,
                nameof(ActualizarLoteCafeRequest.CodigoLote),
                "El código de lote es requerido.");
        }
        else if (codigo.Length > 50)
        {
            AddError(
                errors,
                nameof(ActualizarLoteCafeRequest.CodigoLote),
                "El código de lote no puede exceder 50 caracteres.");
        }
        else
        {
            data.CodigoLote = codigo;
        }

        if (request.FechaProduccion == default)
        {
            AddError(
                errors,
                nameof(ActualizarLoteCafeRequest.FechaProduccion),
                "La fecha de tueste es requerida.");
        }
        else if (request.FechaProduccion > today)
        {
            AddError(
                errors,
                nameof(ActualizarLoteCafeRequest.FechaProduccion),
                "La fecha de tueste no puede ser futura.");
        }
        else
        {
            data.FechaProduccion = request.FechaProduccion;
            data.FechaVencimiento = request.FechaProduccion.AddMonths(3);
        }

        return errors.Count == 0;
    }

    private static bool TryNormalizeLote(
        CreateLoteCafeRequest request,
        DateOnly today,
        out LoteNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new LoteNormalizado();
        errors = new Dictionary<string, string[]>();

        var codigo = NormalizeCode(request.CodigoLote);
        if (string.IsNullOrWhiteSpace(codigo))
        {
            AddError(errors, nameof(CreateLoteCafeRequest.CodigoLote), "El código de lote es requerido.");
        }
        else if (codigo.Length > 50)
        {
            AddError(errors, nameof(CreateLoteCafeRequest.CodigoLote),
                "El código de lote no puede exceder 50 caracteres.");
        }
        else
        {
            data.CodigoLote = codigo;
        }

        if (request.FechaProduccion == default)
        {
            AddError(errors, nameof(CreateLoteCafeRequest.FechaProduccion),
                "La fecha de tueste es requerida.");
        }
        else if (request.FechaProduccion > today)
        {
            AddError(errors, nameof(CreateLoteCafeRequest.FechaProduccion),
                "La fecha de tueste no puede ser futura.");
        }
        else
        {
            data.FechaProduccion = request.FechaProduccion;
            data.FechaVencimiento = request.FechaProduccion.AddMonths(3);
        }

        if (request.FechaEnvasado is { } fechaEnvasado)
        {
            if (data.FechaProduccion != default && fechaEnvasado < data.FechaProduccion)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.FechaEnvasado),
                    "La fecha de envasado no puede ser anterior a la fecha de tueste.");
            }
            else
            {
                data.FechaEnvasado = fechaEnvasado;
            }
        }

        // La fecha de vencimiento se calcula en el backend (tueste + 3 meses).
        // No se confía en el valor enviado por el cliente.

        var observacion = NormalizeOptionalText(request.Observacion);
        if (string.IsNullOrWhiteSpace(observacion))
        {
            AddError(errors, nameof(CreateLoteCafeRequest.Observacion),
                "La observación es requerida.");
        }
        else if (observacion.Length > 250)
        {
            AddError(errors, nameof(CreateLoteCafeRequest.Observacion),
                "La observación no puede exceder 250 caracteres.");
        }
        else
        {
            data.Observacion = observacion;
        }

        if (!request.TipoTuesteCafeId.HasValue || request.TipoTuesteCafeId.Value <= 0)
        {
            AddError(errors, nameof(CreateLoteCafeRequest.TipoTuesteCafeId),
                "El tipo de tueste es requerido.");
        }
        else
        {
            data.TipoTuesteCafeId = request.TipoTuesteCafeId.Value;
        }

        data.Consumos.AddRange(NormalizeConsumos(
            request.Consumos,
            nameof(CreateLoteCafeRequest.Consumos),
            "No se puede repetir una compra en el mismo lote.",
            errors));

        var ingresos = request.Ingresos ?? [];
        if (ingresos.Count == 0)
        {
            AddError(errors, nameof(CreateLoteCafeRequest.Ingresos),
                "El lote debe registrar al menos una línea de ingreso de productos.");
        }

        var combinaciones = new Dictionary<(int PresentacionCafeId, int TipoCafeId), int>();
        foreach (var ingreso in ingresos)
        {
            if (ingreso.PresentacionCafeId <= 0)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.Ingresos),
                    "La presentación del ingreso es requerida.");
                continue;
            }

            if (ingreso.TipoCafeId <= 0)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.Ingresos),
                    "El tipo de café del ingreso es requerido.");
                continue;
            }

            if (ingreso.CantidadPaquetes <= 0)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.Ingresos),
                    "La cantidad de paquetes del ingreso debe ser mayor que cero.");
                continue;
            }

            var key = (ingreso.PresentacionCafeId, ingreso.TipoCafeId);
            var cantidad = (long)ingreso.CantidadPaquetes +
                (combinaciones.TryGetValue(key, out var actual) ? actual : 0);

            if (cantidad > int.MaxValue)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.Ingresos),
                    "La cantidad de paquetes del ingreso excede el máximo permitido.");
                continue;
            }

            combinaciones[key] = (int)cantidad;
        }

        foreach (var (key, cantidad) in combinaciones)
        {
            data.Ingresos.Add(new IngresoNormalizado
            {
                PresentacionCafeId = key.PresentacionCafeId,
                TipoCafeId = key.TipoCafeId,
                CantidadPaquetes = cantidad,
            });
        }

        return errors.Count == 0;
    }

    private async Task ValidateLoteCatalogosAsync(
        LoteNormalizado data,
        Dictionary<string, string[]> errors,
        CancellationToken ct)
    {
        if (data.TipoTuesteCafeId.HasValue)
        {
            var tipoTueste = await _catalogos.FindTipoTuesteAsync(data.TipoTuesteCafeId.Value, ct);
            if (tipoTueste is null || tipoTueste.Estado != EstadoCatalogoCafe.Activo)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.TipoTuesteCafeId),
                    "El tipo de tueste no existe o no está activo.");
            }
        }

        foreach (var ingreso in data.Ingresos)
        {
            var presentacion = await _catalogos.FindPresentacionAsync(
                ingreso.PresentacionCafeId,
                ct);
            if (presentacion is null ||
                presentacion.Estado != EstadoCatalogoCafe.Activo)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.Ingresos),
                    "La presentación del ingreso no existe o no está activa.");
                continue;
            }

            var tipoCafe = await _catalogos.FindTipoCafeAsync(
                ingreso.TipoCafeId,
                ct);
            if (tipoCafe is null || tipoCafe.Estado != EstadoCatalogoCafe.Activo)
            {
                AddError(errors, nameof(CreateLoteCafeRequest.Ingresos),
                    "El tipo de café del ingreso no existe o no está activo.");
                continue;
            }

            ingreso.PesoUnitarioGramos = presentacion.PesoUnitarioGramos;
        }
    }

    private static bool TryNormalizeMovement(
        RegistrarMovimientoRequest request,
        DateTime now,
        out MovimientoNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new MovimientoNormalizado();
        errors = new Dictionary<string, string[]>();

        if (!Enum.IsDefined(request.TipoMovimiento))
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.TipoMovimiento),
                "El tipo de movimiento no es válido.");
        }
        else
        {
            data.TipoMovimiento = request.TipoMovimiento;
        }

        if (request.PresentacionCafeId <= 0)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.PresentacionCafeId),
                "La presentación es requerida.");
        }
        else
        {
            data.PresentacionCafeId = request.PresentacionCafeId;
        }

        if (request.TipoCafeId <= 0)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.TipoCafeId),
                "El tipo de café es requerido.");
        }
        else
        {
            data.TipoCafeId = request.TipoCafeId;
        }

        if (request.CantidadPaquetes <= 0)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.CantidadPaquetes),
                "La cantidad de paquetes debe ser mayor que cero.");
        }
        else
        {
            data.CantidadPaquetes = request.CantidadPaquetes;
        }

        var fechaMovimiento = request.FechaMovimiento is { } fechaSolicitada
            ? BusinessTime.NormalizeUtc(fechaSolicitada)
            : now;
        if (fechaMovimiento > now)
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.FechaMovimiento),
                "La fecha del movimiento no puede ser futura.");
        }
        else
        {
            data.FechaMovimiento = fechaMovimiento;
        }

        var referencia = NormalizeOptionalText(request.Referencia);
        if (referencia is { Length: > 100 })
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.Referencia),
                "La referencia no puede exceder 100 caracteres.");
        }
        else
        {
            data.Referencia = referencia;
        }

        var observacion = NormalizeOptionalText(request.Observacion);
        if (observacion is { Length: > 250 })
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.Observacion),
                "La observación no puede exceder 250 caracteres.");
        }
        else
        {
            data.Observacion = observacion;
        }

        if (data.TipoMovimiento is TipoMovimientoLoteCafe.AjustePositivo or TipoMovimientoLoteCafe.AjusteNegativo &&
            string.IsNullOrWhiteSpace(data.Observacion))
        {
            AddError(errors, nameof(RegistrarMovimientoRequest.Observacion),
                "Los ajustes requieren una justificación en la observación.");
        }

        return errors.Count == 0;
    }

    private static void AgregarErroresEdicionMateriaPrima(
        Dictionary<string, string[]> errors,
        IReadOnlyList<string> motivos)
    {
        foreach (var motivo in motivos)
        {
            switch (motivo)
            {
                case MotivosNoElegibilidadLoteCafe.EstadoInvalido:
                    AddError(
                        errors,
                        "Estado",
                        "Solo se pueden editar consumos de lotes activos o agotados.");
                    break;
                case MotivosNoElegibilidadLoteCafe.SinTrazabilidad:
                    AddError(
                        errors,
                        "Trazabilidad",
                        "El lote no tiene trazabilidad completa de materia prima. Utilice la regularización de trazabilidad.");
                    break;
                case MotivosNoElegibilidadLoteCafe.VentaActiva:
                    AddError(
                        errors,
                        "Lote",
                        "El lote tiene ventas activas y no se puede editar su materia prima.");
                    break;
                case MotivosNoElegibilidadLoteCafe.MovimientoBloqueante:
                    AddError(
                        errors,
                        "Lote",
                        "El lote tiene movimientos bloqueantes y no se puede editar su materia prima.");
                    break;
                case MotivosNoElegibilidadLoteCafe.CosteoNoDisponible:
                    AddError(
                        errors,
                        "Costeo",
                        "No hay parámetros de costeo configurados para editar la materia prima.");
                    break;
                case MotivosNoElegibilidadLoteCafe.FechaAnteriorInicioCosteo:
                    AddError(
                        errors,
                        "Costeo",
                        "El lote es anterior al inicio del período de costeo y no se puede editar su materia prima.");
                    break;
            }
        }
    }

    private static void AgregarErroresEdicionLote(
        Dictionary<string, string[]> errors,
        IReadOnlyList<string> motivos)
    {
        foreach (var motivo in motivos)
        {
            switch (motivo)
            {
                case MotivosNoElegibilidadLoteCafe.EstadoInvalido:
                    AddError(
                        errors,
                        "Estado",
                        "Solo se pueden editar lotes con estado activo.");
                    break;
                case MotivosNoElegibilidadLoteCafe.VentaActiva:
                    AddError(
                        errors,
                        "Lote",
                        "El lote tiene ventas activas y no se puede editar.");
                    break;
            }
        }
    }

    private static void AgregarErroresEliminacionLote(
        Dictionary<string, string[]> errors,
        IReadOnlyList<string> motivos)
    {
        foreach (var motivo in motivos)
        {
            switch (motivo)
            {
                case MotivosNoElegibilidadLoteCafe.VentaActiva:
                    AddError(
                        errors,
                        "Lote",
                        "El lote tiene ventas activas y no se puede eliminar.");
                    break;
                case MotivosNoElegibilidadLoteCafe.MovimientoBloqueante:
                    AddError(
                        errors,
                        "Lote",
                        "El lote tiene movimientos bloqueantes y no se puede eliminar sin afectar el historial.");
                    break;
            }
        }
    }

    private static LoteCafeResumenDto MapResumen(
        LoteCafeResumenRow row,
        IReadOnlyDictionary<int, string> variedadNames,
        IReadOnlyDictionary<int, string> tipoTuesteNames,
        IReadOnlyDictionary<int, string> tipoCompraNames,
        IReadOnlyList<LoteCafeConsumoRow> consumos,
        IReadOnlyList<PaqueteProduccionInicialCafeDto> paquetesProduccionInicial,
        LoteCafeElegibilidad elegibilidad)
    {
        var variedadNombre = row.VariedadCafeId.HasValue &&
            variedadNames.TryGetValue(row.VariedadCafeId.Value, out var nombreVariedad)
            ? nombreVariedad
            : null;
        var tipoCompraNombre = row.TipoCompraCafeId.HasValue &&
            tipoCompraNames.TryGetValue(row.TipoCompraCafeId.Value, out var nombreTipo)
            ? nombreTipo
            : null;

        return new LoteCafeResumenDto
        {
            LoteCafeId = row.LoteCafeId,
            CodigoLote = row.CodigoLote,
            FechaProduccion = row.FechaProduccion,
            FechaEnvasado = row.FechaEnvasado,
            FechaVencimiento = row.FechaVencimiento,
            Estado = row.Estado,
            Observacion = row.Observacion,
            CreadoEn = row.CreadoEn,
            ActualizadoEn = row.ActualizadoEn,
            VariedadCafeId = row.VariedadCafeId,
            VariedadCafeNombre = variedadNombre,
            TipoTuesteCafeId = row.TipoTuesteCafeId,
            TipoTuesteCafeNombre = row.TipoTuesteCafeId.HasValue &&
                tipoTuesteNames.TryGetValue(row.TipoTuesteCafeId.Value, out var tipoTuesteNombre)
                ? tipoTuesteNombre
                : null,
            TipoCompraCafeId = row.TipoCompraCafeId,
            TipoCompraCafeNombre = tipoCompraNombre,
            EsMezcla = row.EsMezcla,
            PesoMateriaPrimaKg = row.PesoMateriaPrimaKg,
            PesoProducidoKg = row.PesoProducidoKg,
            RendimientoPorcentaje = CalcularRendimiento(
                row.PesoMateriaPrimaKg,
                row.PesoProducidoKg),
            TrazabilidadCompleta = EsTrazabilidadCompleta(
                row.PesoMateriaPrimaKg,
                consumos),
            TrazabilidadRegularizadaEn = row.TrazabilidadRegularizadaEn,
            RegularizadoPorUsuarioId = row.RegularizadoPorUsuarioId,
            PuedeEliminarse = elegibilidad.PuedeEliminarse,
            PuedeEditarMateriaPrima = elegibilidad.PuedeEditarMateriaPrima,
            PuedeEditarLote = elegibilidad.PuedeEditarLote,
            MotivosNoEditarMateriaPrima =
                elegibilidad.MotivosNoEditarMateriaPrima.ToList(),
            MotivosNoEditarLote = elegibilidad.MotivosNoEditarLote.ToList(),
            MotivosNoEliminarLote = elegibilidad.MotivosNoEliminarLote.ToList(),
            Variedades = DeriveVariedades(
                consumos,
                row.VariedadCafeId,
                variedadNombre),
            TiposCompra = DeriveTiposCompra(
                consumos,
                row.TipoCompraCafeId,
                tipoCompraNombre),
            Consumos = consumos.Select(MapConsumo).ToList(),
            PaquetesProduccionInicial = paquetesProduccionInicial.ToList(),
            TotalPaquetes = row.TotalPaquetes,
            TotalPesoNetoKg = Redondear(row.TotalPesoNetoKg),
        };
    }

    private static LoteCafeConsumoDto MapConsumo(LoteCafeConsumoRow row) =>
        new()
        {
            MovimientoInventarioCompraCafeId = row.MovimientoInventarioCompraCafeId,
            CompraCafeId = row.CompraCafeId,
            NumeroCompra = row.NumeroCompra,
            CaficultorNombreAplicado = row.CaficultorNombreAplicado,
            VariedadCafeId = row.VariedadCafeId,
            VariedadNombreAplicado = row.VariedadNombreAplicado,
            TipoCompraCafeId = row.TipoCompraCafeId,
            TipoCompraNombreAplicado = row.TipoCompraNombreAplicado,
            PesoKg = Redondear(row.PesoKg),
            FechaMovimiento = row.FechaMovimiento,
        };

    private static List<LoteCafeVariedadDto> DeriveVariedades(
        IReadOnlyList<LoteCafeConsumoRow> consumos,
        int? variedadCafeId,
        string? variedadNombre)
    {
        var variedades = consumos
            .Where(x => x.VariedadCafeId.HasValue)
            .GroupBy(x => x.VariedadCafeId!.Value)
            .Select(x => new LoteCafeVariedadDto
            {
                VariedadCafeId = x.Key,
                Nombre = x.Select(y => y.VariedadNombreAplicado)
                    .FirstOrDefault(y => !string.IsNullOrWhiteSpace(y)) ?? string.Empty,
            })
            .ToList();

        if (variedades.Count == 0 && variedadCafeId.HasValue)
        {
            variedades.Add(new LoteCafeVariedadDto
            {
                VariedadCafeId = variedadCafeId.Value,
                Nombre = variedadNombre ?? string.Empty,
            });
        }

        return variedades;
    }

    private static List<LoteCafeTipoCompraDto> DeriveTiposCompra(
        IReadOnlyList<LoteCafeConsumoRow> consumos,
        int? tipoCompraCafeId,
        string? tipoCompraNombre)
    {
        var tipos = consumos
            .GroupBy(x => x.TipoCompraCafeId)
            .Select(x => new LoteCafeTipoCompraDto
            {
                TipoCompraCafeId = x.Key,
                Nombre = x.Select(y => y.TipoCompraNombreAplicado)
                    .FirstOrDefault(y => !string.IsNullOrWhiteSpace(y)) ?? string.Empty,
            })
            .ToList();

        if (tipos.Count == 0 && tipoCompraCafeId.HasValue)
        {
            tipos.Add(new LoteCafeTipoCompraDto
            {
                TipoCompraCafeId = tipoCompraCafeId.Value,
                Nombre = tipoCompraNombre ?? string.Empty,
            });
        }

        return tipos;
    }

    private static bool EsTrazabilidadCompleta(
        decimal? pesoMateriaPrimaKg,
        IReadOnlyList<LoteCafeConsumoRow> consumos) =>
        consumos.Count > 0 ||
        (pesoMateriaPrimaKg.HasValue && pesoMateriaPrimaKg.Value > 0m);

    private static bool EsTrazabilidadCompleta(
        decimal? pesoMateriaPrimaKg,
        int cantidadConsumos) =>
        cantidadConsumos > 0 ||
        (pesoMateriaPrimaKg.HasValue && pesoMateriaPrimaKg.Value > 0m);

    private static decimal? CalcularRendimiento(
        decimal? pesoMateriaPrimaKg,
        decimal? pesoProducidoKg)
    {
        if (pesoMateriaPrimaKg is null or <= 0m || pesoProducidoKg is null)
        {
            return null;
        }

        return Math.Round(
            pesoProducidoKg.Value / pesoMateriaPrimaKg.Value * 100m,
            2,
            MidpointRounding.AwayFromZero);
    }

    private static ExistenciaCafeDto MapExistencia(ExistenciaCafeRow row) =>
        new()
        {
            LoteCafeExistenciaId = row.LoteCafeExistenciaId,
            LoteCafeId = row.LoteCafeId,
            PresentacionCafeId = row.PresentacionCafeId,
            PresentacionCodigo = row.PresentacionCodigo,
            PresentacionNombre = row.PresentacionNombre,
            PresentacionEstado = row.PresentacionEstado,
            TipoCafeId = row.TipoCafeId,
            TipoCafeCodigo = row.TipoCafeCodigo,
            TipoCafeNombre = row.TipoCafeNombre,
            TipoCafeEstado = row.TipoCafeEstado,
            CantidadPaquetes = row.CantidadPaquetes,
            PesoUnitarioGramos = row.PesoUnitarioGramos,
            PesoNetoKg = CalcularPesoNetoKg(row.CantidadPaquetes, row.PesoUnitarioGramos),
            ActualizadoEn = row.ActualizadoEn,
        };

    private static MovimientoCafeDto MapMovimiento(MovimientoCafeRow row) =>
        new()
        {
            MovimientoLoteCafeId = row.MovimientoLoteCafeId,
            LoteCafeExistenciaId = row.LoteCafeExistenciaId,
            LoteCafeId = row.LoteCafeId,
            TipoMovimiento = row.TipoMovimiento,
            OrigenMovimiento = row.OrigenMovimiento,
            CantidadPaquetes = row.CantidadPaquetes,
            PesoNetoKg = Redondear(row.PesoNetoKg),
            FechaMovimiento = row.FechaMovimiento,
            Referencia = row.Referencia,
            Observacion = row.Observacion,
            UsuarioId = row.UsuarioId,
            CreadoEn = row.CreadoEn,
            PresentacionCafeId = row.PresentacionCafeId,
            PresentacionCodigo = row.PresentacionCodigo,
            PresentacionNombre = row.PresentacionNombre,
            TipoCafeId = row.TipoCafeId,
            TipoCafeCodigo = row.TipoCafeCodigo,
            TipoCafeNombre = row.TipoCafeNombre,
        };

    private static MovimientoCafeDto MapMovimiento(
        MovimientoLoteCafe movimiento,
        int loteCafeId,
        PresentacionCafe presentacion,
        TipoCafe tipoCafe) =>
        new()
        {
            MovimientoLoteCafeId = movimiento.MovimientoLoteCafeId,
            LoteCafeExistenciaId = movimiento.LoteCafeExistenciaId,
            LoteCafeId = loteCafeId,
            TipoMovimiento = movimiento.TipoMovimiento,
            OrigenMovimiento = movimiento.OrigenMovimiento,
            CantidadPaquetes = movimiento.CantidadPaquetes,
            PesoNetoKg = Redondear(movimiento.PesoNetoKg),
            FechaMovimiento = movimiento.FechaMovimiento,
            Referencia = movimiento.Referencia,
            Observacion = movimiento.Observacion,
            UsuarioId = movimiento.UsuarioId,
            CreadoEn = movimiento.CreadoEn,
            PresentacionCafeId = presentacion.PresentacionCafeId,
            PresentacionCodigo = presentacion.Codigo,
            PresentacionNombre = presentacion.Nombre,
            TipoCafeId = tipoCafe.TipoCafeId,
            TipoCafeCodigo = tipoCafe.Codigo,
            TipoCafeNombre = tipoCafe.Nombre,
        };

    private static decimal CalcularPesoNetoKg(int cantidadPaquetes, int pesoUnitarioGramos) =>
        Redondear((decimal)cantidadPaquetes * pesoUnitarioGramos / 1000m);

    private static decimal Redondear(decimal value) =>
        Math.Round(value, 3, MidpointRounding.AwayFromZero);

    private static string NormalizeCode(string? value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant();

    private static string? NormalizeOptionalText(string? value)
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

    private sealed class LoteEdicionNormalizado
    {
        public string CodigoLote { get; set; } = string.Empty;
        public DateOnly FechaProduccion { get; set; }
        public DateOnly FechaVencimiento { get; set; }
    }

    private sealed class LoteNormalizado
    {
        public string CodigoLote { get; set; } = string.Empty;
        public DateOnly FechaProduccion { get; set; }
        public DateOnly? FechaEnvasado { get; set; }
        public DateOnly? FechaVencimiento { get; set; }
        public string? Observacion { get; set; }
        public int? TipoTuesteCafeId { get; set; }
        public List<ConsumoNormalizado> Consumos { get; } = new();
        public List<IngresoNormalizado> Ingresos { get; } = new();
    }

    private sealed class ConsumoNormalizado
    {
        public int CompraCafeId { get; set; }
        public decimal PesoKg { get; set; }
    }

    private sealed class IngresoNormalizado
    {
        public int PresentacionCafeId { get; set; }
        public int TipoCafeId { get; set; }
        public int CantidadPaquetes { get; set; }
        public int PesoUnitarioGramos { get; set; }
    }

    private sealed class MovimientoNormalizado
    {
        public TipoMovimientoLoteCafe TipoMovimiento { get; set; }
        public int PresentacionCafeId { get; set; }
        public int TipoCafeId { get; set; }
        public int CantidadPaquetes { get; set; }
        public DateTime FechaMovimiento { get; set; }
        public string? Referencia { get; set; }
        public string? Observacion { get; set; }
    }
}
