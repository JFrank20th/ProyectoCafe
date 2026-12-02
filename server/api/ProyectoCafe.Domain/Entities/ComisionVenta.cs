namespace ProyectoCafe.Domain.Entities;

public enum EstadoComision
{
    Pendiente = 1,
    Pagada = 2,
    Anulada = 3,
}

/// <summary>
/// Comisión única por venta. Conserva los snapshots de vendedor, regla,
/// modalidad, valor, base y monto para que los cambios posteriores del catálogo
/// no alteren el cálculo histórico.
/// </summary>
public sealed class ComisionVenta
{
    public int ComisionVentaId { get; set; }

    /// <summary>Una venta tiene como máximo una comisión.</summary>
    public int VentaId { get; set; }

    public Venta? Venta { get; set; }

    public int VendedorId { get; set; }

    public Vendedor? Vendedor { get; set; }

    public int? ReglaComisionId { get; set; }

    public ReglaComision? ReglaComision { get; set; }

    public required string VendedorNombreAplicado { get; set; }

    public ModalidadComision ModalidadAplicada { get; set; }

    public decimal ValorAplicado { get; set; }

    /// <summary>Base usada: venta, utilidad o unidades vendidas.</summary>
    public decimal BaseCalculo { get; set; }

    public decimal Monto { get; set; }

    public EstadoComision EstadoComision { get; set; } = EstadoComision.Pendiente;

    public DateTime FechaCalculo { get; set; }

    public DateTime? FechaPago { get; set; }

    public string? ReferenciaPago { get; set; }

    public DateTime? AnuladaEn { get; set; }

    public string? MotivoAnulacion { get; set; }

    public int? UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public string? Observacion { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
