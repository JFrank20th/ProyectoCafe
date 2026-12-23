namespace ProyectoCafe.Domain.Entities.Web;

public sealed class AjusteSitio
{
    public const int FilaUnicaId = 1;

    public int AjusteSitioId { get; set; } = FilaUnicaId;

    public decimal TarifaEnvio { get; set; }

    public decimal UmbralEnvioGratis { get; set; }

    public bool HabilitarRecogida { get; set; } = true;

    public string? ContactoEmail { get; set; }

    public string? WhatsApp { get; set; }

    public string? Telefono { get; set; }

    public string? InstagramUrl { get; set; }

    public string? FacebookUrl { get; set; }

    public string? TikTokUrl { get; set; }

    public string? TextoLegalPrivacidad { get; set; }

    public string? TextoLegalTerminos { get; set; }

    public string? TextoLegalEnvios { get; set; }

    public string? SeoTituloGlobal { get; set; }

    public string? SeoDescripcionGlobal { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
