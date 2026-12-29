using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.Abstractions.Persistence;

/// <summary>
/// Fila de lectura del listado de lotes, con el total de paquetes y peso neto
/// calculados a partir de sus existencias.
/// </summary>
public sealed class LoteCafeResumenRow
{
    public required int LoteCafeId { get; set; }
    public required string CodigoLote { get; set; }
    public required DateOnly FechaProduccion { get; set; }
    public DateOnly? FechaEnvasado { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public required EstadoLoteCafe Estado { get; set; }
    public string? Observacion { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
    public int? VariedadCafeId { get; set; }
    public int? TipoTuesteCafeId { get; set; }
    public int? TipoCompraCafeId { get; set; }
    public bool EsMezcla { get; set; }
    public decimal? PesoMateriaPrimaKg { get; set; }
    public decimal? PesoProducidoKg { get; set; }
    public DateTime? TrazabilidadRegularizadaEn { get; set; }
    public int? RegularizadoPorUsuarioId { get; set; }
    public bool PuedeEliminarse { get; set; }
    public int TotalPaquetes { get; set; }
    public decimal TotalPesoNetoKg { get; set; }
}

/// <summary>
/// Fila de lectura de un consumo de materia prima asociado a un lote, con los
/// datos de la compra que lo origin�.
/// </summary>
public sealed class LoteCafeConsumoRow
{
    public required int MovimientoInventarioCompraCafeId { get; set; }
    public required int LoteCafeId { get; set; }
    public required int CompraCafeId { get; set; }
    public required int NumeroCompra { get; set; }
    public required string CaficultorNombreAplicado { get; set; }
    public int? VariedadCafeId { get; set; }
    public string? VariedadNombreAplicado { get; set; }
    public required int TipoCompraCafeId { get; set; }
    public required string TipoCompraNombreAplicado { get; set; }
    public required decimal PesoKg { get; set; }
    public required DateTime FechaMovimiento { get; set; }
}

/// <summary>
/// Fila de lectura de existencias. Incluye los datos del catálogo para que la
/// API pueda mostrar el SKU sin depender de consultas adicionales.
/// </summary>
public sealed class ExistenciaCafeRow
{
    public required int LoteCafeExistenciaId { get; set; }
    public required int LoteCafeId { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required EstadoCatalogoCafe PresentacionEstado { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
    public required EstadoCatalogoCafe TipoCafeEstado { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required int PesoUnitarioGramos { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

/// <summary>
/// Fila de lectura de los movimientos de producción inicial de un lote,
/// agrupable por presentación para mostrar las cantidades originales.
/// </summary>
public sealed class ProduccionInicialCafeRow
{
    public required int LoteCafeId { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int PesoUnitarioGramos { get; set; }
    public required int CantidadPaquetes { get; set; }
}

/// <summary>
/// Fila de lectura del historial de movimientos de un lote.
/// </summary>
public sealed class MovimientoCafeRow
{
    public required int MovimientoLoteCafeId { get; set; }
    public required int LoteCafeExistenciaId { get; set; }
    public required int LoteCafeId { get; set; }
    public required TipoMovimientoLoteCafe TipoMovimiento { get; set; }
    public required OrigenMovimientoLoteCafe OrigenMovimiento { get; set; }
    public required int CantidadPaquetes { get; set; }
    public required decimal PesoNetoKg { get; set; }
    public required DateTime FechaMovimiento { get; set; }
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
    public int? UsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public required int PresentacionCafeId { get; set; }
    public required string PresentacionCodigo { get; set; }
    public required string PresentacionNombre { get; set; }
    public required int TipoCafeId { get; set; }
    public required string TipoCafeCodigo { get; set; }
    public required string TipoCafeNombre { get; set; }
}

public interface ILoteCafeRepository
{
    Task<bool> CodigoExistsAsync(string codigoLote, CancellationToken ct);

    /// <summary>
    /// Verifica si otro lote (incluidos los eliminados, porque el índice único
    /// los conserva) ya usa el código indicado.
    /// </summary>
    Task<bool> CodigoExistsExcludingAsync(
        string codigoLote,
        int excludeLoteCafeId,
        CancellationToken ct);

    Task AddLoteAsync(LoteCafeTerminado lote, CancellationToken ct);

    Task<LoteCafeTerminado?> FindLoteAsync(int loteCafeId, CancellationToken ct);

    Task<IReadOnlyList<LoteCafeResumenRow>> ListLotesAsync(CancellationToken ct);

    Task<IReadOnlyList<LoteCafeConsumoRow>> ListConsumosAsync(
        IReadOnlyCollection<int> loteCafeIds,
        CancellationToken ct);

    Task<IReadOnlyList<ExistenciaCafeRow>> ListExistenciasAsync(int loteCafeId, CancellationToken ct);

    /// <summary>
    /// Existencias vigentes de todos los lotes no eliminados. Evita que el
    /// Portal solicite las existencias lote por lote (N+1).
    /// </summary>
    Task<IReadOnlyList<ExistenciaCafeRow>> ListAllExistenciasAsync(CancellationToken ct);

    Task<LoteCafeExistencia?> FindExistenciaAsync(
        int loteCafeId,
        int presentacionCafeId,
        int tipoCafeId,
        CancellationToken ct);

    Task AddExistenciaAsync(LoteCafeExistencia existencia, CancellationToken ct);

    Task AddMovimientoAsync(MovimientoLoteCafe movimiento, CancellationToken ct);

    /// <summary>
    /// Movimientos de producción inicial de los lotes indicados. La producción
    /// inicial es la fuente de las cantidades originales mostradas en el listado.
    /// </summary>
    Task<IReadOnlyList<ProduccionInicialCafeRow>> ListProduccionInicialAsync(
        IReadOnlyCollection<int> loteCafeIds,
        CancellationToken ct);

    Task<IReadOnlyList<MovimientoCafeRow>> ListMovimientosAsync(int loteCafeId, CancellationToken ct);

    /// <summary>
    /// Movimientos de todos los lotes que comparten una referencia (por
    /// ejemplo VENTA-123). Evita consultar los movimientos lote por lote.
    /// </summary>
    Task<IReadOnlyList<MovimientoCafeRow>> ListMovimientosRowsByReferenciaAsync(
        string referencia,
        CancellationToken ct);

    Task<IReadOnlyList<MovimientoLoteCafe>> ListMovimientosByReferenciaAsync(
        string referencia,
        TipoMovimientoLoteCafe? tipoMovimiento = null,
        CancellationToken ct = default);

    Task<int> GetTotalPaquetesAsync(int loteCafeId, CancellationToken ct);

    Task<bool> TieneConsumosAsync(int loteCafeId, CancellationToken ct);

    /// <summary>
    /// Toma un bloqueo de actualización sobre el lote dentro de la transacción
    /// actual. Serializa la eliminación del lote con ventas concurrentes.
    /// </summary>
    Task LockLoteAsync(int loteCafeId, CancellationToken ct);

    /// <summary>
    /// Indica si el lote tiene alguna línea de venta cuya venta sigue en estado
    /// Registrada. Las ventas Canceladas o Anuladas no bloquean.
    /// </summary>
    Task<bool> TieneVentasActivasAsync(int loteCafeId, CancellationToken ct);

    /// <summary>
    /// Identifica en bloque los lotes de la colección con ventas activas, para
    /// exponer la elegibilidad de edición en el listado sin consultas N+1.
    /// </summary>
    Task<IReadOnlySet<int>> ListLoteIdsConVentasActivasAsync(
        IReadOnlyCollection<int> loteCafeIds,
        CancellationToken ct);

    /// <summary>
    /// Indica si el lote tiene movimientos que impiden editar su materia prima
    /// o eliminarlo. Solo son bloqueantes los orígenes Ajuste y Otro; se
    /// conservan como historial ProduccionInicial, Venta, CancelacionVenta y
    /// AnulacionVenta.
    /// </summary>
    Task<bool> TieneMovimientosBloqueantesAsync(int loteCafeId, CancellationToken ct);

    /// <summary>
    /// Identifica en bloque los lotes de la colección con movimientos
    /// bloqueantes para exponer su elegibilidad en el listado sin consultas N+1.
    /// </summary>
    Task<IReadOnlySet<int>> ListLoteIdsConMovimientosBloqueantesAsync(
        IReadOnlyCollection<int> loteCafeIds,
        CancellationToken ct);

    /// <summary>
    /// Detecta si existe alguna fecha histórica del lote (envasado, movimientos
    /// o costos, sin filtrar por estado) anterior a la fecha de tueste indicada.
    /// </summary>
    Task<bool> TieneFechasHistoricasAnterioresAsync(
        int loteCafeId,
        DateOnly fechaProduccion,
        CancellationToken ct);

    /// <summary>
    /// Indica si el lote tiene movimientos de café terminado con un origen
    /// distinto a la producción inicial (ventas, cancelaciones, ajustes, otros).
    /// </summary>
    Task<bool> TieneMovimientosNoProduccionInicialAsync(
        int loteCafeId,
        CancellationToken ct);

    /// <summary>Suma los kg de los ingresos de producción inicial del lote.</summary>
    Task<decimal> SumarPesoProduccionInicialAsync(int loteCafeId, CancellationToken ct);
}
