namespace ProyectoCafe.Domain.Entities;

public enum TipoCosteo
{
    Estimado = 1,
    Real = 2,
    Ajuste = 3,
}

public enum OrigenCosto
{
    MateriaPrimaAutomatica = 1,
    EstimadoAutomatico = 2,
    Manual = 3,
    Ajuste = 4,
}

public enum EstadoCosto
{
    Activo = 1,
    Anulado = 2,
}

public enum ClaseCostoLote
{
    MateriaPrima = 1,
    GastoAdicional = 2,
    Ajuste = 3,
}

public enum EstadoCosteoLote
{
    SinCosteo = 1,
    Estimado = 2,
    Real = 3,
    Conciliado = 4,
}

/// <summary>
/// Fila del ledger de costos de un lote. Conserva los snapshots del concepto,
/// etapa, categoría, tarifa y desperdicio para que los cambios posteriores del
/// catálogo no alteren el costo histórico.
/// </summary>
public sealed class CostoLote
{
    public int CostoLoteId { get; set; }

    public int LoteCafeId { get; set; }

    public LoteCafeTerminado? LoteCafe { get; set; }

    public ClaseCostoLote ClaseCostoLote { get; set; } = ClaseCostoLote.GastoAdicional;

    /// <summary>
    /// Referencia histórica al catálogo de conceptos retirado. Se conserva la
    /// columna nullable sin navegación ni uso activo; las filas nuevas usan
    /// <see cref="Concepto"/> y <see cref="Monto"/>.
    /// </summary>
    public int? ConceptoCostoId { get; set; }

    /// <summary>Descripción del costo o gasto adicional capturada por el usuario.</summary>
    public string? Concepto { get; set; }

    /// <summary>Costo directo a una presentación; nulo cuando es compartido.</summary>
    public int? PresentacionCafeId { get; set; }

    public PresentacionCafe? PresentacionCafe { get; set; }

    /// <summary>Costo directo a un tipo de café; nulo cuando aplica a todos.</summary>
    public int? TipoCafeId { get; set; }

    public TipoCafe? TipoCafe { get; set; }

    public EtapaCosto? EtapaAplicada { get; set; }

    public CategoriaCosto? CategoriaAplicada { get; set; }

    public string? ConceptoCodigoAplicado { get; set; }

    public string? ConceptoNombreAplicado { get; set; }

    public TipoCosteo TipoCosteo { get; set; }

    public OrigenCosto OrigenCosto { get; set; }

    /// <summary>
    /// Movimiento de consumo de materia prima que originó la fila. La restricción
    /// única filtrada impide duplicar el costo de un mismo consumo.
    /// </summary>
    public int? MovimientoInventarioCompraCafeId { get; set; }

    public MovimientoInventarioCompraCafe? MovimientoInventarioCompraCafe { get; set; }

    /// <summary>Fila que corrige un ajuste; la fila original no se modifica.</summary>
    public int? CostoRelacionadoId { get; set; }

    public CostoLote? CostoRelacionado { get; set; }

    /// <summary>Kg de materia prima, kg producidos o unidades, según la base.</summary>
    public decimal? BaseCantidad { get; set; }

    public decimal? TarifaAplicada { get; set; }

    public decimal PorcentajeDesperdicioAplicado { get; set; }

    public decimal Monto { get; set; }

    public DateTime FechaCosto { get; set; }

    public EstadoCosto EstadoCosto { get; set; } = EstadoCosto.Activo;

    public string? ProveedorNombre { get; set; }

    public string? ReferenciaDocumento { get; set; }

    public string? Observacion { get; set; }

    public int? UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<CostoLoteMateriaPrimaDetalle> DetallesMateriaPrima { get; set; } =
        new List<CostoLoteMateriaPrimaDetalle>();

    /// <summary>Ajustes de costo de venta originados por esta fila de costo.</summary>
    public ICollection<AjusteCostoVenta> AjustesCostoVenta { get; set; } =
        new List<AjusteCostoVenta>();
}
