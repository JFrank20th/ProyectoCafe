using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Casos de uso del ledger de costos de un lote. Esta fase registra materia
/// prima real, estimados automáticos y costos manuales; todavía no distribuye
/// costos entre presentaciones ni calcula rentabilidad.
/// </summary>
public sealed class CostoLoteService(
    ICostoLoteRepository costos,
    ICatalogoCostoRepository catalogosCosto,
    ICatalogoCafeRepository catalogosCafe,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CostoLoteService>? logger = null)
{
    public const string CodigoMateriaPrima = "MATERIA_PRIMA";

    private readonly ICostoLoteRepository _costos = costos;
    private readonly ICatalogoCostoRepository _catalogosCosto = catalogosCosto;
    private readonly ICatalogoCafeRepository _catalogosCafe = catalogosCafe;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<CostoLoteService> _logger =
        logger ?? NullLogger<CostoLoteService>.Instance;

    /// <summary>
    /// Genera los costos iniciales del lote de forma idempotente: materia prima
    /// real por cada movimiento de consumo y estimados para los conceptos que
    /// los generan automáticamente. No actúa sobre lotes históricos anteriores
    /// a <see cref="ParametroCosteo.FechaInicioCosteo"/>.
    /// </summary>
    public async Task<int> GenerarCostosInicialesAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return 0;
        }

        var parametros = await _catalogosCosto.GetParametrosAsync(ct);
        if (parametros is not null &&
            lote.FechaProduccion.Date < parametros.FechaInicioCosteo.Date)
        {
            return 0;
        }

        var conceptos = await _catalogosCosto.ListConceptosAsync(ct);
        var materiaPrima = conceptos.FirstOrDefault(c =>
            string.Equals(c.Codigo, CodigoMateriaPrima, StringComparison.Ordinal));

        if (materiaPrima is null)
        {
            throw new InvalidOperationException(
                "Falta el concepto de sistema MATERIA_PRIMA en Costos.ConceptosCosto. " +
                "Cree la plantilla de conceptos o restablezca el concepto de sistema antes de costear lotes.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var existentes = (await _costos.ListByLoteAsync(loteCafeId, ct)).ToList();
        var agregados = 0;

        agregados += await GenerarMateriaPrimaAsync(
            lote,
            materiaPrima,
            existentes,
            now,
            ct);

        var costoMateriaPrima = existentes
            .Where(c => c.ConceptoCostoId == materiaPrima.ConceptoCostoId &&
                        c.EstadoCosto == EstadoCosto.Activo)
            .Sum(c => c.Monto);

        agregados += await GenerarEstimadosAsync(
            lote,
            conceptos,
            existentes,
            costoMateriaPrima,
            now,
            ct);

        if (agregados > 0)
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return agregados;
    }

    public async Task<OperationResult<CostosLoteDto>> ListarCostosAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CostosLoteDto>.NotFound();
        }

        var rows = await _costos.ListByLoteAsync(loteCafeId, ct);
        var tieneVentas = await _costos.LoteTieneVentasAsync(loteCafeId, ct);

        return OperationResult<CostosLoteDto>.Success(new CostosLoteDto
        {
            LoteCafeId = lote.LoteCafeId,
            CodigoLote = lote.CodigoLote,
            FechaProduccion = lote.FechaProduccion,
            LoteTieneVentas = tieneVentas,
            TotalEstimado = CosteoReglas.RedondearMoneda(rows
                .Where(c => c.EstadoCosto == EstadoCosto.Activo &&
                            c.TipoCosteo == TipoCosteo.Estimado)
                .Sum(c => c.Monto)),
            TotalReal = CosteoReglas.RedondearMoneda(rows
                .Where(c => c.EstadoCosto == EstadoCosto.Activo &&
                            c.TipoCosteo == TipoCosteo.Real)
                .Sum(c => c.Monto)),
            TotalAjustes = CosteoReglas.RedondearMoneda(rows
                .Where(c => c.EstadoCosto == EstadoCosto.Activo &&
                            c.TipoCosteo == TipoCosteo.Ajuste)
                .Sum(c => c.Monto)),
            Costos = rows.Select(Map).ToArray(),
        });
    }

    public Task<OperationResult<CostoLoteDto>> RegistrarCostoAsync(
        int loteCafeId,
        RegistrarCostoLoteRequest request,
        CancellationToken ct) =>
        RegistrarCostoAsync(loteCafeId, request, null, ct);

    public async Task<OperationResult<CostoLoteDto>> RegistrarCostoAsync(
        int loteCafeId,
        RegistrarCostoLoteRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CostoLoteDto>.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var concepto = await _catalogosCosto.FindConceptoAsync(
            request.ConceptoCostoId ?? 0,
            ct);

        if (concepto is null || concepto.Estado != EstadoCatalogoCafe.Activo)
        {
            AddError(
                errors,
                nameof(RegistrarCostoLoteRequest.ConceptoCostoId),
                "El concepto de costo no existe o no está activo.");
        }
        else if (concepto.EsSistema &&
                 string.Equals(concepto.Codigo, CodigoMateriaPrima, StringComparison.Ordinal))
        {
            AddError(
                errors,
                nameof(RegistrarCostoLoteRequest.ConceptoCostoId),
                "La materia prima se genera automáticamente desde los consumos del lote. " +
                "Para corregirla registre un ajuste.");
        }

        var tipoCosteo = request.TipoCosteo ?? TipoCosteo.Real;
        if (!Enum.IsDefined(tipoCosteo) || tipoCosteo == TipoCosteo.Ajuste)
        {
            AddError(
                errors,
                nameof(RegistrarCostoLoteRequest.TipoCosteo),
                "El tipo de costeo debe ser Estimado o Real.");
        }

        var fechaCosto = (request.FechaCosto ?? now).Date;
        ValidateFechaCosto(fechaCosto, lote, now, errors);

        var presentacion = await ResolvePresentacionAsync(
            request.PresentacionCafeId,
            nameof(RegistrarCostoLoteRequest.PresentacionCafeId),
            errors,
            ct);

        if (concepto?.RequierePresentacion == true && presentacion is null)
        {
            AddError(
                errors,
                nameof(RegistrarCostoLoteRequest.PresentacionCafeId),
                "La presentación es obligatoria para este concepto.");
        }

        _ = await ResolveTipoCafeAsync(
            request.TipoCafeId,
            nameof(RegistrarCostoLoteRequest.TipoCafeId),
            errors,
            ct);

        var baseCantidad = request.BaseCantidad;
        ValidateBaseCantidad(baseCantidad, nameof(RegistrarCostoLoteRequest.BaseCantidad), errors);
        ValidateMonto(request.Monto, nameof(RegistrarCostoLoteRequest.Monto), errors);
        ValidateTarifa(
            request.TarifaAplicada,
            nameof(RegistrarCostoLoteRequest.TarifaAplicada),
            errors);
        ValidateOptionalText(
            request.ProveedorNombre,
            150,
            nameof(RegistrarCostoLoteRequest.ProveedorNombre),
            errors);
        ValidateOptionalText(
            request.ReferenciaDocumento,
            100,
            nameof(RegistrarCostoLoteRequest.ReferenciaDocumento),
            errors);
        ValidateOptionalText(
            request.Observacion,
            250,
            nameof(RegistrarCostoLoteRequest.Observacion),
            errors);

        if (errors.Count > 0 || concepto is null)
        {
            return OperationResult<CostoLoteDto>.Validation(errors);
        }

        var tarifa = await ResolveTarifaAsync(
            concepto,
            request.TarifaConceptoId,
            request.PresentacionCafeId,
            fechaCosto,
            nameof(RegistrarCostoLoteRequest.TarifaConceptoId),
            errors,
            ct);

        if (errors.Count > 0)
        {
            return OperationResult<CostoLoteDto>.Validation(errors);
        }

        var tarifaAplicada = request.TarifaAplicada ?? tarifa?.Valor;
        var porcentajeDesperdicio = tarifa?.PorcentajeDesperdicio ?? 0m;

        var costoMateriaPrima = await ObtenerCostoMateriaPrimaAsync(loteCafeId, ct);
        var baseCalculada = await CalcularBaseAsync(
            concepto,
            lote,
            request.PresentacionCafeId,
            costoMateriaPrima,
            ct);

        if (request.BaseCantidad is not null)
        {
            baseCalculada = request.BaseCantidad;
        }

        ValidateBaseSegunConcepto(
            concepto,
            baseCalculada,
            costoMateriaPrima,
            nameof(RegistrarCostoLoteRequest.BaseCantidad),
            errors);

        if (concepto.BaseCalculo == BaseCalculoConcepto.PorcentajeVenta)
        {
            if (concepto.Etapa != EtapaCosto.Comercializacion)
            {
                AddError(
                    errors,
                    nameof(RegistrarCostoLoteRequest.ConceptoCostoId),
                    "El concepto porcentual de venta solo se permite en la etapa de comercialización.");
            }

            if (!await _costos.LoteTieneVentasAsync(loteCafeId, ct))
            {
                AddError(
                    errors,
                    nameof(RegistrarCostoLoteRequest.ConceptoCostoId),
                    "El concepto porcentual de venta requiere que el lote tenga ventas.");
            }

            var ingresosVendidos = await _costos.ObtenerIngresosVendidosLoteAsync(
                loteCafeId,
                ct);

            if (ingresosVendidos <= 0m)
            {
                AddError(
                    errors,
                    nameof(RegistrarCostoLoteRequest.BaseCantidad),
                    "No se pudieron determinar los ingresos vendidos del lote.");
            }
            else
            {
                // La base de una comisión/porcentaje de venta se congela con los
                // ingresos existentes al momento del registro.
                baseCalculada = CosteoReglas.RedondearMoneda(ingresosVendidos);
            }
        }

        if (errors.Count > 0)
        {
            return OperationResult<CostoLoteDto>.Validation(errors);
        }

        decimal monto;
        if (request.Monto is { } montoManual)
        {
            monto = CosteoReglas.RedondearMoneda(montoManual);
        }
        else
        {
            if (concepto.BaseCalculo == BaseCalculoConcepto.Manual)
            {
                return OperationResult<CostoLoteDto>.Validation(Error(
                    nameof(RegistrarCostoLoteRequest.Monto),
                    "Este concepto requiere un monto manual."));
            }

            if (tarifaAplicada is null)
            {
                return OperationResult<CostoLoteDto>.Validation(Error(
                    nameof(RegistrarCostoLoteRequest.TarifaConceptoId),
                    "No hay una tarifa vigente para el concepto y la fecha del costo. " +
                    "Registre una tarifa o envíe un monto manual."));
            }

            monto = CalcularMonto(
                concepto,
                tarifaAplicada.Value,
                baseCalculada,
                costoMateriaPrima,
                porcentajeDesperdicio);

            if (monto <= 0m &&
                concepto.BaseCalculo != BaseCalculoConcepto.FijoPorLote)
            {
                return OperationResult<CostoLoteDto>.Validation(Error(
                    nameof(RegistrarCostoLoteRequest.BaseCantidad),
                    "La base del concepto no permite calcular un monto mayor que cero."));
            }
        }

        if (tipoCosteo == TipoCosteo.Estimado)
        {
            var existentes = await _costos.ListActivosByLoteAsync(loteCafeId, ct);
            if (existentes.Any(c =>
                    c.TipoCosteo == TipoCosteo.Estimado &&
                    c.ConceptoCostoId == concepto.ConceptoCostoId &&
                    c.PresentacionCafeId == request.PresentacionCafeId &&
                    c.TipoCafeId == request.TipoCafeId))
            {
                return OperationResult<CostoLoteDto>.Validation(Error(
                    nameof(RegistrarCostoLoteRequest.TipoCosteo),
                    "Ya existe un estimado activo para ese concepto y SKU en el lote."));
            }
        }

        var costo = new CostoLote
        {
            LoteCafeId = loteCafeId,
            ConceptoCostoId = concepto.ConceptoCostoId,
            PresentacionCafeId = request.PresentacionCafeId,
            TipoCafeId = request.TipoCafeId,
            EtapaAplicada = concepto.Etapa,
            CategoriaAplicada = concepto.Categoria,
            ConceptoCodigoAplicado = concepto.Codigo,
            ConceptoNombreAplicado = concepto.Nombre,
            TipoCosteo = tipoCosteo,
            OrigenCosto = OrigenCosto.Manual,
            BaseCantidad = EsBaseCantidad(concepto.BaseCalculo) ? baseCalculada : null,
            TarifaAplicada = tarifaAplicada,
            PorcentajeDesperdicioAplicado = porcentajeDesperdicio,
            Monto = monto,
            FechaCosto = fechaCosto,
            EstadoCosto = EstadoCosto.Activo,
            ProveedorNombre = NormalizeOptionalText(request.ProveedorNombre),
            ReferenciaDocumento = NormalizeOptionalText(request.ReferenciaDocumento),
            Observacion = NormalizeOptionalText(request.Observacion),
            UsuarioId = usuarioId,
            CreadoEn = now,
        };

        try
        {
            await _costos.AddAsync(costo, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CostoLoteDto>.Conflict();
        }

        await LoadNavegacionesAsync(costo, ct);
        return OperationResult<CostoLoteDto>.Success(Map(costo));
    }

    public Task<OperationResult<CostoLoteDto>> ActualizarCostoAsync(
        int loteCafeId,
        int costoLoteId,
        ActualizarCostoLoteRequest request,
        CancellationToken ct) =>
        ActualizarCostoAsync(loteCafeId, costoLoteId, request, null, ct);

    public async Task<OperationResult<CostoLoteDto>> ActualizarCostoAsync(
        int loteCafeId,
        int costoLoteId,
        ActualizarCostoLoteRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CostoLoteDto>.NotFound();
        }

        var costo = await _costos.FindAsync(loteCafeId, costoLoteId, ct);
        if (costo is null)
        {
            return OperationResult<CostoLoteDto>.NotFound();
        }

        if (costo.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica)
        {
            return OperationResult<CostoLoteDto>.Validation(Error(
                nameof(CostoLote.CostoLoteId),
                "La materia prima automática no se edita. Registre un ajuste relacionado."));
        }

        if (costo.TipoCosteo == TipoCosteo.Ajuste)
        {
            return OperationResult<CostoLoteDto>.Validation(Error(
                nameof(CostoLote.CostoLoteId),
                "Los ajustes no se editan. Registre otro ajuste si necesita corregir el monto."));
        }

        if (costo.EstadoCosto != EstadoCosto.Activo)
        {
            return OperationResult<CostoLoteDto>.Validation(Error(
                nameof(CostoLote.CostoLoteId),
                "El costo está anulado y no se puede editar."));
        }

        if (await _costos.LoteTieneVentasAsync(loteCafeId, ct))
        {
            return OperationResult<CostoLoteDto>.Validation(Error(
                nameof(CostoLote.CostoLoteId),
                "El lote ya tiene ventas. Los costos no se pueden editar; registre un ajuste."));
        }

        var concepto = await _catalogosCosto.FindConceptoAsync(
            costo.ConceptoCostoId,
            ct);
        if (concepto is null)
        {
            return OperationResult<CostoLoteDto>.Validation(Error(
                nameof(CostoLote.ConceptoCostoId),
                "El concepto del costo ya no existe en el catálogo."));
        }

        var errors = new Dictionary<string, string[]>();

        var presentacionCafeId = request.PresentacionCafeId ?? costo.PresentacionCafeId;
        var tipoCafeId = request.TipoCafeId ?? costo.TipoCafeId;

        var presentacion = await ResolvePresentacionAsync(
            presentacionCafeId,
            nameof(ActualizarCostoLoteRequest.PresentacionCafeId),
            errors,
            ct);

        if (concepto.RequierePresentacion && presentacion is null)
        {
            AddError(
                errors,
                nameof(ActualizarCostoLoteRequest.PresentacionCafeId),
                "La presentación es obligatoria para este concepto.");
        }

        _ = await ResolveTipoCafeAsync(
            tipoCafeId,
            nameof(ActualizarCostoLoteRequest.TipoCafeId),
            errors,
            ct);

        var fechaCosto = request.FechaCosto?.Date ?? costo.FechaCosto.Date;
        ValidateFechaCosto(fechaCosto, lote, now, errors);

        ValidateBaseCantidad(
            request.BaseCantidad,
            nameof(ActualizarCostoLoteRequest.BaseCantidad),
            errors);
        ValidateMonto(request.Monto, nameof(ActualizarCostoLoteRequest.Monto), errors);
        ValidateTarifa(
            request.TarifaAplicada,
            nameof(ActualizarCostoLoteRequest.TarifaAplicada),
            errors);
        ValidateOptionalText(
            request.ProveedorNombre,
            150,
            nameof(ActualizarCostoLoteRequest.ProveedorNombre),
            errors);
        ValidateOptionalText(
            request.ReferenciaDocumento,
            100,
            nameof(ActualizarCostoLoteRequest.ReferenciaDocumento),
            errors);
        ValidateOptionalText(
            request.Observacion,
            250,
            nameof(ActualizarCostoLoteRequest.Observacion),
            errors);

        if (errors.Count > 0)
        {
            return OperationResult<CostoLoteDto>.Validation(errors);
        }

        TarifaConcepto? tarifa = null;
        if (request.TarifaConceptoId is not null)
        {
            tarifa = await ResolveTarifaAsync(
                concepto,
                request.TarifaConceptoId,
                presentacionCafeId,
                fechaCosto,
                nameof(ActualizarCostoLoteRequest.TarifaConceptoId),
                errors,
                ct);

            if (errors.Count > 0)
            {
                return OperationResult<CostoLoteDto>.Validation(errors);
            }
        }

        var tarifaAplicada = request.TarifaAplicada ?? tarifa?.Valor ?? costo.TarifaAplicada;
        var porcentajeDesperdicio = tarifa?.PorcentajeDesperdicio
            ?? costo.PorcentajeDesperdicioAplicado;
        var costoMateriaPrima = await ObtenerCostoMateriaPrimaAsync(loteCafeId, ct);

        var baseCalculada = request.BaseCantidad ?? costo.BaseCantidad;
        if (baseCalculada is null)
        {
            baseCalculada = await CalcularBaseAsync(
                concepto,
                lote,
                presentacionCafeId,
                costoMateriaPrima,
                ct);
        }

        ValidateBaseSegunConcepto(
            concepto,
            baseCalculada,
            costoMateriaPrima,
            nameof(ActualizarCostoLoteRequest.BaseCantidad),
            errors);

        if (errors.Count > 0)
        {
            return OperationResult<CostoLoteDto>.Validation(errors);
        }

        decimal monto;
        if (request.Monto is { } montoManual)
        {
            monto = CosteoReglas.RedondearMoneda(montoManual);
        }
        else if (concepto.BaseCalculo == BaseCalculoConcepto.Manual)
        {
            monto = costo.Monto;
        }
        else
        {
            if (tarifaAplicada is null)
            {
                return OperationResult<CostoLoteDto>.Validation(Error(
                    nameof(ActualizarCostoLoteRequest.TarifaConceptoId),
                    "No hay una tarifa vigente para recalcular el costo."));
            }

            monto = CalcularMonto(
                concepto,
                tarifaAplicada.Value,
                baseCalculada,
                costoMateriaPrima,
                porcentajeDesperdicio);

            if (monto <= 0m &&
                concepto.BaseCalculo != BaseCalculoConcepto.FijoPorLote)
            {
                return OperationResult<CostoLoteDto>.Validation(Error(
                    nameof(ActualizarCostoLoteRequest.BaseCantidad),
                    "La base del concepto no permite calcular un monto mayor que cero."));
            }
        }

        costo.PresentacionCafeId = presentacionCafeId;
        costo.PresentacionCafe = presentacion;
        costo.TipoCafeId = tipoCafeId;
        costo.BaseCantidad = EsBaseCantidad(concepto.BaseCalculo) ? baseCalculada : null;
        costo.TarifaAplicada = tarifaAplicada;
        costo.PorcentajeDesperdicioAplicado = porcentajeDesperdicio;
        costo.Monto = monto;
        costo.FechaCosto = fechaCosto;
        costo.OrigenCosto = OrigenCosto.Manual;
        costo.ProveedorNombre = request.ProveedorNombre is null
            ? costo.ProveedorNombre
            : NormalizeOptionalText(request.ProveedorNombre);
        costo.ReferenciaDocumento = request.ReferenciaDocumento is null
            ? costo.ReferenciaDocumento
            : NormalizeOptionalText(request.ReferenciaDocumento);
        costo.Observacion = request.Observacion is null
            ? costo.Observacion
            : NormalizeOptionalText(request.Observacion);
        costo.UsuarioId = usuarioId;
        costo.ActualizadoEn = now;

        try
        {
            await _costos.UpdateAsync(costo, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CostoLoteDto>.Conflict();
        }

        await LoadNavegacionesAsync(costo, ct);
        return OperationResult<CostoLoteDto>.Success(Map(costo));
    }

    public Task<OperationResult> AnularCostoAsync(
        int loteCafeId,
        int costoLoteId,
        CancellationToken ct) =>
        AnularCostoAsync(loteCafeId, costoLoteId, null, ct);

    public async Task<OperationResult> AnularCostoAsync(
        int loteCafeId,
        int costoLoteId,
        int? usuarioId,
        CancellationToken ct)
    {
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult.NotFound();
        }

        var costo = await _costos.FindAsync(loteCafeId, costoLoteId, ct);
        if (costo is null)
        {
            return OperationResult.NotFound();
        }

        if (costo.OrigenCosto == OrigenCosto.MateriaPrimaAutomatica)
        {
            return OperationResult.Validation(Error(
                nameof(CostoLote.CostoLoteId),
                "La materia prima automática no se elimina. Registre un ajuste relacionado."));
        }

        if (costo.EstadoCosto == EstadoCosto.Anulado)
        {
            return OperationResult.Success();
        }

        if (await _costos.LoteTieneVentasAsync(loteCafeId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(CostoLote.CostoLoteId),
                "El lote ya tiene ventas. Los costos no se pueden anular; registre un ajuste."));
        }

        costo.EstadoCosto = EstadoCosto.Anulado;
        costo.UsuarioId = usuarioId;
        costo.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            await _costos.UpdateAsync(costo, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public Task<OperationResult<CostoLoteDto>> RegistrarAjusteAsync(
        int loteCafeId,
        RegistrarAjusteCostoLoteRequest request,
        CancellationToken ct) =>
        RegistrarAjusteAsync(loteCafeId, request, null, ct);

    public async Task<OperationResult<CostoLoteDto>> RegistrarAjusteAsync(
        int loteCafeId,
        RegistrarAjusteCostoLoteRequest request,
        int? usuarioId,
        CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var lote = await _costos.FindLoteAsync(loteCafeId, ct);
        if (lote is null)
        {
            return OperationResult<CostoLoteDto>.NotFound();
        }

        var relacionado = await _costos.FindAsync(
            loteCafeId,
            request.CostoRelacionadoId,
            ct);
        if (relacionado is null)
        {
            return OperationResult<CostoLoteDto>.Validation(Error(
                nameof(RegistrarAjusteCostoLoteRequest.CostoRelacionadoId),
                "El costo relacionado no existe en el lote."));
        }

        if (relacionado.EstadoCosto != EstadoCosto.Activo)
        {
            return OperationResult<CostoLoteDto>.Validation(Error(
                nameof(RegistrarAjusteCostoLoteRequest.CostoRelacionadoId),
                "El costo relacionado está anulado y no admite ajustes."));
        }

        var errors = new Dictionary<string, string[]>();

        if (request.Monto is null)
        {
            AddError(
                errors,
                nameof(RegistrarAjusteCostoLoteRequest.Monto),
                "El monto del ajuste es requerido.");
        }
        else
        {
            var monto = CosteoReglas.RedondearMoneda(request.Monto.Value);
            if (monto == 0m)
            {
                AddError(
                    errors,
                    nameof(RegistrarAjusteCostoLoteRequest.Monto),
                    "El monto del ajuste no puede ser cero.");
            }
            else if (monto != request.Monto.Value)
            {
                AddError(
                    errors,
                    nameof(RegistrarAjusteCostoLoteRequest.Monto),
                    "El monto del ajuste no puede tener más de 2 decimales.");
            }
        }

        var motivo = NormalizeOptionalText(request.Motivo);
        if (motivo is null)
        {
            AddError(
                errors,
                nameof(RegistrarAjusteCostoLoteRequest.Motivo),
                "El motivo del ajuste es requerido.");
        }
        else if (motivo.Length > 250)
        {
            AddError(
                errors,
                nameof(RegistrarAjusteCostoLoteRequest.Motivo),
                "El motivo no puede exceder 250 caracteres.");
        }

        ValidateOptionalText(
            request.ProveedorNombre,
            150,
            nameof(RegistrarAjusteCostoLoteRequest.ProveedorNombre),
            errors);
        ValidateOptionalText(
            request.ReferenciaDocumento,
            100,
            nameof(RegistrarAjusteCostoLoteRequest.ReferenciaDocumento),
            errors);

        var fechaCosto = (request.FechaCosto ?? now).Date;
        ValidateFechaCosto(fechaCosto, lote, now, errors);

        if (errors.Count > 0)
        {
            return OperationResult<CostoLoteDto>.Validation(errors);
        }

        var ajuste = new CostoLote
        {
            LoteCafeId = loteCafeId,
            ConceptoCostoId = relacionado.ConceptoCostoId,
            PresentacionCafeId = relacionado.PresentacionCafeId,
            TipoCafeId = relacionado.TipoCafeId,
            EtapaAplicada = relacionado.EtapaAplicada,
            CategoriaAplicada = relacionado.CategoriaAplicada,
            ConceptoCodigoAplicado = relacionado.ConceptoCodigoAplicado,
            ConceptoNombreAplicado = relacionado.ConceptoNombreAplicado,
            TipoCosteo = TipoCosteo.Ajuste,
            OrigenCosto = OrigenCosto.Ajuste,
            CostoRelacionadoId = relacionado.CostoLoteId,
            BaseCantidad = null,
            TarifaAplicada = null,
            PorcentajeDesperdicioAplicado = 0m,
            Monto = CosteoReglas.RedondearMoneda(request.Monto!.Value),
            FechaCosto = fechaCosto,
            EstadoCosto = EstadoCosto.Activo,
            ProveedorNombre = NormalizeOptionalText(request.ProveedorNombre),
            ReferenciaDocumento = NormalizeOptionalText(request.ReferenciaDocumento),
            Observacion = motivo,
            UsuarioId = usuarioId,
            CreadoEn = now,
        };

        try
        {
            await _costos.AddAsync(ajuste, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<CostoLoteDto>.Conflict();
        }

        await LoadNavegacionesAsync(ajuste, ct);
        return OperationResult<CostoLoteDto>.Success(Map(ajuste));
    }

    /// <summary>
    /// Anula todos los costos activos del lote cuando este se elimina. No borra
    /// filas: conserva el ledger y su auditoría.
    /// </summary>
    public Task<int> AnularCostosLoteAsync(
        int loteCafeId,
        CancellationToken ct) =>
        AnularCostosLoteAsync(loteCafeId, null, ct);

    public async Task<int> AnularCostosLoteAsync(
        int loteCafeId,
        int? usuarioId,
        CancellationToken ct)
    {
        var rows = await _costos.ListActivosByLoteAsync(loteCafeId, ct);
        if (rows.Count == 0)
        {
            return 0;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var row in rows)
        {
            row.EstadoCosto = EstadoCosto.Anulado;
            row.UsuarioId = usuarioId;
            row.ActualizadoEn = now;
            await _costos.UpdateAsync(row, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return rows.Count;
    }

    private async Task<int> GenerarMateriaPrimaAsync(
        LoteCafeTerminado lote,
        ConceptoCosto materiaPrima,
        List<CostoLote> existentes,
        DateTime now,
        CancellationToken ct)
    {
        var consumos = await _costos.ListConsumosLoteAsync(lote.LoteCafeId, ct);
        var movimientosConCosto = existentes
            .Where(c => c.MovimientoInventarioCompraCafeId.HasValue)
            .Select(c => c.MovimientoInventarioCompraCafeId!.Value)
            .ToHashSet();

        var agregados = 0;
        foreach (var consumo in consumos)
        {
            if (!movimientosConCosto.Add(consumo.MovimientoInventarioCompraCafeId))
            {
                continue;
            }

            var costoKg = CosteoReglas.CalcularCostoKgCompra(
                consumo.TotalPagar,
                consumo.PesoInicialKg,
                consumo.PesoFinalKg,
                consumo.SecadoCompleto);

            var baseCantidad = CosteoReglas.RedondearKg(consumo.PesoConsumidoKg);
            var costo = new CostoLote
            {
                LoteCafeId = lote.LoteCafeId,
                ConceptoCostoId = materiaPrima.ConceptoCostoId,
                EtapaAplicada = materiaPrima.Etapa,
                CategoriaAplicada = materiaPrima.Categoria,
                ConceptoCodigoAplicado = materiaPrima.Codigo,
                ConceptoNombreAplicado = materiaPrima.Nombre,
                TipoCosteo = TipoCosteo.Real,
                OrigenCosto = OrigenCosto.MateriaPrimaAutomatica,
                MovimientoInventarioCompraCafeId =
                    consumo.MovimientoInventarioCompraCafeId,
                BaseCantidad = baseCantidad,
                TarifaAplicada = costoKg,
                PorcentajeDesperdicioAplicado = 0m,
                Monto = CosteoReglas.RedondearMoneda(baseCantidad * costoKg),
                FechaCosto = consumo.FechaMovimiento.Date,
                EstadoCosto = EstadoCosto.Activo,
                Observacion = "Costo real de materia prima del consumo.",
                CreadoEn = now,
            };

            await _costos.AddAsync(costo, ct);
            existentes.Add(costo);
            agregados++;
        }

        return agregados;
    }

    private async Task<int> GenerarEstimadosAsync(
        LoteCafeTerminado lote,
        IReadOnlyList<ConceptoCosto> conceptos,
        List<CostoLote> existentes,
        decimal costoMateriaPrima,
        DateTime now,
        CancellationToken ct)
    {
        var ingresos = await _costos.ListIngresosProduccionInicialAsync(
            lote.LoteCafeId,
            ct);

        var totalUnidades = ingresos.Sum(x => x.CantidadPaquetes);
        var totalKgProducidos = CosteoReglas.RedondearKg(
            lote.PesoProducidoKg ?? ingresos.Sum(x => x.PesoNetoKg));
        var totalKgMateriaPrima = CosteoReglas.RedondearKg(
            lote.PesoMateriaPrimaKg ??
            (await _costos.ListConsumosLoteAsync(lote.LoteCafeId, ct))
                .Sum(x => x.PesoConsumidoKg));

        var agregados = 0;
        foreach (var concepto in conceptos.Where(c =>
                     c.GeneraEstimadoAutomatico &&
                     c.Estado == EstadoCatalogoCafe.Activo &&
                     !c.EsSistema))
        {
            if (concepto.BaseCalculo == BaseCalculoConcepto.PorcentajeVenta ||
                concepto.BaseCalculo == BaseCalculoConcepto.Manual)
            {
                continue;
            }

            if (concepto.RequierePresentacion)
            {
                foreach (var presentacion in ingresos
                             .GroupBy(x => new
                             {
                                 x.PresentacionCafeId,
                                 x.PresentacionCodigo,
                             })
                             .OrderBy(x => x.Key.PresentacionCodigo))
                {
                    if (concepto.BaseCalculo != BaseCalculoConcepto.PorUnidadEmpacada)
                    {
                        _logger.LogWarning(
                            "El concepto {Codigo} exige presentación pero su base {Base} no es por unidad empacada; no se generó el estimado del lote {LoteCafeId}.",
                            concepto.Codigo,
                            concepto.BaseCalculo,
                            lote.LoteCafeId);
                        continue;
                    }

                    var unidades = presentacion.Sum(x => x.CantidadPaquetes);
                    if (unidades <= 0)
                    {
                        continue;
                    }

                    agregados += await AgregarEstimadoAsync(
                        lote,
                        concepto,
                        presentacion.Key.PresentacionCafeId,
                        null,
                        unidades,
                        costoMateriaPrima,
                        existentes,
                        now,
                        ct);
                }

                continue;
            }

            decimal? baseCantidad = concepto.BaseCalculo switch
            {
                BaseCalculoConcepto.FijoPorLote => null,
                BaseCalculoConcepto.PorKgMateriaPrima => totalKgMateriaPrima,
                BaseCalculoConcepto.PorKgProducido => totalKgProducidos,
                BaseCalculoConcepto.PorUnidadEmpacada => totalUnidades,
                BaseCalculoConcepto.PorcentajeCostoMateriaPrima => null,
                _ => null,
            };

            if (concepto.BaseCalculo is
                    BaseCalculoConcepto.PorKgMateriaPrima or
                    BaseCalculoConcepto.PorKgProducido or
                    BaseCalculoConcepto.PorUnidadEmpacada &&
                baseCantidad is null or <= 0m)
            {
                continue;
            }

            if (concepto.BaseCalculo == BaseCalculoConcepto.PorcentajeCostoMateriaPrima &&
                costoMateriaPrima <= 0m)
            {
                continue;
            }

            agregados += await AgregarEstimadoAsync(
                lote,
                concepto,
                null,
                null,
                baseCantidad,
                costoMateriaPrima,
                existentes,
                now,
                ct);
        }

        return agregados;
    }

    private async Task<int> AgregarEstimadoAsync(
        LoteCafeTerminado lote,
        ConceptoCosto concepto,
        int? presentacionCafeId,
        int? tipoCafeId,
        decimal? baseCantidad,
        decimal costoMateriaPrima,
        List<CostoLote> existentes,
        DateTime now,
        CancellationToken ct)
    {
        if (existentes.Any(c =>
                c.TipoCosteo == TipoCosteo.Estimado &&
                c.ConceptoCostoId == concepto.ConceptoCostoId &&
                c.PresentacionCafeId == presentacionCafeId &&
                c.TipoCafeId == tipoCafeId))
        {
            return 0;
        }

        var tarifa = await BuscarTarifaVigenteAsync(
            concepto.ConceptoCostoId,
            presentacionCafeId,
            lote.FechaProduccion.Date,
            ct);

        if (tarifa is null)
        {
            // La ausencia de tarifa no bloquea el alta del lote: la alerta de
            // costeo pendiente la detecta al revisar la hoja del lote.
            _logger.LogWarning(
                "No se generó el estimado del concepto {Codigo} para el lote {LoteCafeId}: no hay tarifa vigente al {Fecha:yyyy-MM-dd}.",
                concepto.Codigo,
                lote.LoteCafeId,
                lote.FechaProduccion.Date);
            return 0;
        }

        var monto = CalcularMonto(
            concepto,
            tarifa.Valor,
            baseCantidad,
            costoMateriaPrima,
            tarifa.PorcentajeDesperdicio);

        if (monto <= 0m &&
            concepto.BaseCalculo != BaseCalculoConcepto.FijoPorLote)
        {
            return 0;
        }

        var costo = new CostoLote
        {
            LoteCafeId = lote.LoteCafeId,
            ConceptoCostoId = concepto.ConceptoCostoId,
            PresentacionCafeId = presentacionCafeId,
            TipoCafeId = tipoCafeId,
            EtapaAplicada = concepto.Etapa,
            CategoriaAplicada = concepto.Categoria,
            ConceptoCodigoAplicado = concepto.Codigo,
            ConceptoNombreAplicado = concepto.Nombre,
            TipoCosteo = TipoCosteo.Estimado,
            OrigenCosto = OrigenCosto.EstimadoAutomatico,
            BaseCantidad = EsBaseCantidad(concepto.BaseCalculo) ? baseCantidad : null,
            TarifaAplicada = tarifa.Valor,
            PorcentajeDesperdicioAplicado = tarifa.PorcentajeDesperdicio,
            Monto = monto,
            FechaCosto = lote.FechaProduccion.Date,
            EstadoCosto = EstadoCosto.Activo,
            Observacion = "Estimado automático generado con la tarifa vigente.",
            CreadoEn = now,
        };

        await _costos.AddAsync(costo, ct);
        existentes.Add(costo);
        return 1;
    }

    private static decimal CalcularMonto(
        ConceptoCosto concepto,
        decimal tarifa,
        decimal? baseCantidad,
        decimal costoMateriaPrima,
        decimal porcentajeDesperdicio) =>
        CosteoReglas.CalcularMontoConcepto(
            concepto.BaseCalculo,
            tarifa,
            baseCantidad ?? 0m,
            costoMateriaPrima,
            porcentajeDesperdicio);

    private async Task<decimal> ObtenerCostoMateriaPrimaAsync(
        int loteCafeId,
        CancellationToken ct)
    {
        var conceptos = await _catalogosCosto.ListConceptosAsync(ct);
        var materiaPrima = conceptos.FirstOrDefault(c =>
            string.Equals(c.Codigo, CodigoMateriaPrima, StringComparison.Ordinal));

        if (materiaPrima is null)
        {
            return 0m;
        }

        var rows = await _costos.ListActivosByLoteAsync(loteCafeId, ct);
        return CosteoReglas.RedondearMoneda(rows
            .Where(c => c.ConceptoCostoId == materiaPrima.ConceptoCostoId)
            .Sum(c => c.Monto));
    }

    private async Task<decimal?> CalcularBaseAsync(
        ConceptoCosto concepto,
        LoteCafeTerminado lote,
        int? presentacionCafeId,
        decimal costoMateriaPrima,
        CancellationToken ct)
    {
        switch (concepto.BaseCalculo)
        {
            case BaseCalculoConcepto.PorKgMateriaPrima:
                return CosteoReglas.RedondearKg(lote.PesoMateriaPrimaKg ?? 0m);

            case BaseCalculoConcepto.PorKgProducido:
                return lote.PesoProducidoKg is { } pesoProducido
                    ? CosteoReglas.RedondearKg(pesoProducido)
                    : null;

            case BaseCalculoConcepto.PorUnidadEmpacada:
            {
                var ingresos = await _costos.ListIngresosProduccionInicialAsync(
                    lote.LoteCafeId,
                    ct);

                var unidades = presentacionCafeId is { } id
                    ? ingresos
                        .Where(x => x.PresentacionCafeId == id)
                        .Sum(x => x.CantidadPaquetes)
                    : ingresos.Sum(x => x.CantidadPaquetes);

                return unidades;
            }

            case BaseCalculoConcepto.PorcentajeCostoMateriaPrima:
                return costoMateriaPrima;

            case BaseCalculoConcepto.PorcentajeVenta:
                return CosteoReglas.RedondearMoneda(
                    await _costos.ObtenerIngresosVendidosLoteAsync(lote.LoteCafeId, ct));

            default:
                return null;
        }
    }

    private async Task<TarifaConcepto?> ResolveTarifaAsync(
        ConceptoCosto concepto,
        int? tarifaConceptoId,
        int? presentacionCafeId,
        DateTime fechaCosto,
        string key,
        Dictionary<string, string[]> errors,
        CancellationToken ct)
    {
        if (tarifaConceptoId is { } id)
        {
            var tarifa = await _catalogosCosto.FindTarifaAsync(id, ct);
            if (tarifa is null ||
                tarifa.Estado != EstadoCatalogoCafe.Activo ||
                tarifa.ConceptoCostoId != concepto.ConceptoCostoId ||
                tarifa.PresentacionCafeId != presentacionCafeId)
            {
                AddError(
                    errors,
                    key,
                    "La tarifa no existe, no está activa o no corresponde al concepto y la presentación.");
                return null;
            }

            if (!EstaVigente(tarifa, fechaCosto))
            {
                AddError(
                    errors,
                    key,
                    "La tarifa seleccionada no está vigente en la fecha del costo.");
                return null;
            }

            return tarifa;
        }

        return await BuscarTarifaVigenteAsync(
            concepto.ConceptoCostoId,
            presentacionCafeId,
            fechaCosto,
            ct);
    }

    private async Task<TarifaConcepto?> BuscarTarifaVigenteAsync(
        int conceptoCostoId,
        int? presentacionCafeId,
        DateTime fecha,
        CancellationToken ct)
    {
        var tarifas = await _catalogosCosto.ListTarifasActivasAsync(
            conceptoCostoId,
            presentacionCafeId,
            ct);

        return tarifas
            .Where(t => EstaVigente(t, fecha))
            .OrderByDescending(t => t.VigenteDesde)
            .ThenByDescending(t => t.TarifaConceptoId)
            .FirstOrDefault();
    }

    private static bool EstaVigente(TarifaConcepto tarifa, DateTime fecha) =>
        tarifa.VigenteDesde.Date <= fecha.Date &&
        (tarifa.VigenteHasta is null || tarifa.VigenteHasta.Value.Date >= fecha.Date);

    private async Task<PresentacionCafe?> ResolvePresentacionAsync(
        int? presentacionCafeId,
        string key,
        Dictionary<string, string[]> errors,
        CancellationToken ct)
    {
        if (presentacionCafeId is not { } id)
        {
            return null;
        }

        var presentacion = await _catalogosCafe.FindPresentacionAsync(id, ct);
        if (presentacion is null || presentacion.Estado != EstadoCatalogoCafe.Activo)
        {
            AddError(errors, key, "La presentación no existe o no está activa.");
            return null;
        }

        return presentacion;
    }

    private async Task<TipoCafe?> ResolveTipoCafeAsync(
        int? tipoCafeId,
        string key,
        Dictionary<string, string[]> errors,
        CancellationToken ct)
    {
        if (tipoCafeId is not { } id)
        {
            return null;
        }

        var tipo = await _catalogosCafe.FindTipoCafeAsync(id, ct);
        if (tipo is null || tipo.Estado != EstadoCatalogoCafe.Activo)
        {
            AddError(errors, key, "El tipo de café no existe o no está activo.");
            return null;
        }

        return tipo;
    }

    private async Task LoadNavegacionesAsync(CostoLote costo, CancellationToken ct)
    {
        costo.ConceptoCosto ??= await _catalogosCosto.FindConceptoAsync(
            costo.ConceptoCostoId,
            ct);

        if (costo.PresentacionCafeId is { } presentacionId)
        {
            costo.PresentacionCafe ??= await _catalogosCafe.FindPresentacionAsync(
                presentacionId,
                ct);
        }

        if (costo.TipoCafeId is { } tipoCafeId)
        {
            costo.TipoCafe ??= await _catalogosCafe.FindTipoCafeAsync(tipoCafeId, ct);
        }
    }

    private static void ValidateFechaCosto(
        DateTime fechaCosto,
        LoteCafeTerminado lote,
        DateTime now,
        Dictionary<string, string[]> errors)
    {
        if (fechaCosto > now.Date)
        {
            AddError(
                errors,
                nameof(RegistrarCostoLoteRequest.FechaCosto),
                "La fecha del costo no puede ser futura.");
        }

        if (fechaCosto < lote.FechaProduccion.Date)
        {
            AddError(
                errors,
                nameof(RegistrarCostoLoteRequest.FechaCosto),
                "La fecha del costo no puede ser anterior a la fecha de producción del lote.");
        }
    }

    private static void ValidateBaseCantidad(
        decimal? baseCantidad,
        string key,
        Dictionary<string, string[]> errors)
    {
        if (baseCantidad is null)
        {
            return;
        }

        if (baseCantidad < 0m)
        {
            AddError(errors, key, "La base no puede ser negativa.");
        }
        else if (CosteoReglas.RedondearKg(baseCantidad.Value) != baseCantidad.Value)
        {
            AddError(errors, key, "La base no puede tener más de 3 decimales.");
        }
    }

    private static void ValidateMonto(
        decimal? monto,
        string key,
        Dictionary<string, string[]> errors)
    {
        if (monto is null)
        {
            return;
        }

        if (monto < 0m)
        {
            AddError(errors, key, "El monto no puede ser negativo.");
        }
        else if (CosteoReglas.RedondearMoneda(monto.Value) != monto.Value)
        {
            AddError(errors, key, "El monto no puede tener más de 2 decimales.");
        }
    }

    private static void ValidateTarifa(
        decimal? tarifa,
        string key,
        Dictionary<string, string[]> errors)
    {
        if (tarifa is null)
        {
            return;
        }

        if (tarifa < 0m)
        {
            AddError(errors, key, "La tarifa no puede ser negativa.");
        }
        else if (CosteoReglas.RedondearTarifa(tarifa.Value) != tarifa.Value)
        {
            AddError(errors, key, "La tarifa no puede tener más de 4 decimales.");
        }
    }

    private static void ValidateOptionalText(
        string? value,
        int maxLength,
        string key,
        Dictionary<string, string[]> errors)
    {
        if (value is null)
        {
            return;
        }

        if (value.Trim().Length > maxLength)
        {
            AddError(errors, key, $"El texto no puede exceder {maxLength} caracteres.");
        }
    }

    private static void ValidateBaseSegunConcepto(
        ConceptoCosto concepto,
        decimal? baseCantidad,
        decimal costoMateriaPrima,
        string key,
        Dictionary<string, string[]> errors)
    {
        switch (concepto.BaseCalculo)
        {
            case BaseCalculoConcepto.PorKgMateriaPrima:
            case BaseCalculoConcepto.PorKgProducido:
            case BaseCalculoConcepto.PorUnidadEmpacada:
                if (baseCantidad is null or <= 0m)
                {
                    AddError(
                        errors,
                        key,
                        "La base del concepto debe ser mayor que cero para este lote.");
                }
                break;

            case BaseCalculoConcepto.PorcentajeCostoMateriaPrima:
                if (costoMateriaPrima <= 0m)
                {
                    AddError(
                        errors,
                        key,
                        "El lote no tiene costo de materia prima registrado para aplicar este porcentaje.");
                }
                break;
        }
    }

    private static bool EsBaseCantidad(BaseCalculoConcepto baseCalculo) =>
        baseCalculo is
            BaseCalculoConcepto.PorKgMateriaPrima or
            BaseCalculoConcepto.PorKgProducido or
            BaseCalculoConcepto.PorUnidadEmpacada or
            BaseCalculoConcepto.PorcentajeVenta;

    private static CostoLoteDto Map(CostoLote costo) =>
        new()
        {
            CostoLoteId = costo.CostoLoteId,
            LoteCafeId = costo.LoteCafeId,
            ConceptoCostoId = costo.ConceptoCostoId,
            ConceptoCodigoAplicado = costo.ConceptoCodigoAplicado,
            ConceptoNombreAplicado = costo.ConceptoNombreAplicado,
            PresentacionCafeId = costo.PresentacionCafeId,
            PresentacionCodigo = costo.PresentacionCafe?.Codigo,
            PresentacionNombre = costo.PresentacionCafe?.Nombre,
            TipoCafeId = costo.TipoCafeId,
            TipoCafeCodigo = costo.TipoCafe?.Codigo,
            TipoCafeNombre = costo.TipoCafe?.Nombre,
            EtapaAplicada = costo.EtapaAplicada,
            CategoriaAplicada = costo.CategoriaAplicada,
            TipoCosteo = costo.TipoCosteo,
            OrigenCosto = costo.OrigenCosto,
            MovimientoInventarioCompraCafeId =
                costo.MovimientoInventarioCompraCafeId,
            CostoRelacionadoId = costo.CostoRelacionadoId,
            BaseCantidad = costo.BaseCantidad,
            TarifaAplicada = costo.TarifaAplicada,
            PorcentajeDesperdicioAplicado = costo.PorcentajeDesperdicioAplicado,
            Monto = costo.Monto,
            FechaCosto = costo.FechaCosto,
            EstadoCosto = costo.EstadoCosto,
            ProveedorNombre = costo.ProveedorNombre,
            ReferenciaDocumento = costo.ReferenciaDocumento,
            Observacion = costo.Observacion,
            UsuarioId = costo.UsuarioId,
            CreadoEn = costo.CreadoEn,
            ActualizadoEn = costo.ActualizadoEn,
        };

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
}
