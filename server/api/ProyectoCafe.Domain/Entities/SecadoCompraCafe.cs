namespace ProyectoCafe.Domain.Entities;

public sealed class SecadoCompraCafe
{
    public int SecadoCompraCafeId { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public DateTime FechaRecoleccion { get; set; }

    /// <summary>Peso húmedo de la porción que entra a esta etapa de secado.</summary>
    public decimal PesoEntradaKg { get; set; }

    public decimal PesoFinalKg { get; set; }

    public DateTime? FechaPesajeFinal { get; set; }

    public decimal ReduccionKg { get; set; }

    public decimal ReduccionPorcentaje { get; set; }

    public string? Observacion { get; set; }

    public int? RegistradoPorUsuarioId { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
