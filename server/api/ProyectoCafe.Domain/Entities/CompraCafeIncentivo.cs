namespace ProyectoCafe.Domain.Entities;

public sealed class CompraCafeIncentivo
{
    public int CompraCafeIncentivoId { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public int IncentivoCompraCafeId { get; set; }

    public IncentivoCompraCafe? IncentivoCompraCafe { get; set; }

    public required string CodigoAplicado { get; set; }

    public required string NombreAplicado { get; set; }

    public ModalidadIncentivoCompraCafe ModalidadAplicada { get; set; }

    public decimal ValorAplicado { get; set; }

    public decimal MontoCalculado { get; set; }
}
