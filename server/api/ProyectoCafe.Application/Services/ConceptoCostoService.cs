using ProyectoCafe.Application.Abstractions.Persistence;
using ProyectoCafe.Application.Common;
using ProyectoCafe.Application.DTOs.Costos;
using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Application.Services;

/// <summary>
/// Casos de uso del catálogo configurable de conceptos de costo, su historial de
/// tarifas con vigencia y los parámetros globales de costeo. Esta fase no calcula
/// costos de lotes ni modifica ventas.
/// </summary>
public sealed class ConceptoCostoService(
    ICatalogoCostoRepository catalogos,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private readonly ICatalogoCostoRepository _catalogos = catalogos;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<IReadOnlyList<ConceptoCostoDto>> GetConceptosAsync(CancellationToken ct)
    {
        var conceptos = await _catalogos.ListConceptosAsync(ct);
        return conceptos.Select(MapConcepto).ToArray();
    }

    public async Task<OperationResult<ConceptoCostoDto>> GetConceptoAsync(
        int conceptoCostoId,
        CancellationToken ct)
    {
        var concepto = await _catalogos.FindConceptoAsync(conceptoCostoId, ct);
        return concepto is null
            ? OperationResult<ConceptoCostoDto>.NotFound()
            : OperationResult<ConceptoCostoDto>.Success(MapConcepto(concepto));
    }

    public async Task<OperationResult<int>> CreateConceptoAsync(
        UpsertConceptoCostoRequest request,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (!TryNormalizeConcepto(request, isUpdate: false, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        if (await _catalogos.ConceptoCodigoExistsAsync(data.Codigo!, null, ct))
        {
            return OperationResult<int>.Validation(Error(
                nameof(UpsertConceptoCostoRequest.Codigo),
                "Ya existe un concepto de costo con ese código."));
        }

        var concepto = new ConceptoCosto
        {
            Codigo = data.Codigo!,
            Nombre = data.Nombre!,
            Descripcion = data.Descripcion,
            Etapa = data.Etapa ?? EtapaCosto.Produccion,
            Categoria = data.Categoria ?? CategoriaCosto.Otro,
            BaseCalculo = data.BaseCalculo ?? BaseCalculoConcepto.Manual,
            MetodoDistribucion = data.MetodoDistribucion ?? MetodoDistribucionCosto.NoDistribuir,
            RequierePresentacion = data.RequierePresentacion ?? false,
            GeneraEstimadoAutomatico = data.GeneraEstimadoAutomatico ?? false,
            EsSistema = false,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            Orden = data.Orden ?? 0,
            CreadoPorUsuarioId = usuarioId,
            CreadoEn = now,
        };

        try
        {
            await _catalogos.AddConceptoAsync(concepto, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(concepto.ConceptoCostoId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateConceptoAsync(
        int conceptoCostoId,
        UpsertConceptoCostoRequest request,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var concepto = await _catalogos.FindConceptoAsync(conceptoCostoId, ct);
        if (concepto is null)
        {
            return OperationResult.NotFound();
        }

        if (!TryNormalizeConcepto(request, isUpdate: true, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        if (concepto.EsSistema)
        {
            AddError(
                errors,
                nameof(ConceptoCosto.EsSistema),
                "El concepto de sistema no se puede modificar.");
            ValidateSystemConceptChanges(concepto, data, errors);
        }

        if (errors.Count > 0)
        {
            return OperationResult.Validation(errors);
        }

        if (data.Codigo is not null &&
            await _catalogos.ConceptoCodigoExistsAsync(data.Codigo, conceptoCostoId, ct))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertConceptoCostoRequest.Codigo),
                "Ya existe un concepto de costo con ese código."));
        }

        var etapa = data.Etapa ?? concepto.Etapa;
        var baseCalculo = data.BaseCalculo ?? concepto.BaseCalculo;
        if (baseCalculo == BaseCalculoConcepto.PorcentajeVenta &&
            etapa != EtapaCosto.Comercializacion)
        {
            return OperationResult.Validation(Error(
                nameof(UpsertConceptoCostoRequest.BaseCalculo),
                "La base PorcentajeVenta solo se permite en la etapa de comercialización."));
        }

        if (data.RequierePresentacion == true &&
            !concepto.RequierePresentacion &&
            (await _catalogos.ListTarifasAsync(conceptoCostoId, ct))
                .Any(t => t.PresentacionCafeId is null))
        {
            return OperationResult.Validation(Error(
                nameof(UpsertConceptoCostoRequest.RequierePresentacion),
                "No se puede exigir presentación mientras existan tarifas sin presentación."));
        }

        if (data.Codigo is not null)
        {
            concepto.Codigo = data.Codigo;
        }

        if (data.Nombre is not null)
        {
            concepto.Nombre = data.Nombre;
        }

        if (data.DescripcionProvided)
        {
            concepto.Descripcion = data.Descripcion;
        }

        if (data.Etapa is { } nuevaEtapa)
        {
            concepto.Etapa = nuevaEtapa;
        }

        if (data.Categoria is { } nuevaCategoria)
        {
            concepto.Categoria = nuevaCategoria;
        }

        if (data.BaseCalculo is { } nuevaBase)
        {
            concepto.BaseCalculo = nuevaBase;
        }

        if (data.MetodoDistribucion is { } nuevoMetodo)
        {
            concepto.MetodoDistribucion = nuevoMetodo;
        }

        if (data.RequierePresentacion is { } requierePresentacion)
        {
            concepto.RequierePresentacion = requierePresentacion;
        }

        if (data.GeneraEstimadoAutomatico is { } generaEstimado)
        {
            concepto.GeneraEstimadoAutomatico = generaEstimado;
        }

        if (data.Estado is { } estado)
        {
            concepto.Estado = estado;
        }

        if (data.Orden is { } orden)
        {
            concepto.Orden = orden;
        }

        concepto.ActualizadoPorUsuarioId = usuarioId;
        concepto.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public async Task<OperationResult> DeleteConceptoAsync(
        int conceptoCostoId,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var concepto = await _catalogos.FindConceptoAsync(conceptoCostoId, ct);
        if (concepto is null)
        {
            return OperationResult.NotFound();
        }

        if (concepto.EsSistema)
        {
            return OperationResult.Validation(Error(
                nameof(ConceptoCosto.EsSistema),
                "El concepto de sistema no se puede eliminar."));
        }

        var tieneTarifas = await _catalogos.ConceptoTieneTarifasAsync(conceptoCostoId, ct);
        var tieneCostos = await _catalogos.ConceptoTieneCostosAsociadosAsync(conceptoCostoId, ct);

        concepto.Estado = tieneTarifas || tieneCostos
            ? EstadoCatalogoCafe.Inactivo
            : EstadoCatalogoCafe.Eliminado;
        concepto.ActualizadoPorUsuarioId = usuarioId;
        concepto.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public async Task<OperationResult<ResultadoPlantillaConceptosDto>> CreatePlantillaAsync(
        CancellationToken ct,
        int? usuarioId = null)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var existentes = new HashSet<string>(
            await _catalogos.ListConceptoCodigosAsync(ct),
            StringComparer.OrdinalIgnoreCase);
        var codigosExistentes = new List<string>();
        var creados = new List<ConceptoCosto>();

        foreach (var definicion in PlantillaConceptos)
        {
            if (existentes.Contains(definicion.Codigo))
            {
                codigosExistentes.Add(definicion.Codigo);
                continue;
            }

            var concepto = new ConceptoCosto
            {
                Codigo = definicion.Codigo,
                Nombre = definicion.Nombre,
                Descripcion = definicion.Descripcion,
                Etapa = definicion.Etapa,
                Categoria = definicion.Categoria,
                BaseCalculo = definicion.BaseCalculo,
                MetodoDistribucion = definicion.MetodoDistribucion,
                RequierePresentacion = definicion.RequierePresentacion,
                GeneraEstimadoAutomatico = definicion.GeneraEstimadoAutomatico,
                EsSistema = definicion.EsSistema,
                Estado = EstadoCatalogoCafe.Activo,
                Orden = definicion.Orden,
                CreadoPorUsuarioId = usuarioId,
                CreadoEn = now,
            };

            await _catalogos.AddConceptoAsync(concepto, ct);
            existentes.Add(definicion.Codigo);
            creados.Add(concepto);
        }

        if (creados.Count > 0)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync(ct);
            }
            catch (ConcurrencyConflictException)
            {
                return OperationResult<ResultadoPlantillaConceptosDto>.Conflict();
            }
        }

        return OperationResult<ResultadoPlantillaConceptosDto>.Success(
            new ResultadoPlantillaConceptosDto
            {
                Creados = creados.Count,
                Existentes = codigosExistentes.Count,
                CodigosExistentes = codigosExistentes,
                Conceptos = creados.Select(MapConcepto).ToArray(),
            });
    }

    public async Task<IReadOnlyList<TarifaConceptoDto>> GetTarifasAsync(
        int conceptoCostoId,
        CancellationToken ct)
    {
        var tarifas = await _catalogos.ListTarifasAsync(conceptoCostoId, ct);
        return tarifas.Select(MapTarifa).ToArray();
    }

    public async Task<OperationResult<TarifaConceptoDto>> GetTarifaAsync(
        int tarifaConceptoId,
        CancellationToken ct)
    {
        var tarifa = await _catalogos.FindTarifaAsync(tarifaConceptoId, ct);
        return tarifa is null
            ? OperationResult<TarifaConceptoDto>.NotFound()
            : OperationResult<TarifaConceptoDto>.Success(MapTarifa(tarifa));
    }

    public async Task<OperationResult<int>> CreateTarifaAsync(
        int conceptoCostoId,
        UpsertTarifaConceptoRequest request,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var concepto = await _catalogos.FindConceptoAsync(conceptoCostoId, ct);
        if (concepto is null)
        {
            return OperationResult<int>.NotFound();
        }

        if (!TryNormalizeTarifa(request, concepto, isUpdate: false, out var data, out var errors))
        {
            return OperationResult<int>.Validation(errors);
        }

        PresentacionCafe? presentacion = null;
        if (data.PresentacionCafeId is { } presentacionCafeId)
        {
            presentacion = await _catalogos.FindPresentacionActivaAsync(presentacionCafeId, ct);
            if (presentacion is null)
            {
                return OperationResult<int>.Validation(Error(
                    nameof(UpsertTarifaConceptoRequest.PresentacionCafeId),
                    "La presentación no existe o está inactiva."));
            }
        }

        var tarifa = new TarifaConcepto
        {
            ConceptoCostoId = conceptoCostoId,
            ConceptoCosto = concepto,
            PresentacionCafeId = data.PresentacionCafeId,
            PresentacionCafe = presentacion,
            Valor = data.Valor,
            PorcentajeDesperdicio = data.PorcentajeDesperdicio,
            VigenteDesde = data.VigenteDesde ?? default,
            VigenteHasta = data.VigenteHasta,
            Estado = data.Estado ?? EstadoCatalogoCafe.Activo,
            Observacion = data.Observacion,
            CreadoPorUsuarioId = usuarioId,
            CreadoEn = now,
        };

        if (tarifa.Estado == EstadoCatalogoCafe.Activo)
        {
            var activas = await _catalogos.ListTarifasActivasAsync(
                conceptoCostoId,
                tarifa.PresentacionCafeId,
                ct);

            foreach (var anterior in activas)
            {
                if (!SeSolapan(
                        anterior.VigenteDesde,
                        anterior.VigenteHasta,
                        tarifa.VigenteDesde,
                        tarifa.VigenteHasta))
                {
                    continue;
                }

                if (anterior.VigenteDesde >= tarifa.VigenteDesde)
                {
                    return OperationResult<int>.Validation(Error(
                        nameof(UpsertTarifaConceptoRequest.VigenteDesde),
                        "La vigencia se solapa con una tarifa activa existente."));
                }

                anterior.VigenteHasta = tarifa.VigenteDesde.AddDays(-1);
                anterior.ActualizadoPorUsuarioId = usuarioId;
                anterior.ActualizadoEn = now;
            }
        }

        try
        {
            await _catalogos.AddTarifaAsync(tarifa, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<int>.Success(tarifa.TarifaConceptoId);
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<int>.Conflict();
        }
    }

    public async Task<OperationResult> UpdateTarifaAsync(
        int tarifaConceptoId,
        UpsertTarifaConceptoRequest request,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var tarifa = await _catalogos.FindTarifaAsync(tarifaConceptoId, ct);
        if (tarifa is null)
        {
            return OperationResult.NotFound();
        }

        var concepto = tarifa.ConceptoCosto
            ?? await _catalogos.FindConceptoAsync(tarifa.ConceptoCostoId, ct);
        if (concepto is null)
        {
            return OperationResult.NotFound();
        }

        if (!TryNormalizeTarifa(request, concepto, isUpdate: true, out var data, out var errors))
        {
            return OperationResult.Validation(errors);
        }

        var presentacionCafeId = data.PresentacionCafeIdProvided
            ? data.PresentacionCafeId
            : tarifa.PresentacionCafeId;

        PresentacionCafe? presentacion = null;
        if (presentacionCafeId is { } id)
        {
            presentacion = await _catalogos.FindPresentacionActivaAsync(id, ct);
            if (presentacion is null)
            {
                return OperationResult.Validation(Error(
                    nameof(UpsertTarifaConceptoRequest.PresentacionCafeId),
                    "La presentación no existe o está inactiva."));
            }
        }

        if (concepto.RequierePresentacion && presentacionCafeId is null)
        {
            return OperationResult.Validation(Error(
                nameof(UpsertTarifaConceptoRequest.PresentacionCafeId),
                "La presentación es obligatoria para este concepto."));
        }

        var estado = data.Estado ?? tarifa.Estado;
        var vigenteDesde = data.VigenteDesde ?? tarifa.VigenteDesde;
        var vigenteHasta = data.VigenteHastaProvided ? data.VigenteHasta : tarifa.VigenteHasta;

        if (vigenteHasta is { } hasta && hasta < vigenteDesde)
        {
            return OperationResult.Validation(Error(
                nameof(UpsertTarifaConceptoRequest.VigenteHasta),
                "La fecha final no puede ser anterior a la fecha inicial."));
        }

        if (estado == EstadoCatalogoCafe.Activo)
        {
            var activas = await _catalogos.ListTarifasActivasAsync(
                tarifa.ConceptoCostoId,
                presentacionCafeId,
                ct);

            var solapada = activas.Any(t =>
                t.TarifaConceptoId != tarifa.TarifaConceptoId &&
                SeSolapan(t.VigenteDesde, t.VigenteHasta, vigenteDesde, vigenteHasta));

            if (solapada)
            {
                return OperationResult.Validation(Error(
                    nameof(UpsertTarifaConceptoRequest.VigenteDesde),
                    "La vigencia se solapa con una tarifa activa existente."));
            }
        }

        tarifa.PresentacionCafeId = presentacionCafeId;
        tarifa.PresentacionCafe = presentacion;
        tarifa.Valor = data.ValorProvided ? data.Valor : tarifa.Valor;
        tarifa.PorcentajeDesperdicio = data.PorcentajeDesperdicioProvided
            ? data.PorcentajeDesperdicio
            : tarifa.PorcentajeDesperdicio;
        tarifa.VigenteDesde = vigenteDesde;
        tarifa.VigenteHasta = vigenteHasta;
        tarifa.Estado = estado;
        if (data.ObservacionProvided)
        {
            tarifa.Observacion = data.Observacion;
        }

        tarifa.ActualizadoPorUsuarioId = usuarioId;
        tarifa.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public async Task<OperationResult> DeleteTarifaAsync(
        int tarifaConceptoId,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var tarifa = await _catalogos.FindTarifaAsync(tarifaConceptoId, ct);
        if (tarifa is null)
        {
            return OperationResult.NotFound();
        }

        tarifa.Estado = EstadoCatalogoCafe.Eliminado;
        tarifa.ActualizadoPorUsuarioId = usuarioId;
        tarifa.ActualizadoEn = _timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult.Success();
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult.Conflict();
        }
    }

    public async Task<ParametroCosteoDto> GetParametrosAsync(CancellationToken ct)
    {
        var parametros = await _catalogos.GetParametrosAsync(ct);
        return parametros is null
            ? DefaultParametrosDto()
            : MapParametros(parametros);
    }

    public async Task<OperationResult<ParametroCosteoDto>> UpdateParametrosAsync(
        UpsertParametroCosteoRequest request,
        CancellationToken ct,
        int? usuarioId = null)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var parametros = await _catalogos.GetParametrosAsync(ct);
        var errors = new Dictionary<string, string[]>();

        var margen = request.MargenObjetivoPorcentaje
            ?? parametros?.MargenObjetivoPorcentaje
            ?? 30m;
        var dias = request.DiasAlertaCostoPendiente
            ?? parametros?.DiasAlertaCostoPendiente
            ?? 7;
        var umbral = request.UmbralVariacionPorcentaje
            ?? parametros?.UmbralVariacionPorcentaje
            ?? 10m;
        var fechaInicio = request.FechaInicioCosteo?.Date
            ?? parametros?.FechaInicioCosteo.Date
            ?? now.Date;

        if (margen < 0m || margen > 100m)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.MargenObjetivoPorcentaje),
                "El margen objetivo debe estar entre 0 y 100.");
        }
        else if (CosteoReglas.RedondearPorcentaje(margen) != margen)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.MargenObjetivoPorcentaje),
                "El margen objetivo no puede tener más de 4 decimales.");
        }

        if (dias is < 1 or > 365)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.DiasAlertaCostoPendiente),
                "Los días de alerta deben estar entre 1 y 365.");
        }

        if (umbral < 0m || umbral > 100m)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.UmbralVariacionPorcentaje),
                "El umbral de variación debe estar entre 0 y 100.");
        }
        else if (CosteoReglas.RedondearPorcentaje(umbral) != umbral)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.UmbralVariacionPorcentaje),
                "El umbral de variación no puede tener más de 4 decimales.");
        }

        if (fechaInicio == default)
        {
            AddError(
                errors,
                nameof(UpsertParametroCosteoRequest.FechaInicioCosteo),
                "La fecha de inicio de costeo es requerida.");
        }

        if (errors.Count > 0)
        {
            return OperationResult<ParametroCosteoDto>.Validation(errors);
        }

        if (parametros is null)
        {
            parametros = new ParametroCosteo
            {
                ParametroCosteoId = ParametroCosteo.FilaUnicaId,
                CreadoPorUsuarioId = usuarioId,
                CreadoEn = now,
            };
            await _catalogos.AddParametrosAsync(parametros, ct);
        }

        parametros.MargenObjetivoPorcentaje = margen;
        parametros.DiasAlertaCostoPendiente = dias;
        parametros.UmbralVariacionPorcentaje = umbral;
        parametros.FechaInicioCosteo = fechaInicio;
        parametros.ActualizadoPorUsuarioId = usuarioId;
        parametros.ActualizadoEn = now;

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return OperationResult<ParametroCosteoDto>.Success(MapParametros(parametros));
        }
        catch (ConcurrencyConflictException)
        {
            return OperationResult<ParametroCosteoDto>.Conflict();
        }
    }

    private static bool TryNormalizeConcepto(
        UpsertConceptoCostoRequest request,
        bool isUpdate,
        out ConceptoNormalizado data,
        out Dictionary<string, string[]> errors)
    {
        data = new ConceptoNormalizado();
        errors = new Dictionary<string, string[]>();

        var codigo = NormalizeCode(request.Codigo);
        if (string.IsNullOrWhiteSpace(codigo))
        {
            if (!isUpdate)
            {
                AddError(
                    errors,
                    nameof(UpsertConceptoCostoRequest.Codigo),
                    "El código del concepto es requerido.");
            }
        }
        else if (codigo.Length > 50)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.Codigo),
                "El código no puede exceder 50 caracteres.");
        }
        else
        {
            data.Codigo = codigo;
        }

        var nombre = NormalizeOptionalText(request.Nombre);
        if (string.IsNullOrWhiteSpace(nombre))
        {
            if (!isUpdate)
            {
                AddError(
                    errors,
                    nameof(UpsertConceptoCostoRequest.Nombre),
                    "El nombre del concepto es requerido.");
            }
        }
        else if (nombre.Length > 150)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.Nombre),
                "El nombre no puede exceder 150 caracteres.");
        }
        else
        {
            data.Nombre = nombre;
        }

        if (request.Descripcion is not null)
        {
            var descripcion = request.Descripcion.Trim();
            if (descripcion.Length > 500)
            {
                AddError(
                    errors,
                    nameof(UpsertConceptoCostoRequest.Descripcion),
                    "La descripción no puede exceder 500 caracteres.");
            }
            else
            {
                data.Descripcion = descripcion.Length == 0 ? null : descripcion;
            }

            data.DescripcionProvided = true;
        }

        ValidateEnum(request.Etapa, nameof(UpsertConceptoCostoRequest.Etapa), errors);
        data.Etapa = request.Etapa;

        ValidateEnum(request.Categoria, nameof(UpsertConceptoCostoRequest.Categoria), errors);
        data.Categoria = request.Categoria;

        ValidateEnum(request.BaseCalculo, nameof(UpsertConceptoCostoRequest.BaseCalculo), errors);
        data.BaseCalculo = request.BaseCalculo;

        ValidateEnum(
            request.MetodoDistribucion,
            nameof(UpsertConceptoCostoRequest.MetodoDistribucion),
            errors);
        data.MetodoDistribucion = request.MetodoDistribucion;

        data.RequierePresentacion = request.RequierePresentacion;
        data.GeneraEstimadoAutomatico = request.GeneraEstimadoAutomatico;
        ValidateEstado(request.Estado, errors, nameof(UpsertConceptoCostoRequest.Estado));
        data.Estado = request.Estado;

        if (request.Orden is < 0)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.Orden),
                "El orden no puede ser negativo.");
        }
        else
        {
            data.Orden = request.Orden;
        }

        if (!isUpdate)
        {
            var etapa = request.Etapa ?? EtapaCosto.Produccion;
            var baseCalculo = request.BaseCalculo ?? BaseCalculoConcepto.Manual;
            if (baseCalculo == BaseCalculoConcepto.PorcentajeVenta &&
                etapa != EtapaCosto.Comercializacion)
            {
                AddError(
                    errors,
                    nameof(UpsertConceptoCostoRequest.BaseCalculo),
                    "La base PorcentajeVenta solo se permite en la etapa de comercialización.");
            }
        }

        return errors.Count == 0;
    }

    private static bool TryNormalizeTarifa(
        UpsertTarifaConceptoRequest request,
        ConceptoCosto concepto,
        bool isUpdate,
        out TarifaNormalizada data,
        out Dictionary<string, string[]> errors)
    {
        data = new TarifaNormalizada();
        errors = new Dictionary<string, string[]>();

        if (request.PresentacionCafeId is { } presentacionCafeId)
        {
            if (presentacionCafeId <= 0)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.PresentacionCafeId),
                    "La presentación no es válida.");
            }
            else
            {
                data.PresentacionCafeId = presentacionCafeId;
                data.PresentacionCafeIdProvided = true;
            }
        }

        if (concepto.RequierePresentacion && data.PresentacionCafeId is null && !isUpdate)
        {
            AddError(
                errors,
                nameof(UpsertTarifaConceptoRequest.PresentacionCafeId),
                "La presentación es obligatoria para este concepto.");
        }

        if (request.Valor is null)
        {
            if (!isUpdate)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.Valor),
                    "El valor de la tarifa es requerido.");
            }
        }
        else
        {
            var valor = request.Valor.Value;
            var esPorcentual = concepto.BaseCalculo is
                BaseCalculoConcepto.PorcentajeCostoMateriaPrima or
                BaseCalculoConcepto.PorcentajeVenta;

            if (valor < 0m)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.Valor),
                    "El valor de la tarifa no puede ser negativo.");
            }
            else if (esPorcentual && valor <= 0m)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.Valor),
                    "El valor porcentual debe ser mayor que cero.");
            }
            else if (esPorcentual && valor > 100m)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.Valor),
                    "El valor porcentual no puede exceder 100.");
            }
            else if (CosteoReglas.RedondearTarifa(valor) != valor)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.Valor),
                    "El valor de la tarifa no puede tener más de 4 decimales.");
            }
            else
            {
                data.Valor = valor;
                data.ValorProvided = true;
            }
        }

        var desperdicioProvided = request.PorcentajeDesperdicio is not null;
        var desperdicio = request.PorcentajeDesperdicio ?? 0m;
        if (desperdicio < 0m || desperdicio > 100m)
        {
            AddError(
                errors,
                nameof(UpsertTarifaConceptoRequest.PorcentajeDesperdicio),
                "El porcentaje de desperdicio debe estar entre 0 y 100.");
        }
        else if (CosteoReglas.RedondearPorcentaje(desperdicio) != desperdicio)
        {
            AddError(
                errors,
                nameof(UpsertTarifaConceptoRequest.PorcentajeDesperdicio),
                "El porcentaje de desperdicio no puede tener más de 4 decimales.");
        }
        else
        {
            data.PorcentajeDesperdicio = desperdicio;
            data.PorcentajeDesperdicioProvided = desperdicioProvided;
        }

        if (request.VigenteDesde is null)
        {
            if (!isUpdate)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.VigenteDesde),
                    "La fecha de vigencia inicial es requerida.");
            }
        }
        else
        {
            data.VigenteDesde = request.VigenteDesde.Value.Date;
        }

        if (request.VigenteHasta is not null)
        {
            data.VigenteHasta = request.VigenteHasta.Value.Date;
            data.VigenteHastaProvided = true;
        }

        if (data.VigenteDesde is { } desde &&
            data.VigenteHasta is { } hasta &&
            hasta < desde)
        {
            AddError(
                errors,
                nameof(UpsertTarifaConceptoRequest.VigenteHasta),
                "La fecha final no puede ser anterior a la fecha inicial.");
        }

        ValidateEstado(request.Estado, errors, nameof(UpsertTarifaConceptoRequest.Estado));
        data.Estado = request.Estado;

        if (request.Observacion is not null)
        {
            var observacion = request.Observacion.Trim();
            if (observacion.Length > 250)
            {
                AddError(
                    errors,
                    nameof(UpsertTarifaConceptoRequest.Observacion),
                    "La observación no puede exceder 250 caracteres.");
            }
            else
            {
                data.Observacion = observacion.Length == 0 ? null : observacion;
            }

            data.ObservacionProvided = true;
        }

        return errors.Count == 0;
    }

    private static void ValidateSystemConceptChanges(
        ConceptoCosto concepto,
        ConceptoNormalizado data,
        Dictionary<string, string[]> errors)
    {
        if (data.Codigo is not null &&
            !string.Equals(data.Codigo, concepto.Codigo, StringComparison.Ordinal))
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.Codigo),
                "El código de un concepto de sistema no se puede modificar.");
        }

        if (data.Etapa is { } etapa && etapa != concepto.Etapa)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.Etapa),
                "La etapa de un concepto de sistema no se puede modificar.");
        }

        if (data.Categoria is { } categoria && categoria != concepto.Categoria)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.Categoria),
                "La categoría de un concepto de sistema no se puede modificar.");
        }

        if (data.BaseCalculo is { } baseCalculo && baseCalculo != concepto.BaseCalculo)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.BaseCalculo),
                "La base de cálculo de un concepto de sistema no se puede modificar.");
        }

        if (data.MetodoDistribucion is { } metodo &&
            metodo != concepto.MetodoDistribucion)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.MetodoDistribucion),
                "El método de distribución de un concepto de sistema no se puede modificar.");
        }

        if (data.RequierePresentacion is not null &&
            data.RequierePresentacion != concepto.RequierePresentacion)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.RequierePresentacion),
                "La exigencia de presentación de un concepto de sistema no se puede modificar.");
        }

        if (data.GeneraEstimadoAutomatico is not null &&
            data.GeneraEstimadoAutomatico != concepto.GeneraEstimadoAutomatico)
        {
            AddError(
                errors,
                nameof(UpsertConceptoCostoRequest.GeneraEstimadoAutomatico),
                "La generación de estimados de un concepto de sistema no se puede modificar.");
        }
    }

    private static bool SeSolapan(
        DateTime desdeA,
        DateTime? hastaA,
        DateTime desdeB,
        DateTime? hastaB)
    {
        var finA = hastaA ?? DateTime.MaxValue.Date;
        var finB = hastaB ?? DateTime.MaxValue.Date;
        return desdeA <= finB && desdeB <= finA;
    }

    private static void ValidateEstado(
        EstadoCatalogoCafe? estado,
        Dictionary<string, string[]> errors,
        string key)
    {
        if (estado is null)
        {
            return;
        }

        if (!Enum.IsDefined(estado.Value))
        {
            AddError(errors, key, "El estado no es válido.");
            return;
        }

        if (estado == EstadoCatalogoCafe.Eliminado)
        {
            AddError(errors, key, "Use la operación de eliminación para retirar el registro.");
        }
    }

    private static void ValidateEnum<TEnum>(
        TEnum? value,
        string key,
        Dictionary<string, string[]> errors)
        where TEnum : struct, Enum
    {
        if (value is not null && !Enum.IsDefined(value.Value))
        {
            AddError(errors, key, "El valor no es válido.");
        }
    }

    private static string NormalizeCode(string? value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant();

    private static string? NormalizeOptionalText(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }

    private static ConceptoCostoDto MapConcepto(ConceptoCosto concepto) =>
        new()
        {
            ConceptoCostoId = concepto.ConceptoCostoId,
            Codigo = concepto.Codigo,
            Nombre = concepto.Nombre,
            Descripcion = concepto.Descripcion,
            Etapa = concepto.Etapa,
            Categoria = concepto.Categoria,
            BaseCalculo = concepto.BaseCalculo,
            MetodoDistribucion = concepto.MetodoDistribucion,
            RequierePresentacion = concepto.RequierePresentacion,
            GeneraEstimadoAutomatico = concepto.GeneraEstimadoAutomatico,
            EsSistema = concepto.EsSistema,
            Estado = concepto.Estado,
            Orden = concepto.Orden,
            CreadoPorUsuarioId = concepto.CreadoPorUsuarioId,
            ActualizadoPorUsuarioId = concepto.ActualizadoPorUsuarioId,
            CreadoEn = concepto.CreadoEn,
            ActualizadoEn = concepto.ActualizadoEn,
        };

    private static TarifaConceptoDto MapTarifa(TarifaConcepto tarifa) =>
        new()
        {
            TarifaConceptoId = tarifa.TarifaConceptoId,
            ConceptoCostoId = tarifa.ConceptoCostoId,
            ConceptoCodigo = tarifa.ConceptoCosto?.Codigo ?? string.Empty,
            ConceptoNombre = tarifa.ConceptoCosto?.Nombre ?? string.Empty,
            PresentacionCafeId = tarifa.PresentacionCafeId,
            PresentacionCodigo = tarifa.PresentacionCafe?.Codigo,
            PresentacionNombre = tarifa.PresentacionCafe?.Nombre,
            Valor = tarifa.Valor,
            PorcentajeDesperdicio = tarifa.PorcentajeDesperdicio,
            VigenteDesde = tarifa.VigenteDesde,
            VigenteHasta = tarifa.VigenteHasta,
            Estado = tarifa.Estado,
            Observacion = tarifa.Observacion,
            CreadoPorUsuarioId = tarifa.CreadoPorUsuarioId,
            ActualizadoPorUsuarioId = tarifa.ActualizadoPorUsuarioId,
            CreadoEn = tarifa.CreadoEn,
            ActualizadoEn = tarifa.ActualizadoEn,
        };

    private ParametroCosteoDto DefaultParametrosDto() =>
        new()
        {
            ParametroCosteoId = ParametroCosteo.FilaUnicaId,
            MargenObjetivoPorcentaje = 30m,
            DiasAlertaCostoPendiente = 7,
            UmbralVariacionPorcentaje = 10m,
            FechaInicioCosteo = _timeProvider.GetUtcNow().UtcDateTime.Date,
            CreadoEn = _timeProvider.GetUtcNow().UtcDateTime,
        };

    private static ParametroCosteoDto MapParametros(ParametroCosteo parametros) =>
        new()
        {
            ParametroCosteoId = parametros.ParametroCosteoId,
            MargenObjetivoPorcentaje = parametros.MargenObjetivoPorcentaje,
            DiasAlertaCostoPendiente = parametros.DiasAlertaCostoPendiente,
            UmbralVariacionPorcentaje = parametros.UmbralVariacionPorcentaje,
            FechaInicioCosteo = parametros.FechaInicioCosteo,
            CreadoPorUsuarioId = parametros.CreadoPorUsuarioId,
            ActualizadoPorUsuarioId = parametros.ActualizadoPorUsuarioId,
            CreadoEn = parametros.CreadoEn,
            ActualizadoEn = parametros.ActualizadoEn,
        };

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

    private sealed class ConceptoNormalizado
    {
        public string? Codigo { get; set; }
        public string? Nombre { get; set; }
        public string? Descripcion { get; set; }
        public bool DescripcionProvided { get; set; }
        public EtapaCosto? Etapa { get; set; }
        public CategoriaCosto? Categoria { get; set; }
        public BaseCalculoConcepto? BaseCalculo { get; set; }
        public MetodoDistribucionCosto? MetodoDistribucion { get; set; }
        public bool? RequierePresentacion { get; set; }
        public bool? GeneraEstimadoAutomatico { get; set; }
        public EstadoCatalogoCafe? Estado { get; set; }
        public int? Orden { get; set; }
    }

    private sealed class TarifaNormalizada
    {
        public int? PresentacionCafeId { get; set; }
        public bool PresentacionCafeIdProvided { get; set; }
        public decimal Valor { get; set; }
        public bool ValorProvided { get; set; }
        public decimal PorcentajeDesperdicio { get; set; }
        public bool PorcentajeDesperdicioProvided { get; set; }
        public DateTime? VigenteDesde { get; set; }
        public DateTime? VigenteHasta { get; set; }
        public bool VigenteHastaProvided { get; set; }
        public EstadoCatalogoCafe? Estado { get; set; }
        public string? Observacion { get; set; }
        public bool ObservacionProvided { get; set; }
    }

    private sealed record PlantillaConcepto(
        string Codigo,
        string Nombre,
        string Descripcion,
        EtapaCosto Etapa,
        CategoriaCosto Categoria,
        BaseCalculoConcepto BaseCalculo,
        MetodoDistribucionCosto MetodoDistribucion,
        bool RequierePresentacion,
        bool GeneraEstimadoAutomatico,
        bool EsSistema,
        int Orden);

    private static readonly PlantillaConcepto[] PlantillaConceptos =
    [
        new("MATERIA_PRIMA", "Materia prima", "Costo real de las compras consumidas por el lote.",
            EtapaCosto.Produccion, CategoriaCosto.MateriaPrima,
            BaseCalculoConcepto.Manual, MetodoDistribucionCosto.PorKgNeto,
            false, false, true, 1),
        new("MAQUILA_TRILLA", "Trilla", "Maquila por kilogramo de pergamino.",
            EtapaCosto.Produccion, CategoriaCosto.Maquila,
            BaseCalculoConcepto.PorKgMateriaPrima, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 2),
        new("MAQUILA_TOSTION", "Tostión", "Maquila por kilogramo tostado.",
            EtapaCosto.Produccion, CategoriaCosto.Maquila,
            BaseCalculoConcepto.PorKgProducido, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 3),
        new("MAQUILA_MOLIENDA", "Molienda", "Maquila de molienda cuando aplique.",
            EtapaCosto.Produccion, CategoriaCosto.Maquila,
            BaseCalculoConcepto.PorKgProducido, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 4),
        new("SELECCION", "Selección / preparación", "Jornales u horas convertidos a kilogramos.",
            EtapaCosto.Produccion, CategoriaCosto.Seleccion,
            BaseCalculoConcepto.PorKgMateriaPrima, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 5),
        new("TRANSPORTE_TOSTADORA", "Transporte a/desde tostadora", "Flete de ida y regreso.",
            EtapaCosto.Produccion, CategoriaCosto.Transporte,
            BaseCalculoConcepto.FijoPorLote, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 6),
        new("EMPAQUE", "Bolsa / empaque", "Empaque por unidad; admite desperdicio.",
            EtapaCosto.Produccion, CategoriaCosto.Empaque,
            BaseCalculoConcepto.PorUnidadEmpacada, MetodoDistribucionCosto.DirectoPresentacion,
            true, true, false, 7),
        new("ETIQUETA", "Etiqueta", "Etiqueta por presentación.",
            EtapaCosto.Produccion, CategoriaCosto.Etiqueta,
            BaseCalculoConcepto.PorUnidadEmpacada, MetodoDistribucionCosto.DirectoPresentacion,
            true, true, false, 8),
        new("MANO_OBRA_EMPAQUE", "Mano de obra de empaque", "Mano de obra por unidad empacada.",
            EtapaCosto.Produccion, CategoriaCosto.ManoObra,
            BaseCalculoConcepto.PorUnidadEmpacada, MetodoDistribucionCosto.PorUnidades,
            false, true, false, 9),
        new("ENERGIA_GAS", "Energía / gas", "Servicios de la tostadora.",
            EtapaCosto.Produccion, CategoriaCosto.Servicio,
            BaseCalculoConcepto.PorKgProducido, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 10),
        new("MANTENIMIENTO", "Mantenimiento de equipos", "Prorrateo de mantenimiento.",
            EtapaCosto.Produccion, CategoriaCosto.Servicio,
            BaseCalculoConcepto.PorKgProducido, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 11),
        new("DEPRECIACION", "Depreciación tostadora", "Prorrateo de depreciación.",
            EtapaCosto.Produccion, CategoriaCosto.Otro,
            BaseCalculoConcepto.PorKgProducido, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 12),
        new("CONTROL_CALIDAD", "Catación / análisis", "Control de calidad por lote.",
            EtapaCosto.Produccion, CategoriaCosto.Servicio,
            BaseCalculoConcepto.FijoPorLote, MetodoDistribucionCosto.PartesIguales,
            false, true, false, 13),
        new("ADMINISTRATIVO", "Costos administrativos", "Prorrateo administrativo.",
            EtapaCosto.Produccion, CategoriaCosto.Administrativo,
            BaseCalculoConcepto.PorcentajeCostoMateriaPrima, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 14),
        new("FLETE_VENTA", "Flete / domicilio", "Flete registrado al cerrar ventas.",
            EtapaCosto.Comercializacion, CategoriaCosto.Transporte,
            BaseCalculoConcepto.Manual, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 15),
        new("PASARELA_PAGO", "Pasarela / comisión bancaria", "Comisión de pasarela y 4x1000.",
            EtapaCosto.Comercializacion, CategoriaCosto.Financiero,
            BaseCalculoConcepto.PorcentajeVenta, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 16),
        new("PUBLICIDAD", "Publicidad / muestras", "Publicidad, muestras y cortesías.",
            EtapaCosto.Comercializacion, CategoriaCosto.Otro,
            BaseCalculoConcepto.Manual, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 17),
        new("DEVOLUCIONES", "Devoluciones / producto vencido", "Devoluciones y producto vencido.",
            EtapaCosto.Comercializacion, CategoriaCosto.Otro,
            BaseCalculoConcepto.Manual, MetodoDistribucionCosto.PorKgNeto,
            false, true, false, 18),
    ];
}
