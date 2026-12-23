namespace ProyectoCafe.Domain.Entities.Web;

public enum EstadoContenidoPublico
{
    Borrador = 1,
    Publicado = 2,
    Archivado = 3,
}

public enum ProcesoPublicoCafe
{
    Lavado = 1,
    Honey = 2,
    Natural = 3,
}

public sealed class ProductoPublico
{
    public int ProductoPublicoId { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? TituloEditorial { get; set; }

    public string? Resumen { get; set; }

    /// <summary>Bloques editoriales del producto en JSON.</summary>
    public string? Historia { get; set; }

    public string? NotasCata { get; set; }

    public int? AlturaMsnm { get; set; }

    public string? VariedadTexto { get; set; }

    public ProcesoPublicoCafe Proceso { get; set; } = ProcesoPublicoCafe.Lavado;

    public string? Cosecha { get; set; }

    public string? Tueste { get; set; }

    public string? Finca { get; set; }

    public string? Region { get; set; }

    public string? ProductorPublico { get; set; }

    /// <summary>Vínculo opcional de solo lectura a un lote operativo.</summary>
    public int? LoteCafeId { get; set; }

    public EstadoContenidoPublico Estado { get; set; } = EstadoContenidoPublico.Borrador;

    public bool Destacado { get; set; }

    public int Orden { get; set; }

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<ProductoPublicoVariante> Variantes { get; set; } =
        new List<ProductoPublicoVariante>();
}
