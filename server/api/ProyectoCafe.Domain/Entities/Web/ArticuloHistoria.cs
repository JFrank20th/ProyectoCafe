namespace ProyectoCafe.Domain.Entities.Web;

public sealed class ArticuloHistoria
{
    public int ArticuloHistoriaId { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Titulo { get; set; } = string.Empty;

    public string? Extracto { get; set; }

    /// <summary>JSON de bloques tipados: parrafo, imagen, cita, galeria, datos.</summary>
    public string Contenido { get; set; } = "[]";

    public int? ImagenPortadaId { get; set; }

    public RecursoMultimedia? ImagenPortada { get; set; }

    public string? Categoria { get; set; }

    /// <summary>Lista de tags en JSON.</summary>
    public string Tags { get; set; } = "[]";

    public string? Autor { get; set; }

    public EstadoContenidoPublico Estado { get; set; } = EstadoContenidoPublico.Borrador;

    public bool Destacado { get; set; }

    public DateTime? PublicadoEn { get; set; }

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
