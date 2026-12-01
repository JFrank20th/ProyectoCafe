namespace ProyectoCafe.Domain.Entities;

public sealed class CompraCafeIncentivo
{
    public int CompraCafeIncentivoId { get; set; }

    public int CompraCafeId { get; set; }

    public CompraCafe? CompraCafe { get; set; }

    public ModalidadIncentivoCompraCafe ModalidadAplicada { get; set; }

    public decimal ValorAplicado { get; set; }

    public decimal MontoCalculado { get; set; }
}
