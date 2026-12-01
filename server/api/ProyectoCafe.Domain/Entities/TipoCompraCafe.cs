namespace ProyectoCafe.Domain.Entities;

public sealed class TipoCompraCafe
{
    public int TipoCompraCafeId { get; set; }

    public required string Codigo { get; set; }

    public required string Nombre { get; set; }

    public bool RequiereSecado { get; set; }

    /// <summary>
    /// Porcentaje del valor de la carga que se liquida para este tipo de compra.
    /// Debe ser mayor que 0 y menor o igual a 100.
    /// </summary>
    public decimal PorcentajePrecioCarga { get; set; }

    public EstadoCatalogoCafe Estado { get; set; } = EstadoCatalogoCafe.Activo;

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
