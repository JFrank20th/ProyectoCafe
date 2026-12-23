namespace ProyectoCafe.Domain.Entities.Web;

public sealed class RecursoMultimedia
{
    public int RecursoMultimediaId { get; set; }

    public string BlobName { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public int? Ancho { get; set; }

    public int? Alto { get; set; }

    public string Mime { get; set; } = string.Empty;

    public string? Alt { get; set; }

    public string? Credito { get; set; }

    public string? BlurHash { get; set; }

    public string? PuntoFocal { get; set; }

    public DateTime CreadoEn { get; set; }
}
