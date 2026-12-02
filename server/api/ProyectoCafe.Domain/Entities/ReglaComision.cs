namespace ProyectoCafe.Domain.Entities;

public enum ModalidadComision
{
    PorcentajeVenta = 1,
    ValorFijoPorVenta = 2,
    ValorFijoPorUnidad = 3,
    PorcentajeUtilidad = 4,
}

/// <summary>
/// Regla de comisión con vigencia explícita. Una regla nueva puede cerrar la
/// anterior del mismo nombre, pero nunca se sobrescribe el pasado: la venta
/// conserva el snapshot de la modalidad y el valor aplicados.
/// </summary>
public sealed class ReglaComision
{
    public int ReglaComisionId { get; set; }

    public required string Nombre { get; set; }

    public ModalidadComision Modalidad { get; set; }

    public decimal Valor { get; set; }

    public DateTime VigenteDesde { get; set; }

    public DateTime? VigenteHasta { get; set; }

    public EstadoCatalogoCafe Estado { get; set; } = EstadoCatalogoCafe.Activo;

    public string? Observacion { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
