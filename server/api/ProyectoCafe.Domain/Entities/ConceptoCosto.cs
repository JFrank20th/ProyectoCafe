namespace ProyectoCafe.Domain.Entities;

public enum EtapaCosto
{
    Produccion = 1,
    Comercializacion = 2,
}

public enum CategoriaCosto
{
    MateriaPrima = 1,
    Maquila = 2,
    Empaque = 3,
    Etiqueta = 4,
    Transporte = 5,
    Seleccion = 6,
    ManoObra = 7,
    Servicio = 8,
    Administrativo = 9,
    Financiero = 10,
    Otro = 99,
}

public enum BaseCalculoConcepto
{
    FijoPorLote = 1,
    PorKgMateriaPrima = 2,
    PorKgProducido = 3,
    PorUnidadEmpacada = 4,
    PorcentajeCostoMateriaPrima = 5,
    PorcentajeVenta = 6,
    Manual = 7,
}

public enum MetodoDistribucionCosto
{
    PorKgNeto = 1,
    PorUnidades = 2,
    PorValorVenta = 3,
    PartesIguales = 4,
    DirectoPresentacion = 5,
    NoDistribuir = 6,
}

/// <summary>
/// Concepto configurable del catálogo de costos. El concepto de sistema
/// <c>MATERIA_PRIMA</c> no puede eliminarse ni cambiar su estructura de cálculo.
/// </summary>
public sealed class ConceptoCosto
{
    public int ConceptoCostoId { get; set; }

    public required string Codigo { get; set; }

    public required string Nombre { get; set; }

    public string? Descripcion { get; set; }

    public EtapaCosto Etapa { get; set; } = EtapaCosto.Produccion;

    public CategoriaCosto Categoria { get; set; } = CategoriaCosto.Otro;

    public BaseCalculoConcepto BaseCalculo { get; set; } = BaseCalculoConcepto.Manual;

    public MetodoDistribucionCosto MetodoDistribucion { get; set; } =
        MetodoDistribucionCosto.NoDistribuir;

    public bool RequierePresentacion { get; set; }

    public bool GeneraEstimadoAutomatico { get; set; }

    public bool EsSistema { get; set; }

    public EstadoCatalogoCafe Estado { get; set; } = EstadoCatalogoCafe.Activo;

    public int Orden { get; set; }

    public int? CreadoPorUsuarioId { get; set; }

    public int? ActualizadoPorUsuarioId { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<TarifaConcepto> Tarifas { get; set; } = new List<TarifaConcepto>();
}
